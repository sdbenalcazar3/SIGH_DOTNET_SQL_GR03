-- =====================================================================
-- REPORTES_DOTNET_MONSTER_GR03 - Registro de opcion REP y permiso OPL004 (SQL Server)
-- Ejecutar despues de 01_sigh_gr3.sql (y opcionalmente 02_datos_crud.sql,
-- 04_listbox_cargos.sql y 05_tabpage_empleados.sql).
-- 100 % idempotente: se puede ejecutar varias veces sin duplicar datos.
-- =====================================================================
USE SIGH_GR3;
GO

-- ---------------------------------------------------------------------
-- 1. Registro de la opcion REP (Reportes) en SEOPC_OPCION
-- ---------------------------------------------------------------------
INSERT INTO dbo.SEOPC_OPCION (SEOPC_CODIGO, SEOPC_NOMBRE, SEOPC_MODULO, SEOPC_OPERAC, SEOPC_DESCRI, SEOPC_ACTIVO, SESIS_CODIGO, SEEST_CODIGO)
SELECT 'REP', 'Reportes', 'Personal', 'Reportes',
       'Generacion de reportes en PDF y Excel para departamentos, cargos y personal', 1,
       (SELECT MIN(SESIS_CODIGO) FROM dbo.SESIS_SISTEM WHERE SESIS_ACTIVO = 1), 'A'
WHERE NOT EXISTS (SELECT 1 FROM dbo.SEOPC_OPCION WHERE SEOPC_CODIGO = 'REP');
GO

-- ---------------------------------------------------------------------
-- 2. Concesion del permiso OPL004 (REP) al perfil ADM en SEOXP_OPCPER
-- ---------------------------------------------------------------------
INSERT INTO dbo.SEOXP_OPCPER (SEOXP_CODIGO, SEOXP_AMBITO, SEOXP_VIGENT, SEOXP_DESDE, SEOXP_HASTA, SEPER_CODIGO, SEOPC_CODIGO, SEUSU_CODIGO)
SELECT TOP (1) 'OPL004', 'Generacion de reportes en PDF y Excel (departamentos, cargos y personal)', 1, SYSDATETIME(), NULL,
       up.SEPER_CODIGO, 'REP', up.SEUSU_CODIGO
FROM dbo.SEUXP_USUPER up
WHERE up.SEPER_CODIGO = 'ADM'
  AND up.SEUXP_VIGENT = 1
  AND up.SEUXP_HASTA IS NULL
  AND NOT EXISTS (SELECT 1 FROM dbo.SEOXP_OPCPER WHERE SEOPC_CODIGO = 'REP' AND SEPER_CODIGO = 'ADM')
  AND NOT EXISTS (SELECT 1 FROM dbo.SEOXP_OPCPER WHERE SEOXP_CODIGO = 'OPL004')
ORDER BY up.SEUXP_CODIGO;
GO

-- ---------------------------------------------------------------------
-- 3. Consulta de verificacion
-- ---------------------------------------------------------------------
SELECT o.SEOPC_CODIGO, o.SEOPC_NOMBRE, x.SEOXP_CODIGO, x.SEPER_CODIGO, x.SEUSU_CODIGO
FROM dbo.SEOPC_OPCION o
LEFT JOIN dbo.SEOXP_OPCPER x ON x.SEOPC_CODIGO = o.SEOPC_CODIGO
WHERE o.SEOPC_CODIGO = 'REP';
GO
