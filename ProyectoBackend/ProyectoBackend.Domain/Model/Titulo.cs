namespace ProyectoBackend.Model
{
    public abstract class Titulo : IComparable<Titulo>, IEquatable<Titulo>
    {
        public int Id { get; set; }
        public string CodigoOriginal { get; set; } = "";   // show_id: "s1", "s2"...
        public string Tipo { get; set; } = "";             // "Movie" o "TV Show"
        public string Nombre { get; set; } = "";           // title
        public DateTime? FechaAlta { get; set; }           // date_added
        public int AnioEstreno { get; set; }               // release_year
        public string? Clasificacion { get; set; }         // rating
        public string? Duracion { get; set; }              // "90 min" o "2 Seasons"
        public string Descripcion { get; set; } = "";

        public List<TituloGenero> TituloGeneros { get; set; } = new();
        public List<TituloPais> TituloPaises { get; set; } = new();
        public List<TituloPersona> TituloPersonas { get; set; } = new();

        public override string ToString()
        {
            return AnioEstreno > 0
                ? $"{Nombre} ({AnioEstreno}) - {Tipo}"
                : Nombre;
        }

        public bool Equals(Titulo? other)
        {
            if (other is null) return false;
            if (ReferenceEquals(this, other)) return true;

            if (Id != 0 || other.Id != 0)
                return Id == other.Id;

            if (!string.IsNullOrWhiteSpace(CodigoOriginal) || !string.IsNullOrWhiteSpace(other.CodigoOriginal))
                return string.Equals(CodigoOriginal, other.CodigoOriginal, StringComparison.OrdinalIgnoreCase);

            return string.Equals(Nombre, other.Nombre, StringComparison.OrdinalIgnoreCase)
                && AnioEstreno == other.AnioEstreno;
        }

        public override bool Equals(object? obj) => Equals(obj as Titulo);

        public override int GetHashCode()
        {
            if (Id != 0)
                return Id.GetHashCode();

            if (!string.IsNullOrWhiteSpace(CodigoOriginal))
                return StringComparer.OrdinalIgnoreCase.GetHashCode(CodigoOriginal);

            return HashCode.Combine(
                StringComparer.OrdinalIgnoreCase.GetHashCode(Nombre ?? string.Empty),
                AnioEstreno);
        }

        public int CompareTo(Titulo? other)
        {
            if (other is null) return 1;

            int comparacionNombre = string.Compare(Nombre, other.Nombre, StringComparison.OrdinalIgnoreCase);
            if (comparacionNombre != 0)
                return comparacionNombre;

            int comparacionAnio = AnioEstreno.CompareTo(other.AnioEstreno);
            return comparacionAnio != 0
                ? comparacionAnio
                : Id.CompareTo(other.Id);
        }
    }
}