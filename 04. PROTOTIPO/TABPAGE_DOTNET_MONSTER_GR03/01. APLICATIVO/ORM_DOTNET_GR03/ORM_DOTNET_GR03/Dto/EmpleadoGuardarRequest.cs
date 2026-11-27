using System.Collections.Generic;
using System.ComponentModel.DataAnnotations;

namespace ORM_DOTNET_GR03.Dto
{
    /// <summary>Solicitud de alta o actualizacion atomica de la ficha completa (maestro + detalles).</summary>
    public class EmpleadoGuardarRequest
    {
        [Required, StringLength(6)]
        public string CodigoPersona { get; set; }

        [StringLength(10)]
        public string CodigoExterno { get; set; }

        [Required, StringLength(150)]
        public string Apellidos { get; set; }

        [Required, StringLength(255)]
        public string Nombres { get; set; }

        [Required, StringLength(255)]
        public string Funcion { get; set; }

        [StringLength(255)]
        public string Habilitacion { get; set; }

        [Required]
        public bool? Activo { get; set; }

        [StringLength(30)]
        public string TipoDocumento { get; set; }

        [StringLength(30)]
        public string NumeroDocumento { get; set; }

        /// <summary>yyyy-MM-dd (opcional).</summary>
        public string FechaNacimiento { get; set; }

        [StringLength(30)]
        public string Telefono { get; set; }

        [StringLength(150)]
        public string Correo { get; set; }

        [StringLength(1)]
        public string CodigoGenero { get; set; }

        [StringLength(1)]
        public string CodigoEstadoCivil { get; set; }

        [StringLength(5)]
        public string TipoSangre { get; set; }

        [Range(20.0, 300.0)]
        public decimal? Peso { get; set; }

        [Range(0.5, 2.5)]
        public decimal? Estatura { get; set; }

        [Required, StringLength(3)]
        public string CodigoDepartamento { get; set; }

        [Required, StringLength(3)]
        public string CodigoCargo { get; set; }

        public List<DatoAcademicoDto> Academicos { get; set; }

        public List<DatoFamiliarDto> Familiares { get; set; }
    }
}
