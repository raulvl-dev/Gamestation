using System;
using System.Collections.ObjectModel;
using System.Globalization;
using System.Linq;
using System.Threading.Tasks;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Input;
using System.Windows.Media;
using System.Windows.Media.Animation;
using System.Windows.Threading;
using GameStation.Componentes;

namespace GameStation.Views
{
    public partial class CarritoWindow : Window
    {
        private readonly ObservableCollection<CarritoEventArgs> _items;
        private readonly CultureInfo _culturaEs = new("es-ES");
        private readonly DispatcherTimer _timerRespuestaVoz;
        private ScrollViewer? _sv;

        public event Func<Task<bool>>? CompraSolicitadaAsync;

        public CarritoWindow(ObservableCollection<CarritoEventArgs> items)
        {
            InitializeComponent();
            _items = items;
            _timerRespuestaVoz = new DispatcherTimer
            {
                Interval = TimeSpan.FromSeconds(5)
            };
            _timerRespuestaVoz.Tick += (_, _) =>
            {
                _timerRespuestaVoz.Stop();
                BannerRespuestaVozCarrito.Visibility = Visibility.Collapsed;
            };
            LstCarrito.ItemsSource = _items;
            _items.CollectionChanged += (_, _) => RefrescarResumen();
            KeyDown += OnKeyDown;
            Loaded += (_, _) =>
            {
                AnimarEntrada();
                LstCarrito.UpdateLayout();
                _sv = ObtenerScrollViewer();
            };
            Closed += (_, _) => _timerRespuestaVoz.Stop();
            RefrescarResumen();
        }

        private void AnimarEntrada()
        {
            RaizCarrito.Opacity = 0;
            TransicionCarrito.Y = 10;
            var duracion = TimeSpan.FromMilliseconds(180);
            var ease = new CubicEase { EasingMode = EasingMode.EaseOut };

            RaizCarrito.BeginAnimation(UIElement.OpacityProperty, new DoubleAnimation(0, 1, duracion) { EasingFunction = ease });
            TransicionCarrito.BeginAnimation(TranslateTransform.YProperty, new DoubleAnimation(10, 0, duracion) { EasingFunction = ease });
        }

        private void OnKeyDown(object sender, KeyEventArgs e)
        {
            if (e.Key == Key.Escape)
            {
                Close();
                e.Handled = true;
            }
            else if (e.Key == Key.Delete)
            {
                QuitarJuego();
                e.Handled = true;
            }
        }

        private ScrollViewer? ObtenerScrollViewer()
        {
            LstCarrito.UpdateLayout();
            if (_sv != null && VisualTreeHelper.GetParent(_sv) != null)
            {
                return _sv;
            }

            _sv = BuscarVisualChild<ScrollViewer>(LstCarrito);
            return _sv;
        }

        private static T? BuscarVisualChild<T>(DependencyObject padre) where T : DependencyObject
        {
            int hijos = VisualTreeHelper.GetChildrenCount(padre);
            for (int i = 0; i < hijos; i++)
            {
                DependencyObject hijo = VisualTreeHelper.GetChild(padre, i);
                if (hijo is T encontrado)
                {
                    return encontrado;
                }

                T? descendiente = BuscarVisualChild<T>(hijo);
                if (descendiente != null)
                {
                    return descendiente;
                }
            }

            return null;
        }

        private int ObtenerIndiceAncla()
        {
            if (LstCarrito.SelectedIndex >= 0)
            {
                return LstCarrito.SelectedIndex;
            }

            if (_sv != null && LstCarrito.Items.Count > 0)
            {
                int desdeOffset = (int)Math.Round(_sv.VerticalOffset / 54.0);
                return Math.Clamp(desdeOffset, 0, LstCarrito.Items.Count - 1);
            }

            return 0;
        }

        public bool DesplazarAbajo(double delta = 54)
        {
            if (_items.Count == 0) return false;

            ScrollViewer? sv = ObtenerScrollViewer();
            if (sv != null && sv.ScrollableHeight > 0.5 && sv.VerticalOffset < sv.ScrollableHeight - 0.5)
            {
                double antes = sv.VerticalOffset;
                sv.ScrollToVerticalOffset(Math.Min(sv.ScrollableHeight, antes + delta));
                sv.UpdateLayout();
                if (Math.Abs(sv.VerticalOffset - antes) > 0.5)
                {
                    int actual = ObtenerIndiceAncla();
                    int siguiente = Math.Min(LstCarrito.Items.Count - 1, actual + 1);
                    LstCarrito.SelectedIndex = siguiente;
                    return true;
                }
            }

            int sig = Math.Min(LstCarrito.Items.Count - 1, ObtenerIndiceAncla() + 1);
            if (sig == LstCarrito.SelectedIndex && LstCarrito.Items.Count == 1)
            {
                return false;
            }

            LstCarrito.SelectedIndex = sig;
            LstCarrito.ScrollIntoView(LstCarrito.Items[sig]);
            LstCarrito.UpdateLayout();
            return true;
        }

        public bool DesplazarArriba(double delta = 54)
        {
            if (_items.Count == 0) return false;

            ScrollViewer? sv = ObtenerScrollViewer();
            if (sv != null && sv.VerticalOffset > 0.5)
            {
                double antes = sv.VerticalOffset;
                sv.ScrollToVerticalOffset(Math.Max(0, antes - delta));
                sv.UpdateLayout();
                if (Math.Abs(antes - sv.VerticalOffset) > 0.5)
                {
                    int actual = ObtenerIndiceAncla();
                    int anterior = Math.Max(0, actual - 1);
                    LstCarrito.SelectedIndex = anterior;
                    return true;
                }
            }

            int ant = Math.Max(0, ObtenerIndiceAncla() - 1);
            if (ant == LstCarrito.SelectedIndex && LstCarrito.Items.Count == 1)
            {
                return false;
            }

            LstCarrito.SelectedIndex = ant;
            LstCarrito.ScrollIntoView(LstCarrito.Items[ant]);
            LstCarrito.UpdateLayout();
            return true;
        }

        public bool IrAlInicio()
        {
            if (_items.Count == 0) return false;

            ScrollViewer? sv = ObtenerScrollViewer();
            if (sv != null)
            {
                sv.ScrollToTop();
                sv.UpdateLayout();
            }

            LstCarrito.SelectedIndex = 0;
            LstCarrito.ScrollIntoView(LstCarrito.Items[0]);
            LstCarrito.UpdateLayout();
            return true;
        }

        public bool IrAlFinal()
        {
            if (_items.Count == 0) return false;

            ScrollViewer? sv = ObtenerScrollViewer();
            if (sv != null)
            {
                sv.ScrollToBottom();
                sv.UpdateLayout();
            }

            int ultimo = LstCarrito.Items.Count - 1;
            LstCarrito.SelectedIndex = ultimo;
            LstCarrito.ScrollIntoView(LstCarrito.Items[ultimo]);
            LstCarrito.UpdateLayout();
            return true;
        }

        public bool QuitarJuego()
        {
            if (_items.Count == 0)
            {
                return false;
            }

            if (LstCarrito.SelectedItem is CarritoEventArgs seleccionado)
            {
                _items.Remove(seleccionado);
            }
            else
            {
                _items.RemoveAt(0);
            }

            RefrescarResumen();
            return true;
        }

        public bool VaciarDesdeFuera()
        {
            if (_items.Count == 0)
            {
                return false;
            }

            _items.Clear();
            RefrescarResumen();
            return true;
        }

        public void CerrarCarrito() => Close();

        public void RefrescarResumenPublico() => RefrescarResumen();

        public void MostrarRespuestaVoz(string comando, string mensaje, bool? exito)
        {
            if (string.IsNullOrWhiteSpace(mensaje))
            {
                return;
            }

            string colorBorde = exito switch
            {
                true => "#34d399",
                false => "#f87171",
                null => "#66c0f4"
            };

            string icono = exito switch
            {
                true => "🔊",
                false => "⚠",
                null => "🎙"
            };

            var converter = new BrushConverter();
            Brush pincelAcento = (Brush)converter.ConvertFrom(colorBorde)!;

            BannerRespuestaVozCarrito.BorderBrush = pincelAcento;
            TxtComandoRespuestaVozCarrito.Foreground = pincelAcento;
            TxtIconoRespuestaVozCarrito.Text = icono;
            TxtComandoRespuestaVozCarrito.Text = string.IsNullOrWhiteSpace(comando)
                ? "RESPUESTA DE VOZ"
                : $"VOZ · \"{comando}\"";
            TxtMensajeRespuestaVozCarrito.Text = mensaje;
            BannerRespuestaVozCarrito.Visibility = Visibility.Visible;

            _timerRespuestaVoz.Stop();
            _timerRespuestaVoz.Start();
        }

        private void RefrescarResumen()
        {
            decimal total = _items.Sum(i => i.Precio);
            TxtResumenArticulos.Text = $"{_items.Count} {(_items.Count == 1 ? "juego" : "juegos")}";
            TxtTotalCarrito.Text = $"Total: {total.ToString("0.00", _culturaEs)} €";
            TxtCarritoVacio.Visibility = _items.Count == 0 ? Visibility.Visible : Visibility.Collapsed;
            BtnComprarCarrito.IsEnabled = _items.Count > 0;
        }

        private void QuitarSeleccionado_Click(object sender, RoutedEventArgs e) => QuitarJuego();

        private void VaciarCarrito_Click(object sender, RoutedEventArgs e)
        {
            _items.Clear();
            RefrescarResumen();
        }

        private async void ComprarCarrito_Click(object sender, RoutedEventArgs e)
        {
            if (_items.Count == 0)
            {
                MessageBox.Show(
                    "El carrito está vacío.",
                    "Carrito GameStation",
                    MessageBoxButton.OK,
                    MessageBoxImage.Information);
                return;
            }

            if (CompraSolicitadaAsync != null)
            {
                bool comprado = await CompraSolicitadaAsync.Invoke();
                if (comprado)
                {
                    RefrescarResumen();
                }
            }
        }

        private void Cerrar_Click(object sender, RoutedEventArgs e) => Close();
    }
}