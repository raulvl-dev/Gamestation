using System;
using System.Collections.Generic;
using System.Linq;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Media;
using System.Windows.Threading;
using GameStation.Data;
using MySql.Data.MySqlClient;

namespace GameStation.Views
{
    public partial class LoginWindow : Window
    {
        private const int MaxIntentosFallidos = 3;
        private const int DuracionBloqueoSegundos = 60;

        private static readonly Dictionary<string, int> _intentosFallidos =
            new Dictionary<string, int>(StringComparer.OrdinalIgnoreCase);

        private static readonly Dictionary<string, DateTime> _tiempoBloqueo =
            new Dictionary<string, DateTime>(StringComparer.OrdinalIgnoreCase);

        private readonly DispatcherTimer _timerBloqueo;
        private bool _passwordVisible;

        public LoginWindow()
        {
            InitializeComponent();

            _timerBloqueo = new DispatcherTimer
            {
                Interval = TimeSpan.FromSeconds(1)
            };
            _timerBloqueo.Tick += TimerBloqueo_Tick;
            _timerBloqueo.Start();
        }

        private string ObtenerPasswordActual()
        {
            return _passwordVisible ? txtPasswordVisible.Text : txtPassword.Password;
        }

        private void LimpiarPasswords()
        {
            txtPassword.Password = string.Empty;
            txtPasswordVisible.Text = string.Empty;
        }

        private void TogglePassword_Click(object sender, RoutedEventArgs e)
        {
            _passwordVisible = !_passwordVisible;

            if (_passwordVisible)
            {
                txtPasswordVisible.Text = txtPassword.Password;
                txtPassword.Visibility = Visibility.Collapsed;
                txtPasswordVisible.Visibility = Visibility.Visible;
                txtPasswordVisible.Focus();
                txtPasswordVisible.CaretIndex = txtPasswordVisible.Text.Length;

                IconoOjoAbierto.Visibility = Visibility.Collapsed;
                IconoOjoCerrado.Visibility = Visibility.Visible;
            }
            else
            {
                txtPassword.Password = txtPasswordVisible.Text;
                txtPasswordVisible.Visibility = Visibility.Collapsed;
                txtPassword.Visibility = Visibility.Visible;
                txtPassword.Focus();

                IconoOjoAbierto.Visibility = Visibility.Visible;
                IconoOjoCerrado.Visibility = Visibility.Collapsed;
            }
        }

        private void TxtUsuario_TextChanged(object sender, TextChangedEventArgs e)
        {
            string usuario = txtUsuario.Text.Trim();
            if (string.IsNullOrWhiteSpace(usuario))
            {
                return;
            }

            if (EstaBloqueado(usuario, out int segundosRestantes))
            {
                MostrarMensajeBloqueo(usuario, segundosRestantes);
            }
        }

        private bool EstaBloqueado(string usuario, out int segundosRestantes)
        {
            segundosRestantes = 0;

            if (!_tiempoBloqueo.TryGetValue(usuario, out DateTime hasta))
            {
                return false;
            }

            TimeSpan restante = hasta - DateTime.Now;
            if (restante <= TimeSpan.Zero)
            {
                _tiempoBloqueo.Remove(usuario);
                _intentosFallidos.Remove(usuario);
                return false;
            }

            segundosRestantes = Math.Max(1, (int)Math.Ceiling(restante.TotalSeconds));
            return true;
        }

        private void TimerBloqueo_Tick(object? sender, EventArgs e)
        {
            if (_tiempoBloqueo.Count == 0)
            {
                return;
            }

            string usuarioActivo = txtUsuario.Text.Trim();
            bool bloqueoActivoParaUsuarioActual = false;
            int segundosUsuarioActual = 0;

            foreach (string usuario in _tiempoBloqueo.Keys.ToList())
            {
                if (!EstaBloqueado(usuario, out int segundosRestantes))
                {
                    if (!string.IsNullOrWhiteSpace(usuarioActivo) &&
                        string.Equals(usuarioActivo, usuario, StringComparison.OrdinalIgnoreCase))
                    {
                        BorderError.Visibility = Visibility.Collapsed;
                        txtError.Text = string.Empty;
                    }
                }
                else if (!string.IsNullOrWhiteSpace(usuarioActivo) &&
                         string.Equals(usuarioActivo, usuario, StringComparison.OrdinalIgnoreCase))
                {
                    bloqueoActivoParaUsuarioActual = true;
                    segundosUsuarioActual = segundosRestantes;
                }
            }

            if (bloqueoActivoParaUsuarioActual)
            {
                MostrarMensajeBloqueo(usuarioActivo, segundosUsuarioActual);
            }
        }

        private void MostrarMensajeBloqueo(string usuario, int segundosRestantes)
        {
            string etiquetaSegundos = segundosRestantes == 1 ? "segundo" : "segundos";
            MostrarMensaje(
                $"Cuenta '{usuario}' bloqueada por intentos fallidos. Tiempo restante: {segundosRestantes} {etiquetaSegundos}.",
                correcto: false);
        }

        private void Login_Click(object sender, RoutedEventArgs e)
        {
            string usuario = txtUsuario.Text.Trim();
            string password = ObtenerPasswordActual();

            if (string.IsNullOrWhiteSpace(usuario) || string.IsNullOrWhiteSpace(password))
            {
                MostrarMensaje("Introduce el usuario y la contraseña.", correcto: false);
                return;
            }

            if (EstaBloqueado(usuario, out int segundosRestantes))
            {
                MostrarMensajeBloqueo(usuario, segundosRestantes);
                return;
            }

            bool credencialesCorrectas;
            try
            {
                var db = new DatabaseHelper();
                credencialesCorrectas = db.ValidarUsuario(usuario, password);
            }
            catch (Exception)
            {
                MostrarErrorConexion();
                return;
            }

            if (credencialesCorrectas)
            {
                _intentosFallidos.Remove(usuario);
                _tiempoBloqueo.Remove(usuario);

                var ventanaPrincipal = new MainWindow(usuario);
                ventanaPrincipal.Show();

                _timerBloqueo.Stop();
                Close();
            }
            else
            {
                int fallos = _intentosFallidos.TryGetValue(usuario, out int actual) ? actual + 1 : 1;
                _intentosFallidos[usuario] = fallos;

                if (fallos >= MaxIntentosFallidos)
                {
                    _tiempoBloqueo[usuario] = DateTime.Now.AddSeconds(DuracionBloqueoSegundos);
                    MostrarMensajeBloqueo(usuario, DuracionBloqueoSegundos);
                }
                else
                {
                    int restantes = MaxIntentosFallidos - fallos;
                    string etiquetaIntentos = restantes == 1 ? "intento" : "intentos";
                    MostrarMensaje(
                        $"Usuario o contraseña incorrectos. Te quedan {restantes} {etiquetaIntentos}.",
                        correcto: false);
                }
            }
        }

        private void NuevoUsuario_Click(object sender, RoutedEventArgs e)
        {
            string usuario = txtUsuario.Text.Trim();
            string password = ObtenerPasswordActual();

            if (string.IsNullOrWhiteSpace(usuario) || string.IsNullOrWhiteSpace(password))
            {
                MostrarMensaje("Introduce un usuario y una contraseña.", correcto: false);
                return;
            }

            try
            {
                var db = new DatabaseHelper();
                db.RegistrarUsuario(usuario, password);

                MostrarMensaje("¡Usuario creado correctamente! Ya puedes iniciar sesión.", correcto: true);
                LimpiarPasswords();
            }
            catch (MySqlException ex)
            {
                if (ex.Number == 1062)
                {
                    MostrarMensaje("Ese nombre de usuario ya existe.", correcto: false);
                }
                else
                {
                    MostrarErrorConexion();
                }
            }
            catch (Exception)
            {
                MostrarErrorConexion();
            }
        }

        private void MostrarMensaje(string mensaje, bool correcto)
        {
            BorderError.Visibility = Visibility.Visible;
            txtError.Text = mensaje;

            if (correcto)
            {
                BorderError.Background = new SolidColorBrush(Color.FromRgb(220, 252, 231));
                txtError.Foreground = new SolidColorBrush(Color.FromRgb(22, 101, 52));
            }
            else
            {
                BorderError.Background = new SolidColorBrush(Color.FromRgb(254, 226, 226));
                txtError.Foreground = new SolidColorBrush(Color.FromRgb(185, 28, 28));
            }
        }

        private void MostrarErrorConexion()
        {
            BorderError.Visibility = Visibility.Visible;
            txtError.Text = "El servicio de base de datos no está disponible actualmente. Por favor, inténtelo de nuevo más tarde.";
            BorderError.Background = new SolidColorBrush(Color.FromRgb(254, 243, 199));
            txtError.Foreground = new SolidColorBrush(Color.FromRgb(146, 64, 14));
        }

        protected override void OnClosed(EventArgs e)
        {
            _timerBloqueo.Stop();
            _timerBloqueo.Tick -= TimerBloqueo_Tick;
            base.OnClosed(e);
        }

        private void Salir_Click(object sender, RoutedEventArgs e)
        {
            _timerBloqueo.Stop();
            Close();
        }
    }
}