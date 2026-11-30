using System.ComponentModel;
using ModelContextProtocol.Server;
using ProyectoBackend.Model.DAO;
using ProyectoBackend.Model.DTO;

namespace ProyectoBackend.Mcp.Tools
{
    [McpServerToolType]
    public static class TitulosTools
    {
        [McpServerTool(Name = "contar_titulos"), Description("Devuelve el número total de títulos en el catálogo")]
        public static Task<int> ContarTitulos(ITituloDAO dao) => dao.ContarAsync();

        [McpServerTool(Name = "buscar_titulos"), Description("Busca títulos por nombre o texto con paginación")]
        public static Task<PaginaDTO<TituloDTO>> BuscarTitulos(
            ITituloDAO dao,
            [Description("Texto a buscar en el título")] string? buscar = null,
            [Description("Número de página (empieza en 1)")] int pagina = 1,
            [Description("Tamaño de página")] int tamano = 10)
            => dao.ObtenerPaginaAsync(pagina, tamano, buscar);

        [McpServerTool(Name = "obtener_titulo_por_id"), Description("Obtiene el detalle completo de un título por su ID")]
        public static Task<TituloDTO?> ObtenerPorId(
            ITituloDAO dao,
            [Description("ID numérico del título")] int id)
            => dao.ObtenerPorIdAsync(id);

        [McpServerTool(Name = "filtrar_titulos"), Description("Filtra títulos por tipo, año de estreno, género o país, y opcionalmente ordena por año")]
        public static async Task<List<TituloDTO>> FiltrarTitulos(
            ITituloDAO dao,
            [Description("Tipo: 'Movie' o 'TV Show'")] string? tipo = null,
            [Description("Año de estreno")] int? anio = null,
            [Description("Género (ej. 'Comedies', 'Dramas')")] string? genero = null,
            [Description("País (ej. 'Spain', 'United States')")] string? pais = null,
            [Description("Orden por año: 'asc' (más antiguo) o 'desc' (más reciente)")] string? ordenarPorAnio = null,
            [Description("Máximo de resultados a devolver")] int limite = 10)
        {
            var todos = await dao.ObtenerTodosAsync();
            IEnumerable<TituloDTO> query = todos;

            if (!string.IsNullOrWhiteSpace(tipo))
                query = query.Where(t => string.Equals(t.Tipo, tipo, StringComparison.OrdinalIgnoreCase));

            if (anio.HasValue)
                query = query.Where(t => t.AnioEstreno == anio.Value);

            if (!string.IsNullOrWhiteSpace(genero))
                query = query.Where(t => t.Generos.Any(g => g.Contains(genero, StringComparison.OrdinalIgnoreCase)));

            if (!string.IsNullOrWhiteSpace(pais))
                query = query.Where(t => t.Paises.Any(p => p.Contains(pais, StringComparison.OrdinalIgnoreCase)));

            if (string.Equals(ordenarPorAnio, "asc", StringComparison.OrdinalIgnoreCase))
                query = query.Where(t => t.AnioEstreno > 0).OrderBy(t => t.AnioEstreno);
            else if (string.Equals(ordenarPorAnio, "desc", StringComparison.OrdinalIgnoreCase))
                query = query.OrderByDescending(t => t.AnioEstreno);

            return query.Take(Math.Clamp(limite, 1, 50)).ToList();
        }

        [McpServerTool(Name = "contar_por_filtro"), Description("Cuenta cuántos títulos cumplen los filtros (tipo, año, género o país)")]
        public static async Task<int> ContarPorFiltro(
            ITituloDAO dao,
            [Description("Tipo: 'Movie' o 'TV Show'")] string? tipo = null,
            [Description("Año de estreno")] int? anio = null,
            [Description("Género (ej. 'Comedies', 'Dramas')")] string? genero = null,
            [Description("País (ej. 'Spain', 'United States')")] string? pais = null)
        {
            var todos = await dao.ObtenerTodosAsync();
            IEnumerable<TituloDTO> query = todos;

            if (!string.IsNullOrWhiteSpace(tipo))
                query = query.Where(t => string.Equals(t.Tipo, tipo, StringComparison.OrdinalIgnoreCase));

            if (anio.HasValue)
                query = query.Where(t => t.AnioEstreno == anio.Value);

            if (!string.IsNullOrWhiteSpace(genero))
                query = query.Where(t => t.Generos.Any(g => g.Contains(genero, StringComparison.OrdinalIgnoreCase)));

            if (!string.IsNullOrWhiteSpace(pais))
                query = query.Where(t => t.Paises.Any(p => p.Contains(pais, StringComparison.OrdinalIgnoreCase)));

            return query.Count();
        }
    }
}