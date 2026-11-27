using System;
using System.Data.Entity;
using System.Linq;
using ORM_DOTNET_GR03.Modelo;

namespace ORM_DOTNET_GR03.Repositorio
{
    /// <summary>
    /// Acceso a SETOK_RECUPE (enlaces de recuperacion de clave).
    /// </summary>
    public class TokenRecuperacionRepositorio : Repositorio<TokenRecuperacion>
    {
        public TokenRecuperacionRepositorio(SighContexto contexto) : base(contexto)
        {
        }

        public TokenRecuperacion BuscarPorToken(string token)
        {
            return Conjunto.Include(t => t.Usuario).FirstOrDefault(t => t.Token == token);
        }

        /// <summary>Solicitudes realizadas por el usuario despues de la fecha indicada.</summary>
        public int ContarPorUsuarioDesde(string codigoUsuario, DateTime desde)
        {
            return Conjunto.Count(t => t.CodigoUsuario == codigoUsuario && t.FechaCreacion > desde);
        }
    }
}
