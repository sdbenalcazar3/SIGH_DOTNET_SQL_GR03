using System.Collections.Generic;
using System.ComponentModel.DataAnnotations;
using System.IO;
using System.Linq;
using System.Text;
using System.Web;
using System.Web.Hosting;
using System.Web.Mvc;
using Newtonsoft.Json;
using ORM_DOTNET_GR03.Dto;
using ORM_DOTNET_GR03.Modelo;
using ORM_DOTNET_GR03.Repositorio;
using ORM_DOTNET_GR03.Servicio;
using ORM_DOTNET_GR03.Utils;

namespace ORM_DOTNET_GR03.Controladores
{
    /// <summary>
    /// API de empleados (PEPER_PERSON). Requiere sesion y la opcion EMP (SesionFiltro). Conserva el listado
    /// y el CRUD generico y agrega los endpoints del TabPage: resumen filtrable, correlativo, ficha
    /// maestro-detalle, foto y registros academicos/familiares.
    /// GET    /api/empleados                              listar (consulta simple)
    /// GET    /api/empleados/resumen                      listado filtrable (q, departamento, cargo, activo)
    /// GET    /api/empleados/siguiente-codigo             siguiente correlativo Pnnnnn
    /// GET    /api/empleados/{codigo}                     buscar
    /// GET    /api/empleados/{codigo}/detalle             ficha completa
    /// POST   /api/empleados/ficha                        registrar ficha
    /// PUT    /api/empleados/{codigo}/ficha               actualizar ficha
    /// POST   /api/empleados/{codigo}/foto                subir foto (campo "archivo")
    /// DELETE /api/empleados/{codigo}/foto                quitar foto
    /// DELETE /api/empleados/{codigo}                     eliminar
    /// POST   /api/empleados/{codigo}/academicos          agregar registro academico
    /// DELETE /api/empleados/{codigo}/academicos/{id}     quitar registro academico
    /// POST   /api/empleados/{codigo}/familiares          agregar registro familiar
    /// DELETE /api/empleados/{codigo}/familiares/{id}     quitar registro familiar
    /// </summary>
    [RoutePrefix("api/empleados")]
    public class PersonaController : CrudController<Persona>
    {
        private readonly PersonaServicio servicio;

        public PersonaController() : base(contexto => new PersonaServicio(
            new PersonaRepositorio(contexto),
            new DepartamentoRepositorio(contexto),
            new CargoRepositorio(contexto),
            new Repositorio<Genero>(contexto),
            new Repositorio<EstadoCivil>(contexto),
            new DatoAcademicoRepositorio(contexto),
            new DatoFamiliarRepositorio(contexto),
            HostingEnvironment.MapPath("~/Content/uploads/empleados")))
        {
            servicio = (PersonaServicio)Servicio;
        }

        [HttpGet]
        [Route("")]
        public ActionResult Listar()
        {
            var personas = servicio.ListarConDepartamento().Select(p => new
            {
                p.CodigoPersona,
                p.Nombres,
                p.Apellidos,
                p.Funcion,
                p.Correo,
                p.Activo,
                Departamento = p.Departamento == null ? null : new { p.Departamento.CodigoDepartamento, p.Departamento.Nombre },
                Cargo = p.Cargo == null ? null : p.Cargo.Nombre
            }).ToList();
            return RespuestaJson.Ok(personas);
        }

        [HttpGet]
        [Route("resumen")]
        public ActionResult Resumen(string q, string departamento, string cargo, bool? activo)
        {
            return RespuestaJson.Ok(servicio.ListarResumen(q, departamento, cargo, activo));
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
        [Route("{codigo}/detalle")]
        public ActionResult Detalle(string codigo)
        {
            return RespuestaJson.Ok(servicio.ObtenerDetalle(codigo));
        }

        [HttpPost]
        [Route("ficha")]
        public ActionResult RegistrarFicha()
        {
            var solicitud = LeerJson<EmpleadoGuardarRequest>();
            ValidarSolicitud(solicitud);
            return RespuestaJson.Ok(servicio.RegistrarFicha(solicitud));
        }

        /// <summary>El codigo de la ruta prevalece sobre el del cuerpo.</summary>
        [HttpPut]
        [Route("{codigo}/ficha")]
        public ActionResult ActualizarFicha(string codigo)
        {
            var solicitud = LeerJson<EmpleadoGuardarRequest>();
            ValidarSolicitud(solicitud);
            return RespuestaJson.Ok(servicio.ActualizarFicha(codigo, solicitud));
        }

        [HttpDelete]
        [Route("{codigo}")]
        public ActionResult Eliminar(string codigo)
        {
            return EliminarUno(codigo);
        }

        [HttpPost]
        [Route("{codigo}/foto")]
        public ActionResult SubirFoto(string codigo)
        {
            HttpPostedFileBase archivo = Request.Files["archivo"];
            if (archivo == null || archivo.ContentLength == 0)
            {
                throw new ExcepcionEstado(400, "Seleccione una imagen.");
            }
            if (archivo.ContentLength > PersonaServicio.TAMANO_MAXIMO_FOTO)
            {
                throw new ExcepcionEstado(413, PersonaServicio.MENSAJE_FOTO_GRANDE);
            }
            byte[] contenido;
            using (var memoria = new MemoryStream())
            {
                archivo.InputStream.CopyTo(memoria);
                contenido = memoria.ToArray();
            }
            string url = servicio.GuardarFoto(codigo, archivo.FileName, archivo.ContentType, contenido);
            return RespuestaJson.Ok(new { foto = url });
        }

        [HttpDelete]
        [Route("{codigo}/foto")]
        public ActionResult QuitarFoto(string codigo)
        {
            servicio.EliminarFoto(codigo);
            return RespuestaJson.SinContenido();
        }

        [HttpPost]
        [Route("{codigo}/academicos")]
        public ActionResult AgregarAcademico(string codigo)
        {
            var dto = LeerJson<DatoAcademicoDto>();
            ValidarObjeto(dto);
            return RespuestaJson.Ok(servicio.AgregarAcademico(codigo, dto));
        }

        [HttpDelete]
        [Route("{codigo}/academicos/{id:long}")]
        public ActionResult QuitarAcademico(string codigo, long id)
        {
            servicio.EliminarAcademico(codigo, id);
            return RespuestaJson.SinContenido();
        }

        [HttpPost]
        [Route("{codigo}/familiares")]
        public ActionResult AgregarFamiliar(string codigo)
        {
            var dto = LeerJson<DatoFamiliarDto>();
            ValidarObjeto(dto);
            return RespuestaJson.Ok(servicio.AgregarFamiliar(codigo, dto));
        }

        [HttpDelete]
        [Route("{codigo}/familiares/{id:long}")]
        public ActionResult QuitarFamiliar(string codigo, long id)
        {
            servicio.EliminarFamiliar(codigo, id);
            return RespuestaJson.SinContenido();
        }

        // ------------------------------------------------------------------ JSON y validacion

        /// <summary>
        /// Lee el cuerpo JSON con Json.NET. Las fechas se dejan como texto (yyyy-MM-dd) y los numeros se
        /// convierten a decimal, por eso no se usa el enlazador de modelos de MVC.
        /// </summary>
        private T LeerJson<T>() where T : class
        {
            string texto;
            if (Request.InputStream.CanSeek)
            {
                Request.InputStream.Position = 0;
            }
            using (var lector = new StreamReader(Request.InputStream, Encoding.UTF8))
            {
                texto = lector.ReadToEnd();
            }
            T objeto;
            try
            {
                objeto = JsonConvert.DeserializeObject<T>(texto, new JsonSerializerSettings
                {
                    DateParseHandling = DateParseHandling.None
                });
            }
            catch (JsonException)
            {
                throw new ExcepcionEstado(400, "El JSON contiene tipos o fechas invalidos.");
            }
            if (objeto == null)
            {
                throw new ExcepcionEstado(400, "El cuerpo de la solicitud es obligatorio.");
            }
            return objeto;
        }

        /// <summary>Equivale a @Valid: revisa [Required], [StringLength] y [Range] de la ficha y de sus listas.</summary>
        private static void ValidarSolicitud(EmpleadoGuardarRequest solicitud)
        {
            var campos = new List<string>();
            Acumular(solicitud, campos, "");
            if (solicitud.Academicos != null)
            {
                foreach (DatoAcademicoDto dto in solicitud.Academicos.Where(d => d != null))
                {
                    Acumular(dto, campos, "academicos.");
                }
            }
            if (solicitud.Familiares != null)
            {
                foreach (DatoFamiliarDto dto in solicitud.Familiares.Where(d => d != null))
                {
                    Acumular(dto, campos, "familiares.");
                }
            }
            LanzarSiHayErrores(campos);
        }

        private static void ValidarObjeto(object objeto)
        {
            var campos = new List<string>();
            Acumular(objeto, campos, "");
            LanzarSiHayErrores(campos);
        }

        private static void Acumular(object objeto, List<string> campos, string prefijo)
        {
            var resultados = new List<ValidationResult>();
            Validator.TryValidateObject(objeto, new ValidationContext(objeto), resultados, true);
            foreach (string miembro in resultados.SelectMany(r => r.MemberNames))
            {
                string nombre = miembro.Length == 0 ? miembro : char.ToLowerInvariant(miembro[0]) + miembro.Substring(1);
                campos.Add(prefijo + nombre);
            }
        }

        private static void LanzarSiHayErrores(List<string> campos)
        {
            if (campos.Count > 0)
            {
                throw new ExcepcionEstado(400, "Revise los campos obligatorios y sus longitudes.",
                    campos.Distinct().OrderBy(c => c).ToList());
            }
        }
    }
}
