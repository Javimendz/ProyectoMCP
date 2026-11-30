namespace ProyectoBackend.Model
{
    public class Genero : AbstractCatalogo<Genero>
    {
        public List<TituloGenero> TituloGeneros { get; set; } = new();
    }
}
