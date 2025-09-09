using Apis.Models;

namespace Apis.DTO
{
    // DTO para la respuesta de validación de cliente.
    public class ValidacionClienteResponse
    {
        public string Tipo { get; set; } // "nuevo" o "existente"
        public Cliente Cliente { get; set; }
        public List<ProductoDetallado> ProductosDisponibles { get; set; }
    }
}
