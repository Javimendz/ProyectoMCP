using System.Windows;
using System.Windows.Controls;
using ClienteWpf.Services;

namespace ClienteWpf.Views;

// Ventana padre MDI: contiene el menú y los documentos hijos (Master, Detail, Configuración, MCP).
// Se pueden tener varios documentos abiertos a la vez, por ejemplo varios Detail.
public partial class MainWindow : Window
{
    private bool _cerrandoSesion = false;

    public MainWindow()
    {
        InitializeComponent();

        lblUsuario.Text = "Usuario: " + Sesion.Usuario;
        lblApi.Text = "API: " + Sesion.Config.ApiUrl;
        if (Sesion.Api.Expira != null)
            lblExpira.Text = "Token válido hasta las " + Sesion.Api.Expira.Value.ToString("HH:mm");

        // Al entrar se abre directamente el listado
        AbrirMaster();
    }

    // ================= Abrir documentos hijos =================

    public void AbrirMaster()
    {
        AbrirDocumento("master", "Títulos", new MasterView(this));
    }

    // id = null -> alta de un título nuevo; id con valor -> edición
    public void AbrirDetail(int? id)
    {
        if (id == null)
        {
            // Cada alta es un documento nuevo (puede haber varias a la vez)
            AbrirDocumento("nuevo-" + Guid.NewGuid(), "Nuevo título", new DetailView(this, null));
        }
        else
        {
            AbrirDocumento("detail-" + id, "Título " + id, new DetailView(this, id));
        }
    }

    // Busca si el documento ya está abierto; si lo está lo activa, si no crea la pestaña
    private void AbrirDocumento(string clave, string titulo, UserControl contenido)
    {
        foreach (TabItem pestanaAbierta in documentos.Items)
        {
            if ((string)pestanaAbierta.Tag == clave)
            {
                documentos.SelectedItem = pestanaAbierta;
                return;
            }
        }

        TabItem pestana = new TabItem();
        pestana.Tag = clave;
        pestana.Header = CrearCabecera(titulo, pestana);
        pestana.Content = contenido;

        documentos.Items.Add(pestana);
        documentos.SelectedItem = pestana;
    }

    // Cabecera de la pestaña: el título y una "x" para cerrarla
    private StackPanel CrearCabecera(string titulo, TabItem pestana)
    {
        StackPanel cabecera = new StackPanel();
        cabecera.Orientation = Orientation.Horizontal;

        TextBlock texto = new TextBlock();
        texto.Text = titulo;
        texto.VerticalAlignment = VerticalAlignment.Center;

        Button cerrar = new Button();
        cerrar.Content = "✕";
        cerrar.MinWidth = 0;
        cerrar.Padding = new Thickness(4, 0, 4, 0);
        cerrar.Margin = new Thickness(8, 0, 0, 0);
        cerrar.BorderThickness = new Thickness(0);
        cerrar.Background = System.Windows.Media.Brushes.Transparent;
        cerrar.ToolTip = "Cerrar";
        cerrar.Click += (s, e) => CerrarDocumento(pestana);

        cabecera.Children.Add(texto);
        cabecera.Children.Add(cerrar);
        return cabecera;
    }

    // Cierra el documento hijo que contiene ese contenido (lo usa el Detail al guardar o cancelar)
    public void CerrarDocumento(UserControl contenido)
    {
        foreach (TabItem pestana in documentos.Items.OfType<TabItem>().ToList())
        {
            if (pestana.Content == contenido)
            {
                CerrarDocumento(pestana);
                return;
            }
        }
    }

    private void CerrarDocumento(TabItem pestana)
    {
        documentos.Items.Remove(pestana);
    }

    // Tras guardar o borrar en un Detail, el Master abierto se recarga
    public async void RefrescarMaster()
    {
        foreach (TabItem pestana in documentos.Items.OfType<TabItem>().ToList())
        {
            if (pestana.Content is MasterView master)
                await master.CargarAsync();
        }
    }

    // ================= Menú =================

    private void MenuMaster_Click(object sender, RoutedEventArgs e) => AbrirMaster();

    private void MenuNuevo_Click(object sender, RoutedEventArgs e) => AbrirDetail(null);

    private void MenuConfiguracion_Click(object sender, RoutedEventArgs e)
    {
        AbrirDocumento("configuracion", "Configuración", new ConfiguracionView(this));
    }

    private void MenuMcp_Click(object sender, RoutedEventArgs e)
    {
        AbrirDocumento("mcp", "Chat MCP", new McpView());
    }

    private void MenuCerrarActiva_Click(object sender, RoutedEventArgs e)
    {
        if (documentos.SelectedItem is TabItem activa)
            CerrarDocumento(activa);
    }

    private void MenuCerrarTodas_Click(object sender, RoutedEventArgs e)
    {
        documentos.Items.Clear();
    }

    private void MenuCerrarSesion_Click(object sender, RoutedEventArgs e)
    {
        if (!Avisos.Confirmar("¿Cerrar la sesión?")) return;

        Sesion.Auth.CerrarSesion();
        _cerrandoSesion = true;
        Close();
        ((App)Application.Current).MostrarLogin();
    }

    private void MenuSalir_Click(object sender, RoutedEventArgs e) => Close();

    private void Window_Closed(object? sender, EventArgs e)
    {
        // Si no se está cambiando de usuario, cerrar la ventana principal cierra la aplicación
        if (!_cerrandoSesion)
            Application.Current.Shutdown();
    }
}
