using System.Data.Entity;
using System.Linq;
using ORM_DOTNET_GR03.Modelo;

namespace ORM_DOTNET_GR03.Repositorio
{
    /// <summary>
    /// Acceso a SEUSU_USUARI con las busquedas que utiliza el login.
    /// </summary>
    public class UsuarioRepositorio : Repositorio<Usuario>
    {
        public UsuarioRepositorio(SighContexto contexto) : base(contexto)
        {
        }

        /// <summary>Busca por SEUSU_USUARI sin distinguir mayusculas.</summary>
        public Usuario BuscarPorNombreUsuario(string nombreUsuario)
        {
            string valor = nombreUsuario.ToLower();
            return Conjunto.Include(u => u.Estado)
                .FirstOrDefault(u => u.NombreUsuario.ToLower() == valor);
        }

        /// <summary>Carga el estado (SEEST_ESTADO) de un usuario obtenido con BuscarPorId.</summary>
        public void CargarEstado(Usuario usuario)
        {
            Contexto.Entry(usuario).Reference(u => u.Estado).Load();
        }

        /// <summary>Primer usuario cuya persona tiene el correo indicado (PEPER_CORREO).</summary>
        public Usuario BuscarPrimeroPorCorreoPersona(string correo)
        {
            string valor = correo.ToLower();
            return Conjunto.Include(u => u.Persona).Include(u => u.Estado)
                .Where(u => u.Persona.Correo != null && u.Persona.Correo.ToLower() == valor)
                .OrderBy(u => u.CodigoUsuario)
                .FirstOrDefault();
        }

        /// <summary>Usuario con persona, estado, perfiles asignados y permisos de cada perfil.</summary>
        public Usuario BuscarConDetalle(string codigoUsuario)
        {
            return Conjunto.AsNoTracking()
                .Include(u => u.Estado)
                .Include(u => u.Persona.Departamento)
                .Include(u => u.Persona.Cargo)
                .Include(u => u.Asignaciones.Select(a => a.Perfil.Permisos.Select(p => p.Opcion)))
                .FirstOrDefault(u => u.CodigoUsuario == codigoUsuario);
        }
    }
}
