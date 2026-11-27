using System;
using System.Linq;
using System.Web.Mvc;
using System.Web.UI;
using ORM_DOTNET_GR03.Dto;
using ORM_DOTNET_GR03.Modelo;
using ORM_DOTNET_GR03.Repositorio;
using ORM_DOTNET_GR03.Seguridad;
using ORM_DOTNET_GR03.Servicio;

namespace ORM_DOTNET_GR03.Controladores
{
    /// <summary>
    /// Controlador MVC de la vista protegida /reportes (Views/ReporteVista/Reportes.cshtml).
    /// Carga los catalogos de departamentos y cargos que usan los filtros de los reportes.
    /// SesionFiltro exige la sesion y la opcion REP antes de llegar a esta accion.
    /// </summary>
    public class ReporteVistaController : Controller
    {
        private readonly SighContexto contexto;
        private readonly LoginServicio loginServicio;
        private readonly DepartamentoServicio departamentoServicio;
        private readonly CargoServicio cargoServicio;

        public ReporteVistaController()
        {
            contexto = new SighContexto();
            loginServicio = new LoginServicio(new UsuarioRepositorio(contexto));
            departamentoServicio = new DepartamentoServicio(new DepartamentoRepositorio(contexto), new PersonaRepositorio(contexto));
            cargoServicio = new CargoServicio(new CargoRepositorio(contexto), new PersonaRepositorio(contexto));
        }

        [HttpGet]
        [Route("reportes")]
        [OutputCache(NoStore = true, Duration = 0, Location = OutputCacheLocation.None)]
        public ActionResult Reportes()
        {
            string codigoUsuario = Session[SesionFiltro.ATRIBUTO_USUARIO] as string;
            Usuario usuario = loginServicio.BuscarPorCodigo(codigoUsuario);
            if (usuario == null)
            {
                Session.Abandon();
                return Redirect("~/login?expirada");
            }

            var modelo = new ReportesVista
            {
                Usuario = usuario,
                Persona = usuario.Persona,
                Departamentos = departamentoServicio.Listar()
                    .OrderBy(d => d.CodigoDepartamento, StringComparer.Ordinal).ToList(),
                Cargos = cargoServicio.Listar()
                    .OrderBy(c => c.CodigoCargo, StringComparer.Ordinal).ToList()
            };
            return View("Reportes", modelo);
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
