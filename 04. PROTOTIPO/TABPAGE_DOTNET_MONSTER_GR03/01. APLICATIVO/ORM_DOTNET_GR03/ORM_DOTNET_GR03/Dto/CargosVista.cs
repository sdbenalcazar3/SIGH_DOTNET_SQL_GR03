using System.Collections.Generic;
using ORM_DOTNET_GR03.Modelo;

namespace ORM_DOTNET_GR03.Dto
{
    /// <summary>
    /// Datos que CargoVistaController envia a la vista Cargos.cshtml: el usuario de la sesion,
    /// los departamentos (ComboBox de filtro) y los cargos (ListBox inicial).
    /// </summary>
    public class CargosVista
    {
        public Usuario Usuario { get; set; }
        public Persona Persona { get; set; }
        public List<Departamento> Departamentos { get; set; }
        public List<Cargo> Cargos { get; set; }
    }
}
