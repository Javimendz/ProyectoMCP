namespace ProyectoBackend.Model.DTO
{
    public class TituloDTO
    {
        public int Id { get; set; }
        public string CodigoOriginal { get; set; } = "";
        public string Tipo { get; set; } = "";
        public string Nombre { get; set; } = "";
        public DateTime? FechaAlta { get; set; }
        public int AnioEstreno { get; set; }
        public string? Clasificacion { get; set; }
        public string? Duracion { get; set; }
        public string Descripcion { get; set; } = "";

        public List<string> Generos { get; set; } = new();
        public List<string> Paises { get; set; } = new();
        public List<string> Directores { get; set; } = new();
        public List<string> Reparto { get; set; } = new();
    }
}