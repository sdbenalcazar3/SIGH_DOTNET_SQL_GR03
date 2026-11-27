using System.ComponentModel.DataAnnotations;

namespace ORM_DOTNET_GR03.Dto
{
    /// <summary>Registro academico del empleado (PEACA_ACADEM) tal como viaja en el JSON de la ficha.</summary>
    public class DatoAcademicoDto
    {
        public long? CodigoAcademico { get; set; }

        [Required, StringLength(60)]
        public string Nivel { get; set; }

        [Required, StringLength(150)]
        public string Institucion { get; set; }

        [Required, StringLength(150)]
        public string Titulo { get; set; }
    }
}
