namespace ProyectoBackend.Model
{
    public class Persona : AbstractCatalogo<Persona>
    {
        public List<TituloPersona> TituloPersonas { get; set; } = new();
    }
}
