IF DB_ID(N'DB_PrintechFixcare') IS NULL
BEGIN
    CREATE DATABASE DB_PrintechFixcare;
END
GO

USE DB_PrintechFixcare;
GO

IF OBJECT_ID(N'dbo.Incidencias', N'U') IS NULL
BEGIN
    CREATE TABLE dbo.Incidencias (
        Id NVARCHAR(64) NOT NULL PRIMARY KEY,
        CodigoError NVARCHAR(50) NOT NULL,
        Modelo NVARCHAR(120) NOT NULL,
        Categoria NVARCHAR(80) NOT NULL,
        Prioridad NVARCHAR(30) NOT NULL,
        Causa NVARCHAR(500) NOT NULL,
        Notas NVARCHAR(1000) NULL,
        CreadoEn DATETIME2 NOT NULL DEFAULT SYSUTCDATETIME(),
        ActualizadoEn DATETIME2 NOT NULL DEFAULT SYSUTCDATETIME()
    );
END
GO

IF OBJECT_ID(N'dbo.PasosSolucion', N'U') IS NULL
BEGIN
    CREATE TABLE dbo.PasosSolucion (
        Id INT IDENTITY(1,1) NOT NULL PRIMARY KEY,
        IncidenciaId NVARCHAR(64) NOT NULL,
        Orden INT NOT NULL,
        Descripcion NVARCHAR(500) NOT NULL,
        CONSTRAINT FK_PasosSolucion_Incidencias
            FOREIGN KEY (IncidenciaId) REFERENCES dbo.Incidencias(Id) ON DELETE CASCADE,
        CONSTRAINT UQ_PasosSolucion_Incidencia_Orden
            UNIQUE (IncidenciaId, Orden)
    );
END
GO

IF OBJECT_ID(N'dbo.HistorialConsultas', N'U') IS NULL
BEGIN
    CREATE TABLE dbo.HistorialConsultas (
        Id INT IDENTITY(1,1) NOT NULL PRIMARY KEY,
        IncidenciaId NVARCHAR(64) NULL,
        TerminoBusqueda NVARCHAR(150) NULL,
        ConsultadoEn DATETIME2 NOT NULL DEFAULT SYSUTCDATETIME(),
        CONSTRAINT FK_HistorialConsultas_Incidencias
            FOREIGN KEY (IncidenciaId) REFERENCES dbo.Incidencias(Id) ON DELETE SET NULL
    );
END
GO

IF NOT EXISTS (SELECT 1 FROM sys.indexes WHERE name = N'IX_Incidencias_CodigoError' AND object_id = OBJECT_ID(N'dbo.Incidencias'))
    CREATE INDEX IX_Incidencias_CodigoError ON dbo.Incidencias (CodigoError);
GO

IF NOT EXISTS (SELECT 1 FROM sys.indexes WHERE name = N'IX_Incidencias_Categoria' AND object_id = OBJECT_ID(N'dbo.Incidencias'))
    CREATE INDEX IX_Incidencias_Categoria ON dbo.Incidencias (Categoria);
GO
