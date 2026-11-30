using ClienteConsola.Config;
using ClienteConsola.Models;
using System;
using System.Net;
using System.Net.Http.Json;
using System.Threading.Tasks;

namespace ClienteConsola.Services;

public class TituloService
{
    private readonly ApiClient _api;
    public TituloService(ApiClient api) => _api = api;

    public async Task<PaginaDTO<TituloDTO>> ListarAsync(int pagina, int tamano, string? buscar)
    {
        string url = $"{Rutas.Titulos}?pagina={pagina}&tamano={tamano}";
        if (!string.IsNullOrWhiteSpace(buscar)) url += $"&buscar={Uri.EscapeDataString(buscar)}";

        using var resp = await _api.EnviarAsync(HttpMethod.Get, url);
        await ApiClient.AsegurarExitoAsync(resp);
        return await resp.Content.ReadFromJsonAsync<PaginaDTO<TituloDTO>>(ApiClient.Json) ?? new();
    }

    public async Task<TituloDTO?> ObtenerAsync(int id)
    {
        using var resp = await _api.EnviarAsync(HttpMethod.Get, $"{Rutas.Titulos}/{id}");
        if (resp.StatusCode == HttpStatusCode.NotFound) return null;
        await ApiClient.AsegurarExitoAsync(resp);
        return await resp.Content.ReadFromJsonAsync<TituloDTO>(ApiClient.Json);
    }

    public async Task<TituloDTO> CrearAsync(TituloDTO dto)
    {
        using var resp = await _api.EnviarAsync(HttpMethod.Post, Rutas.Titulos, dto);
        await ApiClient.AsegurarExitoAsync(resp);
        return await resp.Content.ReadFromJsonAsync<TituloDTO>(ApiClient.Json) ?? dto;
    }

    public async Task<bool> ActualizarAsync(TituloDTO dto)
    {
        using var resp = await _api.EnviarAsync(HttpMethod.Put, $"{Rutas.Titulos}/{dto.Id}", dto);
        if (resp.StatusCode == HttpStatusCode.NotFound) return false;
        await ApiClient.AsegurarExitoAsync(resp);
        return true;
    }

    public async Task<bool> EliminarAsync(int id)
    {
        using var resp = await _api.EnviarAsync(HttpMethod.Delete, $"{Rutas.Titulos}/{id}");
        if (resp.StatusCode == HttpStatusCode.NotFound) return false;
        await ApiClient.AsegurarExitoAsync(resp);
        return true;
    }
}