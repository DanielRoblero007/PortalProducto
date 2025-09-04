using Microsoft.AspNetCore.Mvc;
using PortalProducto.DAL;

namespace PortalProducto.Controllers
{
    // Controlador para manejar operaciones relacionadas con productos
    [Route("api/[controller]")]
    [ApiController]
    public class ProductosController : ControllerBase
    {
        // Inyección de la capa de acceso a datos
        private readonly ProductoDAL _dal;

        public ProductosController(ProductoDAL dal)
        {
            _dal = dal;
        }

        // Endpoint para obtener el catálogo completo de productos
        [HttpGet]
        public IActionResult GetProductos()
        {
            // Obtener todos los productos disponibles
            try
            {
                var productos = _dal.GetCatalogoCompletoProductos();
                return Ok(productos);
            }
            catch (Exception ex)
            {
                // Considerar registrar el error con un logger
                return StatusCode(500, "Ocurrió un error al obtener el catálogo de productos.");
            }
        }
    }
}
