using System;
using System.IO;
using System.Runtime.InteropServices;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Input;
using System.Windows.Interop;
using System.Windows.Media;
using System.Windows.Media.Animation;
using System.Windows.Media.Imaging;
using Microsoft.Win32;

namespace MarcoFotos;

public partial class MainWindow : Window
{
    [DllImport("dwmapi.dll")]
    private static extern int DwmSetWindowAttribute(IntPtr hwnd, int attr, ref int value, int size);

    [StructLayout(LayoutKind.Sequential)]
    private struct MARGINS { public int Left, Right, Top, Bottom; }

    [DllImport("dwmapi.dll")]
    private static extern int DwmExtendFrameIntoClientArea(IntPtr hwnd, ref MARGINS margins);

    private void Barra_Mover(object sender, MouseButtonEventArgs e)
{
    try { DragMove(); } catch (InvalidOperationException) { }
}

    // Paleta: nombre, color y opacidad sugerida al elegirlo
    private static readonly (string Nombre, string Hex, byte Alfa)[] Colores =
    {
        ("Cristal",  "#FFFFFF", 0x18), ("Negro",   "#000000", 0x60),
        ("Gris",     "#808080", 0x50), ("Rojo",    "#EF4444", 0x50),
        ("Naranja",  "#F97316", 0x50), ("Ámbar",   "#F59E0B", 0x50),
        ("Amarillo", "#EAB308", 0x50), ("Lima",    "#84CC16", 0x50),
        ("Verde",    "#10B981", 0x50), ("Turquesa","#14B8A6", 0x50),
        ("Cian",     "#06B6D4", 0x50), ("Azul",    "#3B82F6", 0x50),
        ("Índigo",   "#6366F1", 0x50), ("Morado",  "#8B5CF6", 0x50),
        ("Rosa",     "#EC4899", 0x50), ("Marrón",  "#92400E", 0x50),
    };

    private Color _color = Colors.White;
    private byte _alfa = 0x18;
    private bool _actualizando = true; // evita eventos mientras se arma la ventana

    public MainWindow()
    {
        // Si ocurre un error, lo muestra y lo guarda en error.log
        Application.Current.DispatcherUnhandledException += (s, e) =>
        {
            var ruta = System.IO.Path.Combine(AppContext.BaseDirectory, "error.log");
            File.WriteAllText(ruta, e.Exception.ToString());
            MessageBox.Show(e.Exception.Message + "\n\nDetalle guardado en:\n" + ruta,
                            "Error en MarcoFotos");
            e.Handled = true;
        };

        InitializeComponent();
        ConstruirPaleta();
        ActualizarCampos();
        _actualizando = false;
    }

    // ---------- Efecto cristal ----------
    protected override void OnSourceInitialized(EventArgs e)
    {
        base.OnSourceInitialized(e);
        var hwnd = new WindowInteropHelper(this).Handle;

        HwndSource.FromHwnd(hwnd).CompositionTarget.BackgroundColor = Colors.Transparent;
        var margenes = new MARGINS { Left = -1, Right = -1, Top = -1, Bottom = -1 };
        DwmExtendFrameIntoClientArea(hwnd, ref margenes);

        int acrilico = 3;
        DwmSetWindowAttribute(hwnd, 38, ref acrilico, sizeof(int));

        int esquinas = 2;
        DwmSetWindowAttribute(hwnd, 33, ref esquinas, sizeof(int));

        int sinColor = unchecked((int)0xFFFFFFFE);
        DwmSetWindowAttribute(hwnd, 34, ref sinColor, sizeof(int)); // sin borde
        DwmSetWindowAttribute(hwnd, 35, ref sinColor, sizeof(int)); // sin color de título
    }

    // ---------- Menú (clic derecho) ----------
    private void Marco_ClicDerecho(object sender, MouseButtonEventArgs e)
    {
        PanelColor.IsOpen = false;
        MenuPopup.IsOpen = true;
    }

    private void MenuElegir_Click(object sender, RoutedEventArgs e)
    {
        MenuPopup.IsOpen = false;
        ElegirImagen();
    }

    private void MenuQuitar_Click(object sender, RoutedEventArgs e)
    {
        MenuPopup.IsOpen = false;
        QuitarImagen();
    }

    private void MenuColor_Click(object sender, RoutedEventArgs e)
    {
        MenuPopup.IsOpen = false;
        PanelColor.IsOpen = true;
    }

    private void ElegirImagen()
    {
        var dialogo = new OpenFileDialog
        {
            Title = "Elige una imagen",
            Filter = "Imágenes|*.png;*.jpg;*.jpeg;*.bmp;*.gif"
        };
        if (dialogo.ShowDialog() != true) return;

        var bmp = new BitmapImage();
        bmp.BeginInit();
        bmp.UriSource = new Uri(dialogo.FileName);
        bmp.DecodePixelWidth = 800;
        bmp.CacheOption = BitmapCacheOption.OnLoad;
        bmp.EndInit();
        bmp.Freeze();

        _imagenOriginal = bmp;
        _giro = 0;
        MostrarImagen();
    }

private void QuitarImagen()
{
    _imagenOriginal = null;
    _giro = 0;
    Foto.Background = null;
    Pista.Visibility = Visibility.Visible;
}

// Dibuja la imagen aplicando el giro actual
private void MostrarImagen()
{
    if (_imagenOriginal is null) return;

    BitmapSource fuente = _giro == 0
        ? _imagenOriginal
        : new TransformedBitmap(_imagenOriginal, new RotateTransform(_giro));

    if (fuente.CanFreeze) fuente.Freeze();

    Foto.Background = new ImageBrush(fuente) { Stretch = Stretch.UniformToFill };
    Pista.Visibility = Visibility.Collapsed;
}

private void Girar(int grados)
{
    if (_imagenOriginal is null) return; // sin foto, no hay nada que girar
    _giro = (_giro + grados + 360) % 360;
    MostrarImagen();
}

private void GirarIzquierda_Click(object sender, RoutedEventArgs e) => Girar(-90);
private void GirarDerecha_Click(object sender, RoutedEventArgs e) => Girar(90);
    // ---------- Panel de color ----------
    private void ConstruirPaleta()
    {
        foreach (var (nombre, hex, alfa) in Colores)
        {
            var color = (Color)ColorConverter.ConvertFromString(hex)!;
            var muestra = new Border
            {
                Width = 24, Height = 24, Margin = new Thickness(2),
                CornerRadius = new CornerRadius(12),
                Background = new SolidColorBrush(color),
                BorderBrush = new SolidColorBrush(Color.FromArgb(0x60, 255, 255, 255)),
                BorderThickness = new Thickness(1),
                Cursor = Cursors.Hand,
                ToolTip = nombre
            };
            muestra.MouseLeftButtonUp += (_, _) =>
            {
                _color = color;
                _alfa = alfa;
                AplicarColor();
            };
            PaletaPanel.Children.Add(muestra);
        }
    }

    // Pinta el marco y sincroniza los campos (menos el que se está editando)
    private void AplicarColor(Control? origen = null)
    {
        Marco.Background = new SolidColorBrush(Color.FromArgb(_alfa, _color.R, _color.G, _color.B));
        ActualizarCampos(origen);
    }

    private void ActualizarCampos(Control? origen = null)
    {
        _actualizando = true;
        if (origen != HexBox) HexBox.Text = $"{_color.R:X2}{_color.G:X2}{_color.B:X2}";
        if (origen != RBox) RBox.Text = _color.R.ToString();
        if (origen != GBox) GBox.Text = _color.G.ToString();
        if (origen != BBox) BBox.Text = _color.B.ToString();
        if (origen != OpacidadSlider) OpacidadSlider.Value = Math.Round(_alfa / 255.0 * 100);
        VistaPrevia.Background = new SolidColorBrush(Color.FromRgb(_color.R, _color.G, _color.B));
        _actualizando = false;
    }

    private void Hex_TextChanged(object sender, TextChangedEventArgs e)
    {
        if (_actualizando) return;

        var t = HexBox.Text.Trim().TrimStart('#');
        if (t.Length == 3)
            t = new string(new[] { t[0], t[0], t[1], t[1], t[2], t[2] });
        if (t.Length != 6) return;
        if (!int.TryParse(t, System.Globalization.NumberStyles.HexNumber, null, out int v)) return;

        _color = Color.FromRgb((byte)(v >> 16), (byte)(v >> 8), (byte)v);
        AplicarColor(HexBox);
    }

    private void Rgb_TextChanged(object sender, TextChangedEventArgs e)
    {
        if (_actualizando) return;

        if (!byte.TryParse(RBox.Text, out var r) ||
            !byte.TryParse(GBox.Text, out var g) ||
            !byte.TryParse(BBox.Text, out var b)) return;

        _color = Color.FromRgb(r, g, b);
        AplicarColor((Control)sender);
    }

    private void Opacidad_Changed(object sender, RoutedPropertyChangedEventArgs<double> e)
    {
        if (_actualizando) return;

        _alfa = (byte)Math.Round(OpacidadSlider.Value / 100.0 * 255);
        AplicarColor(OpacidadSlider);
    }

    // ---------- Distinge entre el arrastre y abrir el explorador de archivos ----------

private BitmapSource? _imagenOriginal;
private int _giro; // 0, 90, 180 o 270 grados
private Point _inicioClic;
private bool _arrastrando;

private void Marco_Down(object sender, MouseButtonEventArgs e)
{
    _inicioClic = e.GetPosition(this);
    _arrastrando = false;
}

private void Marco_Move(object sender, MouseEventArgs e)
{
    if (e.LeftButton != MouseButtonState.Pressed || _arrastrando) return;

    var p = e.GetPosition(this);
    if (Math.Abs(p.X - _inicioClic.X) > SystemParameters.MinimumHorizontalDragDistance ||
        Math.Abs(p.Y - _inicioClic.Y) > SystemParameters.MinimumVerticalDragDistance)
    {
        _arrastrando = true;
        try { DragMove(); } catch (InvalidOperationException) { }
    }
}

private void Marco_Up(object sender, MouseButtonEventArgs e)
{
    if (!_arrastrando)
    {
        MenuPopup.IsOpen = false;
        PanelColor.IsOpen = false;
        ElegirImagen();
    }
    _arrastrando = false;
}

    // ---------- Barra superior animada ----------
    private void MostrarBarra(bool mostrar)
    {
        var duracion = TimeSpan.FromMilliseconds(220);
        var suavizado = new CubicEase { EasingMode = EasingMode.EaseOut };

        BarraDesplazamiento.BeginAnimation(TranslateTransform.YProperty,
            new DoubleAnimation(mostrar ? 0 : -38, duracion) { EasingFunction = suavizado });

        Barra.BeginAnimation(OpacityProperty,
            new DoubleAnimation(mostrar ? 1 : 0, duracion));
    }

    private void Raiz_MouseEnter(object sender, MouseEventArgs e) => MostrarBarra(true);
    private void Raiz_MouseLeave(object sender, MouseEventArgs e) => MostrarBarra(false);

    private void Minimizar_Click(object sender, RoutedEventArgs e) =>
        WindowState = WindowState.Minimized;

    private void Cerrar_Click(object sender, RoutedEventArgs e) => Close();
}