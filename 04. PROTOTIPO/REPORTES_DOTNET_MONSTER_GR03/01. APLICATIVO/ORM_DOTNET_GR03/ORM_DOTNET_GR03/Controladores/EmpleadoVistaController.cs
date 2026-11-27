using System;
using System.Collections.Generic;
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
    /// Controlador MVC de la vista protegida /empleados (Views/EmpleadoVista/Empleados.cshtml, modulo TabPage).
    /// Carga los catalogos que llenan los combos del formulario y de los filtros del modal Listar.
    /// SesionFiltro exige la sesion y la opcion EMP antes de llegar a esta accion.
    /// </summary>
    public class EmpleadoVistaController : Controller
    {
        public static readonly List<string> TIPOS_SANGRE = new List<string>
        {
            "O+", "O-", "A+", "A-", "B+", "B-", "AB+", "AB-"
        };

        public static readonly List<string> NIVELES_ACADEMICOS = new List<string>
        {
            "Bachiller", "Tecnólogo", "Tercer Nivel", "Especialidad", "Maestría", "Doctorado"
        };

        public static readonly List<string> PARENTESCOS = new List<string>
        {
            "Cónyuge", "Hijo/a", "Padre", "Madre", "Hermano/a", "Otro"
        };

        private readonly SighContexto contexto;
        private readonly LoginServicio loginServicio;
        private readonly DepartamentoServicio departamentoServicio;
        private readonly CargoServicio cargoServicio;
        private readonly Repositorio<Genero> generoRepositorio;
        private readonly Repositorio<EstadoCivil> estadoCivilRepositorio;

        public EmpleadoVistaController()
        {
            contexto = new SighContexto();
            loginServicio = new LoginServicio(new UsuarioRepositorio(contexto));
            departamentoServicio = new DepartamentoServicio(new DepartamentoRepositorio(contexto), new PersonaRepositorio(contexto));
            cargoServicio = new CargoServicio(new CargoRepositorio(contexto), new PersonaRepositorio(contexto));
            generoRepositorio = new Repositorio<Genero>(contexto);
            estadoCivilRepositorio = new Repositorio<EstadoCivil>(contexto);
        }

        [HttpGet]
        [Route("empleados")]
        [OutputCache(NoStore = true, Duration = 0, Location = OutputCacheLocation.None)]
        public ActionResult Empleados()
        {
            string codigoUsuario = Session[SesionFiltro.ATRIBUTO_USUARIO] as string;
            Usuario usuario = loginServicio.BuscarPorCodigo(codigoUsuario);
            if (usuario == null)
            {
                Session.Abandon();
                return Redirect("~/login?expirada");
            }

            var modelo = new EmpleadosVista
            {
                Usuario = usuario,
                Persona = usuario.Persona,
                Generos = generoRepositorio.ListarTodos()
                    .Where(g => g.Activo == true)
                    .OrderBy(g => g.CodigoGenero, StringComparer.Ordinal).ToList(),
                EstadosCiviles = estadoCivilRepositorio.ListarTodos()
                    .Where(e => e.Activo == true)
                    .OrderBy(e => e.CodigoEstadoCivil, StringComparer.Ordinal).ToList(),
                Departamentos = departamentoServicio.Listar()
                    .OrderBy(d => d.CodigoDepartamento, StringComparer.Ordinal).ToList(),
                Cargos = cargoServicio.Listar()
                    .OrderBy(c => c.CodigoCargo, StringComparer.Ordinal).ToList(),
                TiposSangre = TIPOS_SANGRE,
                NivelesAcademicos = NIVELES_ACADEMICOS,
                Parentescos = PARENTESCOS
            };
            return View("Empleados", modelo);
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
