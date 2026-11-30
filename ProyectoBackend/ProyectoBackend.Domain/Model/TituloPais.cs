namespace ProyectoBackend.Model
{
    public class TituloPais : IComparable<TituloPais>, IEquatable<TituloPais>
    {
        public int TituloId { get; set; }
        public Titulo Titulo { get; set; } = null!;

        public int PaisId { get; set; }
        public Pais Pais { get; set; } = null!;

        public override string ToString()
        {
            var tituloNombre = Titulo?.Nombre ?? TituloId.ToString();
            var paisNombre = Pais?.Nombre ?? PaisId.ToString();
            return $"{tituloNombre} - {paisNombre}";
        }

        public bool Equals(TituloPais? other)
        {
            if (other is null) return false;
            if (ReferenceEquals(this, other)) return true;

            return TituloId == other.TituloId && PaisId == other.PaisId;
        }

        public override bool Equals(object? obj) => Equals(obj as TituloPais);

        public override int GetHashCode() => HashCode.Combine(TituloId, PaisId);

        public int CompareTo(TituloPais? other)
        {
            if (other is null) return 1;

            int comparacionTitulo = TituloId.CompareTo(other.TituloId);
            return comparacionTitulo != 0
                ? comparacionTitulo
                : PaisId.CompareTo(other.PaisId);
        }
    }
}