using System.Collections.Generic;
using System.Linq;
using ORM_DOTNET_GR03.Modelo;

namespace ORM_DOTNET_GR03.Repositorio
{
    /// <summary>
    /// Acceso a PECAR_CARGO. Ademas de las operaciones del repositorio generico ofrece el filtrado
    /// combinado del ListBox (texto, estado y departamento) y las consultas del mantenimiento de cargos.
    /// </summary>
    public class CargoRepositorio : Repositorio<Cargo>
    {
        /// <summary>Valor del filtro de departamento que selecciona los cargos sin personal en PEPER_PERSON.</summary>
        public const string SIN_PERSONAL = "SIN_PERSONAL";

        public CargoRepositorio(SighContexto contexto) : base(contexto)
        {
        }

        /// <summary>
        /// Filtrado combinado del ListBox.
        /// texto: patron en minusculas que se busca en codigo o nombre (nulo = sin filtro; EF escapa % y _).
        /// todosEstados: true ignora el parametro activo.
        /// departamento: "" = todos, SIN_PERSONAL = cargos sin personal, otro valor = codigo PEDEP_CODIGO
        /// (cargos ocupados por personal de ese departamento).
        /// </summary>
        public List<Cargo> Filtrar(string texto, bool todosEstados, bool activo, string departamento)
        {
            IQueryable<Cargo> consulta = Conjunto.AsNoTracking();
            IQueryable<Persona> personas = Contexto.Personas;

            if (!todosEstados)
            {
                consulta = consulta.Where(c => c.Activo == activo);
            }
            if (!string.IsNullOrEmpty(texto))
            {
                consulta = consulta.Where(c => c.CodigoCargo.ToLower().Contains(texto)
                                            || c.Nombre.ToLower().Contains(texto));
            }
            if (departamento == SIN_PERSONAL)
            {
                consulta = consulta.Where(c => !personas.Any(p => p.CodigoCargo == c.CodigoCargo));
            }
            else if (!string.IsNullOrEmpty(departamento))
            {
                consulta = consulta.Where(c => personas.Any(p => p.CodigoCargo == c.CodigoCargo
                                                              && p.CodigoDepartamento == departamento));
            }
            return consulta.OrderBy(c => c.CodigoCargo).ToList();
        }

        /// <summary>Unicidad de nombre sin distinguir mayusculas, excluyendo el propio cargo en una edicion.</summary>
        public bool ExisteNombre(string nombre, string codigoExcluido)
        {
            string valor = nombre.ToLower();
            return Conjunto.Any(c => c.Nombre.ToLower() == valor && c.CodigoCargo != codigoExcluido);
        }

        /// <summary>Todos los codigos; el servicio valida el patron correlativo exacto ^C\d{2}$.</summary>
        public List<string> ListarCodigos()
        {
            return Conjunto.Select(c => c.CodigoCargo).ToList();
        }

        /// <summary>Cargos (con seguimiento de cambios) cuyos codigos estan en la lista.</summary>
        public List<Cargo> BuscarVarios(List<string> codigos)
        {
            return Conjunto.Where(c => codigos.Contains(c.CodigoCargo)).ToList();
        }
    }
}
