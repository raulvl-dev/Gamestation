
using System;
using System.Collections.Generic;
using System.Linq;
using System.Windows;
using System.Windows.Threading;
using MySql.Data.MySqlClient;

namespace ProyectoRaul
{
    public partial class LoginWindow : Window
    {
        private static Dictionary<string, int> intentosFallidos =
            new Dictionary<string, int>();

        private static Dictionary<string, DateTime> tiempoBloqueo =
            new Dictionary<string, DateTime>();

        private DispatcherTimer timerVerificacion;

        public LoginWindow()
        {
            InitializeComponent();

            timerVerificacion = new DispatcherTimer();
            timerVerificacion.Interval = TimeSpan.FromSeconds(1);
            timerVerificacion.Tick += TimerVerificacion_Tick;
            timerVerificacion.Start();
        }

        // Comprobar el tiempo de bloqueo
        private void TimerVerificacion_Tick(object sender, EventArgs e)
        {
            foreach (string usuario in tiempoBloqueo.Keys.ToList())
            {
                if (DateTime.Now >= tiempoBloqueo[usuario])
                {
                    tiempoBloqueo.Remove(usuario);
                    intentosFallidos.Remove(usuario);

                    if (txtUsuario.Text.Trim() == usuario)
                    {
                        BorderError.Visibility = Visibility.Collapsed;
                        txtError.Text = "";
                    }
                }
                else if (txtUsuario.Text.Trim() == usuario)
                {
                    TimeSpan restante = tiempoBloqueo[usuario] - DateTime.Now;

                    BorderError.Visibility = Visibility.Visible;
                    txtError.Text =
                        $"Cuenta bloqueada. Espera {(int)Math.Ceiling(restante.TotalSeconds)} segundos.";
                }
            }
        }

        // Iniciar sesión
        private void Login_Click(object sender, RoutedEventArgs e)
        {
            string usuario = txtUsuario.Text.Trim();
            string password = txtPassword.Password;

            if (string.IsNullOrWhiteSpace(usuario) ||
                string.IsNullOrWhiteSpace(password))
            {
                BorderError.Visibility = Visibility.Visible;
                txtError.Text = "Introduce el usuario y la contraseña.";
                return;
            }

            if (tiempoBloqueo.ContainsKey(usuario))
            {
                if (DateTime.Now < tiempoBloqueo[usuario])
                {
                    TimeSpan restante = tiempoBloqueo[usuario] - DateTime.Now;

                    BorderError.Visibility = Visibility.Visible;
                    txtError.Text =
                        $"Cuenta bloqueada. Espera {(int)Math.Ceiling(restante.TotalSeconds)} segundos.";
                    return;
                }
                else
                {
                    tiempoBloqueo.Remove(usuario);
                    intentosFallidos.Remove(usuario);
                }
            }

            bool credencialesCorrectas;

            try
            {
                DatabaseHelper db = new DatabaseHelper();
                credencialesCorrectas =
                    db.ValidarUsuario(usuario, password);
            }

            catch (Exception)
            {
                MostrarErrorConexion();
                return;
            }


            if (credencialesCorrectas)
            {
                intentosFallidos.Remove(usuario);
                tiempoBloqueo.Remove(usuario);

                MainWindow ventanaPrincipal = new MainWindow(usuario);
                ventanaPrincipal.Show();

                timerVerificacion.Stop();
                this.Close();
            }
            else
            {
                if (!intentosFallidos.ContainsKey(usuario))
                {
                    intentosFallidos[usuario] = 0;
                }

                intentosFallidos[usuario]++;

                if (intentosFallidos[usuario] >= 3)
                {
                    tiempoBloqueo[usuario] =
                        DateTime.Now.AddSeconds(60);

                    BorderError.Visibility = Visibility.Visible;
                    txtError.Text =
                        "Demasiados intentos. Cuenta bloqueada durante 60 segundos.";
                }
                else
                {
                    int restantes = 3 - intentosFallidos[usuario];

                    BorderError.Visibility = Visibility.Visible;
                    txtError.Text =
                        $"Usuario o contraseña incorrectos. Te quedan {restantes} intentos.";
                }
            }
        }

        // Registrar un usuario nuevo

        private void NuevoUsuario_Click(object sender, RoutedEventArgs e)
        {
            string usuario = txtUsuario.Text.Trim();
            string password = txtPassword.Password;

            if (string.IsNullOrWhiteSpace(usuario) ||
                string.IsNullOrWhiteSpace(password))
            {
                MostrarMensaje("Introduce un usuario y una contraseña.", false);
                return;
            }

            try
            {
                DatabaseHelper db = new DatabaseHelper();
                db.RegistrarUsuario(usuario, password);

                MostrarMensaje(
                    "¡Usuario creado correctamente! Ya puedes iniciar sesión.",
                    true);

                txtPassword.Clear();
            }

            catch (MySqlException ex)
            {
                if (ex.Number == 1062)
                {
                    MostrarMensaje("Ese nombre de usuario ya existe.", false);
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

        // Mostrar mensajes con colores diferentes
        private void MostrarMensaje(string mensaje, bool correcto)
        {
            BorderError.Visibility = Visibility.Visible;
            txtError.Text = mensaje;

            if (correcto)
            {
                BorderError.Background =
                    new System.Windows.Media.SolidColorBrush(
                        System.Windows.Media.Color.FromRgb(220, 252, 231));

                txtError.Foreground =
                    new System.Windows.Media.SolidColorBrush(
                        System.Windows.Media.Color.FromRgb(22, 101, 52));
            }
            else
            {
                BorderError.Background =
                    new System.Windows.Media.SolidColorBrush(
                        System.Windows.Media.Color.FromRgb(254, 226, 226));

                txtError.Foreground =
                    new System.Windows.Media.SolidColorBrush(
                        System.Windows.Media.Color.FromRgb(185, 28, 28));
            }
        }


        //Controla el error que aparece cuando no se puede conectar con la base de datos
        private void MostrarErrorConexion()
        {
            BorderError.Visibility = Visibility.Visible;

            txtError.Text =
                "El servicio de base de datos no está disponible actualmente. Por favor, inténtelo de nuevo más tarde.";

            BorderError.Background =
                new System.Windows.Media.SolidColorBrush(
                    System.Windows.Media.Color.FromRgb(254, 243, 199));

            txtError.Foreground =
                new System.Windows.Media.SolidColorBrush(
                    System.Windows.Media.Color.FromRgb(146, 64, 14));
        }



        // Salir de la aplicación
        private void Salir_Click(object sender, RoutedEventArgs e)
        {
            timerVerificacion.Stop();
            this.Close();
        }
    }
}
