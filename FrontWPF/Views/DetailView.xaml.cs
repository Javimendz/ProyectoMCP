using System.Windows;
using System.Windows.Controls;
using ClienteWpf.Models;
using ClienteWpf.Services;

namespace ClienteWpf.Views;

// Vista Detail: alta de un título nuevo (id = null) o edición de uno existente
public partial class DetailView : UserControl
{
    private readonly MainWindow _principal;
    private readonly int? _id;

    public DetailView(MainWindow principal, int? id)
    {
        InitializeComponent();
        _principal = principal;
        _id = id;

        if (_id == null)
        {
            lblTitulo.Text = "Nuevo título";
            txtId.Text = "(se asigna al guardar)";
            btnEliminar.Visibility = Visibility.Collapsed;   // no se puede borrar lo que no existe
        }
        else
        {
            lblTitulo.Text = "Editar título";
            txtCodigo.IsReadOnly = true;                      // el código original no se modifica
            txtCodigo.Background = txtId.Background;
            Loaded += DetailView_Loaded;
        }
    }

    // En edición, se cargan los datos del título desde la API
    private async void DetailView_Loaded(object sender, RoutedEventArgs e)
    {
        Loaded -= DetailView_Loaded;
        MostrarCarga(true);
        try
        {
            TituloDTO? titulo = await Sesion.Titulos.ObtenerAsync(_id!.Value);
            if (titulo == null)
            {
                Avisos.Info("El título " + _id + " ya no existe.");
                _principal.CerrarDocumento(this);
                return;
            }
            Rellenar(titulo);
        }
        catch (Exception ex)
        {
            Avisos.Error(ex);
        }
        finally
        {
            MostrarCarga(false);
        }
    }

    // Pasa los datos del DTO a los controles
    private void Rellenar(TituloDTO t)
    {
        txtId.Text = t.Id.ToString();
        txtCodigo.Text = t.CodigoOriginal;
        txtNombre.Text = t.Nombre;
        cmbTipo.SelectedIndex = t.Tipo == "TV Show" ? 1 : 0;
        txtAnio.Text = t.AnioEstreno.ToString();
        dpFechaAlta.SelectedDate = t.FechaAlta;
        txtClasificacion.Text = t.Clasificacion ?? "";
        txtDuracion.Text = t.Duracion ?? "";
        txtDescripcion.Text = t.Descripcion;
        txtGeneros.Text = string.Join(", ", t.Generos);
        txtPaises.Text = string.Join(", ", t.Paises);
        txtDirectores.Text = string.Join(", ", t.Directores);
        txtReparto.Text = string.Join(", ", t.Reparto);
    }

    // Lee los controles y construye el DTO; devuelve null si falta algo obligatorio
    private TituloDTO? LeerFormulario()
    {
        string nombre = txtNombre.Text.Trim();
        if (nombre == "")
        {
            Avisos.Info("El nombre es obligatorio.");
            txtNombre.Focus();
            return null;
        }

        int anio;
        if (!int.TryParse(txtAnio.Text.Trim(), out anio) || anio < 1900 || anio > 2100)
        {
            Avisos.Info("Escribe un año de estreno válido (por ejemplo 2021).");
            txtAnio.Focus();
            return null;
        }

        TituloDTO dto = new TituloDTO();
        if (_id != null) dto.Id = _id.Value;
        dto.CodigoOriginal = txtCodigo.Text.Trim();
        dto.Nombre = nombre;
        dto.Tipo = ((ComboBoxItem)cmbTipo.SelectedItem).Content.ToString() ?? "Movie";
        dto.AnioEstreno = anio;
        dto.FechaAlta = dpFechaAlta.SelectedDate;
        dto.Clasificacion = TextoONulo(txtClasificacion.Text);
        dto.Duracion = TextoONulo(txtDuracion.Text);
        dto.Descripcion = txtDescripcion.Text.Trim();
        dto.Generos = SepararPorComas(txtGeneros.Text);
        dto.Paises = SepararPorComas(txtPaises.Text);
        dto.Directores = SepararPorComas(txtDirectores.Text);
        dto.Reparto = SepararPorComas(txtReparto.Text);
        return dto;
    }

    private async void BtnGuardar_Click(object sender, RoutedEventArgs e)
    {
        TituloDTO? dto = LeerFormulario();
        if (dto == null) return;

        MostrarCarga(true);
        try
        {
            if (_id == null)
            {
                TituloDTO creado = await Sesion.Titulos.CrearAsync(dto);
                Avisos.Info("Título creado con ID " + creado.Id + ".");
            }
            else
            {
                bool ok = await Sesion.Titulos.ActualizarAsync(dto);
                if (!ok)
                {
                    Avisos.Info("El título ya no existe.");
                    return;
                }
                Avisos.Info("Cambios guardados.");
            }

            // Vuelve al Master: se cierra este documento y se recarga el listado
            _principal.RefrescarMaster();
            _principal.CerrarDocumento(this);
        }
        catch (Exception ex)
        {
            Avisos.Error(ex);
        }
        finally
        {
            MostrarCarga(false);
        }
    }

    private async void BtnEliminar_Click(object sender, RoutedEventArgs e)
    {
        if (_id == null) return;
        if (!Avisos.Confirmar("¿Eliminar este título?")) return;

        MostrarCarga(true);
        try
        {
            await Sesion.Titulos.EliminarAsync(_id.Value);
            _principal.RefrescarMaster();
            _principal.CerrarDocumento(this);
        }
        catch (Exception ex)
        {
            Avisos.Error(ex);
        }
        finally
        {
            MostrarCarga(false);
        }
    }

    private void BtnCancelar_Click(object sender, RoutedEventArgs e)
    {
        _principal.CerrarDocumento(this);
    }

    // ================= Auxiliares =================

    private void MostrarCarga(bool cargando)
    {
        barraCarga.Visibility = cargando ? Visibility.Visible : Visibility.Collapsed;
        btnGuardar.IsEnabled = !cargando;
        btnEliminar.IsEnabled = !cargando;
    }

    private static string? TextoONulo(string texto)
    {
        texto = texto.Trim();
        if (texto == "") return null;
        return texto;
    }

    private static List<string> SepararPorComas(string texto)
    {
        List<string> lista = new List<string>();
        foreach (string parte in texto.Split(','))
        {
            string limpio = parte.Trim();
            if (limpio != "") lista.Add(limpio);
        }
        return lista;
    }
}
