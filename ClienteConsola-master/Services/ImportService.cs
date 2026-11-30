using ClienteConsola.Config;

namespace ClienteConsola.Services;

public class ImportService
{
    private readonly ApiClient _api;
    public ImportService(ApiClient api) => _api = api;

    // Importa el CSV en la persistencia que esté activa; devuelve cuántos títulos se cargaron
    public async Task<int> ImportarAsync()
    {
        using var resp = await _api.EnviarAsync(HttpMethod.Post, Rutas.Importar);
        await ApiClient.AsegurarExitoAsync(resp);

        string texto = (await resp.Content.ReadAsStringAsync()).Trim();
        return int.TryParse(texto, out int n) ? n : 0;
    }
}