using System.Windows;
using System.Windows.Controls;
using System.Windows.Input;
using System.Windows.Media;
using ClienteWpf.Services;

namespace ClienteWpf.Views;

// Pantalla MCP: chat en lenguaje natural contra POST api/mcp/consultar
public partial class McpView : UserControl
{
    public McpView()
    {
        InitializeComponent();

        // La voz se ofrece si hay modelo de Piper (español local) o clave de Groq (inglés)
        bool tienePiper = !string.IsNullOrWhiteSpace(Sesion.Config.PiperVoice);
        bool tieneGroq = !string.IsNullOrWhiteSpace(Sesion.Config.GroqApiKey);
        if (!tienePiper && !tieneGroq)
        {
            chkVoz.IsEnabled = false;
            chkVoz.ToolTip = "Añade PiperVoice (PIPER_VOICE) o GroqApiKey en appsettings.json para activar la voz";
        }
        else
        {
            chkVoz.ToolTip = tienePiper
                ? "Motor de voz activo: Piper (español local)"
                : "Motor de voz activo: Groq TTS (inglés)";
        }

        AnadirMensaje("Chatbot", "Hola, ¿qué quieres saber del catálogo de Netflix?", false);
        Loaded += (s, e) => txtPrompt.Focus();
    }

    private void TxtPrompt_KeyDown(object sender, KeyEventArgs e)
    {
        if (e.Key == Key.Enter) BtnEnviar_Click(sender, e);
    }

    private async void BtnEnviar_Click(object sender, RoutedEventArgs e)
    {
        string pregunta = txtPrompt.Text.Trim();
        if (pregunta == "" || !btnEnviar.IsEnabled) return;

        AnadirMensaje("Usuario", pregunta, true);
        txtPrompt.Text = "";

        btnEnviar.IsEnabled = false;
        barraCarga.Visibility = Visibility.Visible;
        try
        {
            // El LLM puede tardar: con await la ventana sigue respondiendo mientras tanto
            string respuesta = await Sesion.Mcp.ConsultarAsync(pregunta);
            AnadirMensaje("Chatbot", respuesta, false);

            if (chkVoz.IsChecked == true)
                await HablarAsync(respuesta);
        }
        catch (Exception ex)
        {
            AnadirMensaje("Chatbot", "⚠ " + ex.Message, false);
        }
        finally
        {
            btnEnviar.IsEnabled = true;
            barraCarga.Visibility = Visibility.Collapsed;
            txtPrompt.Focus();
        }
    }

    private async Task HablarAsync(string texto)
    {
        try
        {
            await Sesion.Mcp.HablarAsync(texto, Sesion.Config.GroqApiKey, Sesion.Config.PiperVoice);
        }
        catch (Exception ex)
        {
            AnadirMensaje("Chatbot", "(No se pudo reproducir la voz: " + ex.Message + ")", false);
        }
    }

    // Añade una "burbuja" al chat: usuario a la izquierda, chatbot a la derecha
    private void AnadirMensaje(string autor, string texto, bool esUsuario)
    {
        Border burbuja = new Border();
        burbuja.CornerRadius = new CornerRadius(10);
        burbuja.Padding = new Thickness(10, 6, 10, 8);
        burbuja.Margin = new Thickness(0, 4, 0, 4);
        burbuja.MaxWidth = 650;

        if (esUsuario)
        {
            burbuja.HorizontalAlignment = HorizontalAlignment.Left;
            burbuja.Background = new SolidColorBrush(Color.FromRgb(0xDB, 0xEA, 0xFE));
        }
        else
        {
            burbuja.HorizontalAlignment = HorizontalAlignment.Right;
            burbuja.Background = Brushes.White;
            burbuja.BorderBrush = new SolidColorBrush(Color.FromRgb(0xD1, 0xD5, 0xDB));
            burbuja.BorderThickness = new Thickness(1);
        }

        StackPanel contenido = new StackPanel();

        TextBlock lblAutor = new TextBlock();
        lblAutor.Text = autor + ":";
        lblAutor.FontWeight = FontWeights.SemiBold;
        lblAutor.FontSize = 12;
        lblAutor.Foreground = Brushes.Gray;

        // TextBox de solo lectura en vez de TextBlock para poder seleccionar y copiar la respuesta
        TextBox lblTexto = new TextBox();
        lblTexto.Text = texto;
        lblTexto.IsReadOnly = true;
        lblTexto.TextWrapping = TextWrapping.Wrap;
        lblTexto.BorderThickness = new Thickness(0);
        lblTexto.Background = Brushes.Transparent;
        lblTexto.Padding = new Thickness(0);
        lblTexto.Margin = new Thickness(0, 2, 0, 0);
        lblTexto.FontFamily = new FontFamily("Consolas, Segoe UI");   // las tablas del MCP se ven alineadas

        contenido.Children.Add(lblAutor);
        contenido.Children.Add(lblTexto);
        burbuja.Child = contenido;

        panelChat.Children.Add(burbuja);
        scrollChat.ScrollToEnd();
    }
}
