using System.ComponentModel.DataAnnotations;

namespace ORM_DOTNET_GR03.Dto
{
    /// <summary>
    /// Registro familiar del empleado (PEFAM_FAMILI). La fecha viaja como texto yyyy-MM-dd,
    /// igual que LocalDate en el proyecto Java.
    /// </summary>
    public class DatoFamiliarDto
    {
        public long? CodigoFamiliar { get; set; }

        [Required, StringLength(60)]
        public string Parentesco { get; set; }

        [Required, StringLength(150)]
        public string Apellidos { get; set; }

        [Required, StringLength(150)]
        public string Nombres { get; set; }

        public string FechaNacimiento { get; set; }
    }
}
