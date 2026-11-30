using System.Globalization;
using CsvHelper;
using CsvHelper.Configuration;
using ProyectoBackend.Model.DAO;
using ProyectoBackend.Model.DTO;

namespace ProyectoBackend.Services
{
    public class KaggleImportService : IKaggleImportService
    {
        private readonly IOrchestrator _orchestrator;
        private readonly IServiceProvider _serviceProvider;

        public KaggleImportService(IOrchestrator orchestrator, IServiceProvider serviceProvider)
        {
            _orchestrator = orchestrator;
            _serviceProvider = serviceProvider;
        }

        public async Task<List<TituloDTO>> LeerCsvAsync(string ruta)
        {
            // Ruta relativa, se busca junto al ejecutable (funciona en local y en Docker)
            string path = Path.IsPathRooted(ruta) ? ruta : Path.Combine(AppContext.BaseDirectory, ruta);
            if (!File.Exists(path))
            {
                string altPath = Path.Combine(Directory.GetCurrentDirectory(), ruta);
                if (File.Exists(altPath)) path = altPath;
                else throw new FileNotFoundException($"No se encuentra el CSV: {path}", path);
            }

            var config = new CsvConfiguration(CultureInfo.InvariantCulture)
            {
                HasHeaderRecord = true,
                MissingFieldFound = null,
                BadDataFound = null,
                HeaderValidated = null
            };

            var resultado = new List<TituloDTO>();
            using var reader = new StreamReader(path);
            using var csv = new CsvReader(reader, config);

            await csv.ReadAsync();
            csv.ReadHeader();

            while (await csv.ReadAsync())
            {
                string? rating = Limpiar(csv.GetField("rating"));
                string? duracion = Limpiar(csv.GetField("duration"));

                // Tres filas del dataset traen la duración en la columna rating
                if (duracion is null && rating is not null &&
                    rating.EndsWith("min", StringComparison.OrdinalIgnoreCase))
                {
                    duracion = rating;
                    rating = null;
                }

                int.TryParse(csv.GetField("release_year"), out int anio);

                resultado.Add(new TituloDTO
                {
                    CodigoOriginal = Limpiar(csv.GetField("show_id")) ?? "",
                    Tipo = Limpiar(csv.GetField("type")) ?? "",
                    Nombre = Limpiar(csv.GetField("title")) ?? "",
                    FechaAlta = ParseFecha(csv.GetField("date_added")),
                    AnioEstreno = anio,
                    Clasificacion = rating,
                    Duracion = duracion,
                    Descripcion = Limpiar(csv.GetField("description")) ?? "",
                    Generos = Dividir(csv.GetField("listed_in")),
                    Paises = Dividir(csv.GetField("country")),
                    Directores = Dividir(csv.GetField("director")),
                    Reparto = Dividir(csv.GetField("cast"))
                });
            }

            return resultado;
        }

        public async Task<int> ImportarDesdeCsvAsync()
        {
            // RutaCsv nunca es null (vale "" por defecto), por eso se comprueba si está vacía
            string rutaCsv = string.IsNullOrWhiteSpace(_orchestrator.RutaCsv)
                ? "Data/netflix.csv"
                : _orchestrator.RutaCsv;
            var titulosDto = await LeerCsvAsync(rutaCsv);

            if (titulosDto.Count == 0) return 0;

            var dao = _orchestrator.ResolveDAO(_serviceProvider);
            int totalImportados = await dao.ImportarAsync(titulosDto);

            return totalImportados;
        }

        // Cadena vacía -> null
        private static string? Limpiar(string? s) =>
            string.IsNullOrWhiteSpace(s) ? null : s.Trim();

        // "September 25, 2021" -> DateTime
        private static DateTime? ParseFecha(string? s) =>
            DateTime.TryParseExact(s?.Trim(), "MMMM d, yyyy", CultureInfo.InvariantCulture,
                                   DateTimeStyles.None, out var d) ? d : null;

        // "A, B, C" -> ["A","B","C"] sin vacíos ni repetidos
        private static List<string> Dividir(string? s) =>
            string.IsNullOrWhiteSpace(s)
                ? new List<string>()
                : s.Split(',')
                   .Select(x => x.Trim())
                   .Where(x => x.Length > 0)
                   .Distinct(StringComparer.OrdinalIgnoreCase)
                   .ToList();
    }
}