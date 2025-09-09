using Microsoft.AspNetCore.Mvc;
using Apis.DAL;
using Apis.DTO;
using Apis.Models;
using System.Text.Json;
using System.Threading.Tasks;
using System;

namespace Apis.Controllers
{
    [Route("api/[controller]")]
    [ApiController]
    public class SolicitudController : ControllerBase
    {
        private readonly ProductoDAL _dal;

        public SolicitudController(ProductoDAL dal)
        {
            _dal = dal;
        }

        [HttpPost("validar-cliente")]
        public async Task<IActionResult> ValidarCliente([FromBody] ValidacionClienteRequest request)
        {
            var bitacora = new Bitacora
            {
                PasoSolicitud = "ValidacionCliente",
                EndpointAPI = "/api/solicitud/validar-cliente",
                CuerpoMensaje = JsonSerializer.Serialize(request),
                FechaSolicitud = DateTime.Now,
                CodigoSolicitud = Guid.NewGuid().ToString()
            };

            try
            {
                var cliente = await _dal.GetClientePorCorreo(request.CorreoElectronico);

                if (cliente != null)
                {
                    var response = new ValidacionClienteResponse
                    {
                        Tipo = "existente",
                        Cliente = cliente
                    };

                    bitacora.CodigoCliente = cliente.CodigoCliente;
                    bitacora.CuerpoRespuesta = JsonSerializer.Serialize(response);
                    await _dal.RegistrarBitacora(bitacora);
                    Response.Headers.Add("X-Codigo-Solicitud", bitacora.CodigoSolicitud);
                    return Ok(response);
                }
                else
                {
                    var productosDisponibles = await _dal.GetProductosDisponibles(0);
                    var response = new ValidacionClienteResponse
                    {
                        Tipo = "nuevo",
                        Cliente = null,
                        ProductosDisponibles = productosDisponibles.ToList()
                    };
                    bitacora.CuerpoRespuesta = JsonSerializer.Serialize(response);
                    await _dal.RegistrarBitacora(bitacora);
                    Response.Headers.Add("X-Codigo-Solicitud", bitacora.CodigoSolicitud);
                    return Ok(response);
                }
            }
            catch (Exception ex)
            {
                bitacora.CuerpoRespuesta = JsonSerializer.Serialize(new { error = ex.Message });
                await _dal.RegistrarBitacora(bitacora);
                return StatusCode(500, new { message = "Ocurrió un error al validar el cliente.", detail = ex.Message });
            }
        }

        [HttpPost("formalizar")]
        public async Task<IActionResult> FormalizarSolicitud([FromBody] FormalizacionRequest request)
        {
            var bitacora = new Bitacora
            {
                PasoSolicitud = "FormalizarSolicitud",
                EndpointAPI = "/api/solicitud/formalizar",
                CuerpoMensaje = JsonSerializer.Serialize(request),
                FechaSolicitud = DateTime.Now,
                CodigoSolicitud = Guid.NewGuid().ToString()
            };

            try
            {
                var productoDetallado = _dal.GetProductoPorId(request.ProductoId);
                if (productoDetallado == null)
                {
                    return BadRequest("El producto seleccionado no es válido.");
                }

                var producto = new ProductoSeleccionado
                {
                    TipoProducto = productoDetallado.Nombre,
                    Duracion = productoDetallado.Duracion
                };

                Cliente cliente;
                var clienteExistente = await _dal.GetClientePorCorreo(request.CorreoElectronico);

                if (clienteExistente != null)
                {
                    await _dal.AsignarProductoACliente(clienteExistente.CodigoCliente, producto);
                    cliente = clienteExistente;
                }
                else
                {
                    cliente = await _dal.CrearClienteYProducto(request, producto);
                }

                bitacora.CodigoCliente = cliente.CodigoCliente;
                bitacora.CuerpoRespuesta = JsonSerializer.Serialize(cliente);
                await _dal.RegistrarBitacora(bitacora);

                Response.Headers.Add("X-Codigo-Solicitud", bitacora.CodigoSolicitud);
                return Ok(cliente);
            }
            catch (Exception ex)
            {
                bitacora.CuerpoRespuesta = ex.Message;
                await _dal.RegistrarBitacora(bitacora);
                return StatusCode(500, new { message = "Error interno del servidor.", detail = ex.Message });
            }
        }
    }
}
