using ClienteConsola.Helpers;
using ClienteConsola.Services;

namespace ClienteConsola.Views;

public class PantallaConfiguracion
{
    private readonly ConfiguracionService _config;
    public PantallaConfiguracion(ConfiguracionService config) => _config = config;

    public async Task EjecutarAsync()
    {
        while (true)
        {
            var cfg = await _config.ObtenerAsync();

            Consola.Cabecera("CONFIGURACIÓN DE LA APLICACIÓN");
            Console.WriteLine($"Persistencia activa:  {cfg.ModoPersistencia}");
            Console.WriteLine($"Enrutador MCP:        {cfg.ModoEnrutadorMcp}");
            Console.WriteLine($"Fichero CSV:          {cfg.RutaCsv}");
            Console.WriteLine();
            Console.WriteLine(" 1. Cambiar a Memoria (DataSet)");
            Console.WriteLine(" 2. Cambiar a MySQL (Entity Framework)");
            Console.WriteLine(" 0. Volver");
            Console.WriteLine();
            Console.Write("Opción: ");

            string? nuevo = (Console.ReadLine() ?? "").Trim() switch
            {
                "1" => "Memoria",
                "2" => "Mysql",
                "0" => null,
                _ => ""
            };

            if (nuevo is null) return;
            if (nuevo == "") { Consola.Aviso("Opción no válida."); Consola.Pausa(); continue; }

            if (string.Equals(nuevo, cfg.ModoPersistencia, StringComparison.OrdinalIgnoreCase))
            {
                Consola.Aviso($"Ya se está usando {cfg.ModoPersistencia}.");
                Consola.Pausa();
                continue;
            }

            var resultado = await _config.CambiarModoPersistenciaAsync(nuevo);
            Console.WriteLine();
            Console.WriteLine($"✔ {resultado.Message} Modo actual: {resultado.ModoActual}");
            Console.WriteLine("Recuerda: memoria y MySQL guardan datos independientes.");
            Console.WriteLine("Usa «Migrar» o «Importar» si quieres cargar datos en el nuevo modo.");
            Consola.Pausa();
        }
    }
}