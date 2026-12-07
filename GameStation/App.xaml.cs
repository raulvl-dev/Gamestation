using System.Windows;
using GameStation.Views;

namespace GameStation
{
    public partial class App : Application
    {
        protected override void OnStartup(StartupEventArgs e)
        {
            base.OnStartup(e);

            // Muestra LoginWindow (ubicada en Views) como pantalla inicial al arrancar la app
            LoginWindow login = new LoginWindow();
            login.Show();
        }
    }
}