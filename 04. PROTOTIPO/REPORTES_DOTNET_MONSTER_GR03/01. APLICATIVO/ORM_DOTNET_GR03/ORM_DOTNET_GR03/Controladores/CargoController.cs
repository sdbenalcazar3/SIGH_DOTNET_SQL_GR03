using System.Collections.Generic;
using System.Linq;
using System.Web.Mvc;
using ORM_DOTNET_GR03.Dto;
using ORM_DOTNET_GR03.Modelo;
using ORM_DOTNET_GR03.Repositorio;
using ORM_DOTNET_GR03.Servicio;
using ORM_DOTNET_GR03.Utils;

namespace ORM_DOTNET_GR03.Controladores
{
    /// <summary>
    /// Mantenimiento de cargos (PECAR_CARGO). Las rutas estan protegidas por SesionFiltro:
    /// sin sesion responden 401 y sin la opcion CAR responden 403.
    /// GET    /api/cargos                       listar
    /// GET    /api/cargos/resumen               listar con filtros (q, activo, departamento)
    /// GET    /api/cargos/siguiente-codigo      siguiente codigo Cxx disponible
    /// GET    /api/cargos/{codigo}              buscar
    /// GET    /api/cargos/{codigo}/personal     personal asignado
    /// POST   /api/cargos                       registrar
    /// PUT    /api/cargos/{codigo}              actualizar
    /// PATCH  /api/cargos/estado-lote           activar o inactivar varios cargos
    /// DELETE /api/cargos/{codigo}              eliminar
    /// </summary>
    [RoutePrefix("api/cargos")]
    public class CargoController : CrudController<Cargo>
    {
        private readonly CargoServicio servicio;

        public CargoController()
            : base(contexto => new CargoServicio(new CargoRepositorio(contexto), new PersonaRepositorio(contexto)))
        {
            servicio = (CargoServicio)Servicio;
        }

        [HttpGet]
        [Route("")]
        public ActionResult Listar()
        {
            return ListarTodos();
        }

        [HttpGet]
        [Route("resumen")]
        public ActionResult Resumen(string q, bool? activo, string departamento)
        {
            return RespuestaJson.Ok(servicio.ListarResumen(q, activo, departamento));
        }

        [HttpGet]
        [Route("siguiente-codigo")]
        public ActionResult SiguienteCodigo()
        {
            return RespuestaJson.Ok(new { codigo = servicio.GenerarSiguienteCodigo() });
        }

        [HttpGet]
        [Route("{codigo}")]
        public ActionResult Buscar(string codigo)
        {
            return BuscarUno(codigo.ToUpperInvariant());
        }

        [HttpGet]
        [Route("{codigo}/personal")]
        public ActionResult Personal(string codigo)
        {
            return RespuestaJson.Ok(servicio.Personal(codigo));
        }

        /// <summary>Registro nuevo: responde 409 si el codigo o el nombre ya existen.</summary>
        [HttpPost]
        [Route("")]
        public ActionResult Guardar(Cargo cargo)
        {
            ValidarModelo();
            return RespuestaJson.Ok(servicio.Registrar(cargo));
        }

        /// <summary>Edicion: el codigo de la ruta manda sobre el del cuerpo.</summary>
        [HttpPut]
        [Route("{codigo}")]
        public ActionResult Actualizar(string codigo, Cargo cargo)
        {
            ValidarModelo();
            return RespuestaJson.Ok(servicio.Actualizar(codigo, cargo));
        }

        /// <summary>Cambio de estado atomico: si falta algun codigo responde 404 sin modificar ningun cargo.</summary>
        [HttpPatch]
        [Route("estado-lote")]
        public ActionResult CambiarEstadoEnLote(CambioEstadoLoteRequest solicitud)
        {
            var campos = new List<string>();
            if (solicitud == null || solicitud.Codigos == null || solicitud.Codigos.Count == 0
                || solicitud.Codigos.Any(c => string.IsNullOrWhiteSpace(c) || c.Length > 3))
            {
                campos.Add("codigos");
            }
            if (solicitud == null || !solicitud.Activo.HasValue)
            {
                campos.Add("activo");
            }
            if (campos.Count > 0)
            {
                throw new ExcepcionEstado(400, "Revise los campos obligatorios y sus longitudes.",
                    campos.OrderBy(c => c).ToList());
            }
            return RespuestaJson.Ok(servicio.CambiarEstadoEnLote(solicitud.Codigos, solicitud.Activo.Value));
        }

        [HttpDelete]
        [Route("{codigo}")]
        public ActionResult Eliminar(string codigo)
        {
            return EliminarUno(codigo.ToUpperInvariant());
        }
    }
}
