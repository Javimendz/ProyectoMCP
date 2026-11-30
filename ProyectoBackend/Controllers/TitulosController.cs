using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using ProyectoBackend.Model.DAO;
using ProyectoBackend.Model.DTO;
using ProyectoBackend.Services;

namespace ProyectoBackend.Controllers
{
    [ApiController]
    [Route("api/[controller]")]
    [Authorize] 
    public class TitulosController : ControllerBase
    {
        private readonly ITituloDAO _dao;

        public TitulosController(ITituloDAO dao)
        {
            _dao = dao;
        }

        // Obtener página con paginación y búsqueda opcional
        [HttpGet]
        public async Task<ActionResult<PaginaDTO<TituloDTO>>> GetPagina(
            [FromQuery] int pagina = 1,
            [FromQuery] int tamano = 10,
            [FromQuery] string? buscar = null)
        {
            var resultado = await _dao.ObtenerPaginaAsync(pagina, tamano, buscar);
            return Ok(resultado);
        }

        // Obtener un título por ID
        [HttpGet("{id:int}")]
        public async Task<ActionResult<TituloDTO>> GetPorId(int id)
        {
            var titulo = await _dao.ObtenerPorIdAsync(id);
            if (titulo == null) return NotFound();
            return Ok(titulo);
        }

        // Crear un nuevo registro (Alta - Vista Detail)
        [HttpPost]
        public async Task<ActionResult<TituloDTO>> Post([FromBody] TituloDTO dto)
        {
            if (!ModelState.IsValid) return BadRequest(ModelState);

            try
            {
                var creado = await _dao.InsertAsync(dto);
                return CreatedAtAction(nameof(GetPorId), new { id = creado.Id }, creado);
            }
            catch (InvalidOperationException ex)
            {
                // Código original repetido -> 409 Conflict en lugar de 500
                return Conflict(new { error = ex.Message });
            }
        }

        // Actualizar un registro existente (Edición - Vista Detail)
        [HttpPut("{id:int}")]
        public async Task<IActionResult> Put(int id, [FromBody] TituloDTO dto)
        {
            if (id != dto.Id) return BadRequest("El ID de la ruta no coincide con el del objeto.");

            var actualizado = await _dao.UpdateAsync(dto);
            if (!actualizado) return NotFound();

            return NoContent();
        }

        // Eliminar un registro (Vista Master)
        [HttpDelete("{id:int}")]
        public async Task<IActionResult> Delete(int id)
        {
            var eliminado = await _dao.DeleteAsync(id);
            if (!eliminado) return NotFound();

            return NoContent();
        }

        // Endpoint para disparar la importación desde el CSV de Kaggle
        [HttpPost("importar")]
        public async Task<ActionResult<int>> ImportarKaggle([FromServices] IKaggleImportService importService)
        {
            try
            { 
                
                    // Este servicio leerá el CSV según la ruta configurada en el Orchestrator
                    int importados = await importService.ImportarDesdeCsvAsync();
                    return Ok(new { message = "Importación completada con éxito", totalImportados = importados });
                }
            catch (Exception ex)
            {
                return StatusCode(500, new { error = ex.Message });
            }
        }
    }
}