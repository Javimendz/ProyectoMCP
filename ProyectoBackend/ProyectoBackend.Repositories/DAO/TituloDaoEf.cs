using Microsoft.EntityFrameworkCore;
using ProyectoBackend.Database;

using ProyectoBackend.Model.DTO;

namespace ProyectoBackend.Model.DAO
{
    public class TituloDaoEf : ITituloDAO
    {
        private readonly AppDbContext _db;
        public TituloDaoEf(AppDbContext db) => _db = db;

        // Consulta base con las tres relaciones cargadas
        private IQueryable<Titulo> ConRelaciones() => _db.Titulos
            .Include(t => t.TituloGeneros).ThenInclude(x => x.Genero)
            .Include(t => t.TituloPaises).ThenInclude(x => x.Pais)
            .Include(t => t.TituloPersonas).ThenInclude(x => x.Persona)
            .AsSplitQuery();

        // Lectura (LINQ) 

        public async Task<PaginaDTO<TituloDTO>> ObtenerPaginaAsync(int pagina, int tamano, string? buscar)
        {
            pagina = Math.Max(1, pagina);
            tamano = Math.Clamp(tamano, 1, 200);

            var q = _db.Titulos.AsNoTracking().AsQueryable();
            if (!string.IsNullOrWhiteSpace(buscar))
                q = q.Where(t => t.Nombre.Contains(buscar));

            int total = await q.CountAsync();

            var ids = await q.OrderBy(t => t.Id)
                             .Skip((pagina - 1) * tamano).Take(tamano)
                             .Select(t => t.Id).ToListAsync();

            var titulos = await ConRelaciones().AsNoTracking()
                                .Where(t => ids.Contains(t.Id))
                                .OrderBy(t => t.Id)
                                .ToListAsync();

            return new PaginaDTO<TituloDTO>
            {
                Items = titulos.Select(ToDTO).ToList(),
                Total = total,
                Pagina = pagina,
                Tamano = tamano
            };
        }

        public async Task<TituloDTO?> ObtenerPorIdAsync(int id)
        {
            var t = await ConRelaciones().AsNoTracking().FirstOrDefaultAsync(x => x.Id == id);
            return t is null ? null : ToDTO(t);
        }

        public async Task<List<TituloDTO>> ObtenerTodosAsync()
        {
            var lista = await ConRelaciones().AsNoTracking().OrderBy(t => t.Id).ToListAsync();
            return lista.Select(ToDTO).ToList();
        }

        public Task<int> ContarAsync() => _db.Titulos.CountAsync();

        // Escritura 

        public async Task<TituloDTO> InsertAsync(TituloDTO dto)
        {
            await using var tx = await _db.Database.BeginTransactionAsync();

            dto.CodigoOriginal = string.IsNullOrWhiteSpace(dto.CodigoOriginal)
                ? NuevoCodigo()
                : dto.CodigoOriginal.Trim();

            // Mismo comportamiento que el DAO de memoria: código repetido -> InvalidOperationException
            if (await _db.Titulos.AnyAsync(x => x.CodigoOriginal == dto.CodigoOriginal))
                throw new InvalidOperationException($"Ya existe el título {dto.CodigoOriginal}.");

            var t = NuevoTitulo(dto);
            _db.Titulos.Add(t);
            await _db.SaveChangesAsync();           // genera el Id

            await VincularAsync(t.Id, dto);
            await tx.CommitAsync();

            dto.Id = t.Id;
            return dto;
        }

        public async Task<bool> UpdateAsync(TituloDTO dto)
        {
            await using var tx = await _db.Database.BeginTransactionAsync();

            var t = await _db.Titulos.FirstOrDefaultAsync(x => x.Id == dto.Id);
            if (t is null) return false;

            t.Tipo = dto.Tipo;                      // el CodigoOriginal no se modifica
            t.Nombre = dto.Nombre;
            t.FechaAlta = dto.FechaAlta;
            t.AnioEstreno = dto.AnioEstreno;
            t.Clasificacion = dto.Clasificacion;
            t.Duracion = dto.Duracion;
            t.Descripcion = dto.Descripcion;
            await _db.SaveChangesAsync();

            // Se rehacen las relaciones: se borran las antiguas y se crean las nuevas
            await _db.TituloGeneros.Where(x => x.TituloId == dto.Id).ExecuteDeleteAsync();
            await _db.TituloPaises.Where(x => x.TituloId == dto.Id).ExecuteDeleteAsync();
            await _db.TituloPersonas.Where(x => x.TituloId == dto.Id).ExecuteDeleteAsync();
            await VincularAsync(dto.Id, dto);

            await tx.CommitAsync();
            return true;
        }

        public async Task<bool> DeleteAsync(int id)
        {
            // Las filas de las tablas intermedias se borran en cascada (clave foránea)
            int n = await _db.Titulos.Where(t => t.Id == id).ExecuteDeleteAsync();
            return n > 0;
        }

        // Carga masiva (CSV o migración desde memoria)
        public async Task<int> ImportarAsync(IEnumerable<TituloDTO> titulos)
        {
            // 1) Descarta los que ya existen
            var existentes = (await _db.Titulos.AsNoTracking()
                                       .Select(t => t.CodigoOriginal).ToListAsync())
                             .ToHashSet(StringComparer.OrdinalIgnoreCase);
            var nuevos = new List<TituloDTO>();
            foreach (var t in titulos)
            {
                string codigo = string.IsNullOrWhiteSpace(t.CodigoOriginal) ? NuevoCodigo() : t.CodigoOriginal.Trim();
                if (existentes.Add(codigo))
                {
                    t.CodigoOriginal = codigo;
                    nuevos.Add(t);
                }
            }
            if (nuevos.Count == 0) return 0;

            // 2) Asegura los catálogos con un solo guardado cada uno
            var idGeneros = await AsegurarCatalogoAsync(_db.Generos, nuevos.SelectMany(t => t.Generos),
                n => new Genero { Nombre = n }, g => g.Nombre, g => g.Id);
            var idPaises = await AsegurarCatalogoAsync(_db.Paises, nuevos.SelectMany(t => t.Paises),
                n => new Pais { Nombre = n }, p => p.Nombre, p => p.Id);
            var idPersonas = await AsegurarCatalogoAsync(_db.Personas,
                nuevos.SelectMany(t => t.Directores.Concat(t.Reparto)),
                n => new Persona { Nombre = n }, p => p.Nombre, p => p.Id);

            // 3) Inserta los títulos por lotes, con las relaciones por clave foránea
            int total = 0;
            foreach (var lote in nuevos.Chunk(500))
            {
                var entidades = lote.Select(d =>
                {
                    var t = NuevoTitulo(d);
                    foreach (var g in Limpiar(d.Generos))
                        t.TituloGeneros.Add(new TituloGenero { GeneroId = idGeneros[g] });
                    foreach (var p in Limpiar(d.Paises))
                        t.TituloPaises.Add(new TituloPais { PaisId = idPaises[p] });
                    foreach (var p in Limpiar(d.Directores))
                        t.TituloPersonas.Add(new TituloPersona { PersonaId = idPersonas[p], Rol = RolPersona.Director });
                    foreach (var p in Limpiar(d.Reparto))
                        t.TituloPersonas.Add(new TituloPersona { PersonaId = idPersonas[p], Rol = RolPersona.Actor });
                    return t;
                }).ToList();

                _db.Titulos.AddRange(entidades);
                await _db.SaveChangesAsync();
                _db.ChangeTracker.Clear();          // libera memoria entre lotes
                total += entidades.Count;
            }
            return total;
        }

        // ================= Auxiliares =================

        // Crea las filas de catálogo que falten y devuelve nombre -> Id
        private async Task<Dictionary<string, int>> AsegurarCatalogoAsync<T>(
            DbSet<T> set, IEnumerable<string> nombres,
            Func<string, T> crear, Func<T, string> nombreDe, Func<T, int> idDe) where T : class
        {
            var dic = new Dictionary<string, int>(SinAcentos);
            foreach (var e in await set.AsNoTracking().ToListAsync())
                dic[nombreDe(e)] = idDe(e);

            var faltan = Limpiar(nombres).Where(n => !dic.ContainsKey(n)).Select(crear).ToList();
            if (faltan.Count > 0)
            {
                set.AddRange(faltan);
                await _db.SaveChangesAsync();
                foreach (var e in faltan) dic[nombreDe(e)] = idDe(e);
                _db.ChangeTracker.Clear();
            }
            return dic;
        }

        // Relaciones de un solo título (alta y edición): busca o crea cada nombre
        private async Task VincularAsync(int tituloId, TituloDTO dto)
        {
            foreach (var n in Limpiar(dto.Generos))
            {
                var g = await _db.Generos.FirstOrDefaultAsync(x => x.Nombre == n);
                if (g is null) { g = new Genero { Nombre = n }; _db.Generos.Add(g); await _db.SaveChangesAsync(); }
                _db.TituloGeneros.Add(new TituloGenero { TituloId = tituloId, GeneroId = g.Id });
            }
            foreach (var n in Limpiar(dto.Paises))
            {
                var p = await _db.Paises.FirstOrDefaultAsync(x => x.Nombre == n);
                if (p is null) { p = new Pais { Nombre = n }; _db.Paises.Add(p); await _db.SaveChangesAsync(); }
                _db.TituloPaises.Add(new TituloPais { TituloId = tituloId, PaisId = p.Id });
            }
            foreach (var (n, rol) in Limpiar(dto.Directores).Select(x => (x, RolPersona.Director))
                                     .Concat(Limpiar(dto.Reparto).Select(x => (x, RolPersona.Actor))))
            {
                var p = await _db.Personas.FirstOrDefaultAsync(x => x.Nombre == n);
                if (p is null) { p = new Persona { Nombre = n }; _db.Personas.Add(p); await _db.SaveChangesAsync(); }
                _db.TituloPersonas.Add(new TituloPersona { TituloId = tituloId, PersonaId = p.Id, Rol = rol });
            }
            await _db.SaveChangesAsync();
        }

        private static Titulo NuevoTitulo(TituloDTO d)
        {
            Titulo titulo = string.Equals(d.Tipo, "TV Show", StringComparison.OrdinalIgnoreCase)
                ? new Serie()
                : new Pelicula();

            titulo.CodigoOriginal = d.CodigoOriginal;
            titulo.Tipo = d.Tipo;
            titulo.Nombre = d.Nombre;
            titulo.FechaAlta = d.FechaAlta;
            titulo.AnioEstreno = d.AnioEstreno;
            titulo.Clasificacion = d.Clasificacion;
            titulo.Duracion = d.Duracion;
            titulo.Descripcion = d.Descripcion;
            return titulo;
        }

        private static string NuevoCodigo() => "n" + Guid.NewGuid().ToString("N")[..8];

        // MySQL (utf8mb4_0900_ai_ci) trata "José" y "Jose" como iguales: C# debe compararlos igual
        private static readonly StringComparer SinAcentos = StringComparer.Create(
            System.Globalization.CultureInfo.InvariantCulture,
            System.Globalization.CompareOptions.IgnoreCase | System.Globalization.CompareOptions.IgnoreNonSpace);

        private static IEnumerable<string> Limpiar(IEnumerable<string> valores) =>
            valores.Select(v => v.Trim()).Where(v => v.Length > 0).Distinct(SinAcentos);

        private static TituloDTO ToDTO(Titulo t) => new()
        {
            Id = t.Id,
            CodigoOriginal = t.CodigoOriginal,
            Tipo = t.Tipo,
            Nombre = t.Nombre,
            FechaAlta = t.FechaAlta,
            AnioEstreno = t.AnioEstreno,
            Clasificacion = t.Clasificacion,
            Duracion = t.Duracion,
            Descripcion = t.Descripcion,
            Generos = t.TituloGeneros.Select(x => x.Genero.Nombre).OrderBy(n => n).ToList(),
            Paises = t.TituloPaises.Select(x => x.Pais.Nombre).OrderBy(n => n).ToList(),
            Directores = t.TituloPersonas.Where(x => x.Rol == RolPersona.Director)
                                         .Select(x => x.Persona.Nombre).ToList(),
            Reparto = t.TituloPersonas.Where(x => x.Rol == RolPersona.Actor)
                                      .Select(x => x.Persona.Nombre).ToList()
        };
    }
}