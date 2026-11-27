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

        // ------------------------------------------------------------------ TabPage de empleados

        /// <summary>
        /// Listado filtrable del modal Listar y del navegador de registros, ordenado por codigo.
        /// texto: ya en minusculas y sin comodines (vacio no filtra); departamento y cargo: codigo exacto o vacio;
        /// activo: null no filtra. El texto se busca en codigo, codigo externo, nombres, apellidos,
        /// "nombres apellidos", "apellidos nombres" y documento.
        /// </summary>
        public List<Persona> Filtrar(string texto, string departamento, string cargo, bool? activo)
        {
            IQueryable<Persona> consulta = Conjunto.AsNoTracking()
                .Include(p => p.Departamento)
                .Include(p => p.Cargo);
            if (activo.HasValue)
            {
                bool valor = activo.Value;
                consulta = consulta.Where(p => p.Activo == valor);
            }
            if (departamento.Length > 0)
            {
                consulta = consulta.Where(p => p.CodigoDepartamento == departamento);
            }
            if (cargo.Length > 0)
            {
                consulta = consulta.Where(p => p.CodigoCargo == cargo);
            }
            if (texto.Length > 0)
            {
                // Contains se traduce a LIKE con los comodines del usuario ya escapados por EF.
                consulta = consulta.Where(p => p.CodigoPersona.Contains(texto)
                    || p.CodigoExterno.Contains(texto)
                    || p.Nombres.Contains(texto)
                    || p.Apellidos.Contains(texto)
                    || (p.Nombres + " " + p.Apellidos).Contains(texto)
                    || (p.Apellidos + " " + p.Nombres).Contains(texto)
                    || p.NumeroDocumento.Contains(texto));
            }
            return consulta.OrderBy(p => p.CodigoPersona).ToList();
        }

        /// <summary>Codigos correlativos candidatos (Pnnnnn); el servicio valida el patron exacto ^P\d{5}$.</summary>
        public List<string> CodigosCorrelativos()
        {
            return Conjunto.Where(p => p.CodigoPersona.StartsWith("P") && p.CodigoPersona.Length == 6)
                .Select(p => p.CodigoPersona)
                .ToList();
        }

        /// <summary>Cuentas de usuario (SEUSU_USUARI) asociadas al empleado: bloquean su eliminacion.</summary>
        public int ContarUsuariosPorPersona(string codigoPersona)
        {
            return Contexto.Usuarios.Count(u => u.CodigoPersona == codigoPersona);
        }

        /// <summary>Unicidad del codigo externo (sin distinguir mayusculas en SQL Server), excluyendo al propio empleado.</summary>
        public bool ExisteCodigoExterno(string codigoExterno, string codigoPersona)
        {
            return Conjunto.Any(p => p.CodigoExterno == codigoExterno && p.CodigoPersona != codigoPersona);
        }

        public bool ExisteNumeroDocumento(string numeroDocumento, string codigoPersona)
        {
            return Conjunto.Any(p => p.NumeroDocumento == numeroDocumento && p.CodigoPersona != codigoPersona);
        }

        public bool ExisteCorreo(string correo, string codigoPersona)
        {
            return Conjunto.Any(p => p.Correo == correo && p.CodigoPersona != codigoPersona);
        }
    }
}
