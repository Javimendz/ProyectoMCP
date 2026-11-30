namespace ProyectoBackend.Model
{
    public class TituloPersona : IComparable<TituloPersona>, IEquatable<TituloPersona>
    {
        public int TituloId { get; set; }
        public Titulo Titulo { get; set; } = null!;

        public int PersonaId { get; set; }
        public Persona Persona { get; set; } = null!;

        public RolPersona Rol { get; set; }

        public override string ToString()
        {
            var tituloNombre = Titulo?.Nombre ?? TituloId.ToString();
            var personaNombre = Persona?.Nombre ?? PersonaId.ToString();
            return $"{tituloNombre} - {personaNombre} ({Rol})";
        }

        public bool Equals(TituloPersona? other)
        {
            if (other is null) return false;
            if (ReferenceEquals(this, other)) return true;

            return TituloId == other.TituloId
                && PersonaId == other.PersonaId
                && Rol == other.Rol;
        }

        public override bool Equals(object? obj) => Equals(obj as TituloPersona);

        public override int GetHashCode() => HashCode.Combine(TituloId, PersonaId, Rol);

        public int CompareTo(TituloPersona? other)
        {
            if (other is null) return 1;

            int comparacionTitulo = TituloId.CompareTo(other.TituloId);
            if (comparacionTitulo != 0)
                return comparacionTitulo;

            int comparacionRol = Rol.CompareTo(other.Rol);
            return comparacionRol != 0
                ? comparacionRol
                : PersonaId.CompareTo(other.PersonaId);
        }
    }
}