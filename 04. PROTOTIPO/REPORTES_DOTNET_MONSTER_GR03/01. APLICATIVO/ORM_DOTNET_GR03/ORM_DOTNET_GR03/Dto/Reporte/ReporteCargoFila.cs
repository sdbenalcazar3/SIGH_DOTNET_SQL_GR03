namespace ORM_DOTNET_GR03.Dto.Reporte
{
    /// <summary>Fila del reporte de cargos (reporte_cargos.rdlc, conjunto de datos "Cargos").</summary>
    public class ReporteCargoFila
    {
        public ReporteCargoFila()
        {
        }

        public ReporteCargoFila(string codigoCargo, string nombre, string estado, long totalPersonal,
            string departamentos)
        {
            CodigoCargo = codigoCargo;
            Nombre = nombre;
            Estado = estado;
            TotalPersonal = totalPersonal;
            Departamentos = departamentos;
        }

        public string CodigoCargo { get; set; }
        public string Nombre { get; set; }
        public string Estado { get; set; }
        public long TotalPersonal { get; set; }
        public string Departamentos { get; set; }
    }
}
