using System.Collections.Generic;
using System.Data.Entity;
using System.Linq;
using ORM_DOTNET_GR03.Modelo;

namespace ORM_DOTNET_GR03.Repositorio
{
    /// <summary>
    /// Acceso a PEPER_PERSON (personal del hospital).
    /// </summary>
    public class PersonaRepositorio : Repositorio<Persona>
    {
        public PersonaRepositorio(SighContexto contexto) : base(contexto)
        {
        }

        /// <summary>Personas con su departamento y cargo, para la API /api/empleados.</summary>
        public List<Persona> ListarConDepartamento()
        {
            return Conjunto.AsNoTracking()
                .Include(p => p.Departamento)
                .Include(p => p.Cargo)
                .OrderBy(p => p.CodigoPersona)
                .ToList();
        }
    }
}
