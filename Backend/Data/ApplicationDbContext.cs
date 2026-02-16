using APWB_SEM_5.Backend.Models;
using APWB_SEM_5.Backend.Models.APWB_SEM_5.Backend.Models;
using Microsoft.EntityFrameworkCore;

namespace APWB_SEM_5.Backend.Data
{
    public class ApplicationDbContext : DbContext
    {
        public ApplicationDbContext(DbContextOptions<ApplicationDbContext> options)
            : base(options)
        {
        }

        public DbSet<Usuario> Usuarios { get; set; }
        public DbSet<Producto> Productos { get; set; }
        public DbSet<Sesion> Sesiones { get; set; }

        protected override void OnModelCreating(ModelBuilder modelBuilder)
        {
            base.OnModelCreating(modelBuilder);

            // índices únicos
            modelBuilder.Entity<Usuario>()
                .HasIndex(u => u.NombreUsuario)
                .IsUnique();

            modelBuilder.Entity<Usuario>()
                .HasIndex(u => u.Email)
                .IsUnique();

            modelBuilder.Entity<Producto>()
                .HasIndex(p => p.Codigo)
                .IsUnique();

            modelBuilder.Entity<Sesion>()
                .HasIndex(s => s.SessionId)
                .IsUnique();

            // las relaciones
            modelBuilder.Entity<Producto>()
                .HasOne(p => p.UsuarioCreacion)
                .WithMany()
                .HasForeignKey(p => p.UsuarioCreacionId)
                .OnDelete(DeleteBehavior.Restrict);

            modelBuilder.Entity<Sesion>()
                .HasOne(s => s.Usuario)
                .WithMany()
                .HasForeignKey(s => s.UsuarioId)
                .OnDelete(DeleteBehavior.Cascade);

            //  seed
            SeedData(modelBuilder);
        }

        private void SeedData(ModelBuilder modelBuilder)
        {
            // TEST: admin/admin123

            var adminSalt = "randomSalt123";
            var adminHash = "$2a$11$ZKGtVxfYvJ7qE.OLxN5HWuH7kKZhJGqYqJ5xJ9mYqJ5xJ9mYqJ5xJ"; // ej nomas

            modelBuilder.Entity<Usuario>().HasData(
                new Usuario
                {
                    Id = 1,
                    NombreUsuario = "admin",
                    Email = "admin@example.com",
                    PasswordHash = adminHash,
                    Salt = adminSalt,
                    FechaCreacion = DateTime.UtcNow,
                    Activo = true
                }
            );
        }
    }
}
