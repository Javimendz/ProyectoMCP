using ProyectoBackend.Model.DTO;

namespace ProyectoBackend.Model.DAO
{
    public interface ITituloDAO
    {
        Task<PaginaDTO<TituloDTO>> ObtenerPaginaAsync(int pagina, int tamano, string? buscar);
        Task<TituloDTO?> ObtenerPorIdAsync(int id);
        Task<List<TituloDTO>> ObtenerTodosAsync();
        Task<TituloDTO> InsertAsync(TituloDTO titulo);
        Task<bool> UpdateAsync(TituloDTO titulo);
        Task<bool> DeleteAsync(int id);
        Task<int> ImportarAsync(IEnumerable<TituloDTO> titulos);   // devuelve cuántos se añadieron
        Task<int> ContarAsync();
    }
}