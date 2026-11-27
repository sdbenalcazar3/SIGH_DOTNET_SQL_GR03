using System.Collections.Generic;
using ORM_DOTNET_GR03.Modelo;

namespace ORM_DOTNET_GR03.Dto
{
    /// <summary>
    /// Datos que EmpleadoVistaController envia a la vista Empleados.cshtml: usuario de la sesion y los
    /// catalogos que llenan los combos del formulario y de los filtros del modal Listar.
    /// </summary>
    public class EmpleadosVista
    {
        public Usuario Usuario { get; set; }
        public Persona Persona { get; set; }
        public List<Genero> Generos { get; set; }
        public List<EstadoCivil> EstadosCiviles { get; set; }
        public List<Departamento> Departamentos { get; set; }
        public List<Cargo> Cargos { get; set; }
        public List<string> TiposSangre { get; set; }
        public List<string> NivelesAcademicos { get; set; }
        public List<string> Parentescos { get; set; }
    }
}
