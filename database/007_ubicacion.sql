/*
    007_ubicacion.sql
    Agrega la ubicación física de cada material (el enunciado pide "gestión de stock y ubicación").

    Va en un script aparte, y no dentro de 002_tablas.sql, para que una base que ya existe
    (por ejemplo la que está instalada en una computadora) se actualice al volver a correr
    ejecutar.ps1 sin perder datos. Por eso todo pregunta antes "¿ya existe?".

    La columna Categoria ya existía: en la aplicación se muestra como "Género".
*/
USE SGBU;
GO

IF COL_LENGTH(N'dbo.Materiales', N'Ubicacion') IS NULL
    ALTER TABLE dbo.Materiales ADD Ubicacion NVARCHAR(60) NULL;
GO

-- Búsqueda por género (columna Categoria).
IF NOT EXISTS (SELECT 1 FROM sys.indexes WHERE name = N'IX_Materiales_Categoria')
    CREATE INDEX IX_Materiales_Categoria ON dbo.Materiales (Categoria);
GO

-- Ubicaciones de los datos de prueba (solo si todavía no tienen una).
UPDATE m
SET Ubicacion = u.Ubicacion
FROM dbo.Materiales m
INNER JOIN (VALUES
    ('9780132350884', N'Estante A-1'),
    ('9780201633610', N'Estante A-1'),
    ('9780134685991', N'Estante A-2'),
    ('9788498745672', N'Estante B-1'),
    ('9786073212342', N'Estante B-2'),
    ('9789580001119', N'Estante C-1'),
    ('9789876543217', N'Estante A-2'),
    ('9780306406157', N'Estante B-3'),
    ('9781234567897', N'Hemeroteca H-1'),
    ('9781111222239', N'Hemeroteca H-1'),
    ('9782222333340', N'Hemeroteca H-2'),
    ('9783333444451', N'Sala de tesis T-1'),
    ('9784444555562', N'Sala de tesis T-1'),
    ('9785555666673', N'Sala de tesis T-2')
) AS u (Isbn, Ubicacion) ON u.Isbn = m.Isbn
WHERE m.Ubicacion IS NULL;
GO
