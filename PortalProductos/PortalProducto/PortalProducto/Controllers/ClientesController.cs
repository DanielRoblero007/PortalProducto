using Microsoft.AspNetCore.Mvc;
using PortalProducto.DAL;
using System.Threading.Tasks;

namespace PortalProducto.Controllers
{
    // Controlador para manejar operaciones relacionadas con clientes
    [Route("api/[controller]")]
    [ApiController]
    public class ClientesController : ControllerBase
    {
        // Inyección de la capa de acceso a datos
        private readonly ProductoDAL _dal;

        public ClientesController(ProductoDAL dal)
        {
            _dal = dal;
        }

        // Endpoint para obtener los productos contratados por un cliente
        [HttpGet("{codigoCliente}/productos")]
        public async Task<IActionResult> GetProductosContratados(int codigoCliente)
        {
            try
            {
                // Obtener productos contratados por el cliente
                var productos = await _dal.GetProductosContratadosPorCliente(codigoCliente);
                return Ok(productos);
            }
            catch (Exception ex)
            {
                // Considerar registrar el error con un logger
                return StatusCode(500, "Ocurrió un error al obtener los productos del cliente.");
            }
        }
    }
}
