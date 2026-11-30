using System.Windows;

namespace ClienteWpf.Views;

// Mensajes emergentes comunes a todas las pantallas
public static class Avisos
{
    public static void Error(Exception ex)
    {
        string mensaje = ex.Message;
        if (ex is HttpRequestException)
            mensaje = "No se puede conectar con la API. ¿Está arrancado el backend?\n\n" + ex.Message;
        if (ex is TaskCanceledException)
            mensaje = "La API ha tardado demasiado en responder.";

        MessageBox.Show(mensaje, "Error", MessageBoxButton.OK, MessageBoxImage.Error);
    }

    public static void Info(string mensaje)
    {
        MessageBox.Show(mensaje, "Información", MessageBoxButton.OK, MessageBoxImage.Information);
    }

    public static bool Confirmar(string mensaje)
    {
        MessageBoxResult r = MessageBox.Show(mensaje, "Confirmar", MessageBoxButton.YesNo, MessageBoxImage.Question);
        return r == MessageBoxResult.Yes;
    }
}
