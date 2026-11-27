-- =====================================================================
-- LISTBOX_conMVC_DOTNET_MONSTER_GR03 - Datos semilla y opcion CAR (SQL Server)
-- Ejecutar despues de 01_sigh_gr3.sql (y opcionalmente 02_datos_crud.sql).
-- 100 % idempotente: se puede ejecutar varias veces sin duplicar datos.
-- La aplicacion tambien registra la opcion CAR al arrancar (DatosInicialesConfig);
-- este script permite aplicarla manualmente desde SQL Server Management Studio.
-- =====================================================================
USE SIGH_GR3;
GO

-- 1. Cargos semilla adicionales en PECAR_CARGO (sin alterar el DDL oficial)
INSERT INTO dbo.PECAR_CARGO (PECAR_CODIGO, PECAR_NOMBRE, PECAR_ACTIVO)
SELECT v.c, v.n, v.a FROM (VALUES
    ('C04', 'Medico especialista', 1),
    ('C05', 'Tecnologo de laboratorio', 1),
    ('C06', 'Farmaceutico hospitalario', 1),
    ('C07', 'Auxiliar administrativo', 0)
) AS v (c, n, a)
WHERE NOT EXISTS (SELECT 1 FROM dbo.PECAR_CARGO t WHERE t.PECAR_CODIGO = v.c);
GO

-- 2. Registro de la opcion CAR (Cargos) en SEOPC_OPCION
INSERT INTO dbo.SEOPC_OPCION (SEOPC_CODIGO, SEOPC_NOMBRE, SEOPC_MODULO, SEOPC_OPERAC, SEOPC_DESCRI, SEOPC_ACTIVO, SESIS_CODIGO, SEEST_CODIGO)
SELECT 'CAR', 'Cargos', 'Personal', 'Mantenimiento',
       'Consulta con ListBox, filtros y mantenimiento de cargos', 1,
       (SELECT MIN(SESIS_CODIGO) FROM dbo.SESIS_SISTEM WHERE SESIS_ACTIVO = 1), 'A'
WHERE NOT EXISTS (SELECT 1 FROM dbo.SEOPC_OPCION WHERE SEOPC_CODIGO = 'CAR');
GO

-- 3. Concesion de la opcion CAR al perfil de la primera asignacion vigente (ADM)
INSERT INTO dbo.SEOXP_OPCPER (SEOXP_CODIGO, SEOXP_AMBITO, SEOXP_VIGENT, SEOXP_DESDE, SEOXP_HASTA, SEPER_CODIGO, SEOPC_CODIGO, SEUSU_CODIGO)
SELECT TOP (1) 'OPL002', 'Mantenimiento de cargos con ListBox y filtros', 1, SYSDATETIME(), NULL,
       up.SEPER_CODIGO, 'CAR', up.SEUSU_CODIGO
FROM dbo.SEUXP_USUPER up
WHERE up.SEUXP_VIGENT = 1 AND up.SEUXP_HASTA IS NULL
  AND NOT EXISTS (SELECT 1 FROM dbo.SEOXP_OPCPER WHERE SEOPC_CODIGO = 'CAR')
  AND NOT EXISTS (SELECT 1 FROM dbo.SEOXP_OPCPER WHERE SEOXP_CODIGO = 'OPL002')
ORDER BY up.SEUXP_CODIGO;
GO

-- Consulta de verificacion: cargos con su total de personal
SELECT c.PECAR_CODIGO, c.PECAR_NOMBRE, c.PECAR_ACTIVO, COUNT(p.PEPER_CODIGO) AS PERSONAL
FROM dbo.PECAR_CARGO c
LEFT JOIN dbo.PEPER_PERSON p ON p.PECAR_CODIGO = c.PECAR_CODIGO
GROUP BY c.PECAR_CODIGO, c.PECAR_NOMBRE, c.PECAR_ACTIVO
ORDER BY c.PECAR_CODIGO;
GO
