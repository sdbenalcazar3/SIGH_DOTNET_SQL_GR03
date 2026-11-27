using System;
using System.Collections.Generic;
using System.Globalization;
using System.IO;
using System.Linq;
using System.Text;
using System.Text.RegularExpressions;
using ORM_DOTNET_GR03.Dto;
using ORM_DOTNET_GR03.Modelo;
using ORM_DOTNET_GR03.Repositorio;
using ORM_DOTNET_GR03.Utils;

namespace ORM_DOTNET_GR03.Servicio
{
    /// <summary>
    /// Mantenimiento de empleados (PEPER_PERSON) con TabPage: ficha maestro-detalle (datos academicos
    /// PEACA_ACADEM y familiares PEFAM_FAMILI), correlativo Pnnnnn y foto de perfil en disco.
    /// Las operaciones de escritura son atomicas: ante cualquier error (400/404/409) se revierte la transaccion.
    /// </summary>
    public class PersonaServicio : CrudServicio<Persona>
    {
        /// <summary>Prefijo publico bajo el que se sirven las fotos (carpeta Content/uploads/empleados).</summary>
        public const string PREFIJO_URL_FOTO = "/Content/uploads/empleados/";
        public const long TAMANO_MAXIMO_FOTO = 2L * 1024 * 1024;
        public const string MENSAJE_FOTO_GRANDE = "La imagen excede el tamano maximo permitido de 2 MB.";

        private const int MAXIMO_CORRELATIVO = 99999;
        private const string FORMATO_FECHA = "yyyy-MM-dd";

        private static readonly Regex CODIGO = new Regex("^[A-Z0-9]{1,6}$", RegexOptions.CultureInvariant);
        private static readonly Regex CODIGO_CORRELATIVO = new Regex("^P([0-9]{5})$", RegexOptions.CultureInvariant);
        private static readonly Regex TELEFONO = new Regex(@"^[0-9+\-\s]{7,20}$", RegexOptions.CultureInvariant);
        private static readonly Regex CORREO = new Regex(@"^[^@\s]+@[^@\s]+\.[^@\s]+$", RegexOptions.CultureInvariant);
        private static readonly Regex CEDULA = new Regex("^[0-9]{10}$", RegexOptions.CultureInvariant);
        private static readonly Regex CON_DIGITOS = new Regex("[0-9]", RegexOptions.CultureInvariant);
        private static readonly Regex ESPACIOS = new Regex(@"\s+", RegexOptions.CultureInvariant);
        private static readonly string[] TIPOS_SANGRE = { "O+", "O-", "A+", "A-", "B+", "B-", "AB+", "AB-" };
        private const decimal PESO_MIN = 20.00m;
        private const decimal PESO_MAX = 300.00m;
        private const decimal ESTATURA_MIN = 0.50m;
        private const decimal ESTATURA_MAX = 2.50m;

        /// <summary>Extension permitida -> tipo real de imagen (PNG, JPEG o WEBP).</summary>
        private static readonly Dictionary<string, string> TIPO_POR_EXTENSION = new Dictionary<string, string>
        {
            { "png", "png" }, { "jpg", "jpeg" }, { "jpeg", "jpeg" }, { "webp", "webp" }
        };

        private static readonly Dictionary<string, string> TIPO_POR_MIME = new Dictionary<string, string>
        {
            { "image/png", "png" }, { "image/jpeg", "jpeg" }, { "image/webp", "webp" }
        };

        private readonly PersonaRepositorio repositorio;
        private readonly DepartamentoRepositorio departamentoRepositorio;
        private readonly CargoRepositorio cargoRepositorio;
        private readonly Repositorio<Genero> generoRepositorio;
        private readonly Repositorio<EstadoCivil> estadoCivilRepositorio;
        private readonly DatoAcademicoRepositorio academicoRepositorio;
        private readonly DatoFamiliarRepositorio familiarRepositorio;
        private readonly string directorioFotos;

        public PersonaServicio(PersonaRepositorio repositorio,
            DepartamentoRepositorio departamentoRepositorio,
            CargoRepositorio cargoRepositorio,
            Repositorio<Genero> generoRepositorio,
            Repositorio<EstadoCivil> estadoCivilRepositorio,
            DatoAcademicoRepositorio academicoRepositorio,
            DatoFamiliarRepositorio familiarRepositorio,
            string directorioFotos) : base(repositorio, p => p.CodigoPersona)
        {
            this.repositorio = repositorio;
            this.departamentoRepositorio = departamentoRepositorio;
            this.cargoRepositorio = cargoRepositorio;
            this.generoRepositorio = generoRepositorio;
            this.estadoCivilRepositorio = estadoCivilRepositorio;
            this.academicoRepositorio = academicoRepositorio;
            this.familiarRepositorio = familiarRepositorio;
            this.directorioFotos = Path.GetFullPath(directorioFotos);
        }

        // ------------------------------------------------------------------ consultas

        public List<Persona> ListarConDepartamento()
        {
            return repositorio.ListarConDepartamento();
        }

        /// <summary>
        /// Listado del modal Listar y del navegador de registros, ordenado por codigo.
        /// q: texto a buscar (codigo, nombres, apellidos, documento); vacio no filtra.
        /// departamento: PEDEP_CODIGO; cargo: PECAR_CODIGO; activo: null no filtra.
        /// </summary>
        public List<EmpleadoResumen> ListarResumen(string q, string departamento, string cargo, bool? activo)
        {
            string texto = q == null ? "" : q.Trim().ToLowerInvariant();
            List<Persona> personas = repositorio.Filtrar(texto, SinEspacios(departamento), SinEspacios(cargo), activo);
            Dictionary<string, long> academicos = academicoRepositorio.ContarPorPersona();
            Dictionary<string, long> familiares = familiarRepositorio.ContarPorPersona();
            return personas.Select(p => new EmpleadoResumen
            {
                CodigoPersona = p.CodigoPersona,
                CodigoExterno = p.CodigoExterno,
                Apellidos = p.Apellidos,
                Nombres = p.Nombres,
                Funcion = p.Funcion,
                NumeroDocumento = p.NumeroDocumento,
                Correo = p.Correo,
                Foto = p.Foto,
                CodigoDepartamento = p.Departamento == null ? null : p.Departamento.CodigoDepartamento,
                Departamento = p.Departamento == null ? null : p.Departamento.Nombre,
                CodigoCargo = p.Cargo == null ? null : p.Cargo.CodigoCargo,
                Cargo = p.Cargo == null ? null : p.Cargo.Nombre,
                Activo = p.Activo,
                TotalAcademicos = Valor(academicos, p.CodigoPersona),
                TotalFamiliares = Valor(familiares, p.CodigoPersona)
            }).ToList();
        }

        /// <summary>Ficha completa del empleado: cabecera, datos generales, academicos y familiares.</summary>
        public EmpleadoDetalle ObtenerDetalle(string codigo)
        {
            return Detalle(Buscar(NormalizarCodigo(codigo)));
        }

        /// <summary>
        /// Siguiente codigo Pnnnnn: maximo + 1 mientras el maximo sea menor que 99999; si ya existe
        /// P99999, el primer hueco libre. Con los 99999 codigos ocupados responde 409.
        /// </summary>
        public string GenerarSiguienteCodigo()
        {
            var usados = new HashSet<int>();
            foreach (string codigo in repositorio.CodigosCorrelativos())
            {
                Match coincidencia = CODIGO_CORRELATIVO.Match(codigo == null ? "" : codigo.Trim().ToUpperInvariant());
                if (coincidencia.Success)
                {
                    usados.Add(int.Parse(coincidencia.Groups[1].Value, CultureInfo.InvariantCulture));
                }
            }
            int maximo = usados.Count == 0 ? 0 : usados.Max();
            if (maximo < MAXIMO_CORRELATIVO)
            {
                return FormatearCodigo(maximo + 1);
            }
            for (int numero = 1; numero <= MAXIMO_CORRELATIVO; numero++)
            {
                if (!usados.Contains(numero))
                {
                    return FormatearCodigo(numero);
                }
            }
            throw new ExcepcionEstado(409, "No hay codigos disponibles: el rango P00001..P99999 esta completo.");
        }

        // ------------------------------------------------------------------ ficha maestro-detalle

        /// <summary>Alta atomica de empleado + academicos + familiares. 409 si el codigo, correo, documento o codigo externo existen.</summary>
        public EmpleadoDetalle RegistrarFicha(EmpleadoGuardarRequest solicitud)
        {
            if (solicitud == null)
            {
                throw new ExcepcionEstado(400, "La ficha del empleado es obligatoria.");
            }
            string codigo = NormalizarCodigo(solicitud.CodigoPersona);
            if (repositorio.Existe(codigo))
            {
                throw new ExcepcionEstado(409, "Ya existe un empleado con el codigo " + codigo + ".");
            }
            using (var transaccion = repositorio.IniciarTransaccion())
            {
                var persona = new Persona { CodigoPersona = codigo };
                Aplicar(persona, solicitud, true);
                List<DatoAcademicoDto> academicos = ValidarAcademicos(solicitud.Academicos);
                List<DatoFamiliarDto> familiares = ValidarFamiliares(solicitud.Familiares);
                repositorio.Agregar(persona);
                repositorio.GuardarCambios();
                SincronizarAcademicos(codigo, academicos);
                SincronizarFamiliares(codigo, familiares);
                transaccion.Commit();
                return Detalle(persona);
            }
        }

        /// <summary>
        /// Actualizacion atomica: el codigo de la ruta prevalece sobre el del cuerpo; los registros
        /// academicos y familiares quedan exactamente como en la solicitud (se conservan los id
        /// recibidos, se crean los nuevos y se eliminan los omitidos). La foto no se modifica aqui.
        /// </summary>
        public EmpleadoDetalle ActualizarFicha(string codigo, EmpleadoGuardarRequest solicitud)
        {
            string normalizado = NormalizarCodigo(codigo);
            Persona persona = Buscar(normalizado);
            if (solicitud == null)
            {
                throw new ExcepcionEstado(400, "La ficha del empleado es obligatoria.");
            }
            using (var transaccion = repositorio.IniciarTransaccion())
            {
                Aplicar(persona, solicitud, false);
                List<DatoAcademicoDto> academicos = ValidarAcademicos(solicitud.Academicos);
                List<DatoFamiliarDto> familiares = ValidarFamiliares(solicitud.Familiares);
                repositorio.GuardarCambios();
                SincronizarAcademicos(normalizado, academicos);
                SincronizarFamiliares(normalizado, familiares);
                transaccion.Commit();
                return Detalle(persona);
            }
        }

        /// <summary>
        /// Elimina el empleado, sus registros hijos y su foto fisica. Si tiene cuenta en SEUSU_USUARI
        /// responde 409 sin modificar nada.
        /// </summary>
        public override void Eliminar(string codigo)
        {
            string normalizado = NormalizarCodigo(codigo);
            Persona persona = Buscar(normalizado);
            if (repositorio.ContarUsuariosPorPersona(normalizado) > 0)
            {
                throw new ExcepcionEstado(409,
                    "El empleado tiene una cuenta de usuario asociada. Puede marcarlo como inactivo.");
            }
            string foto = persona.Foto;
            using (var transaccion = repositorio.IniciarTransaccion())
            {
                academicoRepositorio.EliminarVarios(academicoRepositorio.ListarPorPersona(normalizado));
                familiarRepositorio.EliminarVarios(familiarRepositorio.ListarPorPersona(normalizado));
                repositorio.Eliminar(persona);
                repositorio.GuardarCambios();
                transaccion.Commit();
            }
            BorrarArchivo(foto);
        }

        // ------------------------------------------------------------------ CRUD granular de hijos

        public DatoAcademicoDto AgregarAcademico(string codigo, DatoAcademicoDto dto)
        {
            string normalizado = NormalizarCodigo(codigo);
            Buscar(normalizado);
            DatoAcademicoDto valido = ValidarAcademico(dto);
            var entidad = new DatoAcademico
            {
                CodigoPersona = normalizado,
                Nivel = valido.Nivel,
                Institucion = valido.Institucion,
                Titulo = valido.Titulo
            };
            academicoRepositorio.Agregar(entidad);
            academicoRepositorio.GuardarCambios();
            return ADto(entidad);
        }

        public void EliminarAcademico(string codigo, long id)
        {
            string normalizado = NormalizarCodigo(codigo);
            Buscar(normalizado);
            DatoAcademico academico = academicoRepositorio.BuscarPorId(id);
            if (academico == null || academico.CodigoPersona != normalizado)
            {
                throw new ExcepcionEstado(404, "El registro academico no existe para este empleado.");
            }
            academicoRepositorio.Eliminar(academico);
            academicoRepositorio.GuardarCambios();
        }

        public DatoFamiliarDto AgregarFamiliar(string codigo, DatoFamiliarDto dto)
        {
            string normalizado = NormalizarCodigo(codigo);
            Buscar(normalizado);
            DatoFamiliarDto valido = ValidarFamiliar(dto);
            var entidad = new DatoFamiliar
            {
                CodigoPersona = normalizado,
                Parentesco = valido.Parentesco,
                Apellidos = valido.Apellidos,
                Nombres = valido.Nombres,
                FechaNacimiento = ParsearFecha(valido.FechaNacimiento)
            };
            familiarRepositorio.Agregar(entidad);
            familiarRepositorio.GuardarCambios();
            return ADto(entidad);
        }

        public void EliminarFamiliar(string codigo, long id)
        {
            string normalizado = NormalizarCodigo(codigo);
            Buscar(normalizado);
            DatoFamiliar familiar = familiarRepositorio.BuscarPorId(id);
            if (familiar == null || familiar.CodigoPersona != normalizado)
            {
                throw new ExcepcionEstado(404, "El registro familiar no existe para este empleado.");
            }
            familiarRepositorio.Eliminar(familiar);
            familiarRepositorio.GuardarCambios();
        }

        // ------------------------------------------------------------------ foto

        /// <summary>
        /// Guarda o reemplaza la foto del empleado. Valida (sin escribir nada en disco hasta que todo sea
        /// correcto): contenido no vacio, tamano maximo de 2 MB, extension png/jpg/jpeg/webp, tipo MIME y
        /// primeros bytes coherentes entre si, y nombre sin separadores de ruta. El nombre en disco se
        /// genera en el servidor a partir del codigo normalizado.
        /// </summary>
        /// <returns>URL publica de la foto, por ejemplo /Content/uploads/empleados/P00001_1730000000000.png</returns>
        public string GuardarFoto(string codigo, string nombreOriginal, string tipoContenido, byte[] contenido)
        {
            string normalizado = NormalizarCodigo(codigo);
            Persona persona = Buscar(normalizado);
            if (contenido == null || contenido.Length == 0)
            {
                throw new ExcepcionEstado(400, "Seleccione una imagen.");
            }
            if (contenido.Length > TAMANO_MAXIMO_FOTO)
            {
                throw new ExcepcionEstado(413, MENSAJE_FOTO_GRANDE);
            }
            string extension = ExtensionPermitida(nombreOriginal);
            string tipoMime;
            if (!TIPO_POR_MIME.TryGetValue((tipoContenido ?? "").Trim().ToLowerInvariant(), out tipoMime))
            {
                throw new ExcepcionEstado(400, "El tipo de archivo no es una imagen PNG, JPG o WEBP.");
            }
            string tipoReal = DetectarTipo(contenido);
            if (tipoReal == null || tipoReal != TIPO_POR_EXTENSION[extension] || tipoReal != tipoMime)
            {
                throw new ExcepcionEstado(400,
                    "El contenido del archivo no corresponde a una imagen PNG, JPG o WEBP valida.");
            }

            long marca = (long)(DateTime.UtcNow - new DateTime(1970, 1, 1, 0, 0, 0, DateTimeKind.Utc)).TotalMilliseconds;
            string nombre = normalizado + "_" + marca.ToString(CultureInfo.InvariantCulture) + "." + extension;
            string destino = ResolverEnDirectorio(nombre);
            if (destino == null)
            {
                throw new ExcepcionEstado(400, "Nombre de archivo no permitido.");
            }
            string anterior = persona.Foto;
            try
            {
                Directory.CreateDirectory(directorioFotos);
                File.WriteAllBytes(destino, contenido);
            }
            catch (IOException)
            {
                throw new ExcepcionEstado(500, "No se pudo guardar la imagen.");
            }
            catch (UnauthorizedAccessException)
            {
                throw new ExcepcionEstado(500, "No se pudo guardar la imagen.");
            }
            try
            {
                persona.Foto = PREFIJO_URL_FOTO + nombre;
                repositorio.GuardarCambios();
            }
            catch
            {
                BorrarArchivo(PREFIJO_URL_FOTO + nombre);
                throw;
            }
            BorrarArchivo(anterior);
            return PREFIJO_URL_FOTO + nombre;
        }

        /// <summary>Quita la foto del empleado y elimina su archivo. Si no tiene foto no hace nada.</summary>
        public void EliminarFoto(string codigo)
        {
            Persona persona = Buscar(NormalizarCodigo(codigo));
            string foto = persona.Foto;
            if (string.IsNullOrWhiteSpace(foto))
            {
                return;
            }
            persona.Foto = null;
            repositorio.GuardarCambios();
            BorrarArchivo(foto);
        }

        /// <summary>Tipo real de imagen segun los primeros bytes (PNG, JPEG o WEBP) o null si no coincide.</summary>
        public static string DetectarTipo(byte[] b)
        {
            if (b == null)
            {
                return null;
            }
            if (b.Length >= 4 && b[0] == 0x89 && b[1] == 0x50 && b[2] == 0x4E && b[3] == 0x47)
            {
                return "png";
            }
            if (b.Length >= 3 && b[0] == 0xFF && b[1] == 0xD8 && b[2] == 0xFF)
            {
                return "jpeg";
            }
            if (b.Length >= 12 && b[0] == 0x52 && b[1] == 0x49 && b[2] == 0x46 && b[3] == 0x46
                && b[8] == 0x57 && b[9] == 0x45 && b[10] == 0x42 && b[11] == 0x50)
            {
                return "webp";
            }
            return null;
        }

        /// <summary>Extension en minusculas; 400 si el nombre trae separadores de ruta, ".." o una extension no permitida.</summary>
        private static string ExtensionPermitida(string nombreOriginal)
        {
            string nombre = nombreOriginal == null ? "" : nombreOriginal.Trim();
            if (nombre.Length == 0 || nombre.Contains("/") || nombre.Contains("\\") || nombre.Contains("..")
                || nombre.IndexOf('\0') >= 0)
            {
                throw new ExcepcionEstado(400, "Nombre de archivo no permitido.");
            }
            int punto = nombre.LastIndexOf('.');
            string extension = punto < 0 ? "" : nombre.Substring(punto + 1).ToLowerInvariant();
            if (!TIPO_POR_EXTENSION.ContainsKey(extension))
            {
                throw new ExcepcionEstado(400, "Solo se permiten imagenes PNG, JPG, JPEG o WEBP.");
            }
            return extension;
        }

        /// <summary>Resuelve el nombre dentro del directorio de fotos; null si la ruta resultante escapa de el.</summary>
        private string ResolverEnDirectorio(string nombre)
        {
            string ruta = Path.GetFullPath(Path.Combine(directorioFotos, nombre));
            string raiz = directorioFotos.TrimEnd(Path.DirectorySeparatorChar) + Path.DirectorySeparatorChar;
            return ruta.StartsWith(raiz, StringComparison.OrdinalIgnoreCase) && ruta.Length > raiz.Length ? ruta : null;
        }

        /// <summary>Elimina el archivo de una URL /Content/uploads/empleados/...; nunca sale del directorio de fotos y no lanza errores.</summary>
        private void BorrarArchivo(string urlFoto)
        {
            if (urlFoto == null || !urlFoto.StartsWith(PREFIJO_URL_FOTO, StringComparison.Ordinal))
            {
                return;
            }
            try
            {
                string ruta = ResolverEnDirectorio(urlFoto.Substring(PREFIJO_URL_FOTO.Length));
                if (ruta != null && File.Exists(ruta))
                {
                    File.Delete(ruta);
                }
            }
            catch (Exception ex)
            {
                Registro.Advertencia("PersonaServicio", "No se pudo eliminar la foto " + urlFoto + ": " + ex.Message);
            }
        }

        // ------------------------------------------------------------------ validacion y mapeo

        /// <summary>Valida los datos de la solicitud y los copia a la entidad (nueva o existente).</summary>
        private void Aplicar(Persona persona, EmpleadoGuardarRequest s, bool nueva)
        {
            string codigo = persona.CodigoPersona;
            string apellidos = NombrePersona(s.Apellidos, "Los apellidos", 2, 150);
            string nombres = NombrePersona(s.Nombres, "Los nombres", 2, 255);
            string funcion = TextoObligatorio(s.Funcion, "La funcion", 255);
            string habilitacion = TextoOpcional(s.Habilitacion, "La habilitacion", 255);
            if (s.Activo == null)
            {
                throw new ExcepcionEstado(400, "El estado del empleado es obligatorio.");
            }
            string tipoDocumento = TextoOpcional(s.TipoDocumento, "El tipo de documento", 30);
            string numeroDocumento = TextoOpcional(s.NumeroDocumento, "El numero de documento", 30);
            if (numeroDocumento != null && string.Equals(tipoDocumento, "CEDULA", StringComparison.OrdinalIgnoreCase)
                && !Coincide(CEDULA, numeroDocumento))
            {
                throw new ExcepcionEstado(400, "La cedula debe tener 10 digitos numericos.");
            }
            DateTime? fechaNacimiento = ParsearFecha(s.FechaNacimiento);
            ValidarFechaNoFutura(fechaNacimiento, "La fecha de nacimiento");
            string telefono = TextoOpcional(s.Telefono, "El telefono", 30);
            if (telefono != null && !Coincide(TELEFONO, telefono))
            {
                throw new ExcepcionEstado(400,
                    "El telefono debe tener entre 7 y 20 digitos (se permiten + - y espacios).");
            }
            string correo = TextoOpcional(s.Correo, "El correo", 150);
            if (correo != null && !Coincide(CORREO, correo))
            {
                throw new ExcepcionEstado(400, "El correo no tiene un formato valido.");
            }
            string tipoSangre = TextoOpcional(s.TipoSangre, "El tipo de sangre", 5);
            if (tipoSangre != null)
            {
                tipoSangre = tipoSangre.ToUpperInvariant();
                if (!TIPOS_SANGRE.Contains(tipoSangre))
                {
                    throw new ExcepcionEstado(400,
                        "El tipo de sangre debe ser uno de: O+, O-, A+, A-, B+, B-, AB+, AB-.");
                }
            }
            decimal? peso = Rango(s.Peso, PESO_MIN, PESO_MAX, "El peso", "kg");
            decimal? estatura = Rango(s.Estatura, ESTATURA_MIN, ESTATURA_MAX, "La estatura", "m");

            string codigoDepartamento = CodigoReferencia(s.CodigoDepartamento, "El departamento", 3, true);
            string codigoCargo = CodigoReferencia(s.CodigoCargo, "El cargo", 3, true);
            string codigoGenero = CodigoReferencia(s.CodigoGenero, "El genero", 1, false);
            string codigoEstadoCivil = CodigoReferencia(s.CodigoEstadoCivil, "El estado civil", 1, false);
            if (departamentoRepositorio.BuscarPorId(codigoDepartamento) == null)
            {
                throw new ExcepcionEstado(404, "No existe el departamento " + codigoDepartamento + ".");
            }
            if (cargoRepositorio.BuscarPorId(codigoCargo) == null)
            {
                throw new ExcepcionEstado(404, "No existe el cargo " + codigoCargo + ".");
            }
            if (codigoGenero != null && generoRepositorio.BuscarPorId(codigoGenero) == null)
            {
                throw new ExcepcionEstado(404, "No existe el genero " + codigoGenero + ".");
            }
            if (codigoEstadoCivil != null && estadoCivilRepositorio.BuscarPorId(codigoEstadoCivil) == null)
            {
                throw new ExcepcionEstado(404, "No existe el estado civil " + codigoEstadoCivil + ".");
            }

            string codigoExterno = TextoOpcional(s.CodigoExterno, "El codigo externo", 10);
            if (codigoExterno == null)
            {
                codigoExterno = nueva ? CodigoExternoAutomatico(codigo) : persona.CodigoExterno;
            }
            if (repositorio.ExisteCodigoExterno(codigoExterno, codigo))
            {
                throw new ExcepcionEstado(409, "Ya existe un empleado con ese codigo externo.");
            }
            if (numeroDocumento != null && repositorio.ExisteNumeroDocumento(numeroDocumento, codigo))
            {
                throw new ExcepcionEstado(409, "Ya existe un empleado con ese numero de documento.");
            }
            if (correo != null && repositorio.ExisteCorreo(correo, codigo))
            {
                throw new ExcepcionEstado(409, "Ya existe un empleado con ese correo.");
            }

            persona.CodigoExterno = codigoExterno;
            persona.Apellidos = apellidos;
            persona.Nombres = nombres;
            persona.Funcion = funcion;
            persona.Habilitacion = habilitacion;
            persona.Activo = s.Activo;
            persona.TipoDocumento = tipoDocumento;
            persona.NumeroDocumento = numeroDocumento;
            persona.FechaNacimiento = fechaNacimiento;
            persona.Telefono = telefono;
            persona.Correo = correo;
            persona.CodigoGenero = codigoGenero;
            persona.CodigoEstadoCivil = codigoEstadoCivil;
            persona.TipoSangre = tipoSangre;
            persona.Peso = peso;
            persona.Estatura = estatura;
            persona.CodigoDepartamento = codigoDepartamento;
            persona.CodigoCargo = codigoCargo;
        }

        /// <summary>EXT + 7 digitos: el numero final del codigo (P00007 -> EXT0000007) o, si no tiene, un derivado estable.</summary>
        private static string CodigoExternoAutomatico(string codigo)
        {
            string digitos = new string(codigo.Where(char.IsDigit).ToArray());
            if (digitos.Length == 0)
            {
                int suma = 0;
                foreach (char c in codigo)
                {
                    suma = (suma * 31 + c) % 10000000;
                }
                digitos = suma.ToString(CultureInfo.InvariantCulture);
            }
            if (digitos.Length > 7)
            {
                digitos = digitos.Substring(digitos.Length - 7);
            }
            return "EXT" + digitos.PadLeft(7, '0');
        }

        private List<DatoAcademicoDto> ValidarAcademicos(List<DatoAcademicoDto> lista)
        {
            var validos = new List<DatoAcademicoDto>();
            foreach (DatoAcademicoDto dto in lista ?? new List<DatoAcademicoDto>())
            {
                validos.Add(ValidarAcademico(dto));
            }
            return validos;
        }

        private DatoAcademicoDto ValidarAcademico(DatoAcademicoDto dto)
        {
            if (dto == null)
            {
                throw new ExcepcionEstado(400, "El registro academico es obligatorio.");
            }
            return new DatoAcademicoDto
            {
                CodigoAcademico = dto.CodigoAcademico,
                Nivel = TextoObligatorio(dto.Nivel, "El nivel academico", 60),
                Institucion = TextoObligatorio(dto.Institucion, "La institucion", 150),
                Titulo = TextoObligatorio(dto.Titulo, "El titulo", 150)
            };
        }

        private List<DatoFamiliarDto> ValidarFamiliares(List<DatoFamiliarDto> lista)
        {
            var validos = new List<DatoFamiliarDto>();
            foreach (DatoFamiliarDto dto in lista ?? new List<DatoFamiliarDto>())
            {
                validos.Add(ValidarFamiliar(dto));
            }
            return validos;
        }

        private DatoFamiliarDto ValidarFamiliar(DatoFamiliarDto dto)
        {
            if (dto == null)
            {
                throw new ExcepcionEstado(400, "El registro familiar es obligatorio.");
            }
            DateTime? fecha = ParsearFecha(dto.FechaNacimiento);
            ValidarFechaNoFutura(fecha, "La fecha de nacimiento del familiar");
            return new DatoFamiliarDto
            {
                CodigoFamiliar = dto.CodigoFamiliar,
                Parentesco = TextoObligatorio(dto.Parentesco, "El parentesco", 60),
                Apellidos = TextoObligatorio(dto.Apellidos, "Los apellidos del familiar", 150),
                Nombres = TextoObligatorio(dto.Nombres, "Los nombres del familiar", 150),
                FechaNacimiento = fecha.HasValue ? fecha.Value.ToString(FORMATO_FECHA, CultureInfo.InvariantCulture) : null
            };
        }

        /// <summary>Deja los academicos exactamente como en la lista: actualiza por id, crea los nuevos y elimina los omitidos.</summary>
        private void SincronizarAcademicos(string codigoPersona, List<DatoAcademicoDto> lista)
        {
            List<DatoAcademico> actuales = academicoRepositorio.ListarPorPersona(codigoPersona);
            Dictionary<long, DatoAcademico> porId = actuales.ToDictionary(a => a.CodigoAcademico);
            var conservados = new HashSet<long>();
            var nuevos = new List<DatoAcademico>();
            foreach (DatoAcademicoDto dto in lista)
            {
                DatoAcademico entidad = null;
                if (dto.CodigoAcademico.HasValue && !conservados.Contains(dto.CodigoAcademico.Value))
                {
                    porId.TryGetValue(dto.CodigoAcademico.Value, out entidad);
                }
                if (entidad == null)
                {
                    entidad = new DatoAcademico { CodigoPersona = codigoPersona };
                    nuevos.Add(entidad);
                }
                else
                {
                    conservados.Add(entidad.CodigoAcademico);
                }
                entidad.Nivel = dto.Nivel;
                entidad.Institucion = dto.Institucion;
                entidad.Titulo = dto.Titulo;
            }
            academicoRepositorio.EliminarVarios(actuales.Where(a => !conservados.Contains(a.CodigoAcademico)));
            academicoRepositorio.AgregarVarios(nuevos);
            academicoRepositorio.GuardarCambios();
        }

        private void SincronizarFamiliares(string codigoPersona, List<DatoFamiliarDto> lista)
        {
            List<DatoFamiliar> actuales = familiarRepositorio.ListarPorPersona(codigoPersona);
            Dictionary<long, DatoFamiliar> porId = actuales.ToDictionary(f => f.CodigoFamiliar);
            var conservados = new HashSet<long>();
            var nuevos = new List<DatoFamiliar>();
            foreach (DatoFamiliarDto dto in lista)
            {
                DatoFamiliar entidad = null;
                if (dto.CodigoFamiliar.HasValue && !conservados.Contains(dto.CodigoFamiliar.Value))
                {
                    porId.TryGetValue(dto.CodigoFamiliar.Value, out entidad);
                }
                if (entidad == null)
                {
                    entidad = new DatoFamiliar { CodigoPersona = codigoPersona };
                    nuevos.Add(entidad);
                }
                else
                {
                    conservados.Add(entidad.CodigoFamiliar);
                }
                entidad.Parentesco = dto.Parentesco;
                entidad.Apellidos = dto.Apellidos;
                entidad.Nombres = dto.Nombres;
                entidad.FechaNacimiento = ParsearFecha(dto.FechaNacimiento);
            }
            familiarRepositorio.EliminarVarios(actuales.Where(f => !conservados.Contains(f.CodigoFamiliar)));
            familiarRepositorio.AgregarVarios(nuevos);
            familiarRepositorio.GuardarCambios();
        }

        private EmpleadoDetalle Detalle(Persona p)
        {
            List<DatoAcademicoDto> academicos = academicoRepositorio.ListarPorPersona(p.CodigoPersona)
                .Select(ADto).ToList();
            List<DatoFamiliarDto> familiares = familiarRepositorio.ListarPorPersona(p.CodigoPersona)
                .Select(ADto).ToList();
            Genero genero = p.CodigoGenero == null ? null : generoRepositorio.BuscarPorId(p.CodigoGenero);
            EstadoCivil estadoCivil = p.CodigoEstadoCivil == null ? null : estadoCivilRepositorio.BuscarPorId(p.CodigoEstadoCivil);
            Departamento departamento = departamentoRepositorio.BuscarPorId(p.CodigoDepartamento);
            Cargo cargo = cargoRepositorio.BuscarPorId(p.CodigoCargo);
            return new EmpleadoDetalle
            {
                CodigoPersona = p.CodigoPersona,
                CodigoExterno = p.CodigoExterno,
                Apellidos = p.Apellidos,
                Nombres = p.Nombres,
                Foto = p.Foto,
                Funcion = p.Funcion,
                Habilitacion = p.Habilitacion,
                Activo = p.Activo,
                TipoDocumento = p.TipoDocumento,
                NumeroDocumento = p.NumeroDocumento,
                FechaNacimiento = p.FechaNacimiento.HasValue
                    ? p.FechaNacimiento.Value.ToString(FORMATO_FECHA, CultureInfo.InvariantCulture) : null,
                Telefono = p.Telefono,
                Correo = p.Correo,
                CodigoGenero = genero == null ? null : genero.CodigoGenero,
                Genero = genero == null ? null : genero.Nombre,
                CodigoEstadoCivil = estadoCivil == null ? null : estadoCivil.CodigoEstadoCivil,
                EstadoCivil = estadoCivil == null ? null : estadoCivil.Nombre,
                TipoSangre = p.TipoSangre,
                Peso = p.Peso,
                Estatura = p.Estatura,
                CodigoDepartamento = departamento == null ? null : departamento.CodigoDepartamento,
                Departamento = departamento == null ? null : departamento.Nombre,
                CodigoCargo = cargo == null ? null : cargo.CodigoCargo,
                Cargo = cargo == null ? null : cargo.Nombre,
                TieneUsuario = repositorio.ContarUsuariosPorPersona(p.CodigoPersona) > 0,
                Academicos = academicos,
                Familiares = familiares
            };
        }

        private static DatoAcademicoDto ADto(DatoAcademico a)
        {
            return new DatoAcademicoDto
            {
                CodigoAcademico = a.CodigoAcademico,
                Nivel = a.Nivel,
                Institucion = a.Institucion,
                Titulo = a.Titulo
            };
        }

        private static DatoFamiliarDto ADto(DatoFamiliar f)
        {
            return new DatoFamiliarDto
            {
                CodigoFamiliar = f.CodigoFamiliar,
                Parentesco = f.Parentesco,
                Apellidos = f.Apellidos,
                Nombres = f.Nombres,
                FechaNacimiento = f.FechaNacimiento.HasValue
                    ? f.FechaNacimiento.Value.ToString(FORMATO_FECHA, CultureInfo.InvariantCulture) : null
            };
        }

        // ------------------------------------------------------------------ utilidades

        private static string FormatearCodigo(int numero)
        {
            return "P" + numero.ToString("D5", CultureInfo.InvariantCulture);
        }

        private static bool Coincide(Regex patron, string texto)
        {
            Match m = patron.Match(texto);
            return m.Success && m.Length == texto.Length;
        }

        private static long Valor(Dictionary<string, long> totales, string codigo)
        {
            long total;
            return totales.TryGetValue(codigo, out total) ? total : 0L;
        }

        private static string NormalizarCodigo(string codigo)
        {
            string normalizado = codigo == null ? "" : codigo.Trim().ToUpperInvariant();
            if (!Coincide(CODIGO, normalizado))
            {
                throw new ExcepcionEstado(400,
                    "El codigo debe tener de 1 a 6 letras o numeros, por ejemplo P00007.");
            }
            return normalizado;
        }

        /// <summary>Codigo de una referencia (departamento, cargo, genero, estado civil) en mayusculas; 400 si falta o excede el largo.</summary>
        private static string CodigoReferencia(string valor, string etiqueta, int maximo, bool obligatorio)
        {
            string codigo = valor == null ? "" : valor.Trim().ToUpperInvariant();
            if (codigo.Length == 0)
            {
                if (obligatorio)
                {
                    throw new ExcepcionEstado(400, etiqueta + " es obligatorio.");
                }
                return null;
            }
            if (codigo.Length > maximo)
            {
                throw new ExcepcionEstado(400, etiqueta + " debe tener maximo " + maximo + " caracter(es).");
            }
            return codigo;
        }

        /// <summary>Apellidos o nombres: espacios colapsados, largo dentro del rango y sin digitos.</summary>
        private static string NombrePersona(string valor, string etiqueta, int minimo, int maximo)
        {
            string texto = Colapsar(valor);
            if (texto.Length < minimo || texto.Length > maximo)
            {
                throw new ExcepcionEstado(400, etiqueta + " deben tener entre " + minimo + " y " + maximo + " caracteres.");
            }
            if (CON_DIGITOS.IsMatch(texto))
            {
                throw new ExcepcionEstado(400, etiqueta + " no deben contener numeros.");
            }
            return texto;
        }

        private static string TextoObligatorio(string valor, string etiqueta, int maximo)
        {
            string texto = Colapsar(valor);
            if (texto.Length == 0)
            {
                throw new ExcepcionEstado(400, etiqueta + " es obligatorio.");
            }
            if (texto.Length > maximo)
            {
                throw new ExcepcionEstado(400, etiqueta + " debe tener maximo " + maximo + " caracteres.");
            }
            return texto;
        }

        private static string TextoOpcional(string valor, string etiqueta, int maximo)
        {
            string texto = Colapsar(valor);
            if (texto.Length == 0)
            {
                return null;
            }
            if (texto.Length > maximo)
            {
                throw new ExcepcionEstado(400, etiqueta + " debe tener maximo " + maximo + " caracteres.");
            }
            return texto;
        }

        private static string Colapsar(string valor)
        {
            return valor == null ? "" : ESPACIOS.Replace(valor.Trim(), " ");
        }

        private static string SinEspacios(string valor)
        {
            return valor == null ? "" : valor.Trim().ToUpperInvariant();
        }

        /// <summary>Convierte yyyy-MM-dd en fecha; texto vacio es null y un formato distinto responde 400.</summary>
        private static DateTime? ParsearFecha(string texto)
        {
            if (string.IsNullOrWhiteSpace(texto))
            {
                return null;
            }
            DateTime fecha;
            if (!DateTime.TryParseExact(texto.Trim(), FORMATO_FECHA, CultureInfo.InvariantCulture,
                DateTimeStyles.None, out fecha))
            {
                throw new ExcepcionEstado(400, "El JSON contiene tipos o fechas invalidos.");
            }
            return fecha;
        }

        private static void ValidarFechaNoFutura(DateTime? fecha, string etiqueta)
        {
            if (fecha.HasValue && fecha.Value.Date > DateTime.Today)
            {
                throw new ExcepcionEstado(400, etiqueta + " no puede ser futura.");
            }
        }

        private static decimal? Rango(decimal? valor, decimal minimo, decimal maximo, string etiqueta, string unidad)
        {
            if (valor == null)
            {
                return null;
            }
            if (valor.Value < minimo || valor.Value > maximo)
            {
                throw new ExcepcionEstado(400, etiqueta + " debe estar entre "
                    + minimo.ToString("0.00", CultureInfo.InvariantCulture) + " y "
                    + maximo.ToString("0.00", CultureInfo.InvariantCulture) + " " + unidad + ".");
            }
            return Math.Round(valor.Value, 2, MidpointRounding.AwayFromZero);
        }
    }
}
