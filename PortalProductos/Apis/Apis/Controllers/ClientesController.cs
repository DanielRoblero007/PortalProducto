using Microsoft.AspNetCore.Mvc;
using Apis.DAL;
using System.Threading.Tasks;
using System;

namespace Apis.Controllers
{
    [Route("api/[controller]")]
    [ApiController]
    public class ClientesController : ControllerBase
    {
        private readonly ProductoDAL _dal;

        public ClientesController(ProductoDAL dal)
        {
            _dal = dal;
        }

        [HttpGet("{codigoCliente}/productos")]
        public async Task<IActionResult> GetProductosContratados(int codigoCliente)
        {
            try
            {
                var productos = await _dal.GetProductosContratadosPorCliente(codigoCliente);
                return Ok(productos);
            }
            catch (Exception ex)
            {
                return StatusCode(500, new { message = "Ocurrió un error al obtener los productos del cliente.", detail = ex.Message });
            }
        }
    }
}
