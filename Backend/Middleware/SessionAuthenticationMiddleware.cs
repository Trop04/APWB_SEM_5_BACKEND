using APWB_SEM_5.Backend.Services;
using System.Security.Claims;

namespace APWB_SEM_5.Backend.Middleware
{
    public class SessionAuthenticationMiddleware
    {
        private readonly RequestDelegate _next;
        private readonly ILogger<SessionAuthenticationMiddleware> _logger;

        public SessionAuthenticationMiddleware(
            RequestDelegate next,
            ILogger<SessionAuthenticationMiddleware> logger)
        {
            _next = next;
            _logger = logger;
        }


        // Hacer el resto el domingo
        public async Task InvokeAsync(HttpContext context, IAuthService authService)
        {
            // Rutas que no requieren autenticación
            var path = context.Request.Path.Value?.ToLower() ?? "";

            if (path.Contains("/api/auth/login") ||
                path.Contains("/api/auth/register") ||
                path.Contains("/api/auth/logout"))
            {
                await _next(context);
                return;
            }

            // Obtener sessionId de la cookie
            if (context.Request.Cookies.TryGetValue("SessionId", out var sessionId))
            {
                var usuario = await authService.ValidateSessionAsync(sessionId);

                if (usuario != null)
                {
                    // Crear claims para el usuario autenticado
                    var claims = new[]
                    {
                        new Claim(ClaimTypes.NameIdentifier, usuario.Id.ToString()),
                        new Claim(ClaimTypes.Name, usuario.NombreUsuario),
                        new Claim(ClaimTypes.Email, usuario.Email)
                    };

                    var identity = new ClaimsIdentity(claims, "SessionAuth");
                    context.User = new ClaimsPrincipal(identity);

                    // Agregar información del usuario al contexto
                    context.Items["UserId"] = usuario.Id;
                    context.Items["UserName"] = usuario.NombreUsuario;

                    await _next(context);
                    return;
                }
                else
                {
                    _logger.LogWarning("Sesión inválida o expirada: {SessionId}", sessionId);
                }
            }

            // Devolver 401
            if (path.Contains("/api/") &&
                !path.Contains("/api/auth/"))
            {
                context.Response.StatusCode = StatusCodes.Status401Unauthorized;
                context.Response.ContentType = "application/json";
                await context.Response.WriteAsJsonAsync(new
                {
                    success = false,
                    message = "No autorizado. Sesión inválida o expirada."
                });
                return;
            }

            await _next(context);
        }
    }

    public static class SessionAuthenticationMiddlewareExtensions
    {
        public static IApplicationBuilder UseSessionAuthentication(this IApplicationBuilder builder)
        {
            return builder.UseMiddleware<SessionAuthenticationMiddleware>();
        }
    }
}
