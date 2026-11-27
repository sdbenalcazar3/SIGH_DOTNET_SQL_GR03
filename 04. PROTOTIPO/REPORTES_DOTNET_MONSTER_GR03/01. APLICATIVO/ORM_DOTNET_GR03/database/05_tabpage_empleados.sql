-- =====================================================================
-- TABPAGE_DOTNET_MONSTER_GR03 - Esquema, opcion EMP y datos semilla (SQL Server)
-- Ejecutar despues de 01_sigh_gr3.sql (y opcionalmente 02_datos_crud.sql
-- y 04_listbox_cargos.sql).
-- 100 % idempotente: se puede ejecutar varias veces sin duplicar datos.
-- La aplicacion tambien aplica este esquema al arrancar (DatosInicialesConfig);
-- este script permite aplicarlo manualmente desde SQL Server Management Studio.
-- =====================================================================
USE SIGH_GR3;
GO

-- ---------------------------------------------------------------------
-- 1. Columnas adicionales NULL en PEPER_PERSON
-- ---------------------------------------------------------------------
IF COL_LENGTH(N'dbo.PEPER_PERSON', N'PEPER_FOTO') IS NULL
    ALTER TABLE dbo.PEPER_PERSON ADD PEPER_FOTO VARCHAR(255) NULL;
GO
IF COL_LENGTH(N'dbo.PEPER_PERSON', N'PEPER_TIPSAN') IS NULL
    ALTER TABLE dbo.PEPER_PERSON ADD PEPER_TIPSAN VARCHAR(5) NULL;
GO
IF COL_LENGTH(N'dbo.PEPER_PERSON', N'PEPER_PESO') IS NULL
    ALTER TABLE dbo.PEPER_PERSON ADD PEPER_PESO DECIMAL(5,2) NULL;
GO
IF COL_LENGTH(N'dbo.PEPER_PERSON', N'PEPER_ESTATU') IS NULL
    ALTER TABLE dbo.PEPER_PERSON ADD PEPER_ESTATU DECIMAL(4,2) NULL;
GO

-- ---------------------------------------------------------------------
-- 2. Tabla hija: Datos Academicos (1:N con PEPER_PERSON)
-- ---------------------------------------------------------------------
IF OBJECT_ID(N'dbo.PEACA_ACADEM', N'U') IS NULL
CREATE TABLE dbo.PEACA_ACADEM (
    PEACA_CODIGO BIGINT IDENTITY(1,1) NOT NULL,
    PEPER_CODIGO CHAR(6)      NOT NULL,
    PEACA_NIVEL  VARCHAR(60)  NOT NULL,
    PEACA_INSTIT VARCHAR(150) NOT NULL,
    PEACA_TITULO VARCHAR(150) NOT NULL,
    CONSTRAINT PK_PEACA PRIMARY KEY CLUSTERED (PEACA_CODIGO),
    CONSTRAINT FK_PEACA_PERSONA FOREIGN KEY (PEPER_CODIGO)
        REFERENCES dbo.PEPER_PERSON (PEPER_CODIGO) ON DELETE CASCADE
);
GO
IF NOT EXISTS (SELECT 1 FROM sys.indexes WHERE name = N'IX_PEACA_PERSONA' AND object_id = OBJECT_ID(N'dbo.PEACA_ACADEM'))
    CREATE NONCLUSTERED INDEX IX_PEACA_PERSONA ON dbo.PEACA_ACADEM (PEPER_CODIGO);
GO

-- ---------------------------------------------------------------------
-- 3. Tabla hija: Datos Familiares (1:N con PEPER_PERSON)
-- ---------------------------------------------------------------------
IF OBJECT_ID(N'dbo.PEFAM_FAMILI', N'U') IS NULL
CREATE TABLE dbo.PEFAM_FAMILI (
    PEFAM_CODIGO BIGINT IDENTITY(1,1) NOT NULL,
    PEPER_CODIGO CHAR(6)      NOT NULL,
    PEFAM_PARENT VARCHAR(60)  NOT NULL,
    PEFAM_APELLI VARCHAR(150) NOT NULL,
    PEFAM_NOMBRE VARCHAR(150) NOT NULL,
    PEFAM_FECNAC DATE         NULL,
    CONSTRAINT PK_PEFAM PRIMARY KEY CLUSTERED (PEFAM_CODIGO),
    CONSTRAINT FK_PEFAM_PERSONA FOREIGN KEY (PEPER_CODIGO)
        REFERENCES dbo.PEPER_PERSON (PEPER_CODIGO) ON DELETE CASCADE
);
GO
IF NOT EXISTS (SELECT 1 FROM sys.indexes WHERE name = N'IX_PEFAM_PERSONA' AND object_id = OBJECT_ID(N'dbo.PEFAM_FAMILI'))
    CREATE NONCLUSTERED INDEX IX_PEFAM_PERSONA ON dbo.PEFAM_FAMILI (PEPER_CODIGO);
GO

-- ---------------------------------------------------------------------
-- 4. Registro de la opcion EMP (Empleados) en SEOPC_OPCION
-- ---------------------------------------------------------------------
INSERT INTO dbo.SEOPC_OPCION (SEOPC_CODIGO, SEOPC_NOMBRE, SEOPC_MODULO, SEOPC_OPERAC, SEOPC_DESCRI, SEOPC_ACTIVO, SESIS_CODIGO, SEEST_CODIGO)
SELECT 'EMP', 'Empleados', 'Personal', 'Mantenimiento',
       'Mantenimiento de empleados con TabPage (datos generales, academicos y familiares)', 1,
       (SELECT MIN(SESIS_CODIGO) FROM dbo.SESIS_SISTEM WHERE SESIS_ACTIVO = 1), 'A'
WHERE NOT EXISTS (SELECT 1 FROM dbo.SEOPC_OPCION WHERE SEOPC_CODIGO = 'EMP');
GO

-- ---------------------------------------------------------------------
-- 5. Concesion del permiso OPL003 (EMP) al perfil ADM
-- ---------------------------------------------------------------------
INSERT INTO dbo.SEOXP_OPCPER (SEOXP_CODIGO, SEOXP_AMBITO, SEOXP_VIGENT, SEOXP_DESDE, SEOXP_HASTA, SEPER_CODIGO, SEOPC_CODIGO, SEUSU_CODIGO)
SELECT TOP (1) 'OPL003', 'Mantenimiento de empleados con TabPage', 1, SYSDATETIME(), NULL,
       up.SEPER_CODIGO, 'EMP', up.SEUSU_CODIGO
FROM dbo.SEUXP_USUPER up
WHERE up.SEPER_CODIGO = 'ADM'
  AND up.SEUXP_VIGENT = 1
  AND up.SEUXP_HASTA IS NULL
  AND NOT EXISTS (SELECT 1 FROM dbo.SEOXP_OPCPER WHERE SEOPC_CODIGO = 'EMP' AND SEPER_CODIGO = 'ADM')
  AND NOT EXISTS (SELECT 1 FROM dbo.SEOXP_OPCPER WHERE SEOXP_CODIGO = 'OPL003')
ORDER BY up.SEUXP_CODIGO;
GO

-- ---------------------------------------------------------------------
-- 6. Datos semilla biometricos para P00001..P00006 (sin sobrescribir cambios)
-- ---------------------------------------------------------------------
UPDATE p
SET PEPER_TIPSAN = COALESCE(p.PEPER_TIPSAN, v.s),
    PEPER_PESO   = COALESCE(p.PEPER_PESO, v.w),
    PEPER_ESTATU = COALESCE(p.PEPER_ESTATU, v.h)
FROM dbo.PEPER_PERSON p
JOIN (VALUES
    ('P00001', 'O+',  61.50, 1.65),
    ('P00002', 'A+',  74.20, 1.76),
    ('P00003', 'B+',  58.00, 1.63),
    ('P00004', 'O-',  78.50, 1.79),
    ('P00005', 'AB+', 60.40, 1.66),
    ('P00006', 'A-',  71.80, 1.74)
) AS v (c, s, w, h) ON v.c = p.PEPER_CODIGO;
GO

-- ---------------------------------------------------------------------
-- 7. Datos semilla academicos (PEACA_ACADEM) para P00001..P00006
-- ---------------------------------------------------------------------
INSERT INTO dbo.PEACA_ACADEM (PEPER_CODIGO, PEACA_NIVEL, PEACA_INSTIT, PEACA_TITULO)
SELECT v.c, v.n, v.i, v.t FROM (VALUES
    ('P00001', N'Tercer Nivel',  N'Universidad de las Fuerzas Armadas ESPE',          N'Ingeniera en Software'),
    ('P00001', N'Maestría',      N'Escuela Politécnica Nacional',                     N'Magíster en Gestión de Sistemas de Salud'),
    ('P00002', N'Tercer Nivel',  N'Universidad Central del Ecuador',                  N'Licenciado en Enfermería'),
    ('P00002', N'Especialidad',  N'Pontificia Universidad Católica del Ecuador',      N'Especialista en Cuidados Críticos'),
    ('P00003', N'Tercer Nivel',  N'Universidad Central del Ecuador',                  N'Médico Cirujano'),
    ('P00003', N'Especialidad',  N'Universidad San Francisco de Quito',               N'Especialista en Medicina de Emergencias'),
    ('P00004', N'Tercer Nivel',  N'Universidad Técnica del Norte',                    N'Licenciado en Enfermería'),
    ('P00005', N'Tercer Nivel',  N'Universidad de Cuenca',                            N'Médico General'),
    ('P00005', N'Maestría',      N'Universidad Andina Simón Bolívar',                 N'Magíster en Salud Pública'),
    ('P00006', N'Tecnólogo',     N'Instituto Superior Tecnológico Quito',             N'Tecnólogo en Laboratorio Clínico')
) AS v (c, n, i, t)
WHERE EXISTS (SELECT 1 FROM dbo.PEPER_PERSON p WHERE p.PEPER_CODIGO = v.c)
  AND NOT EXISTS (SELECT 1 FROM dbo.PEACA_ACADEM a WHERE a.PEPER_CODIGO = v.c AND a.PEACA_TITULO = v.t);
GO

-- ---------------------------------------------------------------------
-- 8. Datos semilla familiares (PEFAM_FAMILI) para P00001..P00006
-- ---------------------------------------------------------------------
INSERT INTO dbo.PEFAM_FAMILI (PEPER_CODIGO, PEFAM_PARENT, PEFAM_APELLI, PEFAM_NOMBRE, PEFAM_FECNAC)
SELECT v.c, v.p, v.a, v.n, v.f FROM (VALUES
    ('P00001', N'Madre',     N'Ejemplo Morales', N'Carmen',  CAST('1968-06-15' AS DATE)),
    ('P00001', N'Hermano/a', N'Ejemplo Morales', N'Carlos',  CAST('1998-03-22' AS DATE)),
    ('P00002', N'Cónyuge',   N'Cárdenas Vega',   N'Paola',   CAST('1993-11-18' AS DATE)),
    ('P00002', N'Hijo/a',    N'Mora Cárdenas',   N'Emilia',  CAST('2020-04-08' AS DATE)),
    ('P00003', N'Cónyuge',   N'Torres Mejía',    N'Andrés',  CAST('1986-08-10' AS DATE)),
    ('P00004', N'Padre',     N'Salazar Ortiz',   N'Jorge',   CAST('1965-01-27' AS DATE)),
    ('P00005', N'Madre',     N'Andrade Ríos',    N'Elena',   CAST('1962-09-05' AS DATE)),
    ('P00006', N'Cónyuge',   N'Núñez Castro',    N'Valeria', CAST('1994-12-12' AS DATE))
) AS v (c, p, a, n, f)
WHERE EXISTS (SELECT 1 FROM dbo.PEPER_PERSON x WHERE x.PEPER_CODIGO = v.c)
  AND NOT EXISTS (SELECT 1 FROM dbo.PEFAM_FAMILI t WHERE t.PEPER_CODIGO = v.c AND t.PEFAM_PARENT = v.p AND t.PEFAM_NOMBRE = v.n);
GO

-- Consulta de verificacion: empleados con sus datos academicos y familiares
SELECT p.PEPER_CODIGO, p.PEPER_APELLI, p.PEPER_NOMBRE,
       (SELECT COUNT(*) FROM dbo.PEACA_ACADEM a WHERE a.PEPER_CODIGO = p.PEPER_CODIGO) AS ACADEMICOS,
       (SELECT COUNT(*) FROM dbo.PEFAM_FAMILI f WHERE f.PEPER_CODIGO = p.PEPER_CODIGO) AS FAMILIARES
FROM dbo.PEPER_PERSON p
ORDER BY p.PEPER_CODIGO;
GO
