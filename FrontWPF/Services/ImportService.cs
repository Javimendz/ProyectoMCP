using System.Text.Json;
using ClienteWpf.Config;

namespace ClienteWpf.Services;

public class ImportService
{
    private readonly ApiClient _api;
    public ImportService(ApiClient api) => _api = api;

    // Importa el CSV de Kaggle en la persistencia activa; devuelve cuántos títulos se cargaron
    public async Task<int> ImportarAsync()
    {
        using HttpResponseMessage resp = await _api.EnviarAsync(HttpMethod.Post, Rutas.Importar);
        await ApiClient.AsegurarExitoAsync(resp);

        // La API responde { "message": "...", "totalImportados": N }
        string texto = await resp.Content.ReadAsStringAsync();
        using JsonDocument doc = JsonDocument.Parse(texto);
        if (doc.RootElement.TryGetProperty("totalImportados", out JsonElement total))
            return total.GetInt32();
        return 0;
    }
}
