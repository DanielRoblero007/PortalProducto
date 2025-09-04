-- Tabla clientes
CREATE TABLE Clientes (
    CodigoCliente INT PRIMARY KEY IDENTITY(1,1),
    NombreCompleto NVARCHAR(255) NOT NULL,
    CorreoElectronico NVARCHAR(255) UNIQUE NOT NULL,
    Telefono NVARCHAR(20),
    Direccion NVARCHAR(MAX)
);

-- Tabla productos
CREATE TABLE Productos (
    ProductoID INT PRIMARY KEY IDENTITY(1,1),
    CodigoCliente INT,
    Producto NVARCHAR(100) NOT NULL,
    Duracion NVARCHAR(50) NOT NULL,
    FechaSolicitud DATE NOT NULL,
    FOREIGN KEY (CodigoCliente) REFERENCES Clientes(CodigoCliente)
);

-- Tabla bitacora
CREATE TABLE Bitacora (
    BitacoraID INT PRIMARY KEY IDENTITY(1,1),
    CodigoSolicitud NVARCHAR(255) NOT NULL,
    CodigoCliente INT,
    PasoSolicitud NVARCHAR(100),
    EndpointAPI NVARCHAR(255),
    CuerpoMensaje NVARCHAR(MAX),
    CuerpoRespuesta NVARCHAR(MAX),
    FechaSolicitud DATETIME DEFAULT GETDATE(),
    FOREIGN KEY (CodigoCliente) REFERENCES Clientes(CodigoCliente)
);