namespace ProyectoBackend.Model
{
    public class Pais : AbstractCatalogo<Pais>
    {
        public List<TituloPais> TituloPaises { get; set; } = new();
    }
}
