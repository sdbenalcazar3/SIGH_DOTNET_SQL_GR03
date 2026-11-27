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
    /// Controlador MVC de la vista protegida /cargos (Views/CargoVista/Cargos.cshtml).
    /// Carga los datos iniciales de PECAR_CARGO (ListBox) y PEDEP_DEPART (ComboBox de filtro).
    /// SesionFiltro exige la sesion y la opcion CAR antes de llegar a esta accion.
    /// </summary>
    public class CargoVistaController : Controller
    {
        private readonly SighContexto contexto;
        private readonly LoginServicio loginServicio;
        private readonly DepartamentoServicio departamentoServicio;
        private readonly CargoServicio cargoServicio;

        public CargoVistaController()
        {
            contexto = new SighContexto();
            loginServicio = new LoginServicio(new UsuarioRepositorio(contexto));
            departamentoServicio = new DepartamentoServicio(new DepartamentoRepositorio(contexto), new PersonaRepositorio(contexto));
            cargoServicio = new CargoServicio(new CargoRepositorio(contexto), new PersonaRepositorio(contexto));
        }

        [HttpGet]
        [Route("cargos")]
        [OutputCache(NoStore = true, Duration = 0, Location = OutputCacheLocation.None)]
        public ActionResult Cargos()
        {
            string codigoUsuario = Session[SesionFiltro.ATRIBUTO_USUARIO] as string;
            Usuario usuario = loginServicio.BuscarPorCodigo(codigoUsuario);
            if (usuario == null)
            {
                Session.Abandon();
                return Redirect("~/login?expirada");
            }

            var modelo = new CargosVista
            {
                Usuario = usuario,
                Persona = usuario.Persona,
                Departamentos = departamentoServicio.Listar()
                    .OrderBy(d => d.CodigoDepartamento, StringComparer.Ordinal).ToList(),
                Cargos = cargoServicio.Listar()
                    .OrderBy(c => c.CodigoCargo, StringComparer.Ordinal).ToList()
            };
            return View("Cargos", modelo);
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
