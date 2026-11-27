using System.Collections.Generic;

namespace ORM_DOTNET_GR03.Dto
{
    /// <summary>Ficha completa del empleado para las 3 pestanas del TabPage (PEPER_PERSON + hijos).</summary>
    public class EmpleadoDetalle
    {
        public string CodigoPersona { get; set; }
        public string CodigoExterno { get; set; }
        public string Apellidos { get; set; }
        public string Nombres { get; set; }
        public string Foto { get; set; }
        public string Funcion { get; set; }
        public string Habilitacion { get; set; }
        public bool? Activo { get; set; }
        public string TipoDocumento { get; set; }
        public string NumeroDocumento { get; set; }
        public string FechaNacimiento { get; set; }
        public string Telefono { get; set; }
        public string Correo { get; set; }
        public string CodigoGenero { get; set; }
        public string Genero { get; set; }
        public string CodigoEstadoCivil { get; set; }
        public string EstadoCivil { get; set; }
        public string TipoSangre { get; set; }
        public decimal? Peso { get; set; }
        public decimal? Estatura { get; set; }
        public string CodigoDepartamento { get; set; }
        public string Departamento { get; set; }
        public string CodigoCargo { get; set; }
        public string Cargo { get; set; }
        public bool TieneUsuario { get; set; }
        public List<DatoAcademicoDto> Academicos { get; set; }
        public List<DatoFamiliarDto> Familiares { get; set; }
    }
}
