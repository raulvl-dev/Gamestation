using System;
using System.Collections.Generic;
using System.Collections.ObjectModel;
using System.Globalization;
using System.Linq;
using System.Threading.Tasks;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Input;
using System.Windows.Media;
using System.Windows.Media.Animation;
using System.Windows.Media.Imaging;
using System.Windows.Threading;
using GameStation.Componentes;
using GameStation.Data;
using GameStation.Servicios;

namespace GameStation.Views
{
    public partial class MainWindow : Window
    {
        private readonly string usuarioActual;
        private readonly List<Juego> _juegosBibliotecaUsuario = new List<Juego>();
        private readonly List<Juego> _juegosBibliotecaVisibles = new List<Juego>();
        private readonly List<Juego> _juegosTienda = new List<Juego>();
        private readonly DatabaseHelper _db = new DatabaseHelper();
        private readonly ObservableCollection<CarritoEventArgs> _carrito = new ObservableCollection<CarritoEventArgs>();
        private readonly CultureInfo _culturaEs = new CultureInfo("es-ES");
        private readonly DispatcherTimer _timerRespuestaVoz;

        private AsistenteVozService? _voz;
        private CarritoWindow? _carritoWin;
        private ComandosWindow? _comandosWin;
        private Juego? _juegoBibliotecaSeleccionado;
        private Juego? _juegoDetalleActual;
        private int _indiceTiendaSeleccionado = -1;
        private int _secuenciaRespuestaVoz;
        private bool _cerrandoSesion;
        private bool _cargandoCarritoDesdeBd;

        public MainWindow() : this("Usuario") { }

        public MainWindow(string nombreUsuario)
        {
            InitializeComponent();
            usuarioActual = nombreUsuario;
            BtnPerfil.Content = $"👤 {usuarioActual}";

            _timerRespuestaVoz = new DispatcherTimer
            {
                Interval = TimeSpan.FromSeconds(5)
            };
            _timerRespuestaVoz.Tick += TimerRespuestaVoz_Tick;

            _carrito.CollectionChanged += async (_, _) =>
            {
                ActualizarResumenCarrito();
                _carritoWin?.RefrescarResumenPublico();
                if (!_cargandoCarritoDesdeBd)
                {
                    await GuardarCarritoUsuarioSeguroAsync();
                }
            };

            KeyDown += MainWindow_KeyDown;
            ActualizarColoresMenu(BtnNavBiblioteca);
            ActualizarResumenCarrito();
            ActualizarTextoSeleccionBiblioteca();
            ActualizarTextoSeleccionTienda();
        }

        private void MainWindow_KeyDown(object sender, KeyEventArgs e)
        {
            if (Keyboard.Modifiers == ModifierKeys.Control && e.Key == Key.F)
            {
                CambiarSeccion(Biblioteca, BtnNavBiblioteca);
                PanelDetalleJuego.Visibility = Visibility.Collapsed;
                PanelListaJuegos.Visibility = Visibility.Visible;
                TxtBuscarJuego.Focus();
                e.Handled = true;
                return;
            }

            if (Keyboard.FocusedElement is TextBox)
            {
                if (e.Key == Key.Escape)
                {
                    TxtBuscarJuego.Text = string.Empty;
                    Keyboard.ClearFocus();
                    e.Handled = true;
                }
                return;
            }

            switch (e.Key)
            {
                case Key.Down:
                    _ = EjecutarComandoVozAsync("seleccionar siguiente");
                    e.Handled = true;
                    break;

                case Key.Up:
                    _ = EjecutarComandoVozAsync("seleccionar anterior");
                    e.Handled = true;
                    break;

                case Key.Enter:
                    _ = EjecutarComandoVozAsync("abrir juego");
                    e.Handled = true;
                    break;

                case Key.Escape:
                    _ = EjecutarComandoVozAsync("volver");
                    e.Handled = true;
                    break;
            }
        }

        private async void Window_Loaded(object sender, RoutedEventArgs e)
        {
            AnimarEntradaElemento(Biblioteca, TransicionBiblioteca, 0, 10);
            await CargarBibliotecaUsuarioAsync();
            await CargarCarritoUsuarioAsync();
            await CargarJuegosDesdeMySqlAsync();
            SincronizarTitulosConocidosVoz();
            InicializarVoz();
        }

        private static void AnimarEntradaElemento(UIElement elemento, TranslateTransform? traslado, double offsetX = 0, double offsetY = 8)
        {
            elemento.Opacity = 0.0;
            if (traslado != null)
            {
                traslado.X = offsetX;
                traslado.Y = offsetY;
            }

            var duracion = TimeSpan.FromMilliseconds(190);
            var suavizado = new CubicEase { EasingMode = EasingMode.EaseOut };

            elemento.BeginAnimation(UIElement.OpacityProperty, new DoubleAnimation(0.0, 1.0, duracion) { EasingFunction = suavizado });

            if (traslado != null)
            {
                if (Math.Abs(offsetX) > 0.01)
                {
                    traslado.BeginAnimation(TranslateTransform.XProperty, new DoubleAnimation(offsetX, 0.0, duracion) { EasingFunction = suavizado });
                }

                if (Math.Abs(offsetY) > 0.01)
                {
                    traslado.BeginAnimation(TranslateTransform.YProperty, new DoubleAnimation(offsetY, 0.0, duracion) { EasingFunction = suavizado });
                }
            }
        }

        private static void AnimarEscalaSuave(UIElement elemento, ScaleTransform escala, double desde, double hasta)
        {
            var duracion = TimeSpan.FromMilliseconds(180);
            var suavizado = new CubicEase { EasingMode = EasingMode.EaseOut };

            escala.BeginAnimation(ScaleTransform.ScaleXProperty, new DoubleAnimation(desde, hasta, duracion) { EasingFunction = suavizado });
            escala.BeginAnimation(ScaleTransform.ScaleYProperty, new DoubleAnimation(desde, hasta, duracion) { EasingFunction = suavizado });
            elemento.BeginAnimation(UIElement.OpacityProperty, new DoubleAnimation(0.25, 1.0, duracion) { EasingFunction = suavizado });
        }

        private async Task CargarBibliotecaUsuarioAsync()
        {
            try
            {
                _juegosBibliotecaUsuario.Clear();
                List<Juego> juegos = await _db.ObtenerBibliotecaUsuarioAsync(usuarioActual);
                _juegosBibliotecaUsuario.AddRange(juegos);

                RenderizarBiblioteca(_juegosBibliotecaUsuario);
            }
            catch (Exception ex)
            {
                MessageBox.Show(
                    $"No se pudo cargar la biblioteca de {usuarioActual}:\n{ex.Message}",
                    "GameStation",
                    MessageBoxButton.OK,
                    MessageBoxImage.Warning);
            }
        }

        private async Task CargarCarritoUsuarioAsync()
        {
            _cargandoCarritoDesdeBd = true;
            try
            {
                List<CarritoEventArgs> guardados = await _db.ObtenerCarritoUsuarioAsync(usuarioActual);
                _carrito.Clear();
                foreach (CarritoEventArgs item in guardados)
                {
                    _carrito.Add(item);
                }
                ActualizarResumenCarrito();
            }
            catch (Exception ex)
            {
                MessageBox.Show(
                    $"No se pudo cargar el carrito guardado de {usuarioActual}:\n{ex.Message}\n\nRevisa que exista la tabla CarritoUsuario en la base de datos 'gamestation'.",
                    "Carrito GameStation",
                    MessageBoxButton.OK,
                    MessageBoxImage.Warning);
            }
            finally
            {
                _cargandoCarritoDesdeBd = false;
            }
        }

        private async Task GuardarCarritoUsuarioSeguroAsync()
        {
            try
            {
                await _db.GuardarCarritoUsuarioAsync(usuarioActual, _carrito);
            }
            catch (Exception ex)
            {
                if (_voz != null)
                {
                    _voz.Responder("carrito", $"Error al guardar el carrito: {ex.Message}", false);
                }
                else
                {
                    TxtDiagnosticoVoz.Text = $"Error al guardar carrito: {ex.Message}";
                    TxtDiagnosticoVoz.Foreground = (Brush)new BrushConverter().ConvertFrom("#f87171")!;
                }
            }
        }

        private async Task<List<string>> ObtenerJuegosYaEnBibliotecaDelCarritoAsync()
        {
            List<Juego> bibliotecaActual = await _db.ObtenerBibliotecaUsuarioAsync(usuarioActual);
            _juegosBibliotecaUsuario.Clear();
            _juegosBibliotecaUsuario.AddRange(bibliotecaActual);

            HashSet<int> idsEnBiblioteca = bibliotecaActual.Select(j => j.Id).ToHashSet();
            HashSet<string> titulosEnBiblioteca = bibliotecaActual
                .Select(j => j.Titulo.Trim())
                .ToHashSet(StringComparer.OrdinalIgnoreCase);

            return _carrito
                .Where(item => idsEnBiblioteca.Contains(item.JuegoId) || titulosEnBiblioteca.Contains(item.Titulo.Trim()))
                .Select(item => item.Titulo)
                .Distinct(StringComparer.OrdinalIgnoreCase)
                .ToList();
        }

        private async Task<bool> ConfirmarCompraCarritoAsync()
        {
            if (_carrito.Count == 0)
            {
                _voz?.Responder("comprar", "El carrito está vacío.", false);
                return false;
            }

            List<string> yaComprados = await ObtenerJuegosYaEnBibliotecaDelCarritoAsync();
            if (yaComprados.Count > 0)
            {
                _voz?.Responder(
                    "comprar",
                    $"No se puede completar la compra. Ya tienes en tu biblioteca: {string.Join(", ", yaComprados)}.",
                    false);
                await Dispatcher.Yield(DispatcherPriority.Render);
                MessageBox.Show(
                    $"No se puede completar la compra porque ya tienes en tu biblioteca:\n• {string.Join("\n• ", yaComprados)}\n\nQuítalos del carrito para poder comprar el resto.",
                    "Juego ya en la biblioteca",
                    MessageBoxButton.OK,
                    MessageBoxImage.Warning);
                return false;
            }

            decimal total = _carrito.Sum(i => i.Precio);
            MessageBoxResult confirmacion = MessageBox.Show(
                $"¿Confirmar compra de {_carrito.Count} {(_carrito.Count == 1 ? "juego" : "juegos")} por {total.ToString("0.00", _culturaEs)} € para '{usuarioActual}'?",
                "Confirmar compra",
                MessageBoxButton.YesNo,
                MessageBoxImage.Question);

            if (confirmacion != MessageBoxResult.Yes)
            {
                _voz?.Responder("comprar", "Compra cancelada.", false);
                return false;
            }

            try
            {
                await _db.ComprarCarritoUsuarioAsync(usuarioActual, _carrito);
            }
            catch (InvalidOperationException ex)
            {
                _voz?.Responder("comprar", ex.Message, false);
                await Dispatcher.Yield(DispatcherPriority.Render);
                MessageBox.Show(
                    ex.Message,
                    "Juego ya en la biblioteca",
                    MessageBoxButton.OK,
                    MessageBoxImage.Warning);
                return false;
            }
            catch (Exception ex)
            {
                _voz?.Responder("comprar", $"No se ha podido completar la compra: {ex.Message}", false);
                await Dispatcher.Yield(DispatcherPriority.Render);
                MessageBox.Show(
                    $"No se ha podido completar la compra:\n{ex.Message}",
                    "GameStation",
                    MessageBoxButton.OK,
                    MessageBoxImage.Warning);
                return false;
            }

            _cargandoCarritoDesdeBd = true;
            try
            {
                _carrito.Clear();
            }
            finally
            {
                _cargandoCarritoDesdeBd = false;
            }
            ActualizarResumenCarrito();
            await CargarBibliotecaUsuarioAsync();
            SincronizarTitulosConocidosVoz();

            _voz?.Responder(
                "comprar",
                $"Compra realizada. Los juegos ya están disponibles en la biblioteca de {usuarioActual}.",
                true);
            await Dispatcher.Yield(DispatcherPriority.Render);

            MessageBox.Show(
                $"Compra realizada. Los juegos ya están disponibles en la biblioteca de {usuarioActual}.",
                "GameStation",
                MessageBoxButton.OK,
                MessageBoxImage.Information);

            return true;
        }

        private async Task ComprarCarritoPorVozAsync(string comando)
        {
            if (_carrito.Count == 0)
            {
                _voz?.Responder(comando, "No hay juegos en el carrito para comprar.", false);
                return;
            }

            try
            {
                List<string> yaComprados = await ObtenerJuegosYaEnBibliotecaDelCarritoAsync();
                if (yaComprados.Count > 0)
                {
                    string listaDuplicados = string.Join(", ", yaComprados);
                    _voz?.Responder(
                        comando,
                        $"No se puede comprar. Ya tienes en tu biblioteca: {listaDuplicados}.",
                        false);
                    return;
                }

                decimal total = _carrito.Sum(i => i.Precio);
                int cantidad = _carrito.Count;

                await _db.ComprarCarritoUsuarioAsync(usuarioActual, _carrito);
                _cargandoCarritoDesdeBd = true;
                try
                {
                    _carrito.Clear();
                }
                finally
                {
                    _cargandoCarritoDesdeBd = false;
                }
                ActualizarResumenCarrito();
                _carritoWin?.RefrescarResumenPublico();
                await CargarBibliotecaUsuarioAsync();
                SincronizarTitulosConocidosVoz();

                _voz?.Responder(
                    comando,
                    $"Compra completada. Se han añadido {cantidad} {(cantidad == 1 ? "juego" : "juegos")} por {total.ToString("0.00", _culturaEs)} € a la biblioteca de {usuarioActual}.",
                    true);
            }
            catch (InvalidOperationException ex)
            {
                _voz?.Responder(comando, ex.Message, false);
            }
            catch (Exception ex)
            {
                _voz?.Responder(comando, $"No se ha podido completar la compra: {ex.Message}", false);
            }
        }

        private void RenderizarBiblioteca(IEnumerable<Juego> juegos, bool esFiltro = false)
        {
            ListaBibliotecaUsuario.Children.Clear();
            PanelBibliotecaUsuario.Children.Clear();
            _juegosBibliotecaVisibles.Clear();

            var lista = juegos.ToList();
            _juegosBibliotecaVisibles.AddRange(lista);

            foreach (Juego juego in lista)
            {
                bool estaSeleccionado = _juegoBibliotecaSeleccionado != null &&
                                        _juegoBibliotecaSeleccionado.Id == juego.Id;

                var btnLista = new Button
                {
                    Content = estaSeleccionado ? $"▸ 🎮  {juego.Titulo}" : $"🎮  {juego.Titulo}",
                    Tag = juego,
                    Style = (Style)FindResource("BibliotecaSidebarItemStyle"),
                    HorizontalAlignment = HorizontalAlignment.Stretch,
                    Foreground = (Brush)new BrushConverter().ConvertFrom(estaSeleccionado ? "#66c0f4" : "#c6d4df")!,
                    Background = (Brush)new BrushConverter().ConvertFrom(estaSeleccionado ? "#1d2a3d" : "Transparent")!,
                    FontWeight = estaSeleccionado ? FontWeights.Bold : FontWeights.Normal
                };
                btnLista.Click += SeleccionarJuegoLista_Click;
                btnLista.MouseDoubleClick += AbrirDetalleJuego_Click;
                ListaBibliotecaUsuario.Children.Add(btnLista);

                var img = new Image
                {
                    Source = new BitmapImage(new Uri(juego.ImagenGrid, UriKind.RelativeOrAbsolute)),
                    Stretch = Stretch.UniformToFill
                };
                RenderOptions.SetBitmapScalingMode(img, BitmapScalingMode.HighQuality);

                var btnTarjeta = new Button
                {
                    Content = img,
                    Tag = juego,
                    Background = Brushes.Transparent,
                    BorderThickness = new Thickness(0),
                    Padding = new Thickness(0),
                    Cursor = System.Windows.Input.Cursors.Hand
                };
                btnTarjeta.Click += TarjetaBiblioteca_Click;

                var card = new Border
                {
                    Width = 172,
                    Height = 242,
                    Margin = new Thickness(8),
                    Style = (Style)FindResource("SteamGridCardStyle"),
                    BorderBrush = (Brush)new BrushConverter().ConvertFrom(estaSeleccionado ? "#66c0f4" : "#27364c")!,
                    BorderThickness = new Thickness(estaSeleccionado ? 2.5 : 1.5),
                    Child = btnTarjeta
                };
                PanelBibliotecaUsuario.Children.Add(card);
            }

            if (_juegoBibliotecaSeleccionado != null &&
                !_juegosBibliotecaVisibles.Any(j => j.Id == _juegoBibliotecaSeleccionado.Id))
            {
                _juegoBibliotecaSeleccionado = null;
            }

            ActualizarTextoSeleccionBiblioteca();
            TxtEtiquetaBiblioteca.Text = $"▾ TU BIBLIOTECA ({_juegosBibliotecaUsuario.Count})";
            TxtContadorJuegos.Text = esFiltro
                ? $"Resultados ({lista.Count})"
                : $"Juegos de {usuarioActual} ({lista.Count})";
        }

        private async Task CargarJuegosDesdeMySqlAsync()
        {
            try
            {
                PanelTarjetasJuegos.Children.Clear();
                _juegosTienda.Clear();

                List<Juego> juegos = await _db.ObtenerJuegosAsync();
                _juegosTienda.AddRange(juegos);

                for (int i = 0; i < juegos.Count; i++)
                {
                    Juego juego = juegos[i];
                    int indiceCapturado = i;

                    var tarjeta = new TarjetaJuego
                    {
                        JuegoId = juego.Id,
                        Titulo = juego.Titulo,
                        Plataforma = juego.Plataforma,
                        Precio = juego.Precio,
                        RutaImagen = juego.ImagenBanner,
                        Tag = juego
                    };

                    var contenedorTarjeta = new Border
                    {
                        Margin = new Thickness(6),
                        Padding = new Thickness(3),
                        CornerRadius = new CornerRadius(8),
                        BorderThickness = new Thickness(2),
                        BorderBrush = Brushes.Transparent,
                        Background = Brushes.Transparent,
                        Tag = juego,
                        Child = tarjeta
                    };

                    tarjeta.AgregadoAlCarrito += Tarjeta_AgregadoAlCarrito;
                    contenedorTarjeta.MouseLeftButtonDown += (_, _) => SeleccionarJuegoTiendaPorIndice(indiceCapturado);
                    PanelTarjetasJuegos.Children.Add(contenedorTarjeta);
                }

                if (_juegosTienda.Count > 0 && _indiceTiendaSeleccionado < 0)
                {
                    SeleccionarJuegoTiendaPorIndice(0);
                }
                else
                {
                    ActualizarTextoSeleccionTienda();
                    RefrescarResaltadoTienda();
                }
            }
            catch (Exception ex)
            {
                MessageBox.Show(
                    $"No se pudieron cargar los juegos desde MySQL:\n{ex.Message}",
                    "GameStation",
                    MessageBoxButton.OK,
                    MessageBoxImage.Warning);
            }
        }

        private void SincronizarTitulosConocidosVoz()
        {
            IEnumerable<string> titulos = _juegosBibliotecaUsuario
                .Select(j => j.Titulo)
                .Concat(_juegosTienda.Select(j => j.Titulo));

            _voz?.ActualizarTitulosConocidos(titulos);
        }

        private void ActualizarResumenCarrito()
        {
            decimal total = _carrito.Sum(i => i.Precio);
            BtnAbrirCarrito.Content = $"🛒 Carrito ({_carrito.Count}) — {total.ToString("0.00", _culturaEs)} €";
        }

        private void Tarjeta_AgregadoAlCarrito(object? sender, CarritoEventArgs e)
        {
            _carrito.Add(e);
            ActualizarResumenCarrito();
        }

        private void AbrirCarrito_Click(object sender, RoutedEventArgs e)
        {
            if (_carritoWin is { IsLoaded: true })
            {
                _carritoWin.Activate();
                return;
            }

            _carritoWin = new CarritoWindow(_carrito)
            {
                Owner = this
            };
            _carritoWin.CompraSolicitadaAsync += ConfirmarCompraCarritoAsync;
            _carritoWin.Closed += (_, _) =>
            {
                _carritoWin = null;
                ActualizarResumenCarrito();
            };
            _carritoWin.Show();
        }

        private void InicializarVoz()
        {
            _voz = new AsistenteVozService();
            SincronizarTitulosConocidosVoz();

            _voz.EstadoActualizado += e =>
            {
                Dispatcher.Invoke(() =>
                {
                    TxtEstadoMicrofono.Text = e.EstadoMicrofono;
                    TxtDiagnosticoVoz.Text = e.MensajeDiagnostico;

                    BadgeMicrofono.Background = (Brush)new BrushConverter().ConvertFrom(
                        e.MicrofonoActivo ? "#122923" : "#1a2230")!;
                    BadgeMicrofono.BorderBrush = (Brush)new BrushConverter().ConvertFrom(
                        e.MicrofonoActivo ? "#10b981" : "#2d3b52")!;
                    IndicadorMicrofono.Fill = (Brush)new BrushConverter().ConvertFrom(
                        e.MicrofonoActivo ? "#34d399" : "#64748b")!;
                    TxtEstadoMicrofono.Foreground = (Brush)new BrushConverter().ConvertFrom(
                        e.MicrofonoActivo ? "#34d399" : "#94a3b8")!;

                    string colorDiagnostico = e.ComandoExitoso switch
                    {
                        true => "#4ade80",
                        false => "#f87171",
                        null => "#c6d4df"
                    };
                    TxtDiagnosticoVoz.Foreground = (Brush)new BrushConverter().ConvertFrom(colorDiagnostico)!;
                });
            };

            _voz.RespuestaGenerada += respuesta =>
            {
                Dispatcher.Invoke(() => MostrarRespuestaVozEnPantalla(respuesta));
            };

            _voz.ComandoReconocido += comando =>
            {
                Dispatcher.Invoke(() => _ = EjecutarComandoVozAsync(comando));
            };

            _voz.TextoDictadoReconocido += textoDictado =>
            {
                Dispatcher.Invoke(() =>
                {
                    try
                    {
                        CambiarSeccion(Biblioteca, BtnNavBiblioteca);
                        PanelDetalleJuego.Visibility = Visibility.Collapsed;
                        PanelListaJuegos.Visibility = Visibility.Visible;
                        TxtBuscarJuego.Text = textoDictado;
                        TxtBuscarJuego.Focus();
                        TxtBuscarJuego.CaretIndex = TxtBuscarJuego.Text.Length;

                        int coincidencias = _juegosBibliotecaUsuario.Count(j =>
                            j.Titulo.Contains(textoDictado.Trim(), StringComparison.OrdinalIgnoreCase));

                        string mensaje = coincidencias == 0
                            ? $"Buscando {textoDictado}. No se encontraron coincidencias."
                            : $"Buscando {textoDictado}. Se han encontrado {coincidencias} {(coincidencias == 1 ? "coincidencia" : "coincidencias")}.";

                        _voz?.Responder("dictar busqueda", mensaje, coincidencias > 0);
                    }
                    catch (Exception ex)
                    {
                        _voz?.Responder("dictar busqueda", $"Error al buscar por voz: {ex.Message}", false);
                    }
                });
            };

            _voz.IniciarEscucha();
        }

        private void MostrarRespuestaVozEnPantalla(RespuestaVozEventArgs respuesta)
        {
            if (string.IsNullOrWhiteSpace(respuesta.Mensaje))
            {
                return;
            }

            _secuenciaRespuestaVoz++;
            _timerRespuestaVoz.Stop();

            string colorAcento = respuesta.Exito switch
            {
                true => "#34d399",
                false => "#f87171",
                null => "#66c0f4"
            };

            string colorFondoIcono = respuesta.Exito switch
            {
                true => "#122923",
                false => "#31181e",
                null => "#1b2b40"
            };

            string icono = respuesta.Exito switch
            {
                true => "🔊",
                false => "⚠",
                null => "🎙"
            };

            var converter = new BrushConverter();
            Brush pincelAcento = (Brush)converter.ConvertFrom(colorAcento)!;

            PanelRespuestaVoz.BorderBrush = pincelAcento;
            TxtTituloRespuestaVoz.Foreground = pincelAcento;
            IconoRespuestaVozBg.Background = (Brush)converter.ConvertFrom(colorFondoIcono)!;
            TxtIconoRespuestaVoz.Text = icono;
            TxtMensajeRespuestaVoz.Text = respuesta.Mensaje;

            if (!string.IsNullOrWhiteSpace(respuesta.Comando))
            {
                TxtComandoRespuestaVoz.Text = $"\"{respuesta.Comando}\"";
                BadgeComandoEjecutado.Visibility = Visibility.Visible;
            }
            else
            {
                BadgeComandoEjecutado.Visibility = Visibility.Collapsed;
            }

            PanelRespuestaVoz.BeginAnimation(UIElement.OpacityProperty, null);
            TransicionRespuestaVoz.BeginAnimation(TranslateTransform.YProperty, null);
            PanelRespuestaVoz.Visibility = Visibility.Visible;

            AnimarEntradaElemento(PanelRespuestaVoz, TransicionRespuestaVoz, 0, 12);

            if (_carritoWin is { IsLoaded: true })
            {
                _carritoWin.MostrarRespuestaVoz(respuesta.Comando, respuesta.Mensaje, respuesta.Exito);
            }

            _timerRespuestaVoz.Start();
        }

        private void TimerRespuestaVoz_Tick(object? sender, EventArgs e)
        {
            _timerRespuestaVoz.Stop();
            int secuenciaActual = _secuenciaRespuestaVoz;

            var animSalida = new DoubleAnimation(PanelRespuestaVoz.Opacity, 0.0, TimeSpan.FromMilliseconds(240))
            {
                EasingFunction = new CubicEase { EasingMode = EasingMode.EaseIn }
            };
            animSalida.Completed += (_, _) =>
            {
                if (secuenciaActual == _secuenciaRespuestaVoz)
                {
                    PanelRespuestaVoz.Visibility = Visibility.Collapsed;
                }
            };
            PanelRespuestaVoz.BeginAnimation(UIElement.OpacityProperty, animSalida);
        }

        private async Task EjecutarComandoVozAsync(string comando)
        {
            try
            {
                switch (comando)
                {
                case "tienda":
                    CambiarSeccion(Tienda, BtnNavTienda);
                    _voz?.Responder(comando, "Abriendo la tienda.", true);
                    break;

                case "biblioteca":
                    CambiarSeccion(Biblioteca, BtnNavBiblioteca);
                    _voz?.Responder(comando, "Mostrando la biblioteca.", true);
                    break;

                case "comunidad":
                    CambiarSeccion(Comunidad, BtnNavComunidad);
                    _voz?.Responder(comando, "Abriendo comunidad.", true);
                    break;

                case "soporte":
                    CambiarSeccion(Soporte, BtnNavSoporte);
                    _voz?.Responder(comando, "Abriendo soporte.", true);
                    break;

                case "perfil":
                    CambiarSeccion(Perfil, BtnPerfil);
                    _voz?.Responder(comando, "Abriendo perfil.", true);
                    break;

                case "volver":
                    if (_carritoWin is { IsLoaded: true })
                    {
                        _carritoWin.CerrarCarrito();
                        _voz?.Responder(comando, "Cerrando el carrito.", true);
                    }
                    else if (PanelDetalleJuego.Visibility == Visibility.Visible)
                    {
                        VolverBiblioteca_Click(this, new RoutedEventArgs());
                        _voz?.Responder(comando, "Volviendo a la biblioteca.", true);
                    }
                    else if (Biblioteca.Visibility != Visibility.Visible)
                    {
                        CambiarSeccion(Biblioteca, BtnNavBiblioteca);
                        _voz?.Responder(comando, "Volviendo a la biblioteca.", true);
                    }
                    else
                    {
                        _voz?.Responder(comando, "Ya estás en la vista principal de la biblioteca.", false);
                    }
                    break;

                case "ver carrito":
                case "abrir carrito":
                    AbrirCarrito_Click(this, new RoutedEventArgs());
                    _voz?.Responder(comando, "Abriendo el carrito.", true);
                    break;

                case "cerrar carrito":
                    if (_carritoWin is { IsLoaded: true })
                    {
                        _carritoWin.CerrarCarrito();
                        _voz?.Responder(comando, "Cerrando el carrito.", true);
                    }
                    else
                    {
                        _voz?.Responder(comando, "El carrito no está abierto.", false);
                    }
                    break;

                case "quitar juego":
                case "quitar seleccionado":
                    if (_carrito.Count == 0)
                    {
                        _voz?.Responder(comando, "No hay juegos en el carrito.", false);
                    }
                    else
                    {
                        bool ok = _carritoWin is { IsLoaded: true }
                            ? _carritoWin.QuitarJuego()
                            : _carrito.Remove(_carrito[0]);
                        ActualizarResumenCarrito();
                        _voz?.Responder(
                            comando,
                            ok ? "Juego quitado del carrito." : "No se pudo quitar el juego del carrito.",
                            ok);
                    }
                    break;

                case "vaciar carrito":
                    if (_carrito.Count == 0)
                    {
                        _voz?.Responder(comando, "El carrito ya está vacío.", false);
                    }
                    else
                    {
                        bool ok = _carritoWin is { IsLoaded: true }
                            ? _carritoWin.VaciarDesdeFuera()
                            : DejarCarritoVacio();
                        ActualizarResumenCarrito();
                        _voz?.Responder(
                            comando,
                            ok ? "Carrito vaciado." : "No se pudo vaciar el carrito.",
                            ok);
                    }
                    break;

                case "comprar carrito":
                case "comprar":
                    await ComprarCarritoPorVozAsync(comando);
                    break;

                case "bajar carrito":
                    if (_carritoWin is { IsLoaded: true })
                    {
                        bool ok = _carritoWin.DesplazarAbajo();
                        _voz?.Responder(
                            comando,
                            ok ? "Bajando en el carrito." : "Ya estás al final del carrito.",
                            ok);
                    }
                    else
                    {
                        _voz?.Responder(comando, "Abre primero el carrito para desplazarte.", false);
                    }
                    break;

                case "subir carrito":
                    if (_carritoWin is { IsLoaded: true })
                    {
                        bool ok = _carritoWin.DesplazarArriba();
                        _voz?.Responder(
                            comando,
                            ok ? "Subiendo en el carrito." : "Ya estás al inicio del carrito.",
                            ok);
                    }
                    else
                    {
                        _voz?.Responder(comando, "Abre primero el carrito para desplazarte.", false);
                    }
                    break;

                case "ir al inicio carrito":
                case "ir al inicio":
                    if (_carritoWin is { IsLoaded: true })
                    {
                        bool ok = _carritoWin.IrAlInicio();
                        _voz?.Responder(
                            comando,
                            ok ? "Desplazado al inicio del carrito." : "El carrito está vacío.",
                            ok);
                    }
                    else
                    {
                        _voz?.Responder(comando, "Abre primero el carrito.", false);
                    }
                    break;

                case "ir al final carrito":
                case "ir al final":
                    if (_carritoWin is { IsLoaded: true })
                    {
                        bool ok = _carritoWin.IrAlFinal();
                        _voz?.Responder(
                            comando,
                            ok ? "Desplazado al final del carrito." : "El carrito está vacío.",
                            ok);
                    }
                    else
                    {
                        _voz?.Responder(comando, "Abre primero el carrito.", false);
                    }
                    break;

                case "anadir al carrito":
                    if (Tienda.Visibility != Visibility.Visible)
                    {
                        CambiarSeccion(Tienda, BtnNavTienda);
                    }
                    if (_juegosTienda.Count > 0)
                    {
                        int idx = _indiceTiendaSeleccionado >= 0 ? _indiceTiendaSeleccionado : 0;
                        SeleccionarJuegoTiendaPorIndice(idx);
                        AgregarJuegoTiendaAlCarrito(_juegosTienda[idx]);
                        _voz?.Responder(comando, $"Añadido {_juegosTienda[idx].Titulo} al carrito.", true);
                    }
                    else
                    {
                        _voz?.Responder(comando, "No hay juegos disponibles en la tienda.", false);
                    }
                    break;

                case "anadir primero":
                    if (Tienda.Visibility != Visibility.Visible)
                    {
                        CambiarSeccion(Tienda, BtnNavTienda);
                    }
                    if (_juegosTienda.Count > 0)
                    {
                        SeleccionarJuegoTiendaPorIndice(0);
                        AgregarJuegoTiendaAlCarrito(_juegosTienda[0]);
                        _voz?.Responder(comando, $"Añadido {_juegosTienda[0].Titulo} al carrito.", true);
                    }
                    else
                    {
                        _voz?.Responder(comando, "No hay juegos disponibles en la tienda.", false);
                    }
                    break;

                case "anadir siguiente":
                    if (Tienda.Visibility != Visibility.Visible)
                    {
                        CambiarSeccion(Tienda, BtnNavTienda);
                    }
                    if (_juegosTienda.Count > 0)
                    {
                        int siguiente = (_indiceTiendaSeleccionado + 1) % _juegosTienda.Count;
                        SeleccionarJuegoTiendaPorIndice(siguiente);
                        AgregarJuegoTiendaAlCarrito(_juegosTienda[siguiente]);
                        _voz?.Responder(comando, $"Añadido {_juegosTienda[siguiente].Titulo} al carrito.", true);
                    }
                    else
                    {
                        _voz?.Responder(comando, "No hay juegos disponibles en la tienda.", false);
                    }
                    break;

                case "anadir anterior":
                    if (Tienda.Visibility != Visibility.Visible)
                    {
                        CambiarSeccion(Tienda, BtnNavTienda);
                    }
                    if (_juegosTienda.Count > 0)
                    {
                        int anterior = (_indiceTiendaSeleccionado - 1 + _juegosTienda.Count) % _juegosTienda.Count;
                        SeleccionarJuegoTiendaPorIndice(anterior);
                        AgregarJuegoTiendaAlCarrito(_juegosTienda[anterior]);
                        _voz?.Responder(comando, $"Añadido {_juegosTienda[anterior].Titulo} al carrito.", true);
                    }
                    else
                    {
                        _voz?.Responder(comando, "No hay juegos disponibles en la tienda.", false);
                    }
                    break;

                case "seleccionar juego":
                case "seleccionar primero":
                    if (Tienda.Visibility == Visibility.Visible)
                    {
                        if (_juegosTienda.Count > 0)
                        {
                            SeleccionarJuegoTiendaPorIndice(0);
                            _voz?.Responder(comando, $"Seleccionado {_juegosTienda[0].Titulo} en la tienda.", true);
                        }
                        else
                        {
                            _voz?.Responder(comando, "No hay juegos en la tienda para seleccionar.", false);
                        }
                    }
                    else if (Biblioteca.Visibility == Visibility.Visible)
                    {
                        PanelDetalleJuego.Visibility = Visibility.Collapsed;
                        PanelListaJuegos.Visibility = Visibility.Visible;
                        if (_juegosBibliotecaVisibles.Count > 0)
                        {
                            EstablecerSeleccionBiblioteca(_juegosBibliotecaVisibles[0]);
                            _voz?.Responder(comando, $"Seleccionado {_juegosBibliotecaVisibles[0].Titulo}.", true);
                        }
                        else
                        {
                            _voz?.Responder(comando, "No hay juegos visibles en la biblioteca.", false);
                        }
                    }
                    else
                    {
                        _voz?.Responder(comando, "Esta sección no tiene juegos para seleccionar.", false);
                    }
                    break;

                case "seleccionar siguiente":
                case "siguiente juego":
                    if (Tienda.Visibility == Visibility.Visible)
                    {
                        if (_juegosTienda.Count > 0)
                        {
                            int siguiente = (_indiceTiendaSeleccionado + 1) % _juegosTienda.Count;
                            SeleccionarJuegoTiendaPorIndice(siguiente);
                            _voz?.Responder(comando, $"Seleccionado {_juegosTienda[siguiente].Titulo} en la tienda.", true);
                        }
                        else
                        {
                            _voz?.Responder(comando, "No hay juegos en la tienda para seleccionar.", false);
                        }
                    }
                    else if (Biblioteca.Visibility == Visibility.Visible)
                    {
                        PanelDetalleJuego.Visibility = Visibility.Collapsed;
                        PanelListaJuegos.Visibility = Visibility.Visible;
                        if (_juegosBibliotecaVisibles.Count > 0)
                        {
                            int actual = _juegoBibliotecaSeleccionado != null
                                ? _juegosBibliotecaVisibles.FindIndex(j => j.Id == _juegoBibliotecaSeleccionado.Id)
                                : -1;
                            int siguiente = (actual + 1) % _juegosBibliotecaVisibles.Count;
                            EstablecerSeleccionBiblioteca(_juegosBibliotecaVisibles[siguiente]);
                            _voz?.Responder(comando, $"Seleccionado {_juegosBibliotecaVisibles[siguiente].Titulo}.", true);
                        }
                        else
                        {
                            _voz?.Responder(comando, "No hay juegos visibles en la biblioteca.", false);
                        }
                    }
                    else
                    {
                        _voz?.Responder(comando, "Esta sección no tiene juegos para seleccionar.", false);
                    }
                    break;

                case "seleccionar anterior":
                case "anterior juego":
                    if (Tienda.Visibility == Visibility.Visible)
                    {
                        if (_juegosTienda.Count > 0)
                        {
                            int anterior = (_indiceTiendaSeleccionado - 1 + _juegosTienda.Count) % _juegosTienda.Count;
                            SeleccionarJuegoTiendaPorIndice(anterior);
                            _voz?.Responder(comando, $"Seleccionado {_juegosTienda[anterior].Titulo} en la tienda.", true);
                        }
                        else
                        {
                            _voz?.Responder(comando, "No hay juegos en la tienda para seleccionar.", false);
                        }
                    }
                    else if (Biblioteca.Visibility == Visibility.Visible)
                    {
                        PanelDetalleJuego.Visibility = Visibility.Collapsed;
                        PanelListaJuegos.Visibility = Visibility.Visible;
                        if (_juegosBibliotecaVisibles.Count > 0)
                        {
                            int actual = _juegoBibliotecaSeleccionado != null
                                ? _juegosBibliotecaVisibles.FindIndex(j => j.Id == _juegoBibliotecaSeleccionado.Id)
                                : 0;
                            int anterior = (actual - 1 + _juegosBibliotecaVisibles.Count) % _juegosBibliotecaVisibles.Count;
                            EstablecerSeleccionBiblioteca(_juegosBibliotecaVisibles[anterior]);
                            _voz?.Responder(comando, $"Seleccionado {_juegosBibliotecaVisibles[anterior].Titulo}.", true);
                        }
                        else
                        {
                            _voz?.Responder(comando, "No hay juegos visibles en la biblioteca.", false);
                        }
                    }
                    else
                    {
                        _voz?.Responder(comando, "Esta sección no tiene juegos para seleccionar.", false);
                    }
                    break;

                case "abrir juego":
                case "confirmar seleccion":
                    if (Tienda.Visibility == Visibility.Visible)
                    {
                        if (_juegosTienda.Count > 0)
                        {
                            int idx = _indiceTiendaSeleccionado >= 0 ? _indiceTiendaSeleccionado : 0;
                            SeleccionarJuegoTiendaPorIndice(idx);
                            AgregarJuegoTiendaAlCarrito(_juegosTienda[idx]);
                            _voz?.Responder(comando, $"Añadido {_juegosTienda[idx].Titulo} al carrito desde la tienda.", true);
                        }
                        else
                        {
                            _voz?.Responder(comando, "No hay juegos en la tienda.", false);
                        }
                    }
                    else
                    {
                        CambiarSeccion(Biblioteca, BtnNavBiblioteca);
                        Juego? objetivo = _juegoBibliotecaSeleccionado ?? _juegosBibliotecaVisibles.FirstOrDefault();
                        if (objetivo != null)
                        {
                            EstablecerSeleccionBiblioteca(objetivo);
                            MostrarDetalleJuego(objetivo);
                            _voz?.Responder(comando, $"Abriendo {objetivo.Titulo}.", true);
                        }
                        else
                        {
                            _voz?.Responder(comando, "No hay ningún juego disponible para abrir.", false);
                        }
                    }
                    break;

                case "jugar":
                    if (PanelDetalleJuego.Visibility == Visibility.Visible && _juegoDetalleActual != null)
                    {
                        _voz?.Responder(comando, $"Ejecutando {_juegoDetalleActual.Titulo}.", true);
                        await Dispatcher.Yield(DispatcherPriority.Render);
                        EjecutarJuegoDetalle_Click(this, new RoutedEventArgs());
                    }
                    else if (_juegoBibliotecaSeleccionado != null)
                    {
                        MostrarDetalleJuego(_juegoBibliotecaSeleccionado);
                        _voz?.Responder(comando, $"Ejecutando {_juegoBibliotecaSeleccionado.Titulo}.", true);
                        await Dispatcher.Yield(DispatcherPriority.Render);
                        EjecutarJuegoDetalle_Click(this, new RoutedEventArgs());
                    }
                    else
                    {
                        _voz?.Responder(comando, "Selecciona o abre primero un juego de la biblioteca.", false);
                    }
                    break;

                case "buscar":
                    CambiarSeccion(Biblioteca, BtnNavBiblioteca);
                    PanelDetalleJuego.Visibility = Visibility.Collapsed;
                    PanelListaJuegos.Visibility = Visibility.Visible;
                    TxtBuscarJuego.Focus();
                    _voz?.Responder(comando, "Buscador listo.", true);
                    break;

                case "dictar busqueda":
                    DictarBusqueda_Click(this, new RoutedEventArgs());
                    break;

                case "limpiar busqueda":
                    TxtBuscarJuego.Text = string.Empty;
                    _voz?.Responder(comando, "Búsqueda limpiada.", true);
                    break;

                case "mi cuenta":
                    CambiarSeccion(Perfil, BtnPerfil);
                    _voz?.Responder(comando, $"Cuenta activa de {usuarioActual}.", true);
                    await Dispatcher.Yield(DispatcherPriority.Render);
                    MiCuenta_Click(this, new RoutedEventArgs());
                    break;

                case "foros":
                    CambiarSeccion(Comunidad, BtnNavComunidad);
                    _voz?.Responder(comando, "Abriendo foros de discusión.", true);
                    await Dispatcher.Yield(DispatcherPriority.Render);
                    Foro_Click(this, new RoutedEventArgs());
                    break;

                case "amigos":
                    CambiarSeccion(Comunidad, BtnNavComunidad);
                    _voz?.Responder(comando, "Abriendo lista de amigos.", true);
                    await Dispatcher.Yield(DispatcherPriority.Render);
                    Amigos_Click(this, new RoutedEventArgs());
                    break;

                case "ayuda":
                    CambiarSeccion(Soporte, BtnNavSoporte);
                    _voz?.Responder(comando, "Abriendo preguntas frecuentes.", true);
                    await Dispatcher.Yield(DispatcherPriority.Render);
                    Ayuda_Click(this, new RoutedEventArgs());
                    break;

                case "contactar":
                    CambiarSeccion(Soporte, BtnNavSoporte);
                    _voz?.Responder(comando, "Abriendo formulario de contacto con soporte.", true);
                    await Dispatcher.Yield(DispatcherPriority.Render);
                    Contactar_Click(this, new RoutedEventArgs());
                    break;

                case "activar micro":
                    if (_voz is { MicrofonoActivo: true })
                    {
                        _voz.Responder(comando, "El micrófono ya estaba activo.", false);
                    }
                    else
                    {
                        _voz?.IniciarEscucha(notificar: false);
                        if (_voz is { MicrofonoActivo: true })
                        {
                            _voz.Responder(comando, "Micrófono activado.", true);
                        }
                        else
                        {
                            _voz?.Responder(comando, "No se pudo activar el micrófono.", false);
                        }
                    }
                    break;

                case "desactivar micro":
                    if (_voz is { MicrofonoActivo: false })
                    {
                        _voz.Responder(comando, "El micrófono ya estaba inactivo.", false);
                    }
                    else
                    {
                        _voz?.DetenerEscucha(notificar: false);
                        _voz?.Responder(comando, "Micrófono desactivado.", true);
                    }
                    break;

                case "ver comandos":
                case "mostrar comandos":
                case "comandos":
                    VerComandos_Click(this, new RoutedEventArgs());
                    _voz?.Responder(comando, "Mostrando comandos de voz.", true);
                    break;

                case "cerrar sesion":
                    await (_voz?.ResponderYEsperarAsync(comando, "Cerrando sesión.", true) ?? Task.CompletedTask);
                    CerrarSesion_Click(this, new RoutedEventArgs());
                    break;

                case "salir":
                    await (_voz?.ResponderYEsperarAsync(comando, "Cerrando GameStation.", true) ?? Task.CompletedTask);
                    Close();
                    break;

                    default:
                        _voz?.Responder(comando, $"Comando '{comando}' no reconocido.", false);
                        break;
                }
            }
            catch (Exception ex)
            {
                _voz?.Responder(comando, $"Error al ejecutar {comando}: {ex.Message}", false);
            }
        }

        private bool DejarCarritoVacio()
        {
            if (_carrito.Count == 0) return false;
            _carrito.Clear();
            return true;
        }

        private void AlternarMicrofono_Click(object sender, RoutedEventArgs e)
        {
            if (_voz == null) return;

            if (_voz.MicrofonoActivo)
            {
                _voz.DetenerEscucha(notificar: false);
                _voz.Responder("desactivar micro", "Micrófono pausado.", true);
            }
            else
            {
                _voz.IniciarEscucha(notificar: false);
                if (_voz.MicrofonoActivo)
                {
                    _voz.Responder("activar micro", "Micrófono activado.", true);
                }
                else
                {
                    _voz.Responder("activar micro", "No se pudo activar el micrófono.", false);
                }
            }
        }

        private void VerComandos_Click(object sender, RoutedEventArgs e)
        {
            if (_comandosWin is { IsLoaded: true })
            {
                _comandosWin.Activate();
                return;
            }

            _comandosWin = new ComandosWindow
            {
                Owner = this
            };
            _comandosWin.Closed += (_, _) => _comandosWin = null;
            _comandosWin.Show();
        }

        private async void DictarBusqueda_Click(object sender, RoutedEventArgs e)
        {
            if (_voz == null || !_voz.MicrofonoActivo)
            {
                const string mensaje = "Activa primero el micrófono para dictar tu búsqueda.";
                if (_voz != null)
                {
                    _voz.Responder("dictar busqueda", mensaje, false);
                }
                else
                {
                    MostrarRespuestaVozEnPantalla(new RespuestaVozEventArgs("dictar busqueda", mensaje, false));
                }

                await Dispatcher.Yield(DispatcherPriority.Render);
                MessageBox.Show(
                    mensaje,
                    "Asistente de Voz",
                    MessageBoxButton.OK,
                    MessageBoxImage.Information);
                return;
            }

            SincronizarTitulosConocidosVoz();
            _voz.ActivarModoDictadoBusqueda();
        }

        private void EstablecerSeleccionBiblioteca(Juego juego)
        {
            _juegoBibliotecaSeleccionado = juego;
            ActualizarTextoSeleccionBiblioteca();
            RefrescarResaltadoBiblioteca();
        }

        private void ActualizarTextoSeleccionBiblioteca()
        {
            TxtJuegoSeleccionado.Text = _juegoBibliotecaSeleccionado != null
                ? $"Seleccionado: {_juegoBibliotecaSeleccionado.Titulo}"
                : "Seleccionado: ninguno";
        }

        private void RefrescarResaltadoBiblioteca()
        {
            foreach (var child in ListaBibliotecaUsuario.Children)
            {
                if (child is Button btn && btn.Tag is Juego j)
                {
                    bool sel = _juegoBibliotecaSeleccionado != null && _juegoBibliotecaSeleccionado.Id == j.Id;
                    btn.Content = sel ? $"▸ 🎮  {j.Titulo}" : $"🎮  {j.Titulo}";
                    btn.Foreground = (Brush)new BrushConverter().ConvertFrom(sel ? "#66c0f4" : "#c6d4df")!;
                    btn.Background = (Brush)new BrushConverter().ConvertFrom(sel ? "#1d2a3d" : "Transparent")!;
                    btn.FontWeight = sel ? FontWeights.Bold : FontWeights.Normal;
                }
            }

            foreach (var child in PanelBibliotecaUsuario.Children)
            {
                if (child is Border card && card.Child is Button btn && btn.Tag is Juego j)
                {
                    bool sel = _juegoBibliotecaSeleccionado != null && _juegoBibliotecaSeleccionado.Id == j.Id;
                    card.BorderBrush = (Brush)new BrushConverter().ConvertFrom(sel ? "#66c0f4" : "#27364c")!;
                    card.BorderThickness = new Thickness(sel ? 2.5 : 1.5);
                }
            }
        }

        private void SeleccionarJuegoLista_Click(object sender, RoutedEventArgs e)
        {
            if (sender is FrameworkElement { Tag: Juego juego })
            {
                EstablecerSeleccionBiblioteca(juego);
            }
        }

        private void TarjetaBiblioteca_Click(object sender, RoutedEventArgs e)
        {
            if (sender is FrameworkElement { Tag: Juego juego })
            {
                EstablecerSeleccionBiblioteca(juego);
                MostrarDetalleJuego(juego);
            }
        }

        private void SeleccionarJuegoTiendaPorIndice(int indice)
        {
            if (_juegosTienda.Count == 0)
            {
                _indiceTiendaSeleccionado = -1;
                ActualizarTextoSeleccionTienda();
                RefrescarResaltadoTienda();
                return;
            }

            _indiceTiendaSeleccionado = Math.Clamp(indice, 0, _juegosTienda.Count - 1);
            ActualizarTextoSeleccionTienda();
            RefrescarResaltadoTienda();
        }

        private void ActualizarTextoSeleccionTienda()
        {
            if (_indiceTiendaSeleccionado >= 0 && _indiceTiendaSeleccionado < _juegosTienda.Count)
            {
                TxtJuegoTiendaSeleccionado.Text = $"Seleccionado: {_juegosTienda[_indiceTiendaSeleccionado].Titulo}";
            }
            else
            {
                TxtJuegoTiendaSeleccionado.Text = "Seleccionado: ninguno";
            }
        }

        private void RefrescarResaltadoTienda()
        {
            for (int i = 0; i < PanelTarjetasJuegos.Children.Count; i++)
            {
                if (PanelTarjetasJuegos.Children[i] is Border marco)
                {
                    bool sel = i == _indiceTiendaSeleccionado;
                    marco.BorderBrush = (Brush)new BrushConverter().ConvertFrom(sel ? "#66c0f4" : "Transparent")!;
                    marco.Background = (Brush)new BrushConverter().ConvertFrom(sel ? "#18273a" : "Transparent")!;
                }
            }
        }

        private void AgregarJuegoTiendaAlCarrito(Juego juego)
        {
            _carrito.Add(new CarritoEventArgs(juego.Id, juego.Titulo, juego.Plataforma, juego.Precio));
            ActualizarResumenCarrito();
        }

        private void AnadirSeleccionadoTienda_Click(object sender, RoutedEventArgs e)
        {
            if (_juegosTienda.Count == 0)
            {
                _voz?.Responder("anadir al carrito", "No hay juegos disponibles en la tienda.", false);
                return;
            }
            int idx = _indiceTiendaSeleccionado >= 0 ? _indiceTiendaSeleccionado : 0;
            SeleccionarJuegoTiendaPorIndice(idx);
            AgregarJuegoTiendaAlCarrito(_juegosTienda[idx]);
        }

        private void AnadirPrimeroTienda_Click(object sender, RoutedEventArgs e)
        {
            if (_juegosTienda.Count == 0)
            {
                _voz?.Responder("anadir primero", "No hay juegos disponibles en la tienda.", false);
                return;
            }
            SeleccionarJuegoTiendaPorIndice(0);
            AgregarJuegoTiendaAlCarrito(_juegosTienda[0]);
        }

        protected override async void OnClosing(System.ComponentModel.CancelEventArgs e)
        {
            if (!_cargandoCarritoDesdeBd)
            {
                await GuardarCarritoUsuarioSeguroAsync();
            }
            base.OnClosing(e);
        }

        protected override void OnClosed(EventArgs e)
        {
            _timerRespuestaVoz.Stop();

            if (_comandosWin is { IsLoaded: true })
            {
                _comandosWin.Close();
            }

            if (_carritoWin is { IsLoaded: true })
            {
                _carritoWin.Close();
            }

            _voz?.Dispose();
            base.OnClosed(e);

            if (!_cerrandoSesion)
            {
                Application.Current.Shutdown();
            }
        }

        private void ActualizarColoresMenu(Button botonActivo)
        {
            var converter = new BrushConverter();
            var colorInactivo = (Brush)converter.ConvertFrom("#9fb0c0")!;
            var colorActivo = (Brush)converter.ConvertFrom("#66c0f4")!;
            var fondoTabActivo = (Brush)converter.ConvertFrom("#1c283b")!;
            var fondoPerfilInactivo = (Brush)converter.ConvertFrom("#1d2636")!;

            BtnNavTienda.Foreground = colorInactivo;
            BtnNavBiblioteca.Foreground = colorInactivo;
            BtnNavComunidad.Foreground = colorInactivo;
            BtnNavSoporte.Foreground = colorInactivo;
            BtnPerfil.Foreground = colorInactivo;

            BtnNavTienda.Background = Brushes.Transparent;
            BtnNavBiblioteca.Background = Brushes.Transparent;
            BtnNavComunidad.Background = Brushes.Transparent;
            BtnNavSoporte.Background = Brushes.Transparent;
            BtnPerfil.Background = fondoPerfilInactivo;

            if (botonActivo != null)
            {
                botonActivo.Foreground = colorActivo;
                botonActivo.Background = fondoTabActivo;
            }
        }

        private void CambiarSeccion(UIElement seccionActiva, Button botonMenu)
        {
            Biblioteca.Visibility = Visibility.Collapsed;
            Tienda.Visibility = Visibility.Collapsed;
            Comunidad.Visibility = Visibility.Collapsed;
            Soporte.Visibility = Visibility.Collapsed;
            Perfil.Visibility = Visibility.Collapsed;

            seccionActiva.Visibility = Visibility.Visible;
            ActualizarColoresMenu(botonMenu);

            TranslateTransform? traslado = seccionActiva switch
            {
                _ when ReferenceEquals(seccionActiva, Biblioteca) => TransicionBiblioteca,
                _ when ReferenceEquals(seccionActiva, Tienda) => TransicionTienda,
                _ when ReferenceEquals(seccionActiva, Comunidad) => TransicionComunidad,
                _ when ReferenceEquals(seccionActiva, Soporte) => TransicionSoporte,
                _ when ReferenceEquals(seccionActiva, Perfil) => TransicionPerfil,
                _ => null
            };

            AnimarEntradaElemento(seccionActiva, traslado, 0, 8);
        }

        private void TxtBuscarJuego_TextChanged(object sender, TextChangedEventArgs e)
        {
            string filtro = TxtBuscarJuego.Text.Trim();

            var filtrados = string.IsNullOrWhiteSpace(filtro)
                ? _juegosBibliotecaUsuario
                : _juegosBibliotecaUsuario.Where(j => j.Titulo.Contains(filtro, StringComparison.OrdinalIgnoreCase)).ToList();

            RenderizarBiblioteca(filtrados, esFiltro: !string.IsNullOrWhiteSpace(filtro));

            if (!string.IsNullOrWhiteSpace(filtro))
            {
                TxtContadorJuegos.Text = $"Buscando \"{filtro}\" ({filtrados.Count})";
            }
        }

        private void Tienda_Click(object sender, RoutedEventArgs e) => CambiarSeccion(Tienda, BtnNavTienda);
        private void Biblioteca_Click(object sender, RoutedEventArgs e) => CambiarSeccion(Biblioteca, BtnNavBiblioteca);
        private void Comunidad_Click(object sender, RoutedEventArgs e) => CambiarSeccion(Comunidad, BtnNavComunidad);
        private void Soporte_Click(object sender, RoutedEventArgs e) => CambiarSeccion(Soporte, BtnNavSoporte);
        private void Perfil_Click(object sender, RoutedEventArgs e) => CambiarSeccion(Perfil, BtnPerfil);

        private void MostrarDetalleJuego(Juego juego)
        {
            _juegoDetalleActual = juego;
            TxtTituloJuegoDetalle.Text = juego.Titulo.ToUpper();

            try
            {
                ImgBannerJuego.Source = new BitmapImage(
                    new Uri(juego.ImagenBanner, UriKind.RelativeOrAbsolute));
            }
            catch
            {
            }

            PanelListaJuegos.Visibility = Visibility.Collapsed;
            PanelDetalleJuego.Visibility = Visibility.Visible;
            AnimarEscalaSuave(PanelDetalleJuego, TransicionDetalle, 0.97, 1.0);
        }

        private void AbrirDetalleJuego_Click(object sender, RoutedEventArgs e)
        {
            if (sender is FrameworkElement { Tag: Juego juego })
            {
                EstablecerSeleccionBiblioteca(juego);
                MostrarDetalleJuego(juego);
            }
        }

        private void VolverBiblioteca_Click(object sender, RoutedEventArgs e)
        {
            PanelDetalleJuego.Visibility = Visibility.Collapsed;
            PanelListaJuegos.Visibility = Visibility.Visible;
            AnimarEntradaElemento(PanelListaJuegos, null, 0, 0);
        }

        private void EjecutarJuegoDetalle_Click(object sender, RoutedEventArgs e)
        {
            MessageBox.Show($"Abriendo {TxtTituloJuegoDetalle.Text}", "GameStation", MessageBoxButton.OK, MessageBoxImage.Information);
        }

        private void Foro_Click(object sender, RoutedEventArgs e) => MessageBox.Show("Abriendo Foros de Discusión", "Comunidad", MessageBoxButton.OK, MessageBoxImage.Information);
        private void Amigos_Click(object sender, RoutedEventArgs e) => MessageBox.Show("Abriendo Lista de Amigos", "Comunidad", MessageBoxButton.OK, MessageBoxImage.Information);
        private void Ayuda_Click(object sender, RoutedEventArgs e) => MessageBox.Show("Abriendo Preguntas Frecuentes", "Soporte", MessageBoxButton.OK, MessageBoxImage.Information);
        private void Contactar_Click(object sender, RoutedEventArgs e) => MessageBox.Show("Abriendo formulario de contacto", "Soporte", MessageBoxButton.OK, MessageBoxImage.Information);

        private void MiCuenta_Click(object sender, RoutedEventArgs e) => MessageBox.Show($"Cuenta activa de: {usuarioActual}", "Perfil", MessageBoxButton.OK, MessageBoxImage.Information);

        private void CerrarSesion_Click(object sender, RoutedEventArgs e)
        {
            _cerrandoSesion = true;
            new LoginWindow().Show();
            Close();
        }

        private void Salir_Click(object sender, RoutedEventArgs e) => Close();
    }
}