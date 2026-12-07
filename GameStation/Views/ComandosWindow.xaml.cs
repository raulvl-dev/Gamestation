using System;
using System.Windows;
using System.Windows.Input;
using System.Windows.Media;
using System.Windows.Media.Animation;

namespace GameStation.Views
{
    public partial class ComandosWindow : Window
    {
        public ComandosWindow()
        {
            InitializeComponent();
            KeyDown += OnKeyDown;
            Loaded += OnLoaded;
        }

        private void OnKeyDown(object sender, KeyEventArgs e)
        {
            if (e.Key == Key.Escape)
            {
                Close();
                e.Handled = true;
            }
        }

        private void OnLoaded(object sender, RoutedEventArgs e)
        {
            RaizComandos.Opacity = 0;
            TransicionComandos.Y = 10;
            var duracion = TimeSpan.FromMilliseconds(180);
            var ease = new CubicEase { EasingMode = EasingMode.EaseOut };
            RaizComandos.BeginAnimation(UIElement.OpacityProperty, new DoubleAnimation(0, 1, duracion) { EasingFunction = ease });
            TransicionComandos.BeginAnimation(TranslateTransform.YProperty, new DoubleAnimation(10, 0, duracion) { EasingFunction = ease });

            Rect area = SystemParameters.WorkArea;
            Height = Math.Min(Height, area.Height - 16);

            double left = Owner != null ? Owner.Left - Width - 10 : area.Left + 8;
            if (left < area.Left) left = area.Left + 8;

            Left = left;
            Top = Owner != null ? Math.Max(area.Top + 8, Owner.Top) : area.Top + 8;
        }

        private void Cerrar_Click(object sender, RoutedEventArgs e) => Close();
    }
}