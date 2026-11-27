using System;
using System.Web.Mvc;
using ORM_DOTNET_GR03.Repositorio;
using ORM_DOTNET_GR03.Servicio;
using ORM_DOTNET_GR03.Utils;

namespace ORM_DOTNET_GR03.Seguridad
{
    /// <summary>
    /// Controla el acceso a las rutas privadas (equivale a SesionInterceptor de Spring MVC):
    /// - Sin sesion: /inicio redirige a /login y la API (/api/...) responde 401.
    /// - /api/departamentos requiere la opcion DEP en alguno de los perfiles vigentes (403).
    /// - /cargos requiere la opcion CAR (si falta redirige a /inicio?sinPermiso) y /api/cargos/... responde 403.
    /// - /empleados requiere la opcion EMP (si falta redirige a /inicio?sinPermiso) y /api/empleados/... responde 403.
    /// - /reportes requiere la opcion REP (si falta redirige a /inicio?sinPermiso) y /api/reportes/... responde 403.
    /// Se registra como filtro global en FilterConfig y se ejecuta antes que el controlador.
    /// </summary>
    public class SesionFiltro : IAuthorizationFilter
    {
        public const string ATRIBUTO_USUARIO = "codigoUsuario";

        public void OnAuthorization(AuthorizationContext filterContext)
        {
            string ruta = Ruta(filterContext);
            bool esApi = ruta.StartsWith("/api/", StringComparison.OrdinalIgnoreCase);
            bool protegida = esApi || EsRuta(ruta, "/inicio") || EsRuta(ruta, "/cargos")
                || EsRuta(ruta, "/empleados") || EsRuta(ruta, "/reportes");
            if (!protegida)
            {
                return;
            }

            var sesion = filterContext.HttpContext.Session;
            string codigoUsuario = sesion == null ? null : sesion[ATRIBUTO_USUARIO] as string;
            if (codigoUsuario == null)
            {
                filterContext.Result = esApi
                    ? (ActionResult)RespuestaJson.Mensaje(401, "Debe iniciar sesion.")
                    : new RedirectResult("~/login?expirada");
                return;
            }

            bool pideDepartamentos = ruta.StartsWith("/api/departamentos", StringComparison.OrdinalIgnoreCase);
            bool pideCargosApi = EsRuta(ruta, "/api/cargos");
            bool pideCargosVista = EsRuta(ruta, "/cargos");
            bool pideEmpleadosApi = EsRuta(ruta, "/api/empleados");
            bool pideEmpleadosVista = EsRuta(ruta, "/empleados");
            bool pideReportesApi = EsRuta(ruta, "/api/reportes");
            bool pideReportesVista = EsRuta(ruta, "/reportes");
            if (!pideDepartamentos && !pideCargosApi && !pideCargosVista && !pideEmpleadosApi && !pideEmpleadosVista
                && !pideReportesApi && !pideReportesVista)
            {
                return;
            }

            using (var contexto = new SighContexto())
            {
                var loginServicio = new LoginServicio(new UsuarioRepositorio(contexto));
                if (pideDepartamentos
                    && !loginServicio.TieneOpcion(codigoUsuario, LoginServicio.OPCION_DEPARTAMENTOS))
                {
                    filterContext.Result = RespuestaJson.Mensaje(403,
                        "Su perfil no tiene asignada la opcion de departamentos.");
                }
                else if (pideCargosApi && !loginServicio.TieneOpcion(codigoUsuario, LoginServicio.OPCION_CARGOS))
                {
                    filterContext.Result = RespuestaJson.Mensaje(403,
                        "Su perfil no tiene asignada la opcion de cargos.");
                }
                else if (pideCargosVista && !loginServicio.TieneOpcion(codigoUsuario, LoginServicio.OPCION_CARGOS))
                {
                    filterContext.Result = new RedirectResult("~/inicio?sinPermiso");
                }
                else if (pideEmpleadosApi && !loginServicio.TieneOpcion(codigoUsuario, LoginServicio.OPCION_EMPLEADOS))
                {
                    filterContext.Result = RespuestaJson.Mensaje(403,
                        "Su perfil no tiene asignada la opcion de empleados.");
                }
                else if (pideEmpleadosVista && !loginServicio.TieneOpcion(codigoUsuario, LoginServicio.OPCION_EMPLEADOS))
                {
                    filterContext.Result = new RedirectResult("~/inicio?sinPermiso");
                }
                else if (pideReportesApi && !loginServicio.TieneOpcion(codigoUsuario, LoginServicio.OPCION_REPORTES))
                {
                    filterContext.Result = RespuestaJson.Mensaje(403,
                        "Su perfil no tiene asignada la opcion de reportes.");
                }
                else if (pideReportesVista && !loginServicio.TieneOpcion(codigoUsuario, LoginServicio.OPCION_REPORTES))
                {
                    filterContext.Result = new RedirectResult("~/inicio?sinPermiso");
                }
            }
        }

        /// <summary>Coincide con la ruta exacta o con una subruta (evita confundir /cargos con /cargosX).</summary>
        private static bool EsRuta(string ruta, string baseRuta)
        {
            return ruta.Equals(baseRuta, StringComparison.OrdinalIgnoreCase)
                || ruta.StartsWith(baseRuta + "/", StringComparison.OrdinalIgnoreCase);
        }

        /// <summary>Ruta relativa a la aplicacion, por ejemplo "/api/departamentos/D01".</summary>
        public static string Ruta(ControllerContext contexto)
        {
            string ruta = contexto.HttpContext.Request.AppRelativeCurrentExecutionFilePath ?? "~/";
            return "/" + ruta.TrimStart('~', '/');
        }
    }
}
