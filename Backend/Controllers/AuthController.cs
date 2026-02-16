using APWB_SEM_5.Backend.DTOs;
using APWB_SEM_5.Backend.Services;
using Azure;
using Azure.Core;
using Microsoft.AspNetCore.Mvc;

namespace APWB_SEM_5.Backend.Controllers
{
    [ApiController]
    [Route("api/[controller]")]
    public class AuthController : ControllerBase
    {
        private readonly IAuthService _authService;
        private readonly ILogger<AuthController> _logger;

        public AuthController(IAuthService authService, ILogger<AuthController> logger)
        {
            _authService = authService;
            _logger = logger;
        }

        [HttpPost("register")]
        public async Task<IActionResult> Register([FromBody] RegistroRequestDto request)
        {
            if (!ModelState.IsValid)
            {
                return BadRequest(new ApiResponse<object>
                {
                    Success = false,
                    Message = "Datos inválidos",
                    Errors = ModelState.Values
                        .SelectMany(v => v.Errors)
                        .Select(e => e.ErrorMessage)
                        .ToList()
                });
            }

            var resultado = await _authService.RegisterAsync(request);

            if (!resultado.Success)
            {
                return BadRequest(resultado);
            }

            return Ok(resultado);
        }

        [HttpPost("login")]
        public async Task<IActionResult> Login([FromBody] LoginRequestDto request)
        {
            if (!ModelState.IsValid)
            {
                return BadRequest(new LoginResponseDto
                {
                    Success = false,
                    Message = "Datos inválidos"
                });
            }

            var ipAddress = HttpContext.Connection.RemoteIpAddress?.ToString() ?? "Unknown";
            var userAgent = HttpContext.Request.Headers["User-Agent"].ToString();

            var resultado = await _authService.LoginAsync(request, ipAddress, userAgent);

            if (!resultado.Success)
            {
                return Unauthorized(resultado);
            }

            // Obtener el sessionId de la sesión creada
            var sessionId = HttpContext.Items["NewSessionId"]?.ToString();

            if (string.IsNullOrEmpty(sessionId))
            {
                // Si no anda en Items, buscarlo en la base de datos
                var usuario = await _authService.ValidateSessionAsync(resultado.Usuario?.Id.ToString() ?? "");
            }

            // Configurar cookie segura con el SessionId
            var cookieOptions = new CookieOptions
            {
                HttpOnly = true,
                Secure = true,
                SameSite = SameSiteMode.None, // ← CAMBIAR
                Expires = DateTimeOffset.UtcNow.AddHours(8),
                Path = "/",
                IsEssential = true
            };


            // Generar nuevo sessionId para la respuesta
            Response.Cookies.Append("SessionId", resultado.SessionId, cookieOptions);


            // También configurar cookie XSRF para protección adicional
            var xsrfToken = Guid.NewGuid().ToString("N");
            var xsrfCookieOptions = new CookieOptions
            {
                HttpOnly = false, // Debe ser accesible por JavaScript...
                Secure = true,
                SameSite = SameSiteMode.None,
                Expires = DateTimeOffset.UtcNow.AddHours(8),
                Path = "/"
            };
            Response.Cookies.Append("XSRF-TOKEN", xsrfToken, xsrfCookieOptions);

            // Guardar asociación SessionId en la base de datos
            // (tipo, se actualiza en el servicio de auth)

            return Ok(resultado);
        }

        [HttpPost("logout")]
        public async Task<IActionResult> Logout()
        {
            if (Request.Cookies.TryGetValue("SessionId", out var sessionId))
            {
                await _authService.LogoutAsync(sessionId);

                // Comerse las cookies
                Response.Cookies.Delete("SessionId", new CookieOptions
                {
                    Path = "/",
                    Secure = true,
                    SameSite = SameSiteMode.None
                });

                Response.Cookies.Delete("XSRF-TOKEN", new CookieOptions
                {
                    Path = "/",
                    Secure = true,
                    SameSite = SameSiteMode.None
                });

                return Ok(new { success = true, message = "Logout exitoso" });
            }

            return BadRequest(new { success = false, message = "No hay sesión activa" });
        }

        [HttpGet("validate")]
        public async Task<IActionResult> ValidateSession()
        {
            if (Request.Cookies.TryGetValue("SessionId", out var sessionId))
            {
                var usuario = await _authService.ValidateSessionAsync(sessionId);

                if (usuario != null)
                {
                    return Ok(new
                    {
                        success = true,
                        usuario = new UsuarioDto
                        {
                            Id = usuario.Id,
                            NombreUsuario = usuario.NombreUsuario,
                            Email = usuario.Email,
                            UltimoAcceso = usuario.UltimoAcceso
                        }
                    });
                }
            }

            return Unauthorized(new { success = false, message = "Sesión inválida" });
        }
    }
}
