using ClienteConsola.Config;
using System.Buffers.Binary;
using System.Diagnostics;
using System.IO;
using System.Media;
using System.Net.Http;
using System.Net.Http.Headers;
using System.Net.Http.Json;
using System.Text;
using System.Text.Json;
using System.Threading.Tasks;

namespace ClienteConsola.Services;

public class McpService
{
    private readonly ApiClient _api;
    public McpService(ApiClient api) => _api = api;

    public async Task<string> ConsultarAsync(string consulta)
    {
        using var resp = await _api.EnviarAsync(HttpMethod.Post, Rutas.Mcp, new { Pregunta = consulta });
        await ApiClient.AsegurarExitoAsync(resp);

        string texto = await resp.Content.ReadAsStringAsync();
        try
        {
            using var doc = JsonDocument.Parse(texto);
            if (doc.RootElement.ValueKind == JsonValueKind.Object &&
                doc.RootElement.TryGetProperty("respuesta", out var prop) &&
                prop.ValueKind == JsonValueKind.String)
            {
                return prop.GetString() ?? texto;
            }
            if (doc.RootElement.ValueKind == JsonValueKind.String)
            {
                return doc.RootElement.GetString() ?? texto;
            }
        }
        catch (JsonException) { }
        return texto;
    }

    public async Task<string> CambiarModoEnrutadorAsync(string nuevoModo)
    {
        using var resp = await _api.EnviarAsync(HttpMethod.Post, Rutas.McpModoEnrutador, new { NuevoModo = nuevoModo });
        await ApiClient.AsegurarExitoAsync(resp);
        return await resp.Content.ReadAsStringAsync();
    }

    // Lee la respuesta en voz alta: usa Piper (español local) si hay modelo válido configurado,
    // y si no, usa el TTS de Groq (inglés) como alternativa.
    public async Task HablarAsync(string texto, string? groqApiKey, string? piperVoice = null)
    {
        string? modeloResuelto = ResolverModeloPiper(piperVoice);
        if (modeloResuelto is not null)
        {
            await HablarConPiperAsync(texto, modeloResuelto);
            return;
        }

        if (!string.IsNullOrWhiteSpace(groqApiKey))
        {
            await HablarConGroqAsync(texto, groqApiKey);
            return;
        }

        throw new InvalidOperationException("Configura PiperVoice (PIPER_VOICE) o GroqApiKey (GROQ_API_KEY).");
    }

    public static string? ResolverModeloPiper(string? ruta)
    {
        if (string.IsNullOrWhiteSpace(ruta)) return null;
        string normalizada = ruta.Replace('/', Path.DirectorySeparatorChar);
        if (Path.IsPathRooted(normalizada))
            return File.Exists(normalizada) ? normalizada : null;

        foreach (string inicio in new[] { Directory.GetCurrentDirectory(), AppContext.BaseDirectory })
        {
            DirectoryInfo? dir = new DirectoryInfo(inicio);
            while (dir is not null)
            {
                string candidato = Path.Combine(dir.FullName, normalizada);
                if (File.Exists(candidato))
                    return candidato;
                dir = dir.Parent;
            }
        }
        return null;
    }

    public async Task HablarConGroqAsync(string texto, string groqApiKey)
    {
        using var http = new HttpClient();
        http.DefaultRequestHeaders.Authorization = new AuthenticationHeaderValue("Bearer", groqApiKey);
        var body = new
        {
            model = "canopylabs/orpheus-v1-english",
            voice = "troy",
            input = texto,
            response_format = "wav"
        };
        using var resp = await http.PostAsJsonAsync("https://api.groq.com/openai/v1/audio/speech", body);
        if (!resp.IsSuccessStatusCode)
        {
            string detalle = await resp.Content.ReadAsStringAsync();
            throw new HttpRequestException($"Groq TTS devolvió {(int)resp.StatusCode} ({resp.ReasonPhrase}): {detalle}");
        }
        var audioBytes = await resp.Content.ReadAsByteArrayAsync();
        RepararCabeceraWav(audioBytes);

        if (OperatingSystem.IsWindows())
        {
            using var ms = new MemoryStream(audioBytes);
            using var player = new SoundPlayer(ms);
            player.PlaySync();
            return;
        }

        string ruta = Path.Combine(Path.GetTempPath(), $"groq_{Guid.NewGuid():N}.wav");
        try
        {
            await File.WriteAllBytesAsync(ruta, audioBytes);
            await ReproducirArchivoWavAsync(ruta);
        }
        finally
        {
            if (File.Exists(ruta))
                try { File.Delete(ruta); } catch { }
        }
    }

    private static async Task HablarConPiperAsync(string texto, string voz)
    {
        string piper = ResolverEjecutablePiper();
        string ruta = Path.Combine(Path.GetTempPath(), $"piper_{Guid.NewGuid():N}.wav");
        try
        {
            string? dirPiper = Path.GetDirectoryName(piper);
            var inicio = new ProcessStartInfo(piper)
            {
                WorkingDirectory = string.IsNullOrEmpty(dirPiper) ? "" : dirPiper,
                RedirectStandardInput = true,
                RedirectStandardError = true,
                UseShellExecute = false,
                CreateNoWindow = true,
                StandardInputEncoding = Encoding.UTF8
            };
            inicio.ArgumentList.Add("--model");
            inicio.ArgumentList.Add(voz);
            inicio.ArgumentList.Add("--output_file");
            inicio.ArgumentList.Add(ruta);

            using Process? proceso = Process.Start(inicio);
            if (proceso is null)
                throw new InvalidOperationException("No se pudo iniciar el proceso 'piper'.");

            await proceso.StandardInput.WriteAsync(texto);
            proceso.StandardInput.Close();

            string stderr = await proceso.StandardError.ReadToEndAsync();
            await proceso.WaitForExitAsync();

            if (proceso.ExitCode != 0 || !File.Exists(ruta))
                throw new InvalidOperationException($"Piper falló (código {proceso.ExitCode}): {stderr.Trim()}");

            await ReproducirArchivoWavAsync(ruta);
        }
        finally
        {
            if (File.Exists(ruta))
                try { File.Delete(ruta); } catch { }
        }
    }

    private static string ResolverEjecutablePiper()
    {
        string? envBin = Environment.GetEnvironmentVariable("PIPER_BIN");
        if (!string.IsNullOrWhiteSpace(envBin))
            return envBin;

        if (OperatingSystem.IsWindows())
        {
            string? localProyecto = ResolverModeloPiper(Path.Combine("piper", "piper", "piper.exe"));
            if (localProyecto is not null)
                return localProyecto;

            string localAppData = Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData);
            string candidato = Path.Combine(localAppData, "piper", "piper", "piper.exe");
            if (File.Exists(candidato))
                return candidato;
        }

        return "piper";
    }

    private static async Task ReproducirArchivoWavAsync(string ruta)
    {
        if (OperatingSystem.IsWindows())
        {
            await Task.Run(() =>
            {
                if (!OperatingSystem.IsWindows()) return;
                using var player = new SoundPlayer(ruta);
                player.PlaySync();
            });
            return;
        }

        string reproductor = OperatingSystem.IsMacOS() ? "afplay"
            : File.Exists("/usr/bin/pw-play") ? "pw-play"
            : File.Exists("/usr/bin/paplay") ? "paplay"
            : "aplay";
        using var player = Process.Start(reproductor, ruta);
        if (player is not null)
            await player.WaitForExitAsync();
    }

    // Groq genera el WAV en streaming con tamaño 0xFFFFFFFF en RIFF y data; SoundPlayer exige tamaños reales.
    private static void RepararCabeceraWav(byte[] wav)
    {
        if (wav.Length < 44) return;
        if (wav[0] != 'R' || wav[1] != 'I' || wav[2] != 'F' || wav[3] != 'F') return;

        if (BinaryPrimitives.ReadUInt32LittleEndian(wav.AsSpan(4, 4)) == 0xFFFFFFFF)
            BinaryPrimitives.WriteUInt32LittleEndian(wav.AsSpan(4, 4), (uint)(wav.Length - 8));

        for (int i = 12; i <= wav.Length - 8; i++)
        {
            if (wav[i] == 'd' && wav[i + 1] == 'a' && wav[i + 2] == 't' && wav[i + 3] == 'a')
            {
                if (BinaryPrimitives.ReadUInt32LittleEndian(wav.AsSpan(i + 4, 4)) == 0xFFFFFFFF)
                    BinaryPrimitives.WriteUInt32LittleEndian(wav.AsSpan(i + 4, 4), (uint)(wav.Length - (i + 8)));
                break;
            }
        }
    }
}