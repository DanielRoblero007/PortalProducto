using Microsoft.Data.SqlClient;
using PortalProducto.DTO;
using PortalProducto.Models;
using System.Data;
using System.Text.Json;

namespace PortalProducto.DAL
{
    public class ProductoDAL
    {
        // conexion a la base de datos
        private readonly string _connectionString;
        // Constructor que recibe la cadena de conexión desde la configuración
        public ProductoDAL(IConfiguration configuration)
        {
            _connectionString = configuration.GetConnectionString("DefaultConnection");
        }

        // Método para validar si un cliente existe por su correo electrónico
        public async Task<Cliente?> GetClientePorCorreo(string correo)
        {
            
            Cliente? cliente = null;
            using (SqlConnection con = new SqlConnection(_connectionString))
            {
                // Abrir la conexión y ejecutar el comando
                await con.OpenAsync();
                // Consulta para buscar el cliente por correo electrónico
                SqlCommand cmd = new SqlCommand("SELECT CodigoCliente, NombreCompleto, CorreoElectronico, Telefono, Direccion FROM Clientes WHERE CorreoElectronico = @Correo", con);
                // Parámetro para evitar inyección SQL
                cmd.Parameters.AddWithValue("@Correo", correo);
                // Ejecutar el lector de datos
                using (SqlDataReader reader = await cmd.ExecuteReaderAsync())
                {
                    // Si se encuentra un cliente, mapear los datos al objeto Cliente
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

        // Método para obtener los productos de un cliente existente
        public async Task<List<Producto>> GetProductosPorCliente(int codigoCliente)
        {
            // 
            List<Producto> productos = new List<Producto>();
            // Abrir la conexión y ejecutar el comando
            using (SqlConnection con = new SqlConnection(_connectionString))
            {
                await con.OpenAsync();
                // Consulta para obtener los productos asociados al cliente
                SqlCommand cmd = new SqlCommand("SELECT ProductoID, CodigoCliente, Producto, Duracion, FechaSolicitud FROM Productos WHERE CodigoCliente = @CodigoCliente", con);
                cmd.Parameters.AddWithValue("@CodigoCliente", codigoCliente);
                // Ejecutar el lector de datos
                using (SqlDataReader reader = await cmd.ExecuteReaderAsync())
                {
                    // Mapear cada fila al objeto Producto y agregarlo a la lista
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

        // Catálogo completo de productos ofrecidos
        public List<ProductoDetallado> GetCatalogoCompletoProductos()
        {
            return new List<ProductoDetallado>
            {
                // Pack Todo Incluido
                new ProductoDetallado { Id = 1, Categoria = "Pack todo incluido", Nombre = "TODO INCLUIDO 16GB", Descripcion = "Redes sociales ilimitadas", Duracion = "30 días" },
                new ProductoDetallado { Id = 2, Categoria = "Pack todo incluido", Nombre = "TODO INCLUIDO 9GB", Descripcion = "Redes sociales ilimitadas", Duracion = "15 días" },
                new ProductoDetallado { Id = 3, Categoria = "Pack todo incluido", Nombre = "TODO INCLUIDO 7GB", Descripcion = "Redes sociales ilimitadas", Duracion = "7 días" },

                // Pack Internet
                new ProductoDetallado { Id = 4, Categoria = "Pack internet", Nombre = "INTERNET 15GB", Descripcion = "Incluye 15GB de navegación", Duracion = "30 días" },
                new ProductoDetallado { Id = 5, Categoria = "Pack internet", Nombre = "Estudiante 30D", Descripcion = "Apps de estudio ilimitadas", Duracion = "30 días" },
                new ProductoDetallado { Id = 6, Categoria = "Pack internet", Nombre = "INTERNET 9GB", Descripcion = "Incluye 9GB de navegación", Duracion = "15 días" },

                // Pack Mensajes y Llamadas
                new ProductoDetallado { Id = 7, Categoria = "Pack mensajes y llamadas", Nombre = "600 Minutos / 600 SMS", Descripcion = "Llamadas a USA/Nac", Duracion = "15 días" },
                new ProductoDetallado { Id = 8, Categoria = "Pack mensajes y llamadas", Nombre = "225 Minutos / 225 SMS", Descripcion = "Llamadas a USA/Nac", Duracion = "7 días" },
                new ProductoDetallado { Id = 9, Categoria = "Pack mensajes y llamadas", Nombre = "180 Minutos / 180 SMS", Descripcion = "Llamadas a USA/Nac", Duracion = "3 días" },
            };
        }

        // Devuelve los productos que el cliente aún no ha contratado
        public async Task<IEnumerable<ProductoDetallado>> GetProductosDisponibles(int codigoCliente)
        {
            var catalogoCompleto = GetCatalogoCompletoProductos();

            // Si es un cliente nuevo (codigoCliente es 0), devolver todo el catálogo
            if (codigoCliente == 0)
            {
                return catalogoCompleto;
            }

            var productosContratados = await GetProductosPorCliente(codigoCliente);
            
            // Nombres de los productos ya contratados
            var nombresProductosContratados = productosContratados.Select(p => p.NombreProducto).ToHashSet();

            // Filtrar el catálogo para devolver solo los productos no contratados
            return catalogoCompleto.Where(p => !nombresProductosContratados.Contains(p.Nombre));
        }

        // Obtener un producto específico del catálogo por su ID
        public ProductoDetallado GetProductoPorId(int id)
        {
            return GetCatalogoCompletoProductos().FirstOrDefault(p => p.Id == id);
        }

        // Método para agregar un producto a un cliente existente
        public async Task AgregarProductoACliente(int codigoCliente, ProductoSeleccionado producto)
        {
            using (SqlConnection con = new SqlConnection(_connectionString))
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

        // Método para registrar una nueva solicitud (cliente y producto)
        public async Task<Cliente> CrearClienteYProducto(FormalizacionRequest request, ProductoSeleccionado producto)
        {
            using (SqlConnection con = new SqlConnection(_connectionString))
            {
                await con.OpenAsync();
                // Usar una transacción para asegurar que ambas operaciones se completen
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

        // Método para registrar en la bitácora
        public async Task RegistrarBitacora(Bitacora bitacora)
        {
            using (SqlConnection con = new SqlConnection(_connectionString))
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
        public async Task AsignarProductoACliente(int codigoCliente, ProductoSeleccionado producto)
        {
            using (SqlConnection con = new SqlConnection(_connectionString))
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
        // Obtener los productos detallados contratados por un cliente
        public async Task<List<ProductoDetallado>> GetProductosContratadosPorCliente(int codigoCliente)
        {
            var productosContratados = new List<ProductoDetallado>(); // Lista para almacenar los productos detallados contratados
            var catalogoCompleto = GetCatalogoCompletoProductos();// Obtener el catálogo completo de productos

            using (SqlConnection con = new SqlConnection(_connectionString))
            {
                await con.OpenAsync();
                SqlCommand cmd = new SqlCommand("SELECT Producto, Duracion FROM Productos WHERE CodigoCliente = @CodigoCliente", con);
                cmd.Parameters.AddWithValue("@CodigoCliente", codigoCliente);
                // Ejecutar el lector de datos
                using (var reader = await cmd.ExecuteReaderAsync())
                {// Leer cada producto contratado por el cliente
                    while (await reader.ReadAsync())
                    {
                        var nombreProducto = reader["Producto"].ToString();// Nombre del producto contratado
                        var duracionContratada = reader["Duracion"].ToString();// Duración del producto contratado

                        var productoEnCatalogo = catalogoCompleto.FirstOrDefault(p => p.Nombre == nombreProducto);// Buscar el producto en el catálogo completo

                        // Si se encuentra el producto en el catálogo, agregarlo a la lista de productos contratados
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
