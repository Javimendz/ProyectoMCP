using System.Net.Http.Json;
using ClienteConsola.Config;
using ClienteConsola.Models;

namespace ClienteConsola.Services;

public class ConfiguracionService
{
    private readonly ApiClient _api;
    public ConfiguracionService(ApiClient api) => _api = api;

    public async Task<ConfiguracionDTO> ObtenerAsync()
    {
        using var resp = await _api.EnviarAsync(HttpMethod.Get, Rutas.Configuracion);
        await ApiClient.AsegurarExitoAsync(resp);
        return await resp.Content.ReadFromJsonAsync<ConfiguracionDTO>(ApiClient.Json) ?? new();
    }

    public async Task<CambioModoResponse> CambiarModoPersistenciaAsync(string nuevoModo)
    {
        var body = new CambioModoDTO { NuevoModo = nuevoModo };
        using var resp = await _api.EnviarAsync(HttpMethod.Post, Rutas.ModoPersistencia, body);
        await ApiClient.AsegurarExitoAsync(resp);
        return await resp.Content.ReadFromJsonAsync<CambioModoResponse>(ApiClient.Json) ?? new();
    }
}