using ClienteConsola.Exceptions;
using ClienteConsola.Helpers;
using ClienteConsola.Services;
using System;
using System.Threading.Tasks;

namespace ClienteConsola.Views;

public class PantallaLogin
{
    private readonly AuthService _auth;
    private readonly string _apiUrl;

    public PantallaLogin(AuthService auth, string apiUrl)
    {
        _auth = auth;
        _apiUrl = apiUrl;
    }

    // Devuelve true si se inició sesión y false si el usuario decide salir
    public async Task<bool> EjecutarAsync()
    {
        while (true)
        {
            Consola.Cabecera("INICIO DE SESIÓN");
            Console.WriteLine($"Servidor: {_apiUrl}");
            Console.WriteLine("Deja el usuario vacío para salir de la aplicación.");
            Console.WriteLine();

            Console.Write("Usuario: ");
            string usuario = (Console.ReadLine() ?? "").Trim();
            if (usuario.Length == 0) return false;

            Console.Write("Contraseña: ");
            string password = Consola.LeerPassword();

            try
            {
                await _auth.LoginAsync(usuario, password);
                return true;
            }
            catch (ApiException ex) { Consola.Error(ex.Message); }
            catch (HttpRequestException ex) { Consola.Error($"No se pudo conectar con la API: {ex.Message}"); }
            catch (TaskCanceledException) { Consola.Error("La API tardó demasiado en responder."); }

            Consola.Pausa();
        }
    }
}