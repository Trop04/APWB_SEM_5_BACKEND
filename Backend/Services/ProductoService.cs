using APWB_SEM_5.Backend.DTOs;
using APWB_SEM_5.Backend.Models;
using APWB_SEM_5.Backend.Repositories;

namespace APWB_SEM_5.Backend.Services
{
    public interface IProductoService
    {
        Task<ApiResponse<IEnumerable<ProductoDto>>> GetAllAsync();
        Task<ApiResponse<ProductoDto>> GetByIdAsync(int id);
        Task<ApiResponse<ProductoDto>> CreateAsync(CrearProductoDto dto, int usuarioId);
        Task<ApiResponse<ProductoDto>> UpdateAsync(int id, ActualizarProductoDto dto);
        Task<ApiResponse<bool>> DeleteAsync(int id);
    }

    public class ProductoService : IProductoService
    {
        private readonly IProductoRepository _repository;
        private readonly ILogger<ProductoService> _logger;

        public ProductoService(IProductoRepository repository, ILogger<ProductoService> logger)
        {
            _repository = repository;
            _logger = logger;
        }

        public async Task<ApiResponse<IEnumerable<ProductoDto>>> GetAllAsync()
        {
            try
            {
                var productos = await _repository.GetAllAsync();
                var productosDto = productos.Select(p => MapToDto(p));

                return new ApiResponse<IEnumerable<ProductoDto>>
                {
                    Success = true,
                    Data = productosDto,
                    Message = "Productos obtenidos exitosamente"
                };
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Error obteniendo productos");
                return new ApiResponse<IEnumerable<ProductoDto>>
                {
                    Success = false,
                    Message = "Error al obtener los productos",
                    Errors = new List<string> { ex.Message }
                };
            }
        }

        public async Task<ApiResponse<ProductoDto>> GetByIdAsync(int id)
        {
            try
            {
                var producto = await _repository.GetByIdAsync(id);

                if (producto == null)
                {
                    return new ApiResponse<ProductoDto>
                    {
                        Success = false,
                        Message = "Producto no encontrado"
                    };
                }

                return new ApiResponse<ProductoDto>
                {
                    Success = true,
                    Data = MapToDto(producto),
                    Message = "Producto obtenido exitosamente"
                };
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Error obteniendo producto {Id}", id);
                return new ApiResponse<ProductoDto>
                {
                    Success = false,
                    Message = "Error al obtener el producto",
                    Errors = new List<string> { ex.Message }
                };
            }
        }

        public async Task<ApiResponse<ProductoDto>> CreateAsync(CrearProductoDto dto, int usuarioId)
        {
            try
            {
                // Validar código único
                if (await _repository.CodigoExistsAsync(dto.Codigo))
                {
                    return new ApiResponse<ProductoDto>
                    {
                        Success = false,
                        Message = "El código de producto ya existe",
                        Errors = new List<string> { "Código duplicado" }
                    };
                }

                var producto = new Producto
                {
                    Codigo = dto.Codigo,
                    Nombre = dto.Nombre,
                    Descripcion = dto.Descripcion,
                    Precio = dto.Precio,
                    Stock = dto.Stock,
                    UsuarioCreacionId = usuarioId,
                    FechaCreacion = DateTime.UtcNow,
                    Activo = true
                };

                var productoCreado = await _repository.CreateAsync(producto);

                // Recargar para incluir la navegación
                productoCreado = await _repository.GetByIdAsync(productoCreado.Id);

                _logger.LogInformation("Producto creado: {Codigo} por usuario {UsuarioId}", dto.Codigo, usuarioId);

                return new ApiResponse<ProductoDto>
                {
                    Success = true,
                    Data = MapToDto(productoCreado!),
                    Message = "Producto creado exitosamente"
                };
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Error creando producto {Codigo}", dto.Codigo);
                return new ApiResponse<ProductoDto>
                {
                    Success = false,
                    Message = "Error al crear el producto",
                    Errors = new List<string> { ex.Message }
                };
            }
        }

        public async Task<ApiResponse<ProductoDto>> UpdateAsync(int id, ActualizarProductoDto dto)
        {
            try
            {
                var producto = await _repository.GetByIdAsync(id);

                if (producto == null)
                {
                    return new ApiResponse<ProductoDto>
                    {
                        Success = false,
                        Message = "Producto no encontrado"
                    };
                }

                // Validar código único (excluyendo el producto actual)
                if (await _repository.CodigoExistsAsync(dto.Codigo, id))
                {
                    return new ApiResponse<ProductoDto>
                    {
                        Success = false,
                        Message = "El código de producto ya existe",
                        Errors = new List<string> { "Código duplicado" }
                    };
                }

                producto.Codigo = dto.Codigo;
                producto.Nombre = dto.Nombre;
                producto.Descripcion = dto.Descripcion;
                producto.Precio = dto.Precio;
                producto.Stock = dto.Stock;
                producto.Activo = dto.Activo;

                var productoActualizado = await _repository.UpdateAsync(producto);

                _logger.LogInformation("Producto actualizado: {Id}", id);

                return new ApiResponse<ProductoDto>
                {
                    Success = true,
                    Data = MapToDto(productoActualizado),
                    Message = "Producto actualizado exitosamente"
                };
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Error actualizando producto {Id}", id);
                return new ApiResponse<ProductoDto>
                {
                    Success = false,
                    Message = "Error al actualizar el producto",
                    Errors = new List<string> { ex.Message }
                };
            }
        }

        public async Task<ApiResponse<bool>> DeleteAsync(int id)
        {
            try
            {
                var exists = await _repository.ExistsAsync(id);

                if (!exists)
                {
                    return new ApiResponse<bool>
                    {
                        Success = false,
                        Message = "Producto no encontrado"
                    };
                }

                var resultado = await _repository.DeleteAsync(id);

                if (resultado)
                {
                    _logger.LogInformation("Producto eliminado: {Id}", id);
                    return new ApiResponse<bool>
                    {
                        Success = true,
                        Data = true,
                        Message = "Producto eliminado exitosamente"
                    };
                }

                return new ApiResponse<bool>
                {
                    Success = false,
                    Message = "Error al eliminar el producto"
                };
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Error eliminando producto {Id}", id);
                return new ApiResponse<bool>
                {
                    Success = false,
                    Message = "Error al eliminar el producto",
                    Errors = new List<string> { ex.Message }
                };
            }
        }

        private ProductoDto MapToDto(Producto producto)
        {
            return new ProductoDto
            {
                Id = producto.Id,
                Codigo = producto.Codigo,
                Nombre = producto.Nombre,
                Descripcion = producto.Descripcion,
                Precio = producto.Precio,
                Stock = producto.Stock,
                Activo = producto.Activo,
                FechaCreacion = producto.FechaCreacion,
                FechaModificacion = producto.FechaModificacion,
                UsuarioCreacion = producto.UsuarioCreacion?.NombreUsuario
            };
        }
    }
}
