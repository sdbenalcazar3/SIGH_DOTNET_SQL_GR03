namespace ORM_DOTNET_GR03.Dto.Reporte
{
    /// <summary>Fila del reporte de departamentos (reporte_departamentos.rdlc, conjunto de datos "Departamentos").</summary>
    public class ReporteDepartamentoFila
    {
        public ReporteDepartamentoFila()
        {
        }

        public ReporteDepartamentoFila(string codigoDepartamento, string nombre, string estado, long totalPersonal)
        {
            CodigoDepartamento = codigoDepartamento;
            Nombre = nombre;
            Estado = estado;
            TotalPersonal = totalPersonal;
        }

        public string CodigoDepartamento { get; set; }
        public string Nombre { get; set; }
        public string Estado { get; set; }
        public long TotalPersonal { get; set; }
    }
}
