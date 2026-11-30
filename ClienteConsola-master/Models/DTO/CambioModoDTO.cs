namespace ClienteConsola.Models;

public class CambioModoDTO
{
    public string NuevoModo { get; set; } = "";
}

public class CambioModoResponse
{
    public string Message { get; set; } = "";
    public string ModoActual { get; set; } = "";
}