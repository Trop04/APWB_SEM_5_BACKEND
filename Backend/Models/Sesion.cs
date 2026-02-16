using APWB_SEM_5.Backend.Models.APWB_SEM_5.Backend.Models;
using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;

namespace APWB_SEM_5.Backend.Models
{
    [Table("Sesiones")]
    public class Sesion
    {
        [Key]
        public int Id { get; set; }

        [Required]
        public string SessionId { get; set; } = string.Empty;

        [Required]
        public int UsuarioId { get; set; }

        [ForeignKey("UsuarioId")]
        public virtual Usuario? Usuario { get; set; }

        public DateTime FechaCreacion { get; set; } = DateTime.UtcNow;

        public DateTime FechaExpiracion { get; set; }

        public string? IpAddress { get; set; }

        public string? UserAgent { get; set; }

        public bool Activa { get; set; } = true;

        public DateTime? FechaRevocacion { get; set; }
    }
}
