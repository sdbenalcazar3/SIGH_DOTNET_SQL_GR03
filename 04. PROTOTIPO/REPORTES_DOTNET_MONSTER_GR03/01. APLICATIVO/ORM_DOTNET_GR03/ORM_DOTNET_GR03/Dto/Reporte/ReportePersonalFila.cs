namespace ORM_DOTNET_GR03.Dto.Reporte
{
    /// <summary>Fila del reporte de personal (reporte_personal.rdlc, conjunto de datos "Personal").</summary>
    public class ReportePersonalFila
    {
        public ReportePersonalFila()
        {
        }

        public ReportePersonalFila(string codigoPersona, string codigoExterno, string nombreCompleto,
            string numeroDocumento, string departamento, string cargo, string funcion, string correo,
            string estado, long totalAcademicos, long totalFamiliares)
        {
            CodigoPersona = codigoPersona;
            CodigoExterno = codigoExterno;
            NombreCompleto = nombreCompleto;
            NumeroDocumento = numeroDocumento;
            Departamento = departamento;
            Cargo = cargo;
            Funcion = funcion;
            Correo = correo;
            Estado = estado;
            TotalAcademicos = totalAcademicos;
            TotalFamiliares = totalFamiliares;
        }

        public string CodigoPersona { get; set; }
        public string CodigoExterno { get; set; }
        public string NombreCompleto { get; set; }
        public string NumeroDocumento { get; set; }
        public string Departamento { get; set; }
        public string Cargo { get; set; }
        public string Funcion { get; set; }
        public string Correo { get; set; }
        public string Estado { get; set; }
        public long TotalAcademicos { get; set; }
        public long TotalFamiliares { get; set; }
    }
}
