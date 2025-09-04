namespace PortalProducto.Models
{
    public class Producto
    {
        public int ProductoID { get; set; }
        public int CodigoCliente { get; set; }
        public string NombreProducto { get; set; }
        public string Duracion { get; set; }
        public DateTime FechaSolicitud { get; set; }
    }
}
