using System.Windows;
using System.Windows.Controls;
using ClienteWpf.Models;
using ClienteWpf.Services;

namespace ClienteWpf.Views;

// Pantalla de configuración: modo de persistencia, enrutador MCP e importación de Kaggle
public partial class ConfiguracionView : UserControl
{
    private readonly MainWindow _principal;

    public ConfiguracionView(MainWindow principal)
    {
        InitializeComponent();
        _principal = principal;
        Loaded += ConfiguracionView_Loaded;
    }

    private async void ConfiguracionView_Loaded(object sender, RoutedEventArgs e)
    {
        Loaded -= ConfiguracionView_Loaded;
        await CargarAsync();
    }

    private async Task CargarAsync()
    {
        try
        {
            ConfiguracionDTO cfg = await Sesion.Configuracion.ObtenerAsync();
            lblPersistencia.Text = "Persistencia activa: " + cfg.ModoPersistencia;
            lblEnrutador.Text = "Enrutador MCP: " + cfg.ModoEnrutadorMcp;
            lblRutaCsv.Text = "Fichero CSV: " + cfg.RutaCsv;

            Seleccionar(cmbPersistencia, cfg.ModoPersistencia);
            Seleccionar(cmbEnrutador, cfg.ModoEnrutadorMcp);

            if (cfg.ModoPersistencia.Equals("Mysql", StringComparison.OrdinalIgnoreCase))
                rbMysql.IsChecked = true;
            else
                rbMemoria.IsChecked = true;
        }
        catch (Exception ex)
        {
            Avisos.Error(ex);
        }
    }

    private async void BtnActualizar_Click(object sender, RoutedEventArgs e)
    {
        await CargarAsync();
    }

    private async void BtnAplicarPersistencia_Click(object sender, RoutedEventArgs e)
    {
        string? modo = TextoSeleccionado(cmbPersistencia);
        if (modo == null) return;

        try
        {
            await Sesion.Configuracion.CambiarModoPersistenciaAsync(modo);
            await CargarAsync();
            _principal.RefrescarMaster();   // los datos cambian al cambiar de persistencia
        }
        catch (Exception ex)
        {
            Avisos.Error(ex);
        }
    }

    private async void BtnAplicarEnrutador_Click(object sender, RoutedEventArgs e)
    {
        string? modo = TextoSeleccionado(cmbEnrutador);
        if (modo == null) return;

        try
        {
            await Sesion.Mcp.CambiarModoEnrutadorAsync(modo);
            await CargarAsync();
        }
        catch (Exception ex)
        {
            Avisos.Error(ex);
        }
    }

    // Importa el CSV de Kaggle en Memoria o en MySQL
    private async void BtnImportar_Click(object sender, RoutedEventArgs e)
    {
        string destino = "Memoria";
        if (rbMysql.IsChecked == true) destino = "Mysql";

        btnImportar.IsEnabled = false;
        barraImportacion.Visibility = Visibility.Visible;
        lblImportacion.Text = "Importando en " + destino + "… puede tardar unos segundos.";

        try
        {
            // La API importa en la persistencia activa: si es otra, se cambia antes
            ConfiguracionDTO cfg = await Sesion.Configuracion.ObtenerAsync();
            if (!destino.Equals(cfg.ModoPersistencia, StringComparison.OrdinalIgnoreCase))
                await Sesion.Configuracion.CambiarModoPersistenciaAsync(destino);

            int total = await Sesion.Importacion.ImportarAsync();
            lblImportacion.Text = "✔ Importación completada en " + destino + ": " + total + " títulos nuevos.";

            await CargarAsync();
            _principal.RefrescarMaster();
        }
        catch (Exception ex)
        {
            lblImportacion.Text = "";
            Avisos.Error(ex);
        }
        finally
        {
            btnImportar.IsEnabled = true;
            barraImportacion.Visibility = Visibility.Collapsed;
        }
    }

    // ================= Auxiliares =================

    private static void Seleccionar(ComboBox combo, string valor)
    {
        foreach (ComboBoxItem item in combo.Items)
        {
            if (string.Equals(item.Content.ToString(), valor, StringComparison.OrdinalIgnoreCase))
            {
                combo.SelectedItem = item;
                return;
            }
        }
    }

    private static string? TextoSeleccionado(ComboBox combo)
    {
        if (combo.SelectedItem is ComboBoxItem item)
            return item.Content.ToString();
        return null;
    }
}
