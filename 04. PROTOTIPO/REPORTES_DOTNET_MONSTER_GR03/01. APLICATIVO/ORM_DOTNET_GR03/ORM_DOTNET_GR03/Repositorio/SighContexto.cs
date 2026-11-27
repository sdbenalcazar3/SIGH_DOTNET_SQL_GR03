using System;
using System.Data.Entity;
using System.Data.Entity.ModelConfiguration.Conventions;
using ORM_DOTNET_GR03.Modelo;

namespace ORM_DOTNET_GR03.Repositorio
{
    /// <summary>
    /// Contexto de Entity Framework 6 sobre la base SIGH_GR3 de SQL Server.
    /// Trabaja con tablas existentes: no crea ni migra la base (inicializador nulo),
    /// igual que spring.jpa.hibernate.ddl-auto=none en el proyecto Java.
    /// La cadena de conexion "SighContexto" se define en Web.config.
    /// </summary>
    public class SighContexto : DbContext
    {
        static SighContexto()
        {
            Database.SetInitializer<SighContexto>(null);
        }

        public SighContexto() : base("name=SighContexto")
        {
            // Las consultas cargan solo lo que se pide con Include; asi las entidades se pueden serializar a JSON.
            Configuration.LazyLoadingEnabled = false;
            Configuration.ProxyCreationEnabled = false;
        }

        public DbSet<Genero> Generos { get; set; }
        public DbSet<EstadoCivil> EstadosCiviles { get; set; }
        public DbSet<Departamento> Departamentos { get; set; }
        public DbSet<Cargo> Cargos { get; set; }
        public DbSet<Estado> Estados { get; set; }
        public DbSet<Sistema> Sistemas { get; set; }
        public DbSet<Persona> Personas { get; set; }
        public DbSet<DatoAcademico> DatosAcademicos { get; set; }
        public DbSet<DatoFamiliar> DatosFamiliares { get; set; }
        public DbSet<Usuario> Usuarios { get; set; }
        public DbSet<Perfil> Perfiles { get; set; }
        public DbSet<Opcion> Opciones { get; set; }
        public DbSet<UsuPer> UsuPers { get; set; }
        public DbSet<OpcPer> OpcPers { get; set; }
        public DbSet<TokenRecuperacion> TokensRecuperacion { get; set; }

        protected override void OnModelCreating(DbModelBuilder modelBuilder)
        {
            modelBuilder.HasDefaultSchema("dbo");
            modelBuilder.Conventions.Remove<PluralizingTableNameConvention>();
            modelBuilder.Conventions.Remove<OneToManyCascadeDeleteConvention>();

            // Tipos del DDL SIGH_GR3_DDL_SQLServer.sql: CHAR/VARCHAR (no Unicode) y DATETIME2.
            modelBuilder.Properties<string>().Configure(p => p.IsUnicode(false));
            modelBuilder.Properties<DateTime>().Configure(p => p.HasColumnType("datetime2"));
            modelBuilder.Entity<Persona>().Property(p => p.FechaNacimiento).HasColumnType("date");
            modelBuilder.Entity<DatoFamiliar>().Property(f => f.FechaNacimiento).HasColumnType("date");
            // PEPER_PESO DECIMAL(5,2) y PEPER_ESTATU DECIMAL(4,2) del script 05_tabpage_empleados.sql.
            modelBuilder.Entity<Persona>().Property(p => p.Peso).HasPrecision(5, 2);
            modelBuilder.Entity<Persona>().Property(p => p.Estatura).HasPrecision(4, 2);
        }
    }
}
