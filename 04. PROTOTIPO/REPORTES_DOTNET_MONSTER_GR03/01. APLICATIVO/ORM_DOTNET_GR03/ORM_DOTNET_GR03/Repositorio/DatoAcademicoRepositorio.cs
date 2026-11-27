using System.Collections.Generic;
using System.Linq;
using ORM_DOTNET_GR03.Modelo;

namespace ORM_DOTNET_GR03.Repositorio
{
    /// <summary>Acceso a PEACA_ACADEM (registros academicos de cada empleado).</summary>
    public class DatoAcademicoRepositorio : Repositorio<DatoAcademico>
    {
        public DatoAcademicoRepositorio(SighContexto contexto) : base(contexto)
        {
        }

        public List<DatoAcademico> ListarPorPersona(string codigoPersona)
        {
            return Conjunto.Where(a => a.CodigoPersona == codigoPersona)
                .OrderBy(a => a.CodigoAcademico)
                .ToList();
        }

        /// <summary>Total de registros academicos por empleado (codigo de persona -> total).</summary>
        public Dictionary<string, long> ContarPorPersona()
        {
            return Conjunto.GroupBy(a => a.CodigoPersona)
                .Select(g => new { Codigo = g.Key, Total = g.Count() })
                .ToList()
                .ToDictionary(x => x.Codigo, x => (long)x.Total);
        }

        public void EliminarVarios(IEnumerable<DatoAcademico> registros)
        {
            Conjunto.RemoveRange(registros.ToList());
        }

        public void AgregarVarios(IEnumerable<DatoAcademico> registros)
        {
            Conjunto.AddRange(registros.ToList());
        }
    }
}
