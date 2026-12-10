-- Catálogo inicial para desarrollo; se puede ejecutar más de una vez.
USE innovation_hub;
GO
INSERT INTO dbo.Skills (Name)
SELECT nombres.Name
FROM (VALUES (N'Programación'), (N'Diseño'), (N'Investigación'),
             (N'Educación'), (N'Gestión')) AS nombres(Name)
WHERE NOT EXISTS (SELECT 1 FROM dbo.Skills AS s WHERE s.Name = nombres.Name);
GO
