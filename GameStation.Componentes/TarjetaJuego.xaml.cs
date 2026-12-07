using System;
using System.ComponentModel;
using System.Globalization;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Media;
using System.Windows.Media.Animation;
using System.Windows.Media.Imaging;

namespace GameStation.Componentes
{
    public partial class TarjetaJuego : UserControl
    {
        private int _juegoId = 1;
        private string _titulo = "Juego sin título";
        private string _plataforma = "PC";
        private decimal _precio = 0.00m;
        private string _rutaImagen = string.Empty;

        private readonly Brush _bordeNormal = new SolidColorBrush(
            (Color)ColorConverter.ConvertFromString("#2a475e"));
        private readonly Brush _bordeHover = new SolidColorBrush(
            (Color)ColorConverter.ConvertFromString("#66c0f4"));
        private readonly Brush _fondoNormal = new SolidColorBrush(
            (Color)ColorConverter.ConvertFromString("#1b2838"));
        private readonly Brush _fondoHover = new SolidColorBrush(
            (Color)ColorConverter.ConvertFromString("#22364d"));

        [Category("Acciones GameStation")]
        [Description("Se produce al pulsar el botón Añadir al carrito de la tarjeta.")]
        public event EventHandler<CarritoEventArgs>? AgregadoAlCarrito;

        public TarjetaJuego()
        {
            InitializeComponent();
            RefrescarVista();

            MouseEnter += TarjetaJuego_MouseEnter;
            MouseLeave += TarjetaJuego_MouseLeave;
        }

        private void TarjetaJuego_MouseEnter(object sender, System.Windows.Input.MouseEventArgs e)
        {
            if (CardBorder != null)
            {
                CardBorder.BorderBrush = _bordeHover;
                CardBorder.BorderThickness = new Thickness(2.5);
                CardBorder.Background = _fondoHover;
            }

            if (OverlayBrillo != null)
            {
                OverlayBrillo.BeginAnimation(
                    UIElement.OpacityProperty,
                    new DoubleAnimation(1.0, TimeSpan.FromMilliseconds(180)));
            }

            if (ImgCaratula?.RenderTransform is ScaleTransform zoom)
            {
                var anim = new DoubleAnimation(1.08, TimeSpan.FromMilliseconds(220))
                {
                    EasingFunction = new QuadraticEase { EasingMode = EasingMode.EaseOut }
                };
                zoom.BeginAnimation(ScaleTransform.ScaleXProperty, anim);
                zoom.BeginAnimation(ScaleTransform.ScaleYProperty, anim);
            }
        }

        private void TarjetaJuego_MouseLeave(object sender, System.Windows.Input.MouseEventArgs e)
        {
            if (CardBorder != null)
            {
                CardBorder.BorderBrush = _bordeNormal;
                CardBorder.BorderThickness = new Thickness(1.5);
                CardBorder.Background = _fondoNormal;
            }

            if (OverlayBrillo != null)
            {
                OverlayBrillo.BeginAnimation(
                    UIElement.OpacityProperty,
                    new DoubleAnimation(0.0, TimeSpan.FromMilliseconds(160)));
            }

            if (ImgCaratula?.RenderTransform is ScaleTransform zoom)
            {
                var anim = new DoubleAnimation(1.0, TimeSpan.FromMilliseconds(180))
                {
                    EasingFunction = new QuadraticEase { EasingMode = EasingMode.EaseOut }
                };
                zoom.BeginAnimation(ScaleTransform.ScaleXProperty, anim);
                zoom.BeginAnimation(ScaleTransform.ScaleYProperty, anim);
            }
        }

        [Category("Datos del juego")]
        [Description("Identificador único del juego en la base de datos.")]
        [DefaultValue(1)]
        public int JuegoId
        {
            get => _juegoId;
            set => _juegoId = value;
        }

        [Category("Datos del juego")]
        [Description("Título visible del videojuego.")]
        [DefaultValue("Juego sin título")]
        public string Titulo
        {
            get => _titulo;
            set
            {
                _titulo = value;
                RefrescarVista();
            }
        }

        [Category("Datos del juego")]
        [Description("Plataforma del juego (por ejemplo PC, PS5, Xbox).")]
        [DefaultValue("PC")]
        public string Plataforma
        {
            get => _plataforma;
            set
            {
                _plataforma = value;
                RefrescarVista();
            }
        }

        [Category("Datos del juego")]
        [Description("Precio del juego en euros.")]
        [DefaultValue(typeof(decimal), "0.00")]
        public decimal Precio
        {
            get => _precio;
            set
            {
                _precio = value;
                RefrescarVista();
            }
        }

        [Category("Apariencia")]
        [Description("Ruta o URI de la carátula del juego.")]
        [DefaultValue("")]
        public string RutaImagen
        {
            get => _rutaImagen;
            set
            {
                _rutaImagen = value;
                CargarImagen();
            }
        }

        public void EstablecerImagen(BitmapImage? imagen)
        {
            if (ImgCaratula != null)
            {
                ImgCaratula.Source = imagen;
            }
        }

        private void RefrescarVista()
        {
            if (TxtTitulo == null || TxtPrecio == null)
            {
                return;
            }

            TxtTitulo.Text = _titulo;

            if (_precio == 0m)
            {
                TxtPrecio.Text = "Gratis";
                TxtPrecio.Foreground = Brushes.MediumSpringGreen;
            }
            else
            {
                TxtPrecio.Text = $"{_precio.ToString("0.00", new CultureInfo("es-ES"))} €";
                TxtPrecio.Foreground = Brushes.White;
            }
        }

        private void CargarImagen()
        {
            if (ImgCaratula == null || string.IsNullOrWhiteSpace(_rutaImagen))
            {
                return;
            }

            try
            {
                ImgCaratula.Source = new BitmapImage(new Uri(_rutaImagen, UriKind.RelativeOrAbsolute));
            }
            catch
            {
            }
        }

        private void BtnAnadirCarrito_Click(object sender, RoutedEventArgs e)
        {
            AgregadoAlCarrito?.Invoke(
                this,
                new CarritoEventArgs(_juegoId, _titulo, _plataforma, _precio));
        }
    }
}