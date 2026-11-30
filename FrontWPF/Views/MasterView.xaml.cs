using System.Windows;
using System.Windows.Controls;
using System.Windows.Input;
using ClienteWpf.Models;
using ClienteWpf.Services;

namespace ClienteWpf.Views;

// Vista Master: lista paginada de títulos, con búsqueda, edición y borrado
public partial class MasterView : UserControl
{
    private const int Tamano = 20;   // registros por página

    private readonly MainWindow _principal;
    private int _pagina = 1;
    private int _totalPaginas = 1;

    public MasterView(MainWindow principal)
    {
        InitializeComponent();
        _principal = principal;
        Loaded += MasterView_Loaded;
    }

    private async void MasterView_Loaded(object sender, RoutedEventArgs e)
    {
        Loaded -= MasterView_Loaded;   // solo la primera vez que se muestra
        await CargarAsync();
    }

    // Pide a la API la página actual sin bloquear la ventana (async/await)
    public async Task CargarAsync()
    {
        barraCarga.Visibility = Visibility.Visible;
        try
        {
            PaginaDTO<TituloDTO> pagina = await Sesion.Titulos.ListarAsync(_pagina, Tamano, txtBuscar.Text.Trim());
            tabla.ItemsSource = pagina.Items;

            _totalPaginas = (pagina.Total + Tamano - 1) / Tamano;
            if (_totalPaginas < 1) _totalPaginas = 1;

            lblResumen.Text = pagina.Total + " registros · Página " + _pagina + " de " + _totalPaginas;
            lblPagina.Text = _pagina + " / " + _totalPaginas;
            btnAnterior.IsEnabled = _pagina > 1;
            btnSiguiente.IsEnabled = _pagina < _totalPaginas;
        }
        catch (Exception ex)
        {
            Avisos.Error(ex);
        }
        finally
        {
            barraCarga.Visibility = Visibility.Collapsed;
        }
    }

    // ================= Búsqueda y paginación =================

    private async void BtnBuscar_Click(object sender, RoutedEventArgs e)
    {
        _pagina = 1;
        await CargarAsync();
    }

    private void TxtBuscar_KeyDown(object sender, KeyEventArgs e)
    {
        if (e.Key == Key.Enter) BtnBuscar_Click(sender, e);
    }

    private async void BtnAnterior_Click(object sender, RoutedEventArgs e)
    {
        if (_pagina > 1)
        {
            _pagina--;
            await CargarAsync();
        }
    }

    private async void BtnSiguiente_Click(object sender, RoutedEventArgs e)
    {
        if (_pagina < _totalPaginas)
        {
            _pagina++;
            await CargarAsync();
        }
    }

    // ================= Acciones =================

    private void BtnNuevo_Click(object sender, RoutedEventArgs e)
    {
        _principal.AbrirDetail(null);
    }

    private void BtnEditar_Click(object sender, RoutedEventArgs e)
    {
        Button boton = (Button)sender;
        _principal.AbrirDetail((int)boton.Tag);
    }

    // Doble clic en una fila también abre el detalle
    private void Tabla_MouseDoubleClick(object sender, MouseButtonEventArgs e)
    {
        if (tabla.SelectedItem is TituloDTO titulo)
            _principal.AbrirDetail(titulo.Id);
    }

    private async void BtnEliminar_Click(object sender, RoutedEventArgs e)
    {
        Button boton = (Button)sender;
        int id = (int)boton.Tag;

        if (!Avisos.Confirmar("¿Eliminar el título " + id + "?")) return;

        try
        {
            bool borrado = await Sesion.Titulos.EliminarAsync(id);
            if (!borrado) Avisos.Info("El título " + id + " ya no existe.");
            await CargarAsync();
        }
        catch (Exception ex)
        {
            Avisos.Error(ex);
        }
    }
}
