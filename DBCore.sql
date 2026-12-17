
/* =========================================================
   1. CREACION DE BASE DE DATOS
   ========================================================= */

IF DB_ID(N'DbCore') IS NULL
BEGIN
    EXEC(N'CREATE DATABASE DbCore');
END
GO

USE DbCore;
GO


/* =========================================================
   2. TABLA CARGO
   ========================================================= */

IF OBJECT_ID('dbo.CARGO', 'U') IS NULL
BEGIN
    CREATE TABLE CARGO
    (
        IdCargo INT PRIMARY KEY IDENTITY(1,1),
        Cargo VARCHAR(100) NULL
    );
END
GO


/* =========================================================
   3. TABLA USUARIOS
   ========================================================= */

IF OBJECT_ID('dbo.USUARIOS', 'U') IS NULL
BEGIN
    CREATE TABLE USUARIOS
    (
        IdUsuario INT PRIMARY KEY IDENTITY(1,1),
        NombreCompleto VARCHAR(100) NULL,
        DUI VARCHAR(12) NULL,
        Usuario VARCHAR(100),
        Clave VARCHAR(100),
        Telefono VARCHAR(11),
        IdCargo INT,
        Activo BIT NOT NULL DEFAULT 0,

        CONSTRAINT fk_Usuarios_Cargo
        FOREIGN KEY(IdCargo) REFERENCES CARGO(IdCargo)
    );
END
GO


/* =========================================================
   4. TABLA CATEGORIA
   ========================================================= */

IF OBJECT_ID('dbo.CATEGORIA', 'U') IS NULL
BEGIN
    CREATE TABLE CATEGORIA
    (
        IdCategoria INT PRIMARY KEY IDENTITY(1,1),
        Categoria VARCHAR(100),
        Activo BIT NOT NULL DEFAULT 1
    );
END
GO


/* =========================================================
   5. TABLA PRODUCTOS
   ========================================================= */

IF OBJECT_ID('dbo.PRODUCTOS', 'U') IS NULL
BEGIN
    CREATE TABLE PRODUCTOS
    (
        IdProducto INT PRIMARY KEY IDENTITY(1,1),
        Producto VARCHAR(100),
        Stock INT,
        Precio DECIMAL(18,2) NOT NULL DEFAULT 0.0,
        Activo BIT NOT NULL DEFAULT 1,
        IdCategoria INT,

        CONSTRAINT fk_Producto_Categoria
        FOREIGN KEY(IdCategoria) REFERENCES CATEGORIA(IdCategoria)
    );
END
GO


/* =========================================================
   6. TABLA PROVEEDOR
   ========================================================= */

IF OBJECT_ID('dbo.PROVEEDOR', 'U') IS NULL
BEGIN
    CREATE TABLE PROVEEDOR
    (
        IdProveedor INT PRIMARY KEY IDENTITY(1,1),
        Proveedor VARCHAR(100),
        Telefono VARCHAR(12)
    );
END
GO


/* =========================================================
   7. TABLA VENTAS
   ========================================================= */

IF OBJECT_ID('dbo.VENTAS', 'U') IS NULL
BEGIN
    CREATE TABLE VENTAS
    (
        IdVenta INT PRIMARY KEY IDENTITY(1,1),
        IdProducto INT,
        Cantidad INT,
        Precio DECIMAL(18,2),
        Total DECIMAL(18,2),
        FechaVenta DATETIME DEFAULT GETDATE(),

        CONSTRAINT fk_Ventas_Producto
        FOREIGN KEY(IdProducto) REFERENCES PRODUCTOS(IdProducto)
    );
END
GO


/* =========================================================
   8. TABLA DETALLE_VENTAS
   ========================================================= */

IF OBJECT_ID('dbo.DETALLE_VENTAS', 'U') IS NULL
BEGIN
    CREATE TABLE DETALLE_VENTAS
    (
        IdDetalleVenta INT PRIMARY KEY IDENTITY(1,1),
        IdVenta INT,
        IdProducto INT,
        PrecioUnitario DECIMAL(18,2),
        Cantidad INT,
        FechaDetalleVenta DATETIME DEFAULT GETDATE(),

        CONSTRAINT fk_DetalleVentas_Producto
        FOREIGN KEY(IdProducto) REFERENCES PRODUCTOS(IdProducto),

        CONSTRAINT fk_DetalleVentas_Ventas
        FOREIGN KEY(IdVenta) REFERENCES VENTAS(IdVenta)
    );
END
GO


/* =========================================================
   9. TABLA COMPRAS
   ========================================================= */

IF OBJECT_ID('dbo.COMPRAS', 'U') IS NULL
BEGIN
    CREATE TABLE COMPRAS
    (
        IdCompras INT PRIMARY KEY IDENTITY(1,1),
        IdProducto INT,
        Cantidad INT,
        Precio DECIMAL(18,2),
        Total DECIMAL(18,2),
        IdProveedor INT,
        FechaCompra DATETIME DEFAULT GETDATE(),

        CONSTRAINT fk_Compras_Producto
        FOREIGN KEY(IdProducto) REFERENCES PRODUCTOS(IdProducto),

        CONSTRAINT fk_Compras_Proveedor
        FOREIGN KEY(IdProveedor) REFERENCES PROVEEDOR(IdProveedor)
    );
END
GO


/* =========================================================
   10. TABLA DETALLE_COMPRA
   ========================================================= */

IF OBJECT_ID('dbo.DETALLE_COMPRA', 'U') IS NULL
BEGIN
    CREATE TABLE DETALLE_COMPRA
    (
        IdDetalleCompra INT PRIMARY KEY IDENTITY(1,1),
        IdCompra INT,
        IdProducto INT,
        PrecioUnitario DECIMAL(18,2),
        Cantidad INT,
        IdProveedor INT,
        FechaDetalleCompraa DATETIME DEFAULT GETDATE(),

        CONSTRAINT fk_DetalleCompra_Producto
        FOREIGN KEY(IdProducto) REFERENCES PRODUCTOS(IdProducto),

        CONSTRAINT fk_DetalleCompra_Compras
        FOREIGN KEY(IdCompra) REFERENCES COMPRAS(IdCompras),

        CONSTRAINT fk_DetalleCompra_Proveedor
        FOREIGN KEY(IdProveedor) REFERENCES PROVEEDOR(IdProveedor)
    );
END
GO


/* =========================================================
   11. INSERTAR DATOS INICIALES
   ========================================================= */

IF NOT EXISTS (SELECT 1 FROM CARGO WHERE Cargo = 'Administrador')
BEGIN
    INSERT INTO CARGO(Cargo)
    VALUES('Administrador');
END
GO

IF NOT EXISTS (SELECT 1 FROM USUARIOS WHERE Usuario = 'Admin')
BEGIN
    INSERT INTO USUARIOS
    (
        NombreCompleto,
        DUI,
        Usuario,
        Clave,
        Telefono,
        IdCargo,
        Activo
    )
    VALUES
    (
        'Administrador',
        '000000-0',
        'Admin',
        'Admin',
        '0000-0000',
        (SELECT TOP 1 IdCargo FROM CARGO WHERE Cargo = 'Administrador'),
        1
    );
END
GO


/* =========================================================
   12. PROCEDIMIENTO AGREGAR USUARIOS
   ========================================================= */

CREATE OR ALTER PROCEDURE SP_AGREGAR_USUARIOS
    @NombreCompleto VARCHAR(100),
    @DUI VARCHAR(12),
    @Usuario VARCHAR(100),
    @Clave VARCHAR(100),
    @Telefono VARCHAR(11),
    @IdCargo INT,
    @Activo BIT
AS
BEGIN
    SET NOCOUNT ON;

    IF EXISTS (SELECT 1 FROM USUARIOS WHERE Usuario = @Usuario)
    BEGIN
        SELECT 0 AS Resultado,
               'El usuario ya existe' AS Mensaje;
        RETURN;
    END

    INSERT INTO USUARIOS
    (
        NombreCompleto,
        DUI,
        Usuario,
        Clave,
        Telefono,
        IdCargo,
        Activo
    )
    VALUES
    (
        @NombreCompleto,
        @DUI,
        @Usuario,
        @Clave,
        @Telefono,
        @IdCargo,
        @Activo
    );

    SELECT 1 AS Resultado,
           'Usuario agregado correctamente' AS Mensaje;
END
GO


/* =========================================================
   13. PROCEDIMIENTO ACTUALIZAR USUARIOS
   ========================================================= */

CREATE OR ALTER PROCEDURE SP_ACTUALIZAR_USUARIOS
    @IdUsuario INT,
    @NombreCompleto VARCHAR(100),
    @DUI VARCHAR(12),
    @Usuario VARCHAR(100),
    @Clave VARCHAR(100),
    @Telefono VARCHAR(11),
    @IdCargo INT,
    @Activo BIT
AS
BEGIN
    SET NOCOUNT ON;

    IF NOT EXISTS (SELECT 1 FROM USUARIOS WHERE IdUsuario = @IdUsuario)
    BEGIN
        SELECT 0 AS Resultado,
               'El usuario no existe' AS Mensaje;
        RETURN;
    END

    IF EXISTS
    (
        SELECT 1
        FROM USUARIOS
        WHERE Usuario = @Usuario
        AND IdUsuario <> @IdUsuario
    )
    BEGIN
        SELECT 0 AS Resultado,
               'El nombre de usuario ya está registrado' AS Mensaje;
        RETURN;
    END

    UPDATE USUARIOS
    SET
        NombreCompleto = @NombreCompleto,
        DUI = @DUI,
        Usuario = @Usuario,
        Clave = @Clave,
        Telefono = @Telefono,
        IdCargo = @IdCargo,
        Activo = @Activo
    WHERE IdUsuario = @IdUsuario;

    SELECT 1 AS Resultado,
           'Usuario actualizado correctamente' AS Mensaje;
END
GO


/* =========================================================
   14. PROCEDIMIENTO ELIMINAR USUARIOS
   ========================================================= */

CREATE OR ALTER PROCEDURE SP_ELIMINAR_USUARIOS
    @IdUsuario INT
AS
BEGIN
    SET NOCOUNT ON;

    DELETE FROM USUARIOS
    WHERE IdUsuario = @IdUsuario;
END
GO


/* =========================================================
   15. PROCEDIMIENTO AGREGAR PROVEEDOR
   ========================================================= */

CREATE OR ALTER PROCEDURE SP_AGREGAR_PROVEEDOR
    @Proveedor VARCHAR(100),
    @Telefono VARCHAR(12)
AS
BEGIN
    SET NOCOUNT ON;

    INSERT INTO PROVEEDOR(Proveedor, Telefono)
    VALUES(@Proveedor, @Telefono);
END
GO


/* =========================================================
   16. PROCEDIMIENTO MODIFICAR PROVEEDOR
   ========================================================= */

CREATE OR ALTER PROCEDURE SP_MODIFICAR_PROVEEDOR
    @IdProveedor INT,
    @Proveedor VARCHAR(100),
    @Telefono VARCHAR(12)
AS
BEGIN
    SET NOCOUNT ON;

    UPDATE PROVEEDOR
    SET
        Proveedor = @Proveedor,
        Telefono = @Telefono
    WHERE IdProveedor = @IdProveedor;
END
GO


/* =========================================================
   17. PROCEDIMIENTO ELIMINAR PROVEEDOR
   ========================================================= */

CREATE OR ALTER PROCEDURE SP_ELIMINAR_PROVEEDOR
    @IdProveedor INT
AS
BEGIN
    SET NOCOUNT ON;

    DELETE FROM PROVEEDOR
    WHERE IdProveedor = @IdProveedor;
END
GO


/* =========================================================
   18. PROCEDIMIENTO AGREGAR PRODUCTOS
   ========================================================= */

CREATE OR ALTER PROCEDURE SP_AGREGAR_PRODUCTOS
    @Producto VARCHAR(50),
    @Stock INT,
    @IdCategoria INT,
    @Precio DECIMAL(18,2)
AS
BEGIN
    SET NOCOUNT ON;

    INSERT INTO PRODUCTOS
    (
        Producto,
        Stock,
        IdCategoria,
        Precio
    )
    VALUES
    (
        @Producto,
        @Stock,
        @IdCategoria,
        @Precio
    );
END
GO


/* =========================================================
   19. PROCEDIMIENTO ACTUALIZAR PRODUCTOS
   ========================================================= */

CREATE OR ALTER PROCEDURE SP_ACTUALIZAR_PRODUCTOS
    @IdProducto INT,
    @Producto VARCHAR(50),
    @Stock INT,
    @IdCategoria INT,
    @Precio DECIMAL(18,2)
AS
BEGIN
    SET NOCOUNT ON;

    UPDATE PRODUCTOS
    SET
        Producto = @Producto,
        Stock = @Stock,
        IdCategoria = @IdCategoria,
        Precio = @Precio
    WHERE IdProducto = @IdProducto;
END
GO


/* =========================================================
   20. PROCEDIMIENTO ELIMINAR PRODUCTOS
   ========================================================= */

CREATE OR ALTER PROCEDURE SP_ELIMINAR_PRODUCTOS
    @IdProducto INT
AS
BEGIN
    SET NOCOUNT ON;

    UPDATE PRODUCTOS
    SET Activo = 0
    WHERE IdProducto = @IdProducto;
END
GO


/* =========================================================
   21. PROCEDIMIENTO AGREGAR CATEGORIA
   ========================================================= */

CREATE OR ALTER PROCEDURE SP_AGREGAR_CATEGORIA
    @Categoria VARCHAR(50)
AS
BEGIN
    SET NOCOUNT ON;

    INSERT INTO CATEGORIA(Categoria)
    VALUES(@Categoria);
END
GO


/* =========================================================
   22. PROCEDIMIENTO ACTUALIZAR CATEGORIA
   ========================================================= */

CREATE OR ALTER PROCEDURE SP_ACTUALIZAR_CATEGORIA
    @IdCategoria INT,
    @Categoria VARCHAR(50)
AS
BEGIN
    SET NOCOUNT ON;

    UPDATE CATEGORIA
    SET Categoria = @Categoria
    WHERE IdCategoria = @IdCategoria;
END
GO


/* =========================================================
   23. PROCEDIMIENTO ELIMINAR CATEGORIA
   ========================================================= */

CREATE OR ALTER PROCEDURE SP_ELIMINAR_CATEGORIA
    @IdCategoria INT
AS
BEGIN
    SET NOCOUNT ON;

    UPDATE CATEGORIA
    SET Activo = 0
    WHERE IdCategoria = @IdCategoria;
END
GO


/* =========================================================
   24. PROCEDIMIENTO AGREGAR CARGO
   ========================================================= */

CREATE OR ALTER PROCEDURE SP_AGREGAR_CARGO
    @Cargo VARCHAR(50)
AS
BEGIN
    SET NOCOUNT ON;

    INSERT INTO CARGO(Cargo)
    VALUES(@Cargo);
END
GO


/* =========================================================
   25. PROCEDIMIENTO ACTUALIZAR CARGO
   ========================================================= */

CREATE OR ALTER PROCEDURE SP_ACTUALIZAR_CARGO
    @IdCargo INT,
    @Cargo VARCHAR(50)
AS
BEGIN
    SET NOCOUNT ON;

    UPDATE CARGO
    SET Cargo = @Cargo
    WHERE IdCargo = @IdCargo;
END
GO


/* =========================================================
   26. PROCEDIMIENTO ELIMINAR CARGO
   ========================================================= */

CREATE OR ALTER PROCEDURE SP_ELIMINAR_CARGO
    @IdCargo INT
AS
BEGIN
    SET NOCOUNT ON;

    DELETE FROM CARGO
    WHERE IdCargo = @IdCargo;
END
GO


/* =========================================================
   FIN DEL SCRIPT DBCORE
   ========================================================= */

PRINT 'Base de datos DbCore y procedimientos almacenados procesados correctamente.';
GO
