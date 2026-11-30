using ClienteConsola.Exceptions;
using ClienteConsola.Helpers;
using ClienteConsola.Services;

namespace ClienteConsola.Views;

public class MenuPrincipal
{
    private readonly ApiClient _api;
    private readonly AuthService _auth;
    private readonly PantallaConfiguracion _configuracion;
    private readonly PantallaImportacion _importacion;
    private readonly PantallaTitulos _titulos;
    private readonly PantallaMcp _mcp;

    public MenuPrincipal(ApiClient api, AuthService auth, PantallaConfiguracion configuracion,
                         PantallaImportacion importacion, PantallaTitulos titulos, PantallaMcp mcp)
    {
        _api = api;
        _auth = auth;
        _configuracion = configuracion;
        _importacion = importacion;
        _titulos = titulos;
        _mcp = mcp;
    }

    // Devuelve true para salir de la aplicación y false para volver al login
    public async Task<bool> EjecutarAsync()
    {
        while (true)
        {
            Mostrar();
            string op = (Console.ReadLine() ?? "").Trim();

            if (op == "0") return true;
            if (op == "9") { _auth.CerrarSesion(); return false; }

            bool pausar = op != "1";   // la pantalla de configuración ya gestiona sus pausas
            try
            {
                switch (op)
                {
                    case "1": await _configuracion.EjecutarAsync(); break;
                    case "2": await _importacion.ImportarAsync(); break;
                    case "3": await _titulos.ListarAsync(); break;
                    case "4": await _titulos.VerAsync(); break;
                    case "5": await _titulos.CrearAsync(); break;
                    case "6": await _titulos.ActualizarAsync(); break;
                    case "7": await _titulos.EliminarAsync(); break;
                    case "8": await _mcp.EjecutarAsync(); break;
                    default: Consola.Aviso("Opción no válida."); break;
                }
            }
            catch (ApiException ex) { Consola.Error(ex.Message); pausar = true; }
            catch (HttpRequestException ex) { Consola.Error($"No se pudo conectar con la API: {ex.Message}"); pausar = true; }
            catch (TaskCanceledException) { Consola.Error("La API tardó demasiado en responder."); pausar = true; }

            if (pausar) Consola.Pausa();

            // Si el token caducó, el cliente cierra la sesión y se vuelve al login
            if (!_api.Autenticado) return false;
        }
    }

    private void Mostrar()
    {
        string sesion = _api.Expira is null
            ? "● Sesión iniciada"
            : $"● Sesión iniciada (el token caduca a las {_api.Expira.Value.ToLocalTime():HH:mm:ss})";
        Consola.Cabecera(sesion);

        Console.WriteLine(" 1. Configuración (ver y cambiar persistencia)");
        Console.WriteLine(" 2. Importar dataset de Kaggle");
        Console.WriteLine(" 3. Listar títulos");
        Console.WriteLine(" 4. Ver un título");
        Console.WriteLine(" 5. Crear título");
        Console.WriteLine(" 6. Actualizar título");
        Console.WriteLine(" 7. Eliminar título");
        Console.WriteLine(" 8. Consulta en lenguaje natural (MCP)");
        Console.WriteLine(" 9. Cerrar sesión");
        Console.WriteLine(" 0. Salir");
        Console.WriteLine();
        Console.Write("Elige una opción: ");
    }
}