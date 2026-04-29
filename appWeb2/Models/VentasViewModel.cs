using System;
using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;

namespace appWeb2.Models
{
    public class VentaViewModel
    {
        public int IdCompra { get; set; }
        public DateTime FechaCompra { get; set; }
        public int UsuarioId { get; set; }
        public int VentaId { get; set; }

        [ForeignKey("VideoJuegosId")]
        public int VideoJuegosId { get; set; }
        public int cantidad { get; set; }
        public decimal total { get; set; }

        public string estadoCompra { get; set; }
        public DateTime fechaHoraTransaccion { get; set; }
        public string codigoTransaccion { get; set; }
    }
}