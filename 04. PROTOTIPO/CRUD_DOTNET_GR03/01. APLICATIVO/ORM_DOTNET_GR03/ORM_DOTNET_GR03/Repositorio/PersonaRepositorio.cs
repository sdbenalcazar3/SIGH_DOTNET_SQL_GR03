using System.Collections.Generic;
using System.Data.Entity;
using System.Linq;
using ORM_DOTNET_GR03.Modelo;

namespace ORM_DOTNET_GR03.Repositorio
{
    /// <summary>
    /// Acceso a PEPER_PERSON con las consultas que necesita el CRUD de departamentos.
    /// </summary>
    public class PersonaRepositorio : Repositorio<Persona>
    {
        public PersonaRepositorio(SighContexto contexto) : base(contexto)
        {
        }

        /// <summary>Personal asignado a un departamento, con su cargo, ordenado por apellidos.</summary>
        public List<Persona> ListarPorDepartamentoOrdenadoPorApellidos(string codigoDepartamento)
        {
            return Conjunto.AsNoTracking()
                .Include(p => p.Cargo)
                .Where(p => p.CodigoDepartamento == codigoDepartamento)
                .OrderBy(p => p.Apellidos)
                .ToList();
        }

        public int ContarPorDepartamento(string codigoDepartamento)
        {
            return Conjunto.Count(p => p.CodigoDepartamento == codigoDepartamento);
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
