using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using ProyectoBackend.McpClient.Services;
using ProyectoBackend.Model.DTO;
using ProyectoBackend.Options;
using ProyectoBackend.Services;

namespace ProyectoBackend.Controllers
{
    [ApiController]
    [Route("api/[controller]")]
    [Authorize]
    public class McpController : ControllerBase
    {
        private readonly McpChatService _mcpChat;
        private readonly IOrchestrator _orchestrator;

        public McpController(McpChatService mcpChat, IOrchestrator orchestrator)
        {
            _mcpChat = mcpChat;
            _orchestrator = orchestrator;
        }

        [HttpPost("consultar")]
        public async Task<IActionResult> Consultar([FromBody] ConsultaMcpDto dto)
        {
            if (string.IsNullOrWhiteSpace(dto.Pregunta))
                return BadRequest(new { message = "La pregunta no puede estar vacía." });

            var respuesta = await _mcpChat.ConsultarAsync(dto.Pregunta, _orchestrator.ModoEnrutador);
            return Ok(new { respuesta });
        }

        [HttpPost("modo-enrutador")]
        public IActionResult CambiarModoEnrutador([FromBody] CambioModoDto request)
        {
            if (request == null || string.IsNullOrWhiteSpace(request.NuevoModo))
                return BadRequest(new { error = "Debe proporcionar un modo válido ('Reglas' o 'Llm')." });

            if (Enum.TryParse<ModoEnrutadorMcp>(request.NuevoModo, true, out var modoParsed))
            {
                _orchestrator.SetModoEnrutador(modoParsed);
                return Ok(new
                {
                    message = "Modo de enrutador MCP actualizado con éxito.",
                    modoActual = modoParsed.ToString()
                });
            }

            return BadRequest(new { error = $"El modo '{request.NuevoModo}' no es válido. Usa 'Reglas' o 'Llm'." });
        }
    }

    public record ConsultaMcpDto(string Pregunta);
}
