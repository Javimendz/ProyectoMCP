using ClienteConsola.Helpers;
using ClienteConsola.Services;

namespace ClienteConsola.Views;

public class PantallaImportacion
{
    private readonly ImportService _import;
    private readonly ConfiguracionService _config;

    public PantallaImportacion(ImportService import, ConfiguracionService config)
    {
        _import = import;
        _config = config;
    }

    public async Task ImportarAsync()
    {
        var cfg = await _config.ObtenerAsync();
        Console.WriteLine($"Persistencia activa: {cfg.ModoPersistencia}");
        Console.WriteLine();
        Console.WriteLine("¿A qué persistencia quieres importar el CSV?");
        Console.WriteLine(" 1. Memoria (DataSet)");
        Console.WriteLine(" 2. MySQL (Entity Framework)");
        Console.WriteLine(" 0. Cancelar");
        Console.Write("Opción: ");

        string? destino = (Console.ReadLine() ?? "").Trim() switch
        {
            "1" => "Memoria",
            "2" => "Mysql",
            "0" => null,
            _ => ""
        };
        if (destino is null) return;
        if (destino == "") { Consola.Aviso("Opción no válida."); return; }

        // La API importa en la persistencia activa: si es otra, se cambia antes
        if (!string.Equals(destino, cfg.ModoPersistencia, StringComparison.OrdinalIgnoreCase))
        {
            if (!Consola.Confirmar($"La persistencia activa pasará de {cfg.ModoPersistencia} a {destino}. ¿Continuar?"))
                return;
            await _config.CambiarModoPersistenciaAsync(destino);
        }

        Console.WriteLine("Importando… puede tardar unos segundos.");
        int n = await _import.ImportarAsync();
        Console.WriteLine($"✔ Importación completada en {destino}: {n} títulos.");
        Console.WriteLine($"La persistencia activa es ahora {destino}.");
    }
}