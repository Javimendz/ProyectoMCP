namespace ProyectoBackend.Model
{
    public class TituloGenero : IComparable<TituloGenero>, IEquatable<TituloGenero>
    {
        public int TituloId { get; set; }
        public Titulo Titulo { get; set; } = null!;

        public int GeneroId { get; set; }
        public Genero Genero { get; set; } = null!;

        public override string ToString()
        {
            var tituloNombre = Titulo?.Nombre ?? TituloId.ToString();
            var generoNombre = Genero?.Nombre ?? GeneroId.ToString();
            return $"{tituloNombre} - {generoNombre}";
        }

        public bool Equals(TituloGenero? other)
        {
            if (other is null) return false;
            if (ReferenceEquals(this, other)) return true;

            return TituloId == other.TituloId && GeneroId == other.GeneroId;
        }

        public override bool Equals(object? obj) => Equals(obj as TituloGenero);

        public override int GetHashCode() => HashCode.Combine(TituloId, GeneroId);

        public int CompareTo(TituloGenero? other)
        {
            if (other is null) return 1;

            int comparacionTitulo = TituloId.CompareTo(other.TituloId);
            return comparacionTitulo != 0
                ? comparacionTitulo
                : GeneroId.CompareTo(other.GeneroId);
        }
    }
}