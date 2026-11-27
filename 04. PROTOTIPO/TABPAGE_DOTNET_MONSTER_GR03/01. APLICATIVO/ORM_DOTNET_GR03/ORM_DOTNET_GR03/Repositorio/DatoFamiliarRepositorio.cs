using System.Collections.Generic;
using System.Linq;
using ORM_DOTNET_GR03.Modelo;

namespace ORM_DOTNET_GR03.Repositorio
{
    /// <summary>Acceso a PEFAM_FAMILI (registros familiares de cada empleado).</summary>
    public class DatoFamiliarRepositorio : Repositorio<DatoFamiliar>
    {
        public DatoFamiliarRepositorio(SighContexto contexto) : base(contexto)
        {
        }

        public List<DatoFamiliar> ListarPorPersona(string codigoPersona)
        {
            return Conjunto.Where(f => f.CodigoPersona == codigoPersona)
                .OrderBy(f => f.CodigoFamiliar)
                .ToList();
        }

        /// <summary>Total de registros familiares por empleado (codigo de persona -> total).</summary>
        public Dictionary<string, long> ContarPorPersona()
        {
            return Conjunto.GroupBy(f => f.CodigoPersona)
                .Select(g => new { Codigo = g.Key, Total = g.Count() })
                .ToList()
                .ToDictionary(x => x.Codigo, x => (long)x.Total);
        }

        public void EliminarVarios(IEnumerable<DatoFamiliar> registros)
        {
            Conjunto.RemoveRange(registros.ToList());
        }

        public void AgregarVarios(IEnumerable<DatoFamiliar> registros)
        {
            Conjunto.AddRange(registros.ToList());
        }
    }
}
