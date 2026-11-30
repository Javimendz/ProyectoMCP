using Microsoft.Extensions.Options;
using ProyectoBackend.Model.DAO;
using ProyectoBackend.Options;

namespace ProyectoBackend.Services
{ // Inicio del espacio de nombres.
    public class Orchestrator : IOrchestrator, IDisposable // Implementa Play() y permite liberar la suscripción mediante Dispose().
    { // Inicio de la clase.
        private readonly IOptionsMonitor<ConfigModel> _options; // Guarda el monitor; readonly impide reasignar este campo fuera del constructor.
        private readonly IDisposable? _optionsSubscription; // Guarda la suscripción para cancelarla después; ? indica que puede ser null.
        private readonly ILogger<Orchestrator> _logger; // Guarda el logger para registrar información y errores.
        private ModoPersistencia? _modoForzado;
        private ModoEnrutadorMcp? _modoEnrutadorForzado;
        public Orchestrator(IOptionsMonitor<ConfigModel> options, ILogger<Orchestrator> logger) // El contenedor de dependencias proporciona el monitor al crear la clase.
        { // Inicio del constructor.
            this._logger = logger;
            this._options = options; // Conserva el monitor para consultar los valores actuales desde Play().
            // Con reloadOnChange: true en Program.cs, el proveedor del archivo detecta los cambios y avisa al monitor.
            this._optionsSubscription = options.OnChange(ReadNewConfig); // Registra ReadNewConfig como función que se ejecutará al cambiar la configuración.
        } // Fin del constructor.

        public ModoPersistencia ModoPersistencia =>
                    this._modoForzado ?? this._options.CurrentValue.ModoPersistencia;
        public ModoEnrutadorMcp ModoEnrutador =>
                    this._modoEnrutadorForzado ?? this._options.CurrentValue.ModoEnrutadorMcp;
        public string RutaCsv => this._options.CurrentValue.RutaCsvKaggle;

        private void ReadNewConfig(ConfigModel newConfig) // Recibe del monitor los nuevos valores cuando se recarga la configuración.
        {
            this._logger.LogInformation(
                "Configuración recargada: Persistencia = {Persistencia} | Enrutador = {Enrutador} | CSV = {Csv}",
                newConfig.ModoPersistencia,
                newConfig.ModoEnrutadorMcp,
                newConfig.RutaCsvKaggle);
        } // Fin de ReadNewConfig; el monitor ya ha actualizado CurrentValue sin que este método tenga que hacerlo.

        public void Play()
        {
            ConfigModel config = this._options.CurrentValue;
            this._logger.LogInformation(
                "Configuración inicial: Persistencia = {Persistencia} | Enrutador = {Enrutador} | CSV = {Csv}",
                config.ModoPersistencia, config.ModoEnrutadorMcp, config.RutaCsvKaggle);
        } // Fin de Play().

        // Elige el DAO según el modo actual (Open/Closed para el resto de la app)
        public ITituloDAO ResolveDAO(IServiceProvider sp)
        {
            return this.ModoPersistencia == ModoPersistencia.Mysql
                ? sp.GetRequiredService<TituloDaoEf>()
                : sp.GetRequiredService<TituloDaoDataSet>();
        }
        public void SetModoPersistencia(ModoPersistencia nuevoModo)
        {
            this._modoForzado = nuevoModo;
            this._logger.LogInformation("¡Modo de persistencia cambiado dinámicamente a: {Modo}!", nuevoModo);
        }

        public void SetModoEnrutador(ModoEnrutadorMcp nuevoModo)
        {
            this._modoEnrutadorForzado = nuevoModo;
            this._logger.LogInformation("¡Modo de enrutador MCP cambiado dinámicamente a: {Modo}!", nuevoModo);
        }
        public void Dispose() // Implementa IDisposable; el contenedor lo llama cuando libera este servicio.
        { // Inicio de la liberación de recursos.
            this._optionsSubscription?.Dispose(); // Cancela los avisos de OnChange si la suscripción existe; ?. evita llamar a Dispose() si es null.
        } // Fin de Dispose().
    } // Fin de la clase Orchestrator.
} // Fin del espacio de nombres PatronOptions.
