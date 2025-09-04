using Microsoft.AspNetCore.Mvc;
using PortalProducto.DAL;
using PortalProducto.DTO;
using PortalProducto.Models;
using System.Text.Json;

namespace PortalProducto.Controllers
{
    // Controlador para manejar la solicitud de productos y clientes
    [Route("api/[controller]")]
    [ApiController]
    public class SolicitudController : ControllerBase
    {
        // Inyección de la capa de acceso a datos
        private readonly ProductoDAL _dal;
        // Constructor para inyectar la dependencia del DAL
        public SolicitudController(ProductoDAL dal)
        {
            _dal = dal;
        }

        // Endpoint 1: Validación del cliente
        [HttpPost("validar-cliente")]
        public async Task<IActionResult> ValidarCliente([FromBody] ValidacionClienteRequest request)
        {
            // Registrar la solicitud en la bitácora
            var bitacora = new Bitacora
            {
                PasoSolicitud = "ValidacionCliente",
                EndpointAPI = "/api/solicitud/validar-cliente",
                CuerpoMensaje = JsonSerializer.Serialize(request),
                FechaSolicitud = DateTime.Now,
                CodigoSolicitud = Guid.NewGuid().ToString()
            };

            try
            // Buscar cliente por correo electrónico
            {
                var cliente = await _dal.GetClientePorCorreo(request.CorreoElectronico);

                if (cliente != null)
                {
                    // Cliente existente: respuesta simple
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
                    // Cliente nuevo: incluir productos disponibles en la respuesta
                    var productosDisponibles = await _dal.GetProductosDisponibles(0); // 0 para cliente nuevo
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
                return StatusCode(500, "Ocurrió un error al validar el cliente.");
            }
        }

        // Endpoint 3: Formalización de la solicitud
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

                // Convertir el DTO al tipo esperado por los métodos del DAL
                var producto = new ProductoSeleccionado
                {
                    TipoProducto = productoDetallado.Nombre,
                    Duracion = productoDetallado.Duracion
                };

                Cliente cliente;
                // Buscar cliente por correo para asegurar que no se duplique
                var clienteExistente = await _dal.GetClientePorCorreo(request.CorreoElectronico);

                if (clienteExistente != null)
                {
                    // Cliente existente: solo asignar el nuevo producto
                    await _dal.AsignarProductoACliente(clienteExistente.CodigoCliente, producto);
                    cliente = clienteExistente;
                }
                else
                {
                    // Cliente nuevo: crear cliente y asignar producto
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
                return StatusCode(500, "Error interno del servidor.");
            }
        }
    }
}
