using System.Collections.Generic;

namespace ClienteConsola.Models;

public class PaginaDTO<T>
{
    public List<T> Items { get; set; } = new();
    public int Total { get; set; }
    public int Pagina { get; set; }
    public int Tamano { get; set; }
}