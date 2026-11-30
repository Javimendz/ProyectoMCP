using ClienteConsola.Config;
using ClienteConsola.Exceptions;
using ClienteConsola.Models;
using System.Net;
using System.Net.Http.Json;
using System.Text.Json;

namespace ClienteConsola.Services;

public class AuthService
{
    private readonly ApiClient _api;
    public AuthService(ApiClient api) => _api = api;

    public async Task LoginAsync(string usuario, string password)
    {
        var body = new LoginRequest { Usuario = usuario, Password = password };
        using var resp = await _api.EnviarAsync(HttpMethod.Post, Rutas.Login, body, controlarSesion: false);

        if (resp.StatusCode == HttpStatusCode.Unauthorized)
            throw new ApiException(MensajeDeError(await resp.Content.ReadAsStringAsync()));
        await ApiClient.AsegurarExitoAsync(resp);

        var datos = await resp.Content.ReadFromJsonAsync<LoginResponse>(ApiClient.Json);
        if (datos is null || string.IsNullOrWhiteSpace(datos.Token))
            throw new ApiException("La API no devolvió ningún token.");

        // La API envía las horas de validez: se calcula la hora de caducidad
        DateTime? expira = datos.ExpiraEnHoras > 0 ? DateTime.Now.AddHours(datos.ExpiraEnHoras) : null;
        _api.IniciarSesion(datos.Token, expira);
    }

    public void CerrarSesion() => _api.CerrarSesion();

    // Traduce el motivo que envía la API al mensaje que ve el usuario
    private static string MensajeDeError(string cuerpo)
    {
        try
        {
            var error = JsonSerializer.Deserialize<LoginError>(cuerpo, ApiClient.Json);
            return error?.Motivo.ToLowerInvariant() switch
            {
                "usuario" => "Usuario erróneo.",
                "password" => "Contraseña errónea.",
                _ => "Usuario o contraseña incorrectos."
            };
        }
        catch (JsonException)
        {
            return "Usuario o contraseña incorrectos.";   // la API no envió un motivo
        }
    }
}