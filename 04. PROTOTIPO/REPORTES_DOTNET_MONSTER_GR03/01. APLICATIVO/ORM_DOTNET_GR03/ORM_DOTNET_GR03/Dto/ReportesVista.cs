using System.Collections.Generic;
using ORM_DOTNET_GR03.Modelo;

namespace ORM_DOTNET_GR03.Dto
{
    /// <summary>
    /// Datos que ReporteVistaController envia a la vista Reportes.cshtml: el usuario de la sesion y los
    /// catalogos de departamentos y cargos que alimentan los ComboBox de filtro.
    /// </summary>
    public class ReportesVista
    {
        public Usuario Usuario { get; set; }
        public Persona Persona { get; set; }
        public List<Departamento> Departamentos { get; set; }
        public List<Cargo> Cargos { get; set; }
    }
}
