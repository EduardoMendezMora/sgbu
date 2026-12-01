/*
    008_parametros.sql
    Parámetros de la biblioteca que el administrador cambia desde Configuración.

    Por qué una tabla y no números fijos en el código: si el reglamento cambia la multa,
    se cambia aquí (o en la pantalla) sin volver a compilar ni instalar el programa.
    sp_RegistrarDevolucion (006_procedimientos.sql) lee estos valores; si faltan, usa 50 y 2000.

    Los límites por rol ya estaban en la tabla Roles (LimitePrestamos y DiasPrestamo).
*/
USE SGBU;
GO

IF OBJECT_ID(N'dbo.Parametros', N'U') IS NULL
BEGIN
    CREATE TABLE dbo.Parametros
    (
        Clave   NVARCHAR(50)   NOT NULL,
        Valor   DECIMAL(10, 2) NOT NULL,

        CONSTRAINT PK_Parametros PRIMARY KEY (Clave),
        CONSTRAINT CK_Parametros_Valor CHECK (Valor > 0)
    );
END
GO

-- Valores iniciales (los del enunciado). Solo se insertan si todavía no existen.
IF NOT EXISTS (SELECT 1 FROM dbo.Parametros WHERE Clave = N'MultaPorDia')
    INSERT dbo.Parametros (Clave, Valor) VALUES (N'MultaPorDia', 50);
IF NOT EXISTS (SELECT 1 FROM dbo.Parametros WHERE Clave = N'TopeMulta')
    INSERT dbo.Parametros (Clave, Valor) VALUES (N'TopeMulta', 2000);
GO
