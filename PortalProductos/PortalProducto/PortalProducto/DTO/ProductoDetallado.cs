using PortalProducto.Models;

namespace PortalProducto.DTO
{
    public class ProductoDetallado
    {
        public int Id { get; set; }
        public string Categoria { get; set; }
        public string Nombre { get; set; }
        public string Descripcion { get; set; }
        public string Duracion { get; set; }
    }
}

