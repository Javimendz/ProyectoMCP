using ClienteConsola.Config;
using ClienteConsola.Helpers;
using ClienteConsola.Services;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Text.Json;
using System.Threading.Tasks;

namespace ClienteConsola.Views;

public class PantallaMcp
{
    private readonly McpService _mcp;
    private readonly ConfigModel _config;

    public PantallaMcp(McpService mcp, ConfigModel config)
    {
        _mcp = mcp;
        _config = config;
    }

    public async Task EjecutarAsync()
    {
        string? groqApiKey = !string.IsNullOrWhiteSpace(_config.GroqApiKey)
            ? _config.GroqApiKey
            : Environment.GetEnvironmentVariable("GROQ_API_KEY");
        string? piperVoice = !string.IsNullOrWhiteSpace(Environment.GetEnvironmentVariable("PIPER_VOICE"))
            ? Environment.GetEnvironmentVariable("PIPER_VOICE")
            : _config.PiperVoice;

        while (true)
        {
            Console.WriteLine();
            Console.WriteLine("--- Menú MCP ---");
            Console.WriteLine("1. Consultar en lenguaje natural");
            Console.WriteLine("2. Cambiar modo del enrutador (Reglas / Llm)");
            Console.WriteLine("0. Volver");
            Console.Write("Elige una opción: ");
            string? opcion = Console.ReadLine()?.Trim();

            switch (opcion)
            {
                case "1":
                    await ConsultarBucleAsync(groqApiKey, piperVoice);
                    break;
                case "2":
                    Console.WriteLine("1. Reglas");
                    Console.WriteLine("2. Llm");
                    Console.Write("Elige modo (1/2) o vacío para cancelar: ");
                    string? modoOp = Console.ReadLine()?.Trim();
                    string? nuevoModo = modoOp switch
                    {
                        "1" => "Reglas",
                        "2" => "Llm",
                        _ => null
                    };
                    if (nuevoModo is null) break;

                    Console.WriteLine(await _mcp.CambiarModoEnrutadorAsync(nuevoModo));
                    break;
                case "0":
                case "q":
                case "Q":
                    return;
                default:
                    Console.WriteLine("Opción no válida.");
                    break;
            }
        }
    }

    private async Task ConsultarBucleAsync(string? groqApiKey, string? piperVoice)
    {
        Console.WriteLine("Escribe tu pregunta en lenguaje natural (vacío o 'q' para volver).");
        Console.WriteLine("Ejemplo: ¿Cuántas películas hay de 2020?");

        while (true)
        {
            Console.WriteLine();
            string? consulta = Consola.LeerOpcional("Consulta");
            if (consulta is null || consulta.Equals("q", StringComparison.OrdinalIgnoreCase)) return;

            Console.WriteLine("Consultando…");
            Console.WriteLine();
            string respuesta = await _mcp.ConsultarAsync(consulta);
            ImprimirRespuesta(respuesta);

            bool tienePiper = McpService.ResolverModeloPiper(piperVoice) is not null;
            if (!tienePiper && string.IsNullOrWhiteSpace(groqApiKey))
            {
                Console.WriteLine("[TTS] No se encontró PiperVoice/PIPER_VOICE válido ni GROQ_API_KEY (en appsettings.json o .env).");
            }
            else if (!string.IsNullOrWhiteSpace(respuesta))
            {
                try
                {
                    await _mcp.HablarAsync(respuesta, groqApiKey, piperVoice);
                }
                catch (Exception ex)
                {
                    Console.WriteLine($"[TTS] No se pudo reproducir el audio: {ex.Message}");
                }
            }
        }
    }

    private static void ImprimirRespuesta(string respuesta)
    {
        if (string.IsNullOrWhiteSpace(respuesta))
        {
            Console.WriteLine(respuesta);
            return;
        }

        string trimmed = respuesta.TrimStart();
        if (trimmed.StartsWith('['))
        {
            try
            {
                using var doc = JsonDocument.Parse(trimmed);
                if (doc.RootElement.ValueKind == JsonValueKind.Array && doc.RootElement.GetArrayLength() > 0 &&
                    doc.RootElement[0].ValueKind == JsonValueKind.Object)
                {
                    ImprimirTablaJson(doc.RootElement);
                    return;
                }
            }
            catch (JsonException) { }
        }

        Console.WriteLine(respuesta);
    }

    private static void ImprimirTablaJson(JsonElement array)
    {
        var filas = new List<Dictionary<string, string>>();
        var columnas = new List<string>();

        foreach (var item in array.EnumerateArray())
        {
            if (item.ValueKind != JsonValueKind.Object) continue;
            var fila = new Dictionary<string, string>();
            foreach (var prop in item.EnumerateObject())
            {
                if (!columnas.Contains(prop.Name))
                    columnas.Add(prop.Name);

                fila[prop.Name] = prop.Value.ValueKind switch
                {
                    JsonValueKind.Array => string.Join(", ", prop.Value.EnumerateArray().Select(e => e.ToString())),
                    JsonValueKind.Null => "",
                    _ => prop.Value.ToString()
                };
            }
            filas.Add(fila);
        }

        if (filas.Count == 0 || columnas.Count == 0)
        {
            Console.WriteLine("Sin resultados.");
            return;
        }

        // Limitar ancho de cada columna para que quepa en consola
        const int maxAncho = 28;
        var anchos = columnas.ToDictionary(
            c => c,
            c => Math.Min(maxAncho, Math.Max(c.Length, filas.Max(f => f.GetValueOrDefault(c, "").Length))));

        string separador = string.Join("-+-", columnas.Select(c => new string('-', anchos[c])));
        Console.WriteLine(string.Join(" | ", columnas.Select(c => Truncar(c, anchos[c]).PadRight(anchos[c]))));
        Console.WriteLine(separador);

        foreach (var fila in filas)
        {
            Console.WriteLine(string.Join(" | ", columnas.Select(c =>
                Truncar(fila.GetValueOrDefault(c, ""), anchos[c]).PadRight(anchos[c]))));
        }

        Console.WriteLine($"\nTotal: {filas.Count} elemento(s).");
    }

    private static string Truncar(string texto, int max) =>
        texto.Length <= max ? texto : texto[..(max - 1)] + "…";
}