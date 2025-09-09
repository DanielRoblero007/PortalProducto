USE master;
GO


-- Si la base de datos existe, ponerla en modo SINGLE_USER y eliminarla
if DB_ID('PortalProducto') is not null
begin
    alter database PortalProducto set single_user with rollback immediate;
    drop database PortalProducto;
end
go

-- Crear la base de datos nueva
CREATE DATABASE PortalProducto;
GO

USE PortalProducto;
GO

-- 1. Tabla para el catálogo de productos
CREATE TABLE CatalogoProductos (
    ProductoID INT PRIMARY KEY, -- Usaremos el ID que ya tienes (1, 2, 3...)
    Categoria NVARCHAR(100) NOT NULL,
    Nombre NVARCHAR(100) NOT NULL,
    Descripcion NVARCHAR(255),
    Duracion NVARCHAR(50) NOT NULL
);
GO

-- 2. Tabla Clientes (sin cambios)
CREATE TABLE Clientes (
    CodigoCliente INT PRIMARY KEY IDENTITY(1,1),
    NombreCompleto NVARCHAR(255) NOT NULL,
    CorreoElectronico NVARCHAR(255) UNIQUE NOT NULL,
    Telefono NVARCHAR(20),
    Direccion NVARCHAR(MAX)
);
GO

-- 3. Tabla Productos (MODIFICADA para referenciar al catálogo)
CREATE TABLE Productos (
    AsignacionID INT PRIMARY KEY IDENTITY(1,1),
    CodigoCliente INT NOT NULL,
    ProductoID INT NOT NULL, -- Referencia a la tabla CatalogoProductos
    FechaSolicitud DATETIME NOT NULL,
    FOREIGN KEY (CodigoCliente) REFERENCES Clientes(CodigoCliente),
    FOREIGN KEY (ProductoID) REFERENCES CatalogoProductos(ProductoID)
);
GO

-- 4. Tabla Bitacora (sin cambios importantes)
CREATE TABLE Bitacora (
    BitacoraID INT PRIMARY KEY IDENTITY(1,1),
    CodigoSolicitud NVARCHAR(255) NOT NULL,
    CodigoCliente INT, -- Permitir nulos para solicitudes de clientes nuevos
    PasoSolicitud NVARCHAR(100),
    EndpointAPI NVARCHAR(255),
    CuerpoMensaje NVARCHAR(MAX),
    CuerpoRespuesta NVARCHAR(MAX),
    FechaSolicitud DATETIME DEFAULT GETDATE()
);
GO

-- INSERTAR EL CATÁLOGO DE PRODUCTOS
INSERT INTO CatalogoProductos (ProductoID, Categoria, Nombre, Descripcion, Duracion)
VALUES
(1, 'Pack todo incluido', 'TODO INCLUIDO 16GB', 'Redes sociales ilimitadas', '30 días'),
(2, 'Pack todo incluido', 'TODO INCLUIDO 9GB', 'Redes sociales ilimitadas', '15 días'),
(3, 'Pack todo incluido', 'TODO INCLUIDO 7GB', 'Redes sociales ilimitadas', '7 días'),
(4, 'Pack internet', 'INTERNET 15GB', 'Incluye 15GB de navegación', '30 días'),
(5, 'Pack internet', 'Estudiante 30D', 'Apps de estudio ilimitadas', '30 días'),
(6, 'Pack internet', 'INTERNET 9GB', 'Incluye 9GB de navegación', '15 días'),
(7, 'Pack mensajes y llamadas', '600 Minutos / 600 SMS', 'Llamadas a USA/Nac', '15 días'),
(8, 'Pack mensajes y llamadas', '225 Minutos / 225 SMS', 'Llamadas a USA/Nac', '7 días'),
(9, 'Pack mensajes y llamadas', '180 Minutos / 180 SMS', 'Llamadas a USA/Nac', '3 días');
GO