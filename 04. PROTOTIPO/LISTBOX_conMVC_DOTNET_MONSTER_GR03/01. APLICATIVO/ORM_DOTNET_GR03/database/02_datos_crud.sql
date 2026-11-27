-- =====================================================================
-- CRUD_DOTNET_MONSTER_GR03 - Datos adicionales para probar el CRUD de departamentos
-- Ejecutar despues de 01_sigh_gr3.sql. Agrega personal para la opcion "Ver personal".
-- =====================================================================
USE SIGH_GR3;
GO

INSERT INTO dbo.PEDEP_DEPART (PEDEP_CODIGO, PEDEP_NOMBRE, PEDEP_ACTIVO)
SELECT v.c, v.n, v.a FROM (VALUES
    ('D04', 'Laboratorio Clinico', 1),
    ('D05', 'Farmacia', 0)
) AS v (c, n, a)
WHERE NOT EXISTS (SELECT 1 FROM dbo.PEDEP_DEPART t WHERE t.PEDEP_CODIGO = v.c);

INSERT INTO dbo.PEPER_PERSON (PEPER_CODIGO, PEPER_CODEXT, PEPER_NOMBRE, PEPER_APELLI, PEPER_FUNCIO, PEPER_ACTIVO,
    PEPER_TIPDOC, PEPER_NUMDOC, PEPER_FECNAC, PEPER_TELEFO, PEPER_CORREO, PEGEN_CODIGO, PEEST_CODIGO, PEDEP_CODIGO, PECAR_CODIGO)
SELECT v.* FROM (VALUES
    ('P00003', 'EXT0000003', 'Carla', 'Benitez', 'Medico de guardia', 1, 'CEDULA', '1700000003', CAST('1988-02-14' AS DATE), '0990000003', 'carla.benitez@sigh.local', 'F', 'C', 'D02', 'C03'),
    ('P00004', 'EXT0000004', 'Mateo', 'Salazar', 'Enfermero de triaje', 1, 'CEDULA', '1700000004', CAST('1996-07-21' AS DATE), '0990000004', 'mateo.salazar@sigh.local', 'M', 'S', 'D02', 'C02'),
    ('P00005', 'EXT0000005', 'Sofia', 'Andrade', 'Medico de consulta', 1, 'CEDULA', '1700000005', CAST('1990-11-03' AS DATE), '0990000005', 'sofia.andrade@sigh.local', 'F', 'S', 'D03', 'C03'),
    ('P00006', 'EXT0000006', 'Diego', 'Paredes', 'Analista de laboratorio', 1, 'CEDULA', '1700000006', CAST('1993-05-09' AS DATE), '0990000006', 'diego.paredes@sigh.local', 'M', 'C', 'D04', 'C01')
) AS v (cod, ext, nom, ape, fun, act, tip, num, fec, tel, cor, gen, est, dep, car)
WHERE NOT EXISTS (SELECT 1 FROM dbo.PEPER_PERSON t WHERE t.PEPER_CODIGO = v.cod);
GO

-- Personal por departamento
SELECT d.PEDEP_CODIGO, d.PEDEP_NOMBRE, d.PEDEP_ACTIVO, COUNT(p.PEPER_CODIGO) AS PERSONAL
FROM dbo.PEDEP_DEPART d
LEFT JOIN dbo.PEPER_PERSON p ON p.PEDEP_CODIGO = d.PEDEP_CODIGO
GROUP BY d.PEDEP_CODIGO, d.PEDEP_NOMBRE, d.PEDEP_ACTIVO
ORDER BY d.PEDEP_CODIGO;
GO
