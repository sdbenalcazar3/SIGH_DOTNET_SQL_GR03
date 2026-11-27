using System;
using System.Data.Entity;
using System.Linq;
using ORM_DOTNET_GR03.Modelo;
using ORM_DOTNET_GR03.Repositorio;
using ORM_DOTNET_GR03.Servicio;
using ORM_DOTNET_GR03.Utils;

namespace ORM_DOTNET_GR03.Config
{
    /// <summary>
    /// Prepara la base SIGH_GR3 para el login al iniciar la aplicacion (Application_Start).
    /// Todas las operaciones son idempotentes: si el dato ya existe no se vuelve a crear.
    /// 1. Crea la tabla SETOK_RECUPE para los enlaces de recuperacion de clave.
    /// 2. Asigna la clave inicial (SHA-256) a los usuarios cuyo hash no es valido.
    /// 3. Registra la opcion DEP (mantenimiento de departamentos) y la concede al perfil
    ///    de la primera asignacion vigente, si ningun perfil la tiene.
    /// 4. Hace lo mismo con la opcion CAR (mantenimiento de cargos con ListBox).
    /// </summary>
    public static class DatosInicialesConfig
    {
        private const string ORIGEN = "DatosInicialesConfig";

        public static void Ejecutar()
        {
            if (!Configuracion.Booleano("login:DatosIniciales", "LOGIN_DATOS_INICIALES", true))
            {
                return;
            }
            try
            {
                using (var contexto = new SighContexto())
                {
                    CrearTablaTokens(contexto);
                    using (DbContextTransaction transaccion = contexto.Database.BeginTransaction())
                    {
                        AsignarClavesIniciales(contexto);
                        transaccion.Commit();
                    }
                    using (DbContextTransaction transaccion = contexto.Database.BeginTransaction())
                    {
                        RegistrarOpcionDepartamentos(contexto);
                        transaccion.Commit();
                    }
                    using (DbContextTransaction transaccion = contexto.Database.BeginTransaction())
                    {
                        RegistrarOpcionCargos(contexto);
                        transaccion.Commit();
                    }
                }
            }
            catch (Exception ex)
            {
                // Si SQL Server no esta disponible la aplicacion arranca igual y el error se informa en Salida.
                Registro.Advertencia(ORIGEN, "No se pudieron preparar los datos iniciales: " + ex.GetBaseException().Message);
            }
        }

        private static void CrearTablaTokens(SighContexto contexto)
        {
            string columnas = string.Format(
                "SETOK_CODIGO BIGINT IDENTITY(1,1) NOT NULL, "
                + "SETOK_TOKEN VARCHAR(64) NOT NULL, "
                + "SETOK_FECCRE DATETIME2 NOT NULL, "
                + "SETOK_EXPIRA DATETIME2 NOT NULL, "
                + "SETOK_USADO BIT NOT NULL CONSTRAINT DF_SETOK_USADO DEFAULT 0, "
                + "SEUSU_CODIGO {0} NOT NULL, "
                + "CONSTRAINT PK_SETOK PRIMARY KEY CLUSTERED (SETOK_CODIGO), "
                + "CONSTRAINT AK_SETOK_TOKEN UNIQUE NONCLUSTERED (SETOK_TOKEN)", TipoCodigoUsuario(contexto));
            const string siNoExiste = "IF OBJECT_ID(N'dbo.SETOK_RECUPE', N'U') IS NULL ";
            try
            {
                contexto.Database.ExecuteSqlCommand(siNoExiste + "CREATE TABLE dbo.SETOK_RECUPE (" + columnas
                    + ", CONSTRAINT FK_SETOK_SEUSU FOREIGN KEY (SEUSU_CODIGO) REFERENCES dbo.SEUSU_USUARI (SEUSU_CODIGO))");
            }
            catch (Exception ex)
            {
                // Si la clave foranea no se puede crear, la tabla se crea sin ella para no detener el arranque.
                Registro.Advertencia(ORIGEN, "SETOK_RECUPE se crea sin clave foranea: " + ex.Message);
                contexto.Database.ExecuteSqlCommand(siNoExiste + "CREATE TABLE dbo.SETOK_RECUPE (" + columnas + ")");
            }
            contexto.Database.ExecuteSqlCommand(
                "IF NOT EXISTS (SELECT 1 FROM sys.indexes WHERE name = 'IX_SETOK_SEUSU' AND object_id = OBJECT_ID(N'dbo.SETOK_RECUPE')) "
                + "CREATE NONCLUSTERED INDEX IX_SETOK_SEUSU ON dbo.SETOK_RECUPE (SEUSU_CODIGO)");
        }

        /// <summary>
        /// La clave foranea exige el mismo tipo que SEUSU_CODIGO, por eso se consulta en INFORMATION_SCHEMA
        /// en lugar de suponerlo (en el DDL oficial es CHAR(6)).
        /// </summary>
        private static string TipoCodigoUsuario(SighContexto contexto)
        {
            string tipo = contexto.Database.SqlQuery<string>(
                "SELECT UPPER(DATA_TYPE) + CASE WHEN CHARACTER_MAXIMUM_LENGTH IS NULL THEN '' "
                + "ELSE '(' + CAST(CHARACTER_MAXIMUM_LENGTH AS VARCHAR(10)) + ')' END "
                + "FROM INFORMATION_SCHEMA.COLUMNS WHERE TABLE_NAME = 'SEUSU_USUARI' AND COLUMN_NAME = 'SEUSU_CODIGO'")
                .FirstOrDefault();
            return string.IsNullOrEmpty(tipo) ? "CHAR(6)" : tipo;
        }

        private static void AsignarClavesIniciales(SighContexto contexto)
        {
            string hashInicial = SeguridadUtil.Sha256(Configuracion.Texto("login:ClaveInicial", "LOGIN_CLAVE_INICIAL", "Sigh2026"));
            foreach (Usuario usuario in contexto.Usuarios.ToList())
            {
                if (!SeguridadUtil.EsSha256(usuario.HashClave))
                {
                    usuario.HashClave = hashInicial;
                    usuario.IntentosFallidos = 0;
                    usuario.BloqueoHasta = null;
                    usuario.FechaModificacion = DateTime.Now;
                    Registro.Info(ORIGEN, "Clave inicial asignada al usuario " + usuario.NombreUsuario);
                }
            }
            contexto.SaveChanges();
        }

        private static void RegistrarOpcionDepartamentos(SighContexto contexto)
        {
            RegistrarOpcion(contexto, LoginServicio.OPCION_DEPARTAMENTOS, "Departamentos",
                "Consulta, registro, edicion y eliminacion de departamentos",
                "Mantenimiento de departamentos desde el login");
        }

        private static void RegistrarOpcionCargos(SighContexto contexto)
        {
            RegistrarOpcion(contexto, LoginServicio.OPCION_CARGOS, "Cargos",
                "Consulta con ListBox, filtros y mantenimiento de cargos",
                "Mantenimiento de cargos con ListBox");
        }

        /// <summary>
        /// Registra la opcion si no existe y, si ningun perfil la tiene, la concede al perfil
        /// de la primera asignacion vigente.
        /// </summary>
        private static void RegistrarOpcion(SighContexto contexto, string codigoOpcion, string nombre,
                                            string descripcion, string ambito)
        {
            Estado activo = contexto.Estados.Find(LoginServicio.ESTADO_ACTIVO);
            Sistema sistema = contexto.Sistemas.Where(s => s.Activo == true).OrderBy(s => s.CodigoSistema).FirstOrDefault();
            if (activo == null || sistema == null)
            {
                Registro.Advertencia(ORIGEN, "No existe el estado A o un sistema activo; no se registra la opcion " + codigoOpcion);
                return;
            }
            Opcion opcion = contexto.Opciones.Find(codigoOpcion);
            if (opcion == null)
            {
                opcion = new Opcion
                {
                    CodigoOpcion = codigoOpcion,
                    Nombre = nombre,
                    Modulo = "Personal",
                    Operacion = "Mantenimiento",
                    Descripcion = descripcion,
                    Activo = true,
                    CodigoSistema = sistema.CodigoSistema,
                    CodigoEstado = activo.CodigoEstado
                };
                contexto.Opciones.Add(opcion);
                contexto.SaveChanges();
            }
            bool yaConcedida = contexto.OpcPers.Any(p => p.CodigoOpcion == codigoOpcion);
            if (yaConcedida)
            {
                return;
            }
            UsuPer asignacion = contexto.UsuPers
                .Where(a => a.Vigente == true && a.Hasta == null)
                .OrderBy(a => a.CodigoAsignacion)
                .FirstOrDefault();
            if (asignacion == null)
            {
                Registro.Advertencia(ORIGEN, "No hay asignaciones usuario-perfil vigentes; la opcion " + codigoOpcion + " queda sin conceder");
                return;
            }
            contexto.OpcPers.Add(new OpcPer
            {
                CodigoPermiso = SiguienteCodigoPermiso(contexto),
                Ambito = ambito,
                Vigente = true,
                Desde = DateTime.Now,
                CodigoPerfil = asignacion.CodigoPerfil,
                CodigoOpcion = opcion.CodigoOpcion,
                CodigoConcedidoPor = asignacion.CodigoUsuario
            });
            contexto.SaveChanges();
            Registro.Info(ORIGEN, "Opcion " + codigoOpcion + " concedida al perfil " + asignacion.CodigoPerfil);
        }

        private static string SiguienteCodigoPermiso(SighContexto contexto)
        {
            int numero = 1;
            string codigo;
            do
            {
                codigo = "OPL" + (numero++).ToString("000");
            }
            while (contexto.OpcPers.Find(codigo) != null);
            return codigo;
        }
    }
}
