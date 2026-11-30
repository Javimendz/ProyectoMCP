using System.Windows;
using ClienteWpf.Services;

namespace ClienteWpf.Views;

public partial class LoginWindow : Window
{
    private bool _modoRegistro;

    public LoginWindow()
    {
        InitializeComponent();
        lblApi.Text = "API: " + Sesion.Config.ApiUrl;
        txtUsuario.Focus();
    }

    private void BtnCambiarModo_Click(object sender, RoutedEventArgs e)
    {
        _modoRegistro = !_modoRegistro;
        lblError.Visibility = Visibility.Collapsed;
        txtConfirmarPassword.Clear();

        if (_modoRegistro)
        {
            Title = "Netflix Catálogo · Registro";
            lblTitulo.Text = "REGISTRO";
            panelConfirmar.Visibility = Visibility.Visible;
            btnLogin.Content = "Registrarse";
            btnCambiarModo.Content = "Volver a Login";
        }
        else
        {
            Title = "Netflix Catálogo · Login";
            lblTitulo.Text = "LOGIN";
            panelConfirmar.Visibility = Visibility.Collapsed;
            btnLogin.Content = "Login";
            btnCambiarModo.Content = "Crear cuenta";
        }

        txtUsuario.Focus();
    }

    private async void BtnLogin_Click(object sender, RoutedEventArgs e)
    {
        string usuario = txtUsuario.Text.Trim();
        string password = txtPassword.Password;

        if (usuario == "" || password == "")
        {
            MostrarError("Escribe usuario y contraseña.");
            return;
        }

        if (_modoRegistro)
        {
            if (password.Length < 4)
            {
                MostrarError("La contraseña debe tener al menos 4 caracteres.");
                return;
            }

            if (password != txtConfirmarPassword.Password)
            {
                MostrarError("Las contraseñas no coinciden.");
                return;
            }
        }

        // Mientras se espera a la API la ventana sigue respondiendo (async/await)
        btnLogin.IsEnabled = false;
        btnCambiarModo.IsEnabled = false;
        barraCarga.Visibility = Visibility.Visible;
        lblError.Visibility = Visibility.Collapsed;

        try
        {
            if (_modoRegistro)
                await Sesion.Auth.RegistrarAsync(usuario, password);
            else
                await Sesion.Auth.LoginAsync(usuario, password);

            Sesion.Usuario = usuario;
            DialogResult = true;   // cierra el login y App abre la ventana principal
        }
        catch (Exception ex)
        {
            if (ex is HttpRequestException)
                MostrarError("No se puede conectar con la API (" + Sesion.Config.ApiUrl + ").");
            else
                MostrarError(ex.Message);
        }
        finally
        {
            btnLogin.IsEnabled = true;
            btnCambiarModo.IsEnabled = true;
            barraCarga.Visibility = Visibility.Collapsed;
        }
    }

    private void MostrarError(string mensaje)
    {
        lblError.Text = mensaje;
        lblError.Visibility = Visibility.Visible;
    }
}
