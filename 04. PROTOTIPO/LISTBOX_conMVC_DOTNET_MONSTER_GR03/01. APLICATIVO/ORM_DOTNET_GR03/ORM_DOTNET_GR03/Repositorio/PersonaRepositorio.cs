using System.Collections.Generic;
using System.Data.Entity;
using System.Linq;
using ORM_DOTNET_GR03.Modelo;

namespace ORM_DOTNET_GR03.Repositorio
{
    /// <summary>Departamento distinto donde un cargo tiene personal (fila de la consulta agrupada).</summary>
    public class DepartamentoDeCargo
    {
        public DepartamentoDeCargo(string codigoCargo, string codigoDepartamento, string nombre)
        {
            CodigoCargo = codigoCargo;
            CodigoDepartamento = codigoDepartamento;
            Nombre = nombre;
        }

        public string CodigoCargo { get; private set; }
        public string CodigoDepartamento { get; private set; }
        public string Nombre { get; private set; }
    }

    /// <summary>
    /// Acceso a PEPER_PERSON con las consultas que necesitan el CRUD de departamentos
    /// y el ListBox de cargos.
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

        /// <summary>Personal asignado a un cargo, con su departamento, ordenado por apellidos.</summary>
        public List<Persona> ListarPorCargoOrdenadoPorApellidos(string codigoCargo)
        {
            return Conjunto.AsNoTracking()
                .Include(p => p.Departamento)
                .Where(p => p.CodigoCargo == codigoCargo)
                .OrderBy(p => p.Apellidos)
                .ToList();
        }

        public int ContarPorCargo(string codigoCargo)
        {
            return Conjunto.Count(p => p.CodigoCargo == codigoCargo);
        }

        /// <summary>Total de personal por cargo (codigo del cargo -> total). Evita una consulta por cargo.</summary>
        public Dictionary<string, int> ContarPersonalPorCargo()
        {
            return Conjunto.GroupBy(p => p.CodigoCargo)
                .Select(g => new { Codigo = g.Key, Total = g.Count() })
                .ToList()
                .ToDictionary(x => x.Codigo, x => x.Total);
        }

        /// <summary>Departamentos distintos donde cada cargo tiene personal, ordenados por cargo y departamento.</summary>
        public List<DepartamentoDeCargo> DepartamentosDistintosPorCargo()
        {
            return Conjunto.AsNoTracking()
                .Select(p => new { p.CodigoCargo, p.CodigoDepartamento, Nombre = p.Departamento.Nombre })
                .ToList()
                .Distinct()
                .OrderBy(x => x.CodigoCargo, System.StringComparer.Ordinal)
                .ThenBy(x => x.CodigoDepartamento, System.StringComparer.Ordinal)
                .Select(x => new DepartamentoDeCargo(x.CodigoCargo, x.CodigoDepartamento, x.Nombre))
                .ToList();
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
