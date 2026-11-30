using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using ProyectoBackend.Options;
using ProyectoBackend.Services;
using ProyectoBackend.Model.DTO;

namespace ProyectoBackend.Controllers
{
    [ApiController]
    [Route("api/[controller]")]
    [Authorize]
    public class ConfiguracionController : ControllerBase
    {
        private readonly IOrchestrator _orchestrator;
        private readonly ILogger<ConfiguracionController> _logger;

        public ConfiguracionController(IOrchestrator orchestrator, ILogger<ConfiguracionController> logger)
        {
            _orchestrator = orchestrator;
            _logger = logger;
        }


        /// Obtiene el estado actual de la configuración de la aplicación.
        [HttpGet]
        public IActionResult ObtenerConfiguracion()
        {
            return Ok(new
            {
                modoPersistencia = _orchestrator.ModoPersistencia.ToString(),
                modoEnrutadorMcp = _orchestrator.ModoEnrutador.ToString(),
                rutaCsv = _orchestrator.RutaCsv
            });
        }


        /// Cambia dinámicamente el modo de persistencia (Memoria o Mysql) en ejecución.
        [HttpPost("modo-persistencia")]
        public IActionResult CambiarModoPersistencia([FromBody] CambioModoDto request)
        {
            if (request == null || string.IsNullOrWhiteSpace(request.NuevoModo))
            {
                return BadRequest(new { error = "Debe proporcionar un modo de persistencia válido." });
            }

            // Intenta convertir el texto recibido al Enum correspondiente, "Mysql" o "Memoria"
            if (Enum.TryParse<ModoPersistencia>(request.NuevoModo, true, out var modoParsed))
            {
                _orchestrator.SetModoPersistencia(modoParsed);
                _logger.LogInformation("Modo de persistencia cambiado por API a: {Modo}", modoParsed);

                return Ok(new
                {
                    message = "Modo de persistencia actualizado con éxito.",
                    modoActual = modoParsed.ToString()
                });
            }

            return BadRequest(new { error = $"El modo '{request.NuevoModo}' no es válido. Los valores permitidos son 'Memoria' o 'Mysql'." });
        }
    }

}