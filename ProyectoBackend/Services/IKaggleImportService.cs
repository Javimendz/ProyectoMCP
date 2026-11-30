using ProyectoBackend.Model.DTO;

namespace ProyectoBackend.Services
{
    public interface IKaggleImportService
    {
        Task<List<TituloDTO>> LeerCsvAsync(string ruta);
        Task<int> ImportarDesdeCsvAsync();
    }
}