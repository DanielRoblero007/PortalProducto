namespace PortalProducto.Models
{
    public class Bitacora
    {
        public int BitacoraID { get; set; }
        public string CodigoSolicitud { get; set; }
        public int? CodigoCliente { get; set; }
        public string PasoSolicitud { get; set; }
        public string EndpointAPI { get; set; }
        public string? CuerpoMensaje { get; set; }
        public string? CuerpoRespuesta { get; set; }
        public DateTime FechaSolicitud { get; set; }
    }
}
