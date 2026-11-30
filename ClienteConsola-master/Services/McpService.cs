using ClienteConsola.Config;
using System.Buffers.Binary;
using System.IO;
using System.Media;
using System.Net.Http;
using System.Net.Http.Headers;
using System.Net.Http.Json;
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

    public async Task HablarConGroqAsync(string texto, string groqApiKey)
    {
        // Groq solo tiene voces en inglés: si el .env define PIPER_VOICE, se lee en español con Piper (local)
        string? piperVoz = Environment.GetEnvironmentVariable("PIPER_VOICE");
        if (!string.IsNullOrWhiteSpace(piperVoz) && !OperatingSystem.IsWindows())
        {
            await HablarConPiperAsync(texto, piperVoz);
            return;
        }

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

        // Linux/macOS: SoundPlayer no existe, se guarda el WAV y se reproduce con el reproductor del sistema
        string ruta = Path.Combine(Path.GetTempPath(), "respuesta_mcp.wav");
        await File.WriteAllBytesAsync(ruta, audioBytes);
        string reproductor = OperatingSystem.IsMacOS() ? "afplay"
            : File.Exists("/usr/bin/pw-play") ? "pw-play"
            : File.Exists("/usr/bin/paplay") ? "paplay"
            : "aplay";
        using var proceso = System.Diagnostics.Process.Start(reproductor, ruta);
        await proceso.WaitForExitAsync();
    }

    private static async Task HablarConPiperAsync(string texto, string voz)
    {
        string piper = Environment.GetEnvironmentVariable("PIPER_BIN") ?? "piper";
        string ruta = Path.Combine(Path.GetTempPath(), "respuesta_mcp.wav");

        var inicio = new System.Diagnostics.ProcessStartInfo(piper)
        {
            RedirectStandardInput = true,
            RedirectStandardError = true,
            UseShellExecute = false
        };
        inicio.ArgumentList.Add("-m");
        inicio.ArgumentList.Add(voz);
        inicio.ArgumentList.Add("-f");
        inicio.ArgumentList.Add(ruta);

        using (var proceso = System.Diagnostics.Process.Start(inicio)!)
        {
            await proceso.StandardInput.WriteAsync(texto);
            proceso.StandardInput.Close();
            await proceso.StandardError.ReadToEndAsync();
            await proceso.WaitForExitAsync();
        }

        string reproductor = File.Exists("/usr/bin/pw-play") ? "pw-play"
            : File.Exists("/usr/bin/paplay") ? "paplay"
            : "aplay";
        using var player = System.Diagnostics.Process.Start(reproductor, ruta);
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