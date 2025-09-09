using Microsoft.AspNetCore.Mvc;
using Apis.DAL;
using System;
using System.Threading.Tasks;

namespace Apis.Controllers
{
    [Route("api/[controller]")]
    [ApiController]
    public class ProductosController : ControllerBase
    {
        private readonly ProductoDAL _dal;

        public ProductosController(ProductoDAL dal)
        {
            _dal = dal;
        }

        [HttpGet]
        public async Task<IActionResult> GetProductos()
        {
            try
            {
                var productos = await _dal.GetCatalogoCompletoProductos();
                return Ok(productos);
            }
            catch (Exception ex)
            {
                return StatusCode(500, new { message = "Ocurrió un error al obtener el catálogo de productos.", detail = ex.Message });
            }
        }
    }
}
