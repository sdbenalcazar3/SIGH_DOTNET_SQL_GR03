using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;

namespace ORM_DOTNET_GR03.Modelo
{
    /// <summary>
    /// Entidad de la tabla PECAR_CARGO (CARGO) de SIGH_GR3.
    /// </summary>
    [Table("PECAR_CARGO")]
    public class Cargo
    {
        [Key]
        [Column("PECAR_CODIGO")]
        [Required(ErrorMessage = "El codigo es obligatorio.")]
        [StringLength(3)]
        public string CodigoCargo { get; set; }

        [Required(ErrorMessage = "El nombre es obligatorio.")]
        [Column("PECAR_NOMBRE")]
        [StringLength(100)]
        public string Nombre { get; set; }

        [Required(ErrorMessage = "El estado es obligatorio.")]
        [Column("PECAR_ACTIVO")]
        public bool? Activo { get; set; }
    }
}
