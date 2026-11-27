using System;
using System.Collections;
using System.Collections.Concurrent;
using System.Collections.Generic;
using System.Globalization;
using System.IO;
using System.Linq;
using Microsoft.Reporting.WebForms;
using ORM_DOTNET_GR03.Dto;
using ORM_DOTNET_GR03.Dto.Reporte;
using ORM_DOTNET_GR03.Utils;

namespace ORM_DOTNET_GR03.Servicio
{
    /// <summary>
    /// Motor de reportes del SIGH (Microsoft ReportViewer, plantillas RDLC): consulta los servicios existentes
    /// de departamentos, cargos y personal, carga la plantilla .rdlc (con cache) y exporta a PDF o XLSX.
    /// Equivale a ReporteServicio de Java, que usa JasperReports.
    /// </summary>
    public class ReporteServicio
    {
        public const string PLANTILLA_DEPARTAMENTOS = "reporte_departamentos";
        public const string PLANTILLA_CARGOS = "reporte_cargos";
        public const string PLANTILLA_PERSONAL = "reporte_personal";

        private const string CONJUNTO_DEPARTAMENTOS = "Departamentos";
        private const string CONJUNTO_CARGOS = "Cargos";
        private const string CONJUNTO_PERSONAL = "Personal";
        private const string SIN_FILTROS = "Sin filtros (todos los registros)";

        /// <summary>Plantillas leidas una sola vez (equivale a la cache de JasperReport compilados).</summary>
        private static readonly ConcurrentDictionary<string, byte[]> PLANTILLAS =
            new ConcurrentDictionary<string, byte[]>();

        /// <summary>Resultado de una exportacion: bytes del archivo, nombre sugerido y formato.</summary>
        public class ResultadoReporte
        {
            public ResultadoReporte(byte[] contenido, string nombreArchivo, FormatoReporte formato)
            {
                Contenido = contenido;
                NombreArchivo = nombreArchivo;
                Formato = formato;
            }

            public byte[] Contenido { get; private set; }
            public string NombreArchivo { get; private set; }
            public FormatoReporte Formato { get; private set; }
        }

        private readonly DepartamentoServicio departamentoServicio;
        private readonly CargoServicio cargoServicio;
        private readonly PersonaServicio personaServicio;
        private readonly string directorioPlantillas;
        private readonly string rutaLogo;

        public ReporteServicio(DepartamentoServicio departamentoServicio, CargoServicio cargoServicio,
            PersonaServicio personaServicio, string directorioPlantillas, string rutaLogo)
        {
            this.departamentoServicio = departamentoServicio;
            this.cargoServicio = cargoServicio;
            this.personaServicio = personaServicio;
            this.directorioPlantillas = directorioPlantillas;
            this.rutaLogo = rutaLogo;
        }

        /// <summary>Convierte el parametro "formato" de la URL; un valor distinto de pdf/xlsx produce 400.</summary>
        public FormatoReporte ResolverFormato(string valor)
        {
            try
            {
                return FormatoReporteInfo.Desde(valor);
            }
            catch (ArgumentException)
            {
                throw new ExcepcionEstado(400, "Formato no soportado. Use pdf o xlsx.");
            }
        }

        public ResumenReportesDto ObtenerResumen()
        {
            List<DepartamentoResumen> departamentos = departamentoServicio.ListarResumen();
            List<CargoResumen> cargos = cargoServicio.ListarResumen(null, null, null);
            List<EmpleadoResumen> personal = personaServicio.ListarResumen(null, null, null, null);
            return new ResumenReportesDto(
                departamentos.Count, departamentos.Count(d => d.Activo == true),
                cargos.Count, cargos.Count(c => c.Activo == true),
                personal.Count, personal.Count(p => p.Activo == true));
        }

        public ResultadoReporte GenerarReporteDepartamentos(string q, bool? activo, FormatoReporte formato,
            string usuarioGenera)
        {
            string texto = q == null ? "" : q.Trim().ToLowerInvariant();
            List<ReporteDepartamentoFila> filas = departamentoServicio.ListarResumen()
                .Where(d => !activo.HasValue || activo.Value == (d.Activo == true))
                .Where(d => texto.Length == 0 || Contiene(d.CodigoDepartamento, texto) || Contiene(d.Nombre, texto))
                .Select(d => new ReporteDepartamentoFila(d.CodigoDepartamento, d.Nombre, Estado(d.Activo), d.Personal))
                .ToList();
            long asignados = filas.Sum(f => f.TotalPersonal);
            long activos = filas.Count(f => f.Estado == "Activo");
            string filtros = Subtitulo(activo, q, null, null);
            return Exportar(PLANTILLA_DEPARTAMENTOS, CONJUNTO_DEPARTAMENTOS, "REPORTE DE DEPARTAMENTOS", filtros,
                filas, activos, asignados, formato, usuarioGenera);
        }

        public ResultadoReporte GenerarReporteCargos(string q, bool? activo, string departamento,
            FormatoReporte formato, string usuarioGenera)
        {
            List<ReporteCargoFila> filas = cargoServicio.ListarResumen(q, activo, departamento)
                .Select(c => new ReporteCargoFila(c.CodigoCargo, c.Nombre, Estado(c.Activo), c.Personal,
                    c.Departamentos == null || c.Departamentos.Count == 0
                        ? "Sin personal asignado" : string.Join(", ", c.Departamentos)))
                .ToList();
            long asignados = filas.Sum(f => f.TotalPersonal);
            long activos = filas.Count(f => f.Estado == "Activo");
            string filtros = Subtitulo(activo, q,
                string.IsNullOrWhiteSpace(departamento) ? null : "Departamento: " + departamento.Trim(), null);
            return Exportar(PLANTILLA_CARGOS, CONJUNTO_CARGOS, "REPORTE DE CARGOS", filtros, filas, activos,
                asignados, formato, usuarioGenera);
        }

        public ResultadoReporte GenerarReportePersonal(string q, bool? activo, string departamento, string cargo,
            FormatoReporte formato, string usuarioGenera)
        {
            List<ReportePersonalFila> filas = personaServicio.ListarResumen(q, departamento, cargo, activo)
                .Select(p => new ReportePersonalFila(p.CodigoPersona, p.CodigoExterno,
                    NombreCompleto(p.Apellidos, p.Nombres), VacioA(p.NumeroDocumento, "—"),
                    p.Departamento, p.Cargo, p.Funcion, VacioA(p.Correo, "Sin registro"),
                    Estado(p.Activo), p.TotalAcademicos, p.TotalFamiliares))
                .ToList();
            long activos = filas.Count(f => f.Estado == "Activo");
            string filtros = Subtitulo(activo, q,
                string.IsNullOrWhiteSpace(departamento) ? null : "Departamento: " + departamento.Trim(),
                string.IsNullOrWhiteSpace(cargo) ? null : "Cargo: " + cargo.Trim());
            return Exportar(PLANTILLA_PERSONAL, CONJUNTO_PERSONAL, "REPORTE DE PERSONAL", filtros, filas, activos,
                filas.Count, formato, usuarioGenera);
        }

        // ---------------------------------------------------------------- motor

        private ResultadoReporte Exportar(string plantilla, string conjuntoDatos, string titulo, string filtros,
            IList filas, long activos, long asignados, FormatoReporte formato, string usuarioGenera)
        {
            DateTime ahora = DateTime.Now;
            try
            {
                // Un LocalReport nuevo por solicitud: no es seguro compartirlo entre hilos.
                using (var informe = new LocalReport())
                {
                    using (var definicion = new MemoryStream(ObtenerPlantilla(plantilla)))
                    {
                        informe.LoadReportDefinition(definicion);
                    }
                    informe.DataSources.Add(new ReportDataSource(conjuntoDatos, filas));
                    informe.SetParameters(new[]
                    {
                        new ReportParameter("TITULO_REPORTE", titulo),
                        new ReportParameter("SUBTITULO_FILTROS", filtros),
                        new ReportParameter("USUARIO_GENERA",
                            string.IsNullOrWhiteSpace(usuarioGenera) ? "sistema" : usuarioGenera),
                        new ReportParameter("FECHA_GENERACION",
                            ahora.ToString("dd/MM/yyyy HH:mm:ss", CultureInfo.InvariantCulture)),
                        new ReportParameter("TOTAL_REGISTROS", filas.Count.ToString(CultureInfo.InvariantCulture)),
                        new ReportParameter("TOTAL_ACTIVOS", activos.ToString(CultureInfo.InvariantCulture)),
                        new ReportParameter("TOTAL_PERSONAL_ASIGNADO", asignados.ToString(CultureInfo.InvariantCulture)),
                        new ReportParameter("LOGO_IMAGEN", LeerLogoBase64())
                    });

                    string tipoMime, codificacion, extension;
                    string[] flujos;
                    Warning[] advertencias;
                    byte[] contenido = informe.Render(formato.FormatoRender(), null, out tipoMime,
                        out codificacion, out extension, out flujos, out advertencias);
                    string nombre = plantilla + "_" + ahora.ToString("yyyyMMdd_HHmmss", CultureInfo.InvariantCulture)
                        + "." + formato.Extension();
                    return new ResultadoReporte(contenido, nombre, formato);
                }
            }
            catch (Exception ex)
            {
                Registro.Advertencia("ReporteServicio", "No se pudo generar el reporte " + plantilla + ": "
                    + ex.GetBaseException().Message);
                throw new ExcepcionEstado(500, "No se pudo generar el reporte. Intente nuevamente.");
            }
        }

        /// <summary>Lee el .rdlc una sola vez y reutiliza los bytes (ConcurrentDictionary, seguro entre hilos).</summary>
        public byte[] ObtenerPlantilla(string nombre)
        {
            return PLANTILLAS.GetOrAdd(nombre, clave => File.ReadAllBytes(Path.Combine(directorioPlantillas, clave + ".rdlc")));
        }

        public int PlantillasEnCache()
        {
            return PLANTILLAS.Count;
        }

        /// <summary>Logo institucional en base64; sin logo el reporte se genera con el espacio en blanco.</summary>
        protected virtual string LeerLogoBase64()
        {
            try
            {
                if (rutaLogo != null && File.Exists(rutaLogo))
                {
                    return Convert.ToBase64String(File.ReadAllBytes(rutaLogo));
                }
            }
            catch (IOException ex)
            {
                Registro.Advertencia("ReporteServicio", "No se pudo abrir el logo institucional: " + ex.Message);
            }
            return "";
        }

        // -------------------------------------------------------------- helpers

        private static string Estado(bool? activo)
        {
            return activo == true ? "Activo" : "Inactivo";
        }

        private static bool Contiene(string texto, string buscado)
        {
            return texto != null && texto.ToLowerInvariant().Contains(buscado);
        }

        private static string VacioA(string texto, string alternativa)
        {
            return string.IsNullOrWhiteSpace(texto) ? alternativa : texto;
        }

        private static string NombreCompleto(string apellidos, string nombres)
        {
            string a = apellidos == null ? "" : apellidos.Trim();
            string n = nombres == null ? "" : nombres.Trim();
            if (a.Length == 0 || n.Length == 0)
            {
                return a.Length == 0 ? n : a;
            }
            return a + ", " + n;
        }

        private static string Subtitulo(bool? activo, string q, string extra1, string extra2)
        {
            var partes = new List<string>();
            if (activo.HasValue)
            {
                partes.Add("Estado: " + (activo.Value ? "Activos" : "Inactivos"));
            }
            if (!string.IsNullOrWhiteSpace(q))
            {
                partes.Add("Búsqueda: " + q.Trim());
            }
            if (extra1 != null)
            {
                partes.Add(extra1);
            }
            if (extra2 != null)
            {
                partes.Add(extra2);
            }
            return partes.Count == 0 ? SIN_FILTROS : string.Join(" · ", partes);
        }
    }
}
