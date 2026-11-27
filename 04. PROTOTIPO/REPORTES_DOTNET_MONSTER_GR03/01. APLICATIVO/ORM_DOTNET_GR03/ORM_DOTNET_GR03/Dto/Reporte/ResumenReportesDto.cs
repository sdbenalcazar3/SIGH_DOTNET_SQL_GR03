namespace ORM_DOTNET_GR03.Dto.Reporte
{
    /// <summary>
    /// Indicadores agregados (KPIs) que devuelve GET /api/reportes/resumen para las tarjetas
    /// superiores de la vista de reportes.
    /// </summary>
    public class ResumenReportesDto
    {
        public ResumenReportesDto(long totalDepartamentos, long departamentosActivos, long totalCargos,
            long cargosActivos, long totalPersonal, long personalActivo)
        {
            TotalDepartamentos = totalDepartamentos;
            DepartamentosActivos = departamentosActivos;
            TotalCargos = totalCargos;
            CargosActivos = cargosActivos;
            TotalPersonal = totalPersonal;
            PersonalActivo = personalActivo;
        }

        public long TotalDepartamentos { get; private set; }
        public long DepartamentosActivos { get; private set; }
        public long TotalCargos { get; private set; }
        public long CargosActivos { get; private set; }
        public long TotalPersonal { get; private set; }
        public long PersonalActivo { get; private set; }
    }
}
