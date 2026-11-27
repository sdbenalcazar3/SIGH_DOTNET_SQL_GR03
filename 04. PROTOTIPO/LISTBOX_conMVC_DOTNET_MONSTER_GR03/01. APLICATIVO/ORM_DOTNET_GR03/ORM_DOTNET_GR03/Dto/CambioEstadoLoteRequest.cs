using System.Collections.Generic;

namespace ORM_DOTNET_GR03.Dto
{
    /// <summary>Solicitud para activar o inactivar varios cargos seleccionados en el ListBox.</summary>
    public class CambioEstadoLoteRequest
    {
        public List<string> Codigos { get; set; }
        public bool? Activo { get; set; }
    }
}
