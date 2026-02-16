namespace APWB_SEM_5.Backend.Models
{
    using System.ComponentModel.DataAnnotations;
    using System.ComponentModel.DataAnnotations.Schema;

    namespace APWB_SEM_5.Backend.Models
    {
        [Table("Usuarios")]
        public class Usuario
        {
            [Key]
            public int Id { get; set; }

            [Required]
            [StringLength(100)]
            public string NombreUsuario { get; set; } = string.Empty;

            [Required]
            [StringLength(100)]
            [EmailAddress]
            public string Email { get; set; } = string.Empty;

            [Required]
            public string PasswordHash { get; set; } = string.Empty;

            public string? Salt { get; set; }

            public DateTime FechaCreacion { get; set; } = DateTime.UtcNow;

            public DateTime? UltimoAcceso { get; set; }

            public bool Activo { get; set; } = true;
        }
    }
}
