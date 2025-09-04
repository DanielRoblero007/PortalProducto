using PortalProducto.Models;
namespace PortalProducto.DTO
{
    public class ValidacionClienteResponse
    {
        public string Tipo { get; set; } // "nuevo" o "existente"
        public Cliente Cliente { get; set; }
        public List<ProductoDetallado> ProductosDisponibles { get; set; }
    }
}
