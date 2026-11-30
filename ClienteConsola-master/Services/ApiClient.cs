using ClienteConsola.Exceptions;
using System;
using System.Net;
using System.Net.Http.Headers;
using System.Text.Json;
using System.Threading.Tasks;

namespace ClienteConsola.Services;

// Capa base: un único HttpClient, el token JWT en memoria y el tratamiento de errores
public class ApiClient
{
    public static readonly JsonSerializerOptions Json = new(JsonSerializerDefaults.Web);
    private readonly HttpClient _http;

    public ApiClient(string baseUrl)
    {
        _http = new HttpClient
        {
            BaseAddress = new Uri(baseUrl.TrimEnd('/') + "/"),
            Timeout = TimeSpan.FromMinutes(10)   // la importación puede tardar
        };
    }

    public bool Autenticado => _http.DefaultRequestHeaders.Authorization is not null;
    public DateTime? Expira { get; private set; }

    // Guarda el token: se enviará en todas las peticiones siguientes
    public void IniciarSesion(string token, DateTime? expira)
    {
        _http.DefaultRequestHeaders.Authorization = new AuthenticationHeaderValue("Bearer", token);
        Expira = expira;
    }

    public void CerrarSesion()
    {
        _http.DefaultRequestHeaders.Authorization = null;
        Expira = null;
    }

    public async Task<HttpResponseMessage> EnviarAsync(
        HttpMethod metodo, string url, object? cuerpo = null, bool controlarSesion = true)
    {
        using var req = new HttpRequestMessage(metodo, url);
        if (cuerpo is not null)
            req.Content = System.Net.Http.Json.JsonContent.Create(cuerpo, options: Json);

        var resp = await _http.SendAsync(req);
        if (controlarSesion && resp.StatusCode == HttpStatusCode.Unauthorized)
        {
            resp.Dispose();
            CerrarSesion();   // token caducado o inválido
            throw new ApiException("La sesión ha caducado o no es válida.");
        }
        return resp;
    }

    public static async Task AsegurarExitoAsync(HttpResponseMessage resp)
    {
        if (resp.IsSuccessStatusCode) return;
        string cuerpo = await resp.Content.ReadAsStringAsync();
        if (cuerpo.Length > 300) cuerpo = cuerpo[..300] + "…";
        throw new ApiException($"La API respondió {(int)resp.StatusCode} {resp.ReasonPhrase}. {cuerpo}");
    }
}