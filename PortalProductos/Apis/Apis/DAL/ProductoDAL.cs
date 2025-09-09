using Microsoft.Data.SqlClient;
using Apis.DTO;
using Apis.Models;
using System.Data;
using System.Text.Json;
using Apis.Data;

namespace Apis.DAL
{
    public class ProductoDAL
    {
        private readonly DbConnection _db;

        public ProductoDAL(DbConnection db)
        {
            _db = db;
        }

        public async Task<Cliente?> GetClientePorCorreo(string correo)
        {
            Cliente? cliente = null;
            using (SqlConnection con = _db.GetConnection())
            {
                await con.OpenAsync();
                SqlCommand cmd = new SqlCommand("SELECT CodigoCliente, NombreCompleto, CorreoElectronico, Telefono, Direccion FROM Clientes WHERE CorreoElectronico = @Correo", con);
                cmd.Parameters.AddWithValue("@Correo", correo);
                using (SqlDataReader reader = await cmd.ExecuteReaderAsync())
                {
                    if (await reader.ReadAsync())
                    {
                        cliente = new Cliente
                        {
                            CodigoCliente = reader.GetInt32("CodigoCliente"),
                            NombreCompleto = reader.GetString("NombreCompleto"),
                            CorreoElectronico = reader.GetString("CorreoElectronico"),
                            Telefono = reader.IsDBNull("Telefono") ? null : reader.GetString("Telefono"),
                            Direccion = reader.IsDBNull("Direccion") ? null : reader.GetString("Direccion")
                        };
                    }
                }
            }
            return cliente;
        }

        public async Task<List<Producto>> GetProductosPorCliente(int codigoCliente)
        {
            List<Producto> productos = new List<Producto>();
            using (SqlConnection con = _db.GetConnection())
            {
                await con.OpenAsync();
                SqlCommand cmd = new SqlCommand("SELECT ProductoID, CodigoCliente, Producto, Duracion, FechaSolicitud FROM Productos WHERE CodigoCliente = @CodigoCliente", con);
                cmd.Parameters.AddWithValue("@CodigoCliente", codigoCliente);
                using (SqlDataReader reader = await cmd.ExecuteReaderAsync())
                {
                    while (await reader.ReadAsync())
                    {
                        productos.Add(new Producto
                        {
                            ProductoID = reader.GetInt32("ProductoID"),
                            CodigoCliente = reader.GetInt32("CodigoCliente"),
                            NombreProducto = reader.GetString("Producto"),
                            Duracion = reader.GetString("Duracion"),
                            FechaSolicitud = reader.GetDateTime("FechaSolicitud")
                        });
                    }
                }
            }
            return productos;
        }

        public List<ProductoDetallado> GetCatalogoCompletoProductos()
        {
            return new List<ProductoDetallado>
            {
                new ProductoDetallado { Id = 1, Categoria = "Pack todo incluido", Nombre = "TODO INCLUIDO 16GB", Descripcion = "Redes sociales ilimitadas", Duracion = "30 días" },
                new ProductoDetallado { Id = 2, Categoria = "Pack todo incluido", Nombre = "TODO INCLUIDO 9GB", Descripcion = "Redes sociales ilimitadas", Duracion = "15 días" },
                new ProductoDetallado { Id = 3, Categoria = "Pack todo incluido", Nombre = "TODO INCLUIDO 7GB", Descripcion = "Redes sociales ilimitadas", Duracion = "7 días" },
                new ProductoDetallado { Id = 4, Categoria = "Pack internet", Nombre = "INTERNET 15GB", Descripcion = "Incluye 15GB de navegación", Duracion = "30 días" },
                new ProductoDetallado { Id = 5, Categoria = "Pack internet", Nombre = "Estudiante 30D", Descripcion = "Apps de estudio ilimitadas", Duracion = "30 días" },
                new ProductoDetallado { Id = 6, Categoria = "Pack internet", Nombre = "INTERNET 9GB", Descripcion = "Incluye 9GB de navegación", Duracion = "15 días" },
                new ProductoDetallado { Id = 7, Categoria = "Pack mensajes y llamadas", Nombre = "600 Minutos / 600 SMS", Descripcion = "Llamadas a USA/Nac", Duracion = "15 días" },
                new ProductoDetallado { Id = 8, Categoria = "Pack mensajes y llamadas", Nombre = "225 Minutos / 225 SMS", Descripcion = "Llamadas a USA/Nac", Duracion = "7 días" },
                new ProductoDetallado { Id = 9, Categoria = "Pack mensajes y llamadas", Nombre = "180 Minutos / 180 SMS", Descripcion = "Llamadas a USA/Nac", Duracion = "3 días" },
            };
        }

        public async Task<IEnumerable<ProductoDetallado>> GetProductosDisponibles(int codigoCliente)
        {
            var catalogoCompleto = GetCatalogoCompletoProductos();
            if (codigoCliente == 0)
            {
                return catalogoCompleto;
            }
            var productosContratados = await GetProductosPorCliente(codigoCliente);
            var nombresProductosContratados = productosContratados.Select(p => p.NombreProducto).ToHashSet();
            return catalogoCompleto.Where(p => !nombresProductosContratados.Contains(p.Nombre));
        }

        public ProductoDetallado GetProductoPorId(int id)
        {
            return GetCatalogoCompletoProductos().FirstOrDefault(p => p.Id == id);
        }

        public async Task AgregarProductoACliente(int codigoCliente, ProductoSeleccionado producto)
        {
            using (SqlConnection con = _db.GetConnection())
            {
                await con.OpenAsync();
                SqlCommand cmdProducto = new SqlCommand(
                    "INSERT INTO Productos (CodigoCliente, Producto, Duracion, FechaSolicitud) VALUES (@CodigoCliente, @Producto, @Duracion, @Fecha);",
                    con);
                cmdProducto.Parameters.AddWithValue("@CodigoCliente", codigoCliente);
                cmdProducto.Parameters.AddWithValue("@Producto", producto.TipoProducto);
                cmdProducto.Parameters.AddWithValue("@Duracion", producto.Duracion);
                cmdProducto.Parameters.AddWithValue("@Fecha", DateTime.Now);
                await cmdProducto.ExecuteNonQueryAsync();
            }
        }

        public async Task<Cliente> CrearClienteYProducto(FormalizacionRequest request, ProductoSeleccionado producto)
        {
            using (SqlConnection con = _db.GetConnection())
            {
                await con.OpenAsync();
                using (var tran = con.BeginTransaction())
                {
                    try
                    {
                        SqlCommand cmdCliente = new SqlCommand(
                            "INSERT INTO Clientes (NombreCompleto, CorreoElectronico, Telefono, Direccion) OUTPUT INSERTED.CodigoCliente VALUES (@Nombre, @Correo, @Telefono, @Direccion);",
                            con, tran);
                        cmdCliente.Parameters.AddWithValue("@Nombre", request.NombreCompleto);
                        cmdCliente.Parameters.AddWithValue("@Correo", request.CorreoElectronico);
                        cmdCliente.Parameters.AddWithValue("@Telefono", (object)request.Telefono ?? DBNull.Value);
                        cmdCliente.Parameters.AddWithValue("@Direccion", (object)request.Direccion ?? DBNull.Value);
                        var codigoCliente = Convert.ToInt32(await cmdCliente.ExecuteScalarAsync());

                        SqlCommand cmdProducto = new SqlCommand(
                            "INSERT INTO Productos (CodigoCliente, Producto, Duracion, FechaSolicitud) VALUES (@CodigoCliente, @Producto, @Duracion, @Fecha);",
                            con, tran);
                        cmdProducto.Parameters.AddWithValue("@CodigoCliente", codigoCliente);
                        cmdProducto.Parameters.AddWithValue("@Producto", producto.TipoProducto);
                        cmdProducto.Parameters.AddWithValue("@Duracion", producto.Duracion);
                        cmdProducto.Parameters.AddWithValue("@Fecha", DateTime.Now);
                        await cmdProducto.ExecuteNonQueryAsync();

                        await tran.CommitAsync();

                        return new Cliente
                        {
                            CodigoCliente = codigoCliente,
                            NombreCompleto = request.NombreCompleto,
                            CorreoElectronico = request.CorreoElectronico,
                            Telefono = request.Telefono,
                            Direccion = request.Direccion
                        };
                    }
                    catch
                    {
                        await tran.RollbackAsync();
                        throw;
                    }
                }
            }
        }

        public async Task RegistrarBitacora(Bitacora bitacora)
        {
            using (SqlConnection con = _db.GetConnection())
            {
                await con.OpenAsync();
                SqlCommand cmd = new SqlCommand(
                    "INSERT INTO Bitacora (CodigoSolicitud, CodigoCliente, PasoSolicitud, EndpointAPI, CuerpoMensaje, CuerpoRespuesta, FechaSolicitud) VALUES (@CodigoSolicitud, @CodigoCliente, @Paso, @Endpoint, @Request, @Response, @Fecha)",
                    con);
                cmd.Parameters.AddWithValue("@CodigoSolicitud", bitacora.CodigoSolicitud);
                cmd.Parameters.AddWithValue("@CodigoCliente", (object)bitacora.CodigoCliente ?? DBNull.Value);
                cmd.Parameters.AddWithValue("@Paso", bitacora.PasoSolicitud);
                cmd.Parameters.AddWithValue("@Endpoint", bitacora.EndpointAPI);
                cmd.Parameters.AddWithValue("@Request", (object)bitacora.CuerpoMensaje ?? DBNull.Value);
                cmd.Parameters.AddWithValue("@Response", (object)bitacora.CuerpoRespuesta ?? DBNull.Value);
                cmd.Parameters.AddWithValue("@Fecha", bitacora.FechaSolicitud);
                await cmd.ExecuteNonQueryAsync();
            }
        }

        public async Task AsignarProductoACliente(int codigoCliente, ProductoSeleccionado producto)
        {
            using (SqlConnection con = _db.GetConnection())
            {
                await con.OpenAsync();
                SqlCommand cmdProducto = new SqlCommand(
                    "INSERT INTO Productos (CodigoCliente, Producto, Duracion, FechaSolicitud) VALUES (@CodigoCliente, @Producto, @Duracion, @Fecha);",
                    con);
                cmdProducto.Parameters.AddWithValue("@CodigoCliente", codigoCliente);
                cmdProducto.Parameters.AddWithValue("@Producto", producto.TipoProducto);
                cmdProducto.Parameters.AddWithValue("@Duracion", producto.Duracion);
                cmdProducto.Parameters.AddWithValue("@Fecha", DateTime.Now);
                await cmdProducto.ExecuteNonQueryAsync();
            }
        }

        public async Task<List<ProductoDetallado>> GetProductosContratadosPorCliente(int codigoCliente)
        {
            var productosContratados = new List<ProductoDetallado>();
            var catalogoCompleto = GetCatalogoCompletoProductos();

            using (SqlConnection con = _db.GetConnection())
            {
                await con.OpenAsync();
                SqlCommand cmd = new SqlCommand("SELECT Producto, Duracion FROM Productos WHERE CodigoCliente = @CodigoCliente", con);
                cmd.Parameters.AddWithValue("@CodigoCliente", codigoCliente);
                using (var reader = await cmd.ExecuteReaderAsync())
                {
                    while (await reader.ReadAsync())
                    {
                        var nombreProducto = reader["Producto"].ToString();
                        var duracionContratada = reader["Duracion"].ToString();
                        var productoEnCatalogo = catalogoCompleto.FirstOrDefault(p => p.Nombre == nombreProducto);

                        if (productoEnCatalogo != null)
                        {
                            productosContratados.Add(new ProductoDetallado
                            {
                                Id = productoEnCatalogo.Id,
                                Categoria = productoEnCatalogo.Categoria,
                                Nombre = productoEnCatalogo.Nombre,
                                Descripcion = productoEnCatalogo.Descripcion,
                                Duracion = duracionContratada
                            });
                        }
                    }
                }
            }
            return productosContratados;
        }
    }
}
