using APWB_SEM_5.Backend.Data;
using APWB_SEM_5.Backend.Models;
using Microsoft.EntityFrameworkCore;

namespace APWB_SEM_5.Backend.Repositories
{
    public interface IProductoRepository
    {
        Task<IEnumerable<Producto>> GetAllAsync();
        Task<Producto?> GetByIdAsync(int id);
        Task<Producto?> GetByCodigoAsync(string codigo);
        Task<Producto> CreateAsync(Producto producto);
        Task<Producto> UpdateAsync(Producto producto);
        Task<bool> DeleteAsync(int id);
        Task<bool> ExistsAsync(int id);
        Task<bool> CodigoExistsAsync(string codigo, int? excludeId = null);
    }

    public class ProductoRepository : IProductoRepository
    {
        private readonly ApplicationDbContext _context;

        public ProductoRepository(ApplicationDbContext context)
        {
            _context = context;
        }

        public async Task<IEnumerable<Producto>> GetAllAsync()
        {
            return await _context.Productos
                .Include(p => p.UsuarioCreacion)
                .Where(p => p.Activo)
                .OrderByDescending(p => p.FechaCreacion)
                .ToListAsync();
        }

        public async Task<Producto?> GetByIdAsync(int id)
        {
            return await _context.Productos
                .Include(p => p.UsuarioCreacion)
                .FirstOrDefaultAsync(p => p.Id == id);
        }

        public async Task<Producto?> GetByCodigoAsync(string codigo)
        {
            return await _context.Productos
                .Include(p => p.UsuarioCreacion)
                .FirstOrDefaultAsync(p => p.Codigo == codigo);
        }

        public async Task<Producto> CreateAsync(Producto producto)
        {
            _context.Productos.Add(producto);
            await _context.SaveChangesAsync();
            return producto;
        }

        public async Task<Producto> UpdateAsync(Producto producto)
        {
            producto.FechaModificacion = DateTime.UtcNow;
            _context.Productos.Update(producto);
            await _context.SaveChangesAsync();
            return producto;
        }

        public async Task<bool> DeleteAsync(int id)
        {
            var producto = await _context.Productos.FindAsync(id);
            if (producto == null)
                return false;

            // Eliminación lógica
            producto.Activo = false;
            producto.FechaModificacion = DateTime.UtcNow;
            _context.Productos.Update(producto);
            await _context.SaveChangesAsync();
            return true;
        }

        public async Task<bool> ExistsAsync(int id)
        {
            return await _context.Productos.AnyAsync(p => p.Id == id);
        }

        public async Task<bool> CodigoExistsAsync(string codigo, int? excludeId = null)
        {
            var query = _context.Productos.Where(p => p.Codigo == codigo && p.Activo);

            if (excludeId.HasValue)
            {
                query = query.Where(p => p.Id != excludeId.Value);
            }

            return await query.AnyAsync();
        }
    }
}
