using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;

namespace appWeb2.Models
{
    public class Usuario
    {
        [Key]
        public int Id { get; set; }
        
        [Required]
        public string Nombre { get; set; }
        
        [Required]
        public string Correo { get; set; }

        [Required]
        public byte[] Password { get; set; }
        
        public string Salt { get; set; }

        [Required]
        public DateTime FechaRegistro { get; set; } = DateTime.Now;


        [ForeignKey("idRol")]
        public Rol Rol { get; set; }
        public int idRol { get; set; }

        public ICollection<Compra> Compras { get; set; }
    }
}
