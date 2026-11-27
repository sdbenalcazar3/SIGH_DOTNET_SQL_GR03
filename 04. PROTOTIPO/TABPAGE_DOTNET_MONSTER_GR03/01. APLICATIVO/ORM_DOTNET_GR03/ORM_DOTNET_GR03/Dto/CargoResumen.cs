using System.Collections.Generic;

namespace ORM_DOTNET_GR03.Dto
{
    /// <summary>
    /// Fila del ListBox de cargos: datos de PECAR_CARGO, total de personal y departamentos donde se ocupa el cargo.
    /// </summary>
    public class CargoResumen
    {
        public CargoResumen(string codigoCargo, string nombre, bool? activo, long personal, List<string> departamentos)
        {
            CodigoCargo = codigoCargo;
            Nombre = nombre;
            Activo = activo;
            Personal = personal;
            Departamentos = departamentos;
        }

        public string CodigoCargo { get; private set; }
        public string Nombre { get; private set; }
        public bool? Activo { get; private set; }
        public long Personal { get; private set; }
        public List<string> Departamentos { get; private set; }
    }
}
