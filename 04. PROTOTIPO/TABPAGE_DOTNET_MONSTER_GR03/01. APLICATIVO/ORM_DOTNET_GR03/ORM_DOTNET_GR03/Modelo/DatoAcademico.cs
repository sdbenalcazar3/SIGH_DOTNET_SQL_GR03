using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;

namespace ORM_DOTNET_GR03.Modelo
{
    /// <summary>
    /// Registro academico de un empleado (tabla PEACA_ACADEM). La relacion con PEPER_PERSON es 1:N
    /// y la base la protege con ON DELETE CASCADE; aqui solo se guarda la clave foranea.
    /// </summary>
    [Table("PEACA_ACADEM")]
    public class DatoAcademico
    {
        [Key]
        [DatabaseGenerated(DatabaseGeneratedOption.Identity)]
        [Column("PEACA_CODIGO")]
        public long CodigoAcademico { get; set; }

        [Required]
        [Column("PEPER_CODIGO")]
        [StringLength(6)]
        public string CodigoPersona { get; set; }

        [Required]
        [Column("PEACA_NIVEL")]
        [StringLength(60)]
        public string Nivel { get; set; }

        [Required]
        [Column("PEACA_INSTIT")]
        [StringLength(150)]
        public string Institucion { get; set; }

        [Required]
        [Column("PEACA_TITULO")]
        [StringLength(150)]
        public string Titulo { get; set; }
    }
}
