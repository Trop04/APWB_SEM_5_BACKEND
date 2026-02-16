using APWB_SEM_5.Backend.Data;
using APWB_SEM_5.Backend.DTOs;
using APWB_SEM_5.Backend.Models;
using APWB_SEM_5.Backend.Models.APWB_SEM_5.Backend.Models;
using Microsoft.EntityFrameworkCore;

namespace APWB_SEM_5.Backend.Services
{
    public interface IAuthService
    {
        Task<LoginResponseDto> LoginAsync(LoginRequestDto request, string ipAddress, string userAgent);
        Task<bool> LogoutAsync(string sessionId);
        Task<ApiResponse<UsuarioDto>> RegisterAsync(RegistroRequestDto request);
        Task<Usuario?> ValidateSessionAsync(string sessionId);
        Task<bool> RevocarSesionesUsuarioAsync(int usuarioId);
    }

    public class AuthService : IAuthService
    {
        private readonly ApplicationDbContext _context;
        private readonly ISecurityService _securityService;
        private readonly ILogger<AuthService> _logger;

        public AuthService(
            ApplicationDbContext context,
            ISecurityService securityService,
            ILogger<AuthService> logger)
        {
            _context = context;
            _securityService = securityService;
            _logger = logger;
        }

        public async Task<LoginResponseDto> LoginAsync(LoginRequestDto request, string ipAddress, string userAgent)
        {
            try
            {
                var usuario = await _context.Usuarios
                    .FirstOrDefaultAsync(u => u.NombreUsuario == request.NombreUsuario && u.Activo);

                if (usuario == null)
                {
                    _logger.LogWarning("Intento de login fallido: usuario no encontrado {Usuario}", request.NombreUsuario);
                    return new LoginResponseDto
                    {
                        Success = false,
                        Message = "Usuario o contraseña incorrectos"
                    };
                }

                if (!_securityService.VerifyPassword(request.Password, usuario.Salt ?? "", usuario.PasswordHash))
                {
                    _logger.LogWarning("Intento de login fallido: contraseña incorrecta para {Usuario}", request.NombreUsuario);
                    return new LoginResponseDto
                    {
                        Success = false,
                        Message = "Usuario o contraseña incorrectos"
                    };
                }

                // Revocar sesiones antiguas en caso que el man se olvide
                await RevocarSesionesUsuarioAsync(usuario.Id);

                // Crear nueva sesión
                var sessionId = _securityService.GenerateSessionId();
                var sesion = new Sesion
                {
                    SessionId = sessionId,
                    UsuarioId = usuario.Id,
                    FechaCreacion = DateTime.UtcNow,
                    FechaExpiracion = DateTime.UtcNow.AddHours(8),
                    IpAddress = ipAddress,
                    UserAgent = userAgent,
                    Activa = true
                };

                _context.Sesiones.Add(sesion);

                // Actualizar último acceso
                usuario.UltimoAcceso = DateTime.UtcNow;
                _context.Usuarios.Update(usuario);

                await _context.SaveChangesAsync();

                _logger.LogInformation("Login exitoso para usuario {Usuario}", request.NombreUsuario);

                return new LoginResponseDto
                {
                    Success = true,
                    Message = "Login exitoso",
                    SessionId = sessionId,
                    Usuario = new UsuarioDto
                    {
                        Id = usuario.Id,
                        NombreUsuario = usuario.NombreUsuario,
                        Email = usuario.Email,
                        UltimoAcceso = usuario.UltimoAcceso
                    }
                };

            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Error durante el login para {Usuario}", request.NombreUsuario);
                return new LoginResponseDto
                {
                    Success = false,
                    Message = "Error durante el proceso de autenticación"
                };
            }
        }

        public async Task<bool> LogoutAsync(string sessionId)
        {
            try
            {
                var sesion = await _context.Sesiones
                    .FirstOrDefaultAsync(s => s.SessionId == sessionId && s.Activa);

                if (sesion != null)
                {
                    sesion.Activa = false;
                    sesion.FechaRevocacion = DateTime.UtcNow;
                    _context.Sesiones.Update(sesion);
                    await _context.SaveChangesAsync();

                    _logger.LogInformation("Logout exitoso para sesión {SessionId}", sessionId);
                    return true;
                }

                return false;
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Error durante el logout para sesión {SessionId}", sessionId);
                return false;
            }
        }

        public async Task<ApiResponse<UsuarioDto>> RegisterAsync(RegistroRequestDto request)
        {
            try
            {
                // Validar si el usuario ya existe
                var existeUsuario = await _context.Usuarios
                    .AnyAsync(u => u.NombreUsuario == request.NombreUsuario || u.Email == request.Email);

                if (existeUsuario)
                {
                    return new ApiResponse<UsuarioDto>
                    {
                        Success = false,
                        Message = "El usuario o email ya está registrado",
                        Errors = new List<string> { "Usuario o email duplicado" }
                    };
                }

                // Crear hash de contraseña
                var salt = _securityService.GenerateSalt();
                var passwordHash = _securityService.HashPassword(request.Password, salt);

                var nuevoUsuario = new Usuario
                {
                    NombreUsuario = request.NombreUsuario,
                    Email = request.Email,
                    PasswordHash = passwordHash,
                    Salt = salt,
                    FechaCreacion = DateTime.UtcNow,
                    Activo = true
                };

                _context.Usuarios.Add(nuevoUsuario);
                await _context.SaveChangesAsync();

                _logger.LogInformation("Usuario registrado exitosamente: {Usuario}", request.NombreUsuario);

                return new ApiResponse<UsuarioDto>
                {
                    Success = true,
                    Message = "Usuario registrado exitosamente",
                    Data = new UsuarioDto
                    {
                        Id = nuevoUsuario.Id,
                        NombreUsuario = nuevoUsuario.NombreUsuario,
                        Email = nuevoUsuario.Email
                    }
                };
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Error durante el registro de usuario {Usuario}", request.NombreUsuario);
                return new ApiResponse<UsuarioDto>
                {
                    Success = false,
                    Message = "Error durante el registro",
                    Errors = new List<string> { ex.Message }
                };
            }
        }

        public async Task<Usuario?> ValidateSessionAsync(string sessionId)
        {
            try
            {
                var sesion = await _context.Sesiones
                    .Include(s => s.Usuario)
                    .FirstOrDefaultAsync(s => s.SessionId == sessionId
                        && s.Activa
                        && s.FechaExpiracion > DateTime.UtcNow);

                if (sesion?.Usuario != null && sesion.Usuario.Activo)
                {
                    return sesion.Usuario;
                }

                return null;
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Error validando sesión {SessionId}", sessionId);
                return null;
            }
        }

        public async Task<bool> RevocarSesionesUsuarioAsync(int usuarioId)
        {
            try
            {
                var sesionesActivas = await _context.Sesiones
                    .Where(s => s.UsuarioId == usuarioId && s.Activa)
                    .ToListAsync();

                foreach (var sesion in sesionesActivas)
                {
                    sesion.Activa = false;
                    sesion.FechaRevocacion = DateTime.UtcNow;
                }

                await _context.SaveChangesAsync();
                return true;
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Error revocando sesiones del usuario {UsuarioId}", usuarioId);
                return false;
            }
        }
    }
}
