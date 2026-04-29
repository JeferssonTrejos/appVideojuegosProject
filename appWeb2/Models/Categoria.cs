using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;

namespace appWeb2.Models
{
    public class Categoria
    {
        [Key]
        public int id { get; set; }

        public string categoria { get; set; }
    }
}