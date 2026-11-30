using ProyectoBackend.Model.DAO;
using ProyectoBackend.Options;

namespace ProyectoBackend.Services
{
    public interface IOrchestrator
    {
        void Play();
        ModoPersistencia ModoPersistencia { get; }
        ModoEnrutadorMcp ModoEnrutador { get; }
        string RutaCsv { get; }
        ITituloDAO ResolveDAO(IServiceProvider sp);
        void SetModoPersistencia(ModoPersistencia nuevoModo);
        void SetModoEnrutador(ModoEnrutadorMcp nuevoModo);

    }
}