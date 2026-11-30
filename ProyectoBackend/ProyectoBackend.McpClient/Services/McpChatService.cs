using System.Net.Http.Headers;
using System.Net.Http.Json;
using System.Text.Json;
using System.Text.Json.Serialization;
using Microsoft.Extensions.Options;
using ModelContextProtocol.Client;
using ModelContextProtocol.Protocol;
using ProyectoBackend.Options;

namespace ProyectoBackend.McpClient.Services
{
    public class McpChatService
    {
        private readonly IOptionsMonitor<ConfigModel> _config;

        public McpChatService(IOptionsMonitor<ConfigModel> config)
        {
            _config = config;
        }

        public async Task<string> ConsultarAsync(string pregunta, ModoEnrutadorMcp? modoOverride = null)
        {
            var cfg = _config.CurrentValue;
            var modo = modoOverride ?? cfg.ModoEnrutadorMcp;
            using var httpMcp = new HttpClient { Timeout = TimeSpan.FromSeconds(10) };
            var transporte = new HttpClientTransport(new HttpClientTransportOptions
            {
                Endpoint = new Uri(cfg.McpServerUrl),
                TransportMode = HttpTransportMode.StreamableHttp
            }, httpMcp);

            await using var cliente = await ModelContextProtocol.Client.McpClient.CreateAsync(transporte);

            if (modo == ModoEnrutadorMcp.Reglas)
            {
                var resultadoRegla = await IntentarPorReglasAsync(cliente, pregunta);
                if (resultadoRegla != null)
                    return resultadoRegla;
            }

            return await ConsultarConGeminiAsync(cliente, cfg, pregunta);
        }

        private static async Task<string?> IntentarPorReglasAsync(ModelContextProtocol.Client.McpClient cliente, string pregunta)
        {
            var texto = pregunta.ToLowerInvariant();

            if (texto.Contains("cuántos") || texto.Contains("cuantos") || texto.Contains("total"))
                return await EjecutarToolAsync(cliente, "contar_titulos", new());

            var matchId = System.Text.RegularExpressions.Regex.Match(texto, @"\bid\s+(\d+)\b");
            if (matchId.Success && int.TryParse(matchId.Groups[1].Value, out int id))
                return await EjecutarToolAsync(cliente, "obtener_titulo_por_id", new() { ["id"] = id });

            if (texto.StartsWith("buscar ") || texto.StartsWith("busca "))
            {
                var termino = pregunta.Substring(pregunta.IndexOf(' ') + 1).Trim();
                if (!string.IsNullOrWhiteSpace(termino))
                    return FormatearLista(await EjecutarToolAsync(cliente, "buscar_titulos", new() { ["buscar"] = termino }));
            }

            if (texto.Contains("película") || texto.Contains("pelicula") || texto.Contains("movie"))
                return FormatearLista(await EjecutarToolAsync(cliente, "filtrar_titulos", new() { ["tipo"] = "Movie" }));

            if (texto.Contains("serie") || texto.Contains("tv show"))
                return FormatearLista(await EjecutarToolAsync(cliente, "filtrar_titulos", new() { ["tipo"] = "TV Show" }));

            return null;
        }

        private static string FormatearLista(string json)
        {
            try
            {
                using var doc = JsonDocument.Parse(json);
                var array = doc.RootElement.ValueKind == JsonValueKind.Array
                    ? doc.RootElement
                    : doc.RootElement.TryGetProperty("elementos", out var el) ? el : default;

                if (array.ValueKind != JsonValueKind.Array)
                    return json;

                var lineas = array.EnumerateArray().Select(item =>
                {
                    var nombre = item.TryGetProperty("nombre", out var n) ? n.GetString() : "Sin nombre";
                    var anio = item.TryGetProperty("anioEstreno", out var a) ? a.GetInt32().ToString() : "?";
                    var tipo = item.TryGetProperty("tipo", out var t) ? t.GetString() : "";
                    return $"- {nombre} ({anio}) [{tipo}]";
                });

                return string.Join("\n", lineas);
            }
            catch
            {
                return json;
            }
        }

        private static async Task<string> ConsultarConGeminiAsync(
            ModelContextProtocol.Client.McpClient cliente, ConfigModel cfg, string pregunta)
        {
            var herramientas = await cliente.ListToolsAsync();
            var tools = herramientas.Select(h => new
            {
                type = "function",
                function = new { name = h.Name, description = h.Description, parameters = h.JsonSchema }
            }).ToArray();

            using var http = new HttpClient { Timeout = TimeSpan.FromSeconds(120) };
            http.DefaultRequestHeaders.Authorization = new AuthenticationHeaderValue("Bearer", cfg.GeminiApiKey);

            var solicitud = new
            {
                model = cfg.GeminiModel,
                messages = new[]
                {
                    new { role = "system", content = "Usa las herramientas MCP disponibles para responder sobre el catálogo." },
                    new { role = "user", content = pregunta }
                },
                tools
            };

            HttpResponseMessage? resp = null;
            for (int intento = 1; intento <= 3; intento++)
            {
                resp?.Dispose();
                resp = await http.PostAsJsonAsync(
                    "https://api.groq.com/openai/v1/chat/completions", solicitud);
                if ((int)resp.StatusCode is 503 or 429 && intento < 3)
                {
                    await Task.Delay(2000);
                    continue;
                }
                break;
            }

            using var respChecked = resp!;
            if (!respChecked.IsSuccessStatusCode)
            {
                var detalle = await respChecked.Content.ReadAsStringAsync();
                throw new HttpRequestException($"Error Gemini {(int)respChecked.StatusCode}: {detalle}");
            }

            var data = await respChecked.Content.ReadFromJsonAsync<RespuestaLlm>();
            var msg = data?.Choices?.FirstOrDefault()?.Message;

            if (msg?.ToolCalls is { Length: > 0 } llamadas && llamadas[0]?.Function is { Name: not null } fn)
            {
                var llamada = llamadas[0]!;
                var args = JsonSerializer.Deserialize<Dictionary<string, object?>>(fn.Arguments ?? "{}") ?? new();
                var resultadoTool = await EjecutarToolAsync(cliente, fn.Name, args);

                // Segunda llamada a Gemini con el resultado de la tool para que redacte la respuesta final
                var solicitudFinal = new
                {
                    model = cfg.GeminiModel,
                    messages = new[]
                    {
                        new { role = "system", content = "Responde de forma clara y concisa en español usando únicamente los datos devueltos por la herramienta. Escribe los números sin separadores de miles (ej. 2752)." },
                        new { role = "user", content = $"Pregunta: {pregunta}\n\nDatos ({fn.Name}):\n{resultadoTool}" }
                    }
                };

                HttpResponseMessage? respFinal = null;
                for (int intento = 1; intento <= 3; intento++)
                {
                    respFinal?.Dispose();
                    respFinal = await http.PostAsJsonAsync(
                        "https://api.groq.com/openai/v1/chat/completions", solicitudFinal);
                    if ((int)respFinal.StatusCode is 503 or 429 && intento < 3)
                    {
                        await Task.Delay(2000);
                        continue;
                    }
                    break;
                }

                using var respFinalChecked = respFinal!;
                if (respFinalChecked.IsSuccessStatusCode)
                {
                    var dataFinal = await respFinalChecked.Content.ReadFromJsonAsync<RespuestaLlm>();
                    var textoFinal = dataFinal?.Choices?.FirstOrDefault()?.Message?.Content;
                    if (!string.IsNullOrWhiteSpace(textoFinal))
                        return textoFinal;
                }

                return resultadoTool;
            }

            return msg?.Content ?? "Sin respuesta del modelo.";
        }

        private static async Task<string> EjecutarToolAsync(
            ModelContextProtocol.Client.McpClient cliente, string nombre, Dictionary<string, object?> args)
        {
            var res = await cliente.CallToolAsync(nombre, args);
            return string.Join("\n", res.Content.OfType<TextContentBlock>().Select(b => b.Text));
        }

        private record RespuestaLlm(EleccionLlm?[]? Choices);
        private record EleccionLlm(MensajeLlm? Message);
        private record MensajeLlm(string? Content, [property: JsonPropertyName("tool_calls")] LlamadaLlm?[]? ToolCalls);
        private record LlamadaLlm(string? Id, FuncionLlm? Function);
        private record FuncionLlm(string? Name, string? Arguments);
    }
}
