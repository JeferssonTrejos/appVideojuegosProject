using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;

namespace appWeb2.Models
{
    public class Videojuegos
    {
        [Key]
        public int Id { get; set; }
        
        [Required]
        public string Titulo { get; set; }

        [Required]
        [Column(TypeName = "decimal(18,2)")]
        public decimal Precio { get;  set; }

        public int IdCategoria { get; set; }

        public string Categoria { get; set; }

        [Required]
        public string Descripcion { get; set; }

        public string? imagen { get; set; }
        
        [Required]
        public DateTime FechaRegistro { get; set; } = DateTime.Now;

        public bool EnPromocion { get; set; } = false;

        [Required]
        public int EdadMinima { get; set; }
    }
}
