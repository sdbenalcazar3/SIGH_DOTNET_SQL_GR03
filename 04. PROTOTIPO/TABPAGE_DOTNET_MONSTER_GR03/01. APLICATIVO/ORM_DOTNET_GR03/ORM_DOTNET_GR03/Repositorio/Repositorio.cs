using System.Collections.Generic;
using System.Data.Entity;
using System.Linq;

namespace ORM_DOTNET_GR03.Repositorio
{
    /// <summary>
    /// Repositorio generico sobre un DbSet de Entity Framework. Cumple el papel de JpaRepository
    /// en el proyecto Java: listar, buscar por clave, agregar, eliminar y guardar cambios.
    /// </summary>
    public class Repositorio<T> where T : class
    {
        protected readonly SighContexto Contexto;
        protected readonly DbSet<T> Conjunto;

        public Repositorio(SighContexto contexto)
        {
            Contexto = contexto;
            Conjunto = contexto.Set<T>();
        }

        public virtual List<T> ListarTodos()
        {
            return Conjunto.ToList();
        }

        public virtual T BuscarPorId(object id)
        {
            return id == null ? null : Conjunto.Find(id);
        }

        public bool Existe(object id)
        {
            return BuscarPorId(id) != null;
        }

        public IQueryable<T> Consultar()
        {
            return Conjunto;
        }

        public void Agregar(T entidad)
        {
            Conjunto.Add(entidad);
        }

        /// <summary>Copia los valores de la entidad recibida sobre la entidad que ya esta en el contexto.</summary>
        public void Actualizar(T existente, T nuevosValores)
        {
            Contexto.Entry(existente).CurrentValues.SetValues(nuevosValores);
        }

        public void Eliminar(T entidad)
        {
            Conjunto.Remove(entidad);
        }

        public int GuardarCambios()
        {
            return Contexto.SaveChanges();
        }

        /// <summary>
        /// Abre una transaccion para que una operacion de varias tablas (ficha maestro-detalle) sea atomica:
        /// si no se llama Commit, al liberarla se revierte todo.
        /// </summary>
        public DbContextTransaction IniciarTransaccion()
        {
            return Contexto.Database.BeginTransaction();
        }
    }
}
