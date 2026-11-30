using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Options;
using ProyectoBackend.Model;
using ProyectoBackend.Options;

namespace ProyectoBackend.Database
{
    public class AppDbContext : DbContext
    {
        private readonly IOptionsMonitor<ConfigModel> _config;

        // El constructor recibe la configuración (patrón options), no DbContextOptions
        public AppDbContext(IOptionsMonitor<ConfigModel> config)
        {
            _config = config;
        }

        public DbSet<Titulo> Titulos { get; set; } = default!;
        public DbSet<Genero> Generos { get; set; } = default!;
        public DbSet<Pais> Paises { get; set; } = default!;
        public DbSet<Persona> Personas { get; set; } = default!;
        public DbSet<TituloGenero> TituloGeneros { get; set; } = default!;
        public DbSet<TituloPais> TituloPaises { get; set; } = default!;
        public DbSet<TituloPersona> TituloPersonas { get; set; } = default!;

        protected override void OnConfiguring(DbContextOptionsBuilder optionsBuilder)
        {
            // La cadena sale de appsettings.json (o de la variable de entorno en Docker)
            string connectionString = _config.CurrentValue.CadenaConexionMysql;
            optionsBuilder.UseMySql(connectionString,
                new MySqlServerVersion(new Version(8, 0, 0)));
        }

        protected override void OnModelCreating(ModelBuilder b)
        {
            b.Entity<Titulo>(e =>
            {
                e.HasDiscriminator(x => x.Tipo)
                    .HasValue<Pelicula>("Movie")
                    .HasValue<Serie>("TV Show");
                e.HasIndex(x => x.CodigoOriginal).IsUnique();
                e.Property(x => x.CodigoOriginal).HasMaxLength(10).IsRequired();
                e.Property(x => x.Tipo).HasMaxLength(20).IsRequired();
                e.Property(x => x.Nombre).HasMaxLength(250).IsRequired();
                e.Property(x => x.Clasificacion).HasMaxLength(20);
                e.Property(x => x.Duracion).HasMaxLength(30);
                e.Property(x => x.Descripcion).HasMaxLength(500);
            });

            b.Entity<Genero>(e =>
            {
                e.HasIndex(x => x.Nombre).IsUnique();
                e.Property(x => x.Nombre).HasMaxLength(100).IsRequired();
            });

            b.Entity<Pais>(e =>
            {
                e.HasIndex(x => x.Nombre).IsUnique();
                e.Property(x => x.Nombre).HasMaxLength(150).IsRequired();
            });

            b.Entity<Persona>(e =>
            {
                e.HasIndex(x => x.Nombre);   // no único: MySQL no distingue acentos
                e.Property(x => x.Nombre).HasMaxLength(200).IsRequired();
            });

            b.Entity<TituloGenero>().HasKey(x => new { x.TituloId, x.GeneroId });
            b.Entity<TituloPais>().HasKey(x => new { x.TituloId, x.PaisId });
            b.Entity<TituloPersona>(e =>
            {
                e.HasKey(x => new { x.TituloId, x.PersonaId, x.Rol });
                e.Property(x => x.Rol).HasConversion<string>().HasMaxLength(10);
            });
        }
    }
}