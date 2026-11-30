using System.Collections.Concurrent;
using System.IdentityModel.Tokens.Jwt;
using System.Security.Claims;
using System.Text;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.IdentityModel.Tokens;
using ProyectoBackend.Model.DTO; 

namespace ProyectoBackend.Controllers
{
    [ApiController]
    [Route("api/[controller]")]
    public class AuthController : ControllerBase
    {
        private static readonly ConcurrentDictionary<string, string> Usuarios = new(StringComparer.OrdinalIgnoreCase)
        {
            ["admin"] = "123456"
        };

        private readonly IConfiguration _configuration;

        public AuthController(IConfiguration configuration)
        {
            _configuration = configuration;
        }

        // Endpoint público para hacer Login y obtener el Token JWT
        [HttpPost("login")]
        [AllowAnonymous]
        public IActionResult Login([FromBody] LoginDto model)
        {
            string usuario = model.Usuario?.Trim() ?? "";
            string password = model.Password ?? "";

            if (Usuarios.TryGetValue(usuario, out string? passwordGuardada) && passwordGuardada == password)
            {
                return Ok(GenerarRespuestaToken(usuario));
            }

            return Unauthorized(new { success = false, message = "Usuario o contraseña incorrectos." });
        }

        // Endpoint público para registrar un nuevo usuario en memoria y obtener su Token JWT
        [HttpPost("register")]
        [AllowAnonymous]
        public IActionResult Register([FromBody] LoginDto model)
        {
            string usuario = model.Usuario?.Trim() ?? "";
            string password = model.Password ?? "";

            if (string.IsNullOrWhiteSpace(usuario) || string.IsNullOrWhiteSpace(password))
            {
                return BadRequest(new { success = false, message = "Usuario y contraseña obligatorios." });
            }

            if (password.Length < 4)
            {
                return BadRequest(new { success = false, message = "La contraseña debe tener al menos 4 caracteres." });
            }

            if (!Usuarios.TryAdd(usuario, password))
            {
                return Conflict(new { success = false, message = "El usuario ya existe." });
            }

            return Ok(GenerarRespuestaToken(usuario));
        }

        private object GenerarRespuestaToken(string usuario)
        {
            var tokenHandler = new JwtSecurityTokenHandler();
            var keyStr = _configuration["Jwt:Key"] ?? "ClaveSecretaPorDefectoMuyLargaParaEvitarErrores123456";
            var key = Encoding.UTF8.GetBytes(keyStr);

            var tokenDescriptor = new SecurityTokenDescriptor
            {
                Subject = new ClaimsIdentity(new[]
                {
                    new Claim(ClaimTypes.Name, usuario),
                    new Claim(ClaimTypes.Role, "Administrador")
                }),
                Expires = DateTime.UtcNow.AddHours(8),
                Issuer = _configuration["Jwt:Issuer"] ?? "ProyectoBackendNet",
                Audience = _configuration["Jwt:Audience"] ?? "ProyectoClientesNet",
                SigningCredentials = new SigningCredentials(new SymmetricSecurityKey(key), SecurityAlgorithms.HmacSha256Signature)
            };

            var token = tokenHandler.CreateToken(tokenDescriptor);
            var tokenString = tokenHandler.WriteToken(token);

            return new
            {
                success = true,
                token = tokenString,
                usuario = usuario,
                expiraEnHoras = 8
            };
        }
    }
}