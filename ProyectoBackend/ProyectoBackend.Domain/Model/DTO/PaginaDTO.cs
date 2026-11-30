namespace ProyectoBackend.Model.DTO
{
    public class PaginaDTO<T>
    {
        public List<T> Items { get; set; } = new List<T>();
        public int Total { get; set; }
        public int Pagina { get; set; }
        public int Tamano { get; set; }


    }
}
