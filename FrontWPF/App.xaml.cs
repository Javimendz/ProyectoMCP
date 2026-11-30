using System.IO;
using System.Windows;
using ClienteWpf.Config;
using ClienteWpf.Services;
using ClienteWpf.Views;
using Microsoft.Extensions.Configuration;

namespace ClienteWpf;

public partial class App : Application
{
    protected override void OnStartup(StartupEventArgs e)
    {
        base.OnStartup(e);

        // 1) Lee appsettings.json y lo enlaza a ConfigModel (patrón options)
        IConfiguration configuracion = new ConfigurationBuilder()
            .SetBasePath(AppContext.BaseDirectory)
            .AddJsonFile("appsettings.json", optional: true)
            .Build();

        ConfigModel config = new ConfigModel();
        configuracion.Bind(config);

        // La clave de Groq también puede venir de la variable de entorno GROQ_API_KEY
        if (string.IsNullOrWhiteSpace(config.GroqApiKey))
            config.GroqApiKey = Environment.GetEnvironmentVariable("GROQ_API_KEY") ?? "";

        // El modelo de voz local de Piper (español) puede venir de PIPER_VOICE
        if (string.IsNullOrWhiteSpace(config.PiperVoice))
            config.PiperVoice = Environment.GetEnvironmentVariable("PIPER_VOICE") ?? "";

        Sesion.Iniciar(config);

        // 2) Arranca pidiendo el login
        MostrarLogin();
    }

    // Muestra el login; si es correcto abre la ventana principal, si se cancela cierra la app
    public void MostrarLogin()
    {
        LoginWindow login = new LoginWindow();
        bool? ok = login.ShowDialog();

        if (ok == true)
        {
            MainWindow principal = new MainWindow();
            MainWindow = principal;
            principal.Show();
        }
        else
        {
            Shutdown();
        }
    }
}
