using System.Buffers.Binary;
using System.Diagnostics;
using System.IO;
using System.Media;
using System.Net.Http.Headers;
using System.Net.Http.Json;
using System.Text;
using System.Text.Json;
using ClienteWpf.Config;

namespace ClienteWpf.Services;

public class McpService
{
    private readonly ApiClient _api;
    public McpService(ApiClient api) => _api = api;

    // Envía la pregunta en lenguaje natural; la API responde { "respuesta": "..." }
    public async Task<string> ConsultarAsync(string pregunta)
    {
        using HttpResponseMessage resp = await _api.EnviarAsync(HttpMethod.Post, Rutas.Mcp, new { Pregunta = pregunta });
        await ApiClient.AsegurarExitoAsync(resp);

        string texto = await resp.Content.ReadAsStringAsync();
        try
        {
            using JsonDocument doc = JsonDocument.Parse(texto);
            if (doc.RootElement.ValueKind == JsonValueKind.Object &&
                doc.RootElement.TryGetProperty("respuesta", out JsonElement prop))
            {
                return prop.ToString();
            }
        }
        catch (JsonException) { }
        return texto;
    }

    public async Task CambiarModoEnrutadorAsync(string nuevoModo)
    {
        using HttpResponseMessage resp = await _api.EnviarAsync(HttpMethod.Post, Rutas.McpModoEnrutador, new { NuevoModo = nuevoModo });
        await ApiClient.AsegurarExitoAsync(resp);
    }

    // Lee la respuesta en voz alta: usa Piper (español local) si está configurado PiperVoice/PIPER_VOICE,
    // y si no, usa el TTS de Groq (inglés) como alternativa.
    public async Task HablarAsync(string texto, string groqApiKey, string piperVoice = "")
    {
        string? modeloResuelto = ResolverRutaEnProyecto(piperVoice);
        if (!string.IsNullOrWhiteSpace(modeloResuelto))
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

    private static async Task HablarConPiperAsync(string texto, string piperVoice)
    {
        string wavTemporal = Path.Combine(Path.GetTempPath(), $"piper_{Guid.NewGuid():N}.wav");
        try
        {
            string piperExe = ResolverEjecutablePiper();
            ProcessStartInfo psi = new ProcessStartInfo
            {
                FileName = piperExe,
                Arguments = $"--model \"{piperVoice}\" --output_file \"{wavTemporal}\"",
                WorkingDirectory = Path.GetDirectoryName(piperExe) ?? "",
                RedirectStandardInput = true,
                RedirectStandardError = true,
                UseShellExecute = false,
                CreateNoWindow = true,
                StandardInputEncoding = Encoding.UTF8
            };

            using Process? proc = Process.Start(psi);
            if (proc == null)
                throw new InvalidOperationException("No se pudo iniciar el proceso 'piper'.");

            await proc.StandardInput.WriteAsync(texto);
            proc.StandardInput.Close();

            string stderr = await proc.StandardError.ReadToEndAsync();
            await proc.WaitForExitAsync();

            if (proc.ExitCode != 0 || !File.Exists(wavTemporal))
                throw new InvalidOperationException($"Piper falló (código {proc.ExitCode}): {stderr.Trim()}");

            await Task.Run(() =>
            {
                using SoundPlayer player = new SoundPlayer(wavTemporal);
                player.PlaySync();
            });
        }
        finally
        {
            if (File.Exists(wavTemporal))
                try { File.Delete(wavTemporal); } catch { }
        }
    }

    private static string ResolverEjecutablePiper()
    {
        string? local = ResolverRutaEnProyecto(Path.Combine("piper", "piper", "piper.exe"));
        if (local is not null)
            return local;

        string localAppData = Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData);
        string candidato = Path.Combine(localAppData, "piper", "piper", "piper.exe");
        return File.Exists(candidato) ? candidato : "piper";
    }

    private static string? ResolverRutaEnProyecto(string? ruta)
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

    private static async Task HablarConGroqAsync(string texto, string groqApiKey)
    {
        using HttpClient http = new HttpClient();
        http.DefaultRequestHeaders.Authorization = new AuthenticationHeaderValue("Bearer", groqApiKey);

        // Groq solo tiene voces en inglés (canopylabs/orpheus-v1-english, voz troy)
        var body = new
        {
            model = "canopylabs/orpheus-v1-english",
            voice = "troy",
            input = texto,
            response_format = "wav"
        };

        using HttpResponseMessage resp = await http.PostAsJsonAsync("https://api.groq.com/openai/v1/audio/speech", body);
        if (!resp.IsSuccessStatusCode)
        {
            string detalle = await resp.Content.ReadAsStringAsync();
            throw new HttpRequestException($"Groq TTS devolvió {(int)resp.StatusCode}: {detalle}");
        }

        byte[] audio = await resp.Content.ReadAsByteArrayAsync();
        RepararCabeceraWav(audio);

        // SoundPlayer bloquea mientras suena: se ejecuta en segundo plano para no congelar la ventana
        await Task.Run(() =>
        {
            using MemoryStream ms = new MemoryStream(audio);
            using SoundPlayer player = new SoundPlayer(ms);
            player.PlaySync();
        });
    }

    // Groq genera el WAV en streaming con tamaño 0xFFFFFFFF; SoundPlayer exige tamaños reales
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
