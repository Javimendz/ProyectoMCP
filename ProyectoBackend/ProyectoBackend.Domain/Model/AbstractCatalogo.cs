namespace ProyectoBackend.Model
{
    /// <summary>
    /// Clase base abstracta para entidades de catálogo con identificador y nombre.
    /// Centraliza la igualdad por Id/Nombre y la ordenación alfabética.
    /// </summary>
    public abstract class AbstractCatalogo<T> : IComparable<T>, IEquatable<T>
        where T : AbstractCatalogo<T>
    {
        public int Id { get; set; }
        public string Nombre { get; set; } = "";

        public override string ToString() => Nombre;

        public bool Equals(T? other)
        {
            if (other is null) return false;
            if (ReferenceEquals(this, other)) return true;

            if (Id != 0 || other.Id != 0)
                return Id == other.Id;

            return string.Equals(Nombre, other.Nombre, StringComparison.OrdinalIgnoreCase);
        }

        public override bool Equals(object? obj) => Equals(obj as T);

        public override int GetHashCode()
        {
            return Id != 0
                ? Id.GetHashCode()
                : StringComparer.OrdinalIgnoreCase.GetHashCode(Nombre ?? string.Empty);
        }

        public int CompareTo(T? other)
        {
            if (other is null) return 1;

            int comparacionNombre = string.Compare(Nombre, other.Nombre, StringComparison.OrdinalIgnoreCase);
            return comparacionNombre != 0
                ? comparacionNombre
                : Id.CompareTo(other.Id);
        }
    }
}
