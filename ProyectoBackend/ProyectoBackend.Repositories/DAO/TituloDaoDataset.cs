using System.Data;
using ProyectoBackend.Model.DTO;

namespace ProyectoBackend.Model.DAO
{
    public class TituloDaoDataSet : ITituloDAO
    {
        private readonly DataSet _ds = new("NetflixMemoria");
        private readonly object _lock = new();   // el DataSet no admite escrituras concurrentes

        private readonly DataTable _tTitulos, _tGeneros, _tPaises, _tPersonas;
        private readonly DataTable _tTituloGeneros, _tTituloPaises, _tTituloPersonas;

        //  Id para no recorrer los catálogos
        private readonly Dictionary<string, int> _idGeneros = new(StringComparer.OrdinalIgnoreCase);
        private readonly Dictionary<string, int> _idPaises = new(StringComparer.OrdinalIgnoreCase);
        private readonly Dictionary<string, int> _idPersonas = new(StringComparer.OrdinalIgnoreCase);
        private readonly HashSet<string> _codigos = new(StringComparer.OrdinalIgnoreCase);

        public TituloDaoDataSet()
        {
            _tTitulos = CrearTabla("Titulos");
            _tTitulos.Columns.Add("CodigoOriginal", typeof(string));
            _tTitulos.Columns.Add("Tipo", typeof(string));
            _tTitulos.Columns.Add("Nombre", typeof(string));
            _tTitulos.Columns.Add("FechaAlta", typeof(DateTime));
            _tTitulos.Columns.Add("AnioEstreno", typeof(int));
            _tTitulos.Columns.Add("Clasificacion", typeof(string));
            _tTitulos.Columns.Add("Duracion", typeof(string));
            _tTitulos.Columns.Add("Descripcion", typeof(string));

            _tGeneros = CrearCatalogo("Generos");
            _tPaises = CrearCatalogo("Paises");
            _tPersonas = CrearCatalogo("Personas");

            _tTituloGeneros = CrearIntermedia("TituloGeneros", "TituloId", "GeneroId");
            _tTituloPaises = CrearIntermedia("TituloPaises", "TituloId", "PaisId");
            _tTituloPersonas = CrearIntermedia("TituloPersonas", "TituloId", "PersonaId");
            _tTituloPersonas.Columns.Add("Rol", typeof(string));
            _tTituloPersonas.PrimaryKey = new[]
            {
                _tTituloPersonas.Columns["TituloId"]!,
                _tTituloPersonas.Columns["PersonaId"]!,
                _tTituloPersonas.Columns["Rol"]!
            };

            // DataRelation, equivalen a las claves foráneas
            Relacionar("Titulo_Generos", _tTitulos, _tTituloGeneros, "TituloId");
            Relacionar("Genero_Titulos", _tGeneros, _tTituloGeneros, "GeneroId");
            Relacionar("Titulo_Paises", _tTitulos, _tTituloPaises, "TituloId");
            Relacionar("Pais_Titulos", _tPaises, _tTituloPaises, "PaisId");
            Relacionar("Titulo_Personas", _tTitulos, _tTituloPersonas, "TituloId");
            Relacionar("Persona_Titulos", _tPersonas, _tTituloPersonas, "PersonaId");
        }

        // Lectura, LINQ sobre AsEnumerable

        public Task<PaginaDTO<TituloDTO>> ObtenerPaginaAsync(int pagina, int tamano, string? buscar)
        {
            pagina = Math.Max(1, pagina);
            tamano = Math.Clamp(tamano, 1, 200);

            lock (_lock)
            {
                var q = _tTitulos.AsEnumerable();
                if (!string.IsNullOrWhiteSpace(buscar))
                    q = q.Where(r => r.Field<string>("Nombre")!
                                      .Contains(buscar, StringComparison.OrdinalIgnoreCase));

                var filas = q.OrderBy(r => r.Field<int>("Id")).ToList();
                var items = filas.Skip((pagina - 1) * tamano).Take(tamano).Select(ToDTO).ToList();

                return Task.FromResult(new PaginaDTO<TituloDTO>
                {
                    Items = items,
                    Total = filas.Count,
                    Pagina = pagina,
                    Tamano = tamano
                });
            }
        }

        public Task<TituloDTO?> ObtenerPorIdAsync(int id)
        {
            lock (_lock)
            {
                var fila = _tTitulos.Rows.Find(id);
                return Task.FromResult(fila is null ? null : ToDTO(fila));
            }
        }

        public Task<List<TituloDTO>> ObtenerTodosAsync()
        {
            lock (_lock)
                return Task.FromResult(_tTitulos.AsEnumerable().OrderBy(r => r.Field<int>("Id")).Select(ToDTO).ToList());
        }

        public Task<int> ContarAsync()
        {
            lock (_lock) return Task.FromResult(_tTitulos.Rows.Count);
        }

        //Escritura, fase desconectada

        public Task<TituloDTO> InsertAsync(TituloDTO titulo)
        {
            lock (_lock)
            {
                AddInterno(titulo);
                _ds.AcceptChanges();
                return Task.FromResult(titulo);
            }
        }

        public Task<bool> UpdateAsync(TituloDTO titulo)
        {
            lock (_lock)
            {
                var fila = _tTitulos.Rows.Find(titulo.Id);
                if (fila is null) return Task.FromResult(false);

                Rellenar(fila, titulo);          // el CodigoOriginal no se modifica
                QuitarVinculos(fila);
                Vincular(titulo.Id, titulo);
                _ds.AcceptChanges();
                return Task.FromResult(true);
            }
        }

        public Task<bool> DeleteAsync(int id)
        {
            lock (_lock)
            {
                var fila = _tTitulos.Rows.Find(id);
                if (fila is null) return Task.FromResult(false);

                _codigos.Remove(fila.Field<string>("CodigoOriginal")!);
                QuitarVinculos(fila);
                _tTitulos.Rows.Remove(fila);
                _ds.AcceptChanges();
                return Task.FromResult(true);
            }
        }

        // vuelca los registros (CSV o migración) en el DataSet
        public Task<int> ImportarAsync(IEnumerable<TituloDTO> titulos)
        {
            lock (_lock)
            {
                int cargados = 0;
                foreach (var t in titulos)
                {
                    if (!string.IsNullOrWhiteSpace(t.CodigoOriginal) &&
                        _codigos.Contains(t.CodigoOriginal.Trim()))
                        continue;                 // ya cargado, se omite
                    AddInterno(t);
                    cargados++;
                }
                _ds.AcceptChanges();
                return Task.FromResult(cargados);
            }
        }

        //  Auxiliares 

        private int AddInterno(TituloDTO dto)
        {
            string codigo = string.IsNullOrWhiteSpace(dto.CodigoOriginal)
                ? "n" + Guid.NewGuid().ToString("N")[..8]
                : dto.CodigoOriginal.Trim();
            if (!_codigos.Add(codigo))
                throw new InvalidOperationException($"Ya existe el título {codigo}.");

            var fila = _tTitulos.NewRow();
            fila["CodigoOriginal"] = codigo;
            Rellenar(fila, dto);
            _tTitulos.Rows.Add(fila);

            int id = fila.Field<int>("Id");       // lo genera el AutoIncrement
            dto.Id = id;
            dto.CodigoOriginal = codigo;
            Vincular(id, dto);
            return id;
        }

        private static void Rellenar(DataRow f, TituloDTO d)
        {
            f["Tipo"] = d.Tipo;
            f["Nombre"] = d.Nombre;
            f["FechaAlta"] = (object?)d.FechaAlta ?? DBNull.Value;
            f["AnioEstreno"] = d.AnioEstreno;
            f["Clasificacion"] = (object?)d.Clasificacion ?? DBNull.Value;
            f["Duracion"] = (object?)d.Duracion ?? DBNull.Value;
            f["Descripcion"] = d.Descripcion;
        }

        private void Vincular(int tituloId, TituloDTO dto)
        {
            foreach (var g in Limpiar(dto.Generos))
                _tTituloGeneros.Rows.Add(tituloId, ObtenerId(_idGeneros, _tGeneros, g));
            foreach (var p in Limpiar(dto.Paises))
                _tTituloPaises.Rows.Add(tituloId, ObtenerId(_idPaises, _tPaises, p));
            foreach (var d in Limpiar(dto.Directores))
                _tTituloPersonas.Rows.Add(tituloId, ObtenerId(_idPersonas, _tPersonas, d), "Director");
            foreach (var a in Limpiar(dto.Reparto))
                _tTituloPersonas.Rows.Add(tituloId, ObtenerId(_idPersonas, _tPersonas, a), "Actor");
        }

        private void QuitarVinculos(DataRow titulo)
        {
            foreach (var h in titulo.GetChildRows("Titulo_Generos")) _tTituloGeneros.Rows.Remove(h);
            foreach (var h in titulo.GetChildRows("Titulo_Paises")) _tTituloPaises.Rows.Remove(h);
            foreach (var h in titulo.GetChildRows("Titulo_Personas")) _tTituloPersonas.Rows.Remove(h);
        }

        // Devuelve el Id del catálogo y lo crea si no existe (sin duplicados)
        private static int ObtenerId(Dictionary<string, int> cache, DataTable tabla, string nombre)
        {
            if (cache.TryGetValue(nombre, out int id)) return id;
            var fila = tabla.NewRow();
            fila["Nombre"] = nombre;
            tabla.Rows.Add(fila);
            id = fila.Field<int>("Id");
            cache[nombre] = id;
            return id;
        }

        private static IEnumerable<string> Limpiar(IEnumerable<string> valores) =>
            valores.Select(v => v.Trim()).Where(v => v.Length > 0).Distinct(StringComparer.OrdinalIgnoreCase);

        //  DTO, recorriendo las DataRelation
        private static TituloDTO ToDTO(DataRow r)
        {
            var personas = r.GetChildRows("Titulo_Personas");
            return new TituloDTO
            {
                Id = r.Field<int>("Id"),
                CodigoOriginal = r.Field<string>("CodigoOriginal") ?? "",
                Tipo = r.Field<string>("Tipo") ?? "",
                Nombre = r.Field<string>("Nombre") ?? "",
                FechaAlta = r.Field<DateTime?>("FechaAlta"),
                AnioEstreno = r.Field<int>("AnioEstreno"),
                Clasificacion = r.Field<string?>("Clasificacion"),
                Duracion = r.Field<string?>("Duracion"),
                Descripcion = r.Field<string>("Descripcion") ?? "",
                Generos = r.GetChildRows("Titulo_Generos")
                           .Select(h => h.GetParentRow("Genero_Titulos")!.Field<string>("Nombre")!)
                           .OrderBy(n => n).ToList(),
                Paises = r.GetChildRows("Titulo_Paises")
                          .Select(h => h.GetParentRow("Pais_Titulos")!.Field<string>("Nombre")!)
                          .OrderBy(n => n).ToList(),
                Directores = personas.Where(h => h.Field<string>("Rol") == "Director")
                                     .Select(h => h.GetParentRow("Persona_Titulos")!.Field<string>("Nombre")!)
                                     .ToList(),
                Reparto = personas.Where(h => h.Field<string>("Rol") == "Actor")
                                  .Select(h => h.GetParentRow("Persona_Titulos")!.Field<string>("Nombre")!)
                                  .ToList()
            };
        }

        // Construcción del esquema 
        private DataTable CrearTabla(string nombre)
        {
            var t = _ds.Tables.Add(nombre);
            var id = t.Columns.Add("Id", typeof(int));
            id.AutoIncrement = true;
            id.AutoIncrementSeed = 1;
            id.AutoIncrementStep = 1;
            t.PrimaryKey = new[] { id };
            return t;
        }

        private DataTable CrearCatalogo(string nombre)
        {
            var t = CrearTabla(nombre);
            t.Columns.Add("Nombre", typeof(string));
            return t;
        }

        private DataTable CrearIntermedia(string nombre, string colA, string colB)
        {
            var t = _ds.Tables.Add(nombre);
            var a = t.Columns.Add(colA, typeof(int));
            var b = t.Columns.Add(colB, typeof(int));
            t.PrimaryKey = new[] { a, b };
            return t;
        }

        private void Relacionar(string nombre, DataTable padre, DataTable hija, string columnaFk) =>
            _ds.Relations.Add(nombre, padre.Columns["Id"]!, hija.Columns[columnaFk]!);
    }
}