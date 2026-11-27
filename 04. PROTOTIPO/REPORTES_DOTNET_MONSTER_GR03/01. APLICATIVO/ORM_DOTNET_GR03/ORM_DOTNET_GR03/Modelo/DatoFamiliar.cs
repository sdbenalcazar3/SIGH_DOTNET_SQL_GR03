using System;
using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;

namespace ORM_DOTNET_GR03.Modelo
{
    /// <summary>
    /// Registro familiar de un empleado (tabla PEFAM_FAMILI). Relacion 1:N con PEPER_PERSON.
    /// </summary>
    [Table("PEFAM_FAMILI")]
    public class DatoFamiliar
    {
        [Key]
        [DatabaseGenerated(DatabaseGeneratedOption.Identity)]
        [Column("PEFAM_CODIGO")]
        public long CodigoFamiliar { get; set; }

        [Required]
        [Column("PEPER_CODIGO")]
        [StringLength(6)]
        public string CodigoPersona { get; set; }

        [Required]
        [Column("PEFAM_PARENT")]
        [StringLength(60)]
        public string Parentesco { get; set; }

        [Required]
        [Column("PEFAM_APELLI")]
        [StringLength(150)]
        public string Apellidos { get; set; }

        [Required]
        [Column("PEFAM_NOMBRE")]
        [StringLength(150)]
        public string Nombres { get; set; }

        [Column("PEFAM_FECNAC")]
        public DateTime? FechaNacimiento { get; set; }
    }
}
