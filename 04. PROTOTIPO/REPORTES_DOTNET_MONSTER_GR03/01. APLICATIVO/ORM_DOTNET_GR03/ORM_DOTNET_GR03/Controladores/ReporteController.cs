using System;
using System.Web;
using System.Web.Hosting;
using System.Web.Mvc;
using ORM_DOTNET_GR03.Dto.Reporte;
using ORM_DOTNET_GR03.Modelo;
using ORM_DOTNET_GR03.Repositorio;
using ORM_DOTNET_GR03.Seguridad;
using ORM_DOTNET_GR03.Servicio;
using ORM_DOTNET_GR03.Utils;

namespace ORM_DOTNET_GR03.Controladores
{
    /// <summary>
    /// API de reportes. SesionFiltro valida la sesion (401) y la opcion REP (403) antes de cada accion.
    ///   GET /api/reportes/resumen        KPIs en JSON
    ///   GET /api/reportes/departamentos  PDF (en linea o adjunto) o XLSX (adjunto)
    ///   GET /api/reportes/cargos         PDF o XLSX
    ///   GET /api/reportes/personal       PDF o XLSX
    /// </summary>
    [RoutePrefix("api/reportes")]
    public class ReporteController : Controller
    {
        private readonly SighContexto contexto;
        private readonly LoginServicio loginServicio;
        private readonly ReporteServicio servicio;

        public ReporteController()
        {
            contexto = new SighContexto();
            loginServicio = new LoginServicio(new UsuarioRepositorio(contexto));
            var departamentoServicio = new DepartamentoServicio(new DepartamentoRepositorio(contexto),
                new PersonaRepositorio(contexto));
            var cargoServicio = new CargoServicio(new CargoRepositorio(contexto), new PersonaRepositorio(contexto));
            var personaServicio = new PersonaServicio(
                new PersonaRepositorio(contexto),
                new DepartamentoRepositorio(contexto),
                new CargoRepositorio(contexto),
                new Repositorio<Genero>(contexto),
                new Repositorio<EstadoCivil>(contexto),
                new DatoAcademicoRepositorio(contexto),
                new DatoFamiliarRepositorio(contexto),
                HostingEnvironment.MapPath("~/Content/uploads/empleados"));
            servicio = new ReporteServicio(departamentoServicio, cargoServicio, personaServicio,
                HostingEnvironment.MapPath("~/Plantillas"), HostingEnvironment.MapPath("~/Content/img/monster-logo.png"));
        }

        [HttpGet]
        [Route("resumen")]
        public ActionResult Resumen()
        {
            return RespuestaJson.Ok(servicio.ObtenerResumen());
        }

        [HttpGet]
        [Route("departamentos")]
        public ActionResult Departamentos(string formato, string q, bool? activo, bool descarga = false)
        {
            FormatoReporte tipo = servicio.ResolverFormato(formato);
            return Responder(servicio.GenerarReporteDepartamentos(q, activo, tipo, UsuarioGenera()), descarga);
        }

        [HttpGet]
        [Route("cargos")]
        public ActionResult Cargos(string formato, string q, bool? activo, string departamento, bool descarga = false)
        {
            FormatoReporte tipo = servicio.ResolverFormato(formato);
            return Responder(servicio.GenerarReporteCargos(q, activo, departamento, tipo, UsuarioGenera()), descarga);
        }

        [HttpGet]
        [Route("personal")]
        public ActionResult Personal(string formato, string q, bool? activo, string departamento, string cargo,
            bool descarga = false)
        {
            FormatoReporte tipo = servicio.ResolverFormato(formato);
            return Responder(servicio.GenerarReportePersonal(q, activo, departamento, cargo, tipo, UsuarioGenera()),
                descarga);
        }

        /// <summary>PDF en linea solo cuando no se pide descarga; XLSX siempre como adjunto.</summary>
        private ActionResult Responder(ReporteServicio.ResultadoReporte resultado, bool descarga)
        {
            bool adjunto = descarga || resultado.Formato != FormatoReporte.Pdf;
            var cabecera = new System.Net.Mime.ContentDisposition
            {
                FileName = resultado.NombreArchivo,
                Inline = !adjunto
            };
            Response.AppendHeader("Content-Disposition", cabecera.ToString());
            Response.AppendHeader("X-Content-Type-Options", "nosniff");
            Response.Cache.SetCacheability(HttpCacheability.NoCache);
            Response.Cache.SetNoStore();
            Response.Cache.SetRevalidation(HttpCacheRevalidation.AllCaches);
            return File(resultado.Contenido, resultado.Formato.TipoMime());
        }

        /// <summary>"usuario - Nombres Apellidos" del usuario autenticado en la sesion.</summary>
        private string UsuarioGenera()
        {
            string codigo = Session == null ? null : Session[SesionFiltro.ATRIBUTO_USUARIO] as string;
            if (codigo == null)
            {
                return "sistema";
            }
            Usuario usuario = loginServicio.BuscarPorCodigo(codigo);
            if (usuario == null)
            {
                return "sistema";
            }
            Persona persona = usuario.Persona;
            string nombre = persona == null ? "" : ((persona.Nombres ?? "") + " " + (persona.Apellidos ?? "")).Trim();
            return nombre.Length == 0 ? usuario.NombreUsuario : usuario.NombreUsuario + " - " + nombre;
        }

        protected override void Dispose(bool disposing)
        {
            if (disposing)
            {
                contexto.Dispose();
            }
            base.Dispose(disposing);
        }
    }
}
