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

        // Devuelve los IDs de los productos que un cliente ha contratado
        public async Task<List<Producto>> GetProductosPorCliente(int codigoCliente)
        {
            List<Producto> productos = new List<Producto>();
            using (SqlConnection con = _db.GetConnection())
            {
                await con.OpenAsync();
                SqlCommand cmd = new SqlCommand("SELECT AsignacionID, CodigoCliente, ProductoID, FechaSolicitud FROM Productos WHERE CodigoCliente = @CodigoCliente", con);
                cmd.Parameters.AddWithValue("@CodigoCliente", codigoCliente);
                using (SqlDataReader reader = await cmd.ExecuteReaderAsync())
                {
                    while (await reader.ReadAsync())
                    {
                        productos.Add(new Producto
                        {
                            AsignacionID = reader.GetInt32("AsignacionID"),
                            CodigoCliente = reader.GetInt32("CodigoCliente"),
                            ProductoID = reader.GetInt32("ProductoID"),
                            FechaSolicitud = reader.GetDateTime("FechaSolicitud")
                        });
                    }
                }
            }
            return productos;
        }

        // Lee el catálogo desde la base de datos
        public async Task<List<ProductoDetallado>> GetCatalogoCompletoProductos()
        {
            var catalogo = new List<ProductoDetallado>();
            using (SqlConnection con = _db.GetConnection())
            {
                await con.OpenAsync();
                SqlCommand cmd = new SqlCommand("SELECT ProductoID, Categoria, Nombre, Descripcion, Duracion FROM CatalogoProductos", con);
                using (var reader = await cmd.ExecuteReaderAsync())
                {
                    while (await reader.ReadAsync())
                    {
                        catalogo.Add(new ProductoDetallado
                        {
                            Id = reader.GetInt32("ProductoID"),
                            Categoria = reader.GetString("Categoria"),
                            Nombre = reader.GetString("Nombre"),
                            Descripcion = reader.GetString("Descripcion"),
                            Duracion = reader.GetString("Duracion")
                        });
                    }
                }
            }
            return catalogo;
        }

        // Devuelve los productos que el cliente aún no ha contratado
        public async Task<IEnumerable<ProductoDetallado>> GetProductosDisponibles(int codigoCliente)
        {
            var catalogoCompleto = await GetCatalogoCompletoProductos();

            if (codigoCliente == 0) // Cliente nuevo
            {
                return catalogoCompleto;
            }

            var productosContratados = await GetProductosPorCliente(codigoCliente);
            var idsProductosContratados = productosContratados.Select(p => p.ProductoID).ToHashSet();

            return catalogoCompleto.Where(p => !idsProductosContratados.Contains(p.Id));
        }

        // Obtener un producto específico del catálogo por su ID desde la BD
        public async Task<ProductoDetallado?> GetProductoPorId(int id)
        {
            ProductoDetallado? producto = null;
            using (SqlConnection con = _db.GetConnection())
            {
                await con.OpenAsync();
                SqlCommand cmd = new SqlCommand("SELECT ProductoID, Categoria, Nombre, Descripcion, Duracion FROM CatalogoProductos WHERE ProductoID = @ProductoID", con);
                cmd.Parameters.AddWithValue("@ProductoID", id);
                using (var reader = await cmd.ExecuteReaderAsync())
                {
                    if (await reader.ReadAsync())
                    {
                        producto = new ProductoDetallado
                        {
                            Id = reader.GetInt32("ProductoID"),
                            Categoria = reader.GetString("Categoria"),
                            Nombre = reader.GetString("Nombre"),
                            Descripcion = reader.GetString("Descripcion"),
                            Duracion = reader.GetString("Duracion")
                        };
                    }
                }
            }
            return producto;
        }

        // Método para registrar una nueva solicitud (cliente y producto)
        public async Task<Cliente> CrearClienteYProducto(FormalizacionRequest request, int productoId)
        {
            using (SqlConnection con = _db.GetConnection())
            {
                await con.OpenAsync();
                using (var tran = con.BeginTransaction())
                {
                    try
                    {
                        // 1. Insertar el nuevo cliente
                        SqlCommand cmdCliente = new SqlCommand(
                            "INSERT INTO Clientes (NombreCompleto, CorreoElectronico, Telefono, Direccion) OUTPUT INSERTED.CodigoCliente VALUES (@Nombre, @Correo, @Telefono, @Direccion);",
                            con, tran);
                        cmdCliente.Parameters.AddWithValue("@Nombre", request.NombreCompleto);
                        cmdCliente.Parameters.AddWithValue("@Correo", request.CorreoElectronico);
                        cmdCliente.Parameters.AddWithValue("@Telefono", (object)request.Telefono ?? DBNull.Value);
                        cmdCliente.Parameters.AddWithValue("@Direccion", (object)request.Direccion ?? DBNull.Value);

                        var codigoCliente = Convert.ToInt32(await cmdCliente.ExecuteScalarAsync());

                        // 2. Insertar el producto asociado
                        await AsignarProductoACliente(codigoCliente, productoId, con, tran);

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

        // Método para registrar en la bitácora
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

        // Asignar un producto a un cliente existente
        public async Task AsignarProductoACliente(int codigoCliente, int productoId, SqlConnection? con = null, SqlTransaction? tran = null)
        {
            var connectionWasProvided = con != null;
            SqlConnection connection = con ?? _db.GetConnection();
            
            try
            {
                if (!connectionWasProvided)
                {
                    await connection.OpenAsync();
                }

                SqlCommand cmdProducto = new SqlCommand(
                    "INSERT INTO Productos (CodigoCliente, ProductoID, FechaSolicitud) VALUES (@CodigoCliente, @ProductoID, @Fecha);",
                    connection, tran);
                cmdProducto.Parameters.AddWithValue("@CodigoCliente", codigoCliente);
                cmdProducto.Parameters.AddWithValue("@ProductoID", productoId);
                cmdProducto.Parameters.AddWithValue("@Fecha", DateTime.Now);

                await cmdProducto.ExecuteNonQueryAsync();
            }
            finally
            {
                if (!connectionWasProvided && connection.State == ConnectionState.Open)
                {
                    await connection.CloseAsync();
                }
            }
        }

        // Obtener los productos detallados contratados por un cliente (usando JOIN para más eficiencia)
        public async Task<List<ProductoDetallado>> GetProductosContratadosPorCliente(int codigoCliente)
        {
            var productosContratados = new List<ProductoDetallado>();

            using (SqlConnection con = _db.GetConnection())
            {
                await con.OpenAsync();
                SqlCommand cmd = new SqlCommand(@"
                    SELECT 
                        cp.ProductoID, 
                        cp.Categoria, 
                        cp.Nombre, 
                        cp.Descripcion, 
                        cp.Duracion
                    FROM Productos p
                    JOIN CatalogoProductos cp ON p.ProductoID = cp.ProductoID
                    WHERE p.CodigoCliente = @CodigoCliente", con);
                
                cmd.Parameters.AddWithValue("@CodigoCliente", codigoCliente);
                
                using (var reader = await cmd.ExecuteReaderAsync())
                {
                    while (await reader.ReadAsync())
                    {
                        productosContratados.Add(new ProductoDetallado
                        {
                            Id = reader.GetInt32("ProductoID"),
                            Categoria = reader.GetString("Categoria"),
                            Nombre = reader.GetString("Nombre"),
                            Descripcion = reader.GetString("Descripcion"),
                            Duracion = reader.GetString("Duracion")
                        });
                    }
                }
            }
            return productosContratados;
        }
    }
}