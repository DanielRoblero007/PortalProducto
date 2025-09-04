namespace PortalProducto.DTO
{
    public class ProductoSeleccionado
    {
        public string TipoProducto { get; set; }
        public string Duracion { get; set; }
    }

    public class FormalizacionRequest
    {
        public string CorreoElectronico { get; set; }
        public string? NombreCompleto { get; set; }
        public string? Telefono { get; set; }
        public string? Direccion { get; set; }
        public int ProductoId { get; set; }
        public int? CodigoCliente { get; set; }
    }
}
