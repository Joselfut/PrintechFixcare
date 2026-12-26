IF COL_LENGTH(N'dbo.Incidencias', N'Notas') IS NULL
BEGIN
    ALTER TABLE dbo.Incidencias ADD Notas NVARCHAR(1000) NULL;
END
GO
