using System.Net;
using System.Net.Http.Json;
using ClienteWpf.Config;
using ClienteWpf.Exceptions;
using ClienteWpf.Models;

namespace ClienteWpf.Services;

public class AuthService
{
    private readonly ApiClient _api;
    public AuthService(ApiClient api) => _api = api;

    public async Task LoginAsync(string usuario, string password)
    {
        LoginRequest body = new LoginRequest { Usuario = usuario, Password = password };
        using HttpResponseMessage resp = await _api.EnviarAsync(HttpMethod.Post, Rutas.Login, body, controlarSesion: false);

        if (resp.StatusCode == HttpStatusCode.Unauthorized)
            throw new ApiException("Usuario o contraseña incorrectos.");
        await ApiClient.AsegurarExitoAsync(resp);

        await GuardarTokenAsync(resp);
    }

    public async Task RegistrarAsync(string usuario, string password)
    {
        LoginRequest body = new LoginRequest { Usuario = usuario, Password = password };
        using HttpResponseMessage resp = await _api.EnviarAsync(HttpMethod.Post, Rutas.Register, body, controlarSesion: false);

        if (resp.StatusCode == HttpStatusCode.Conflict)
            throw new ApiException("Ese usuario ya existe.");
        await ApiClient.AsegurarExitoAsync(resp);

        await GuardarTokenAsync(resp);
    }

    private async Task GuardarTokenAsync(HttpResponseMessage resp)
    {
        LoginResponse? datos = await resp.Content.ReadFromJsonAsync<LoginResponse>(ApiClient.Json);
        if (datos == null || string.IsNullOrWhiteSpace(datos.Token))
            throw new ApiException("La API no devolvió ningún token.");

        // La API envía las horas de validez: se calcula la hora de caducidad
        DateTime? expira = null;
        if (datos.ExpiraEnHoras > 0) expira = DateTime.Now.AddHours(datos.ExpiraEnHoras);
        _api.IniciarSesion(datos.Token, expira);
    }

    public void CerrarSesion() => _api.CerrarSesion();
}
