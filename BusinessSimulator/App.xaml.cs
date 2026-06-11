using System.Windows;

namespace BusinessSimulator
{
    public partial class App : Application
    {
        protected override void OnStartup(StartupEventArgs e)
        {
            base.OnStartup(e);
            this.DispatcherUnhandledException += (sender, args) =>
            {
                MessageBox.Show($"Произошла неожиданная ошибка: {args.Exception.Message}",
                                "Ошибка", MessageBoxButton.OK, MessageBoxImage.Error);
                System.Diagnostics.Debug.WriteLine(args.Exception);
                args.Handled = true;
            };

            var loginWindow = new LoginWindow();
            loginWindow.Show();
        }
    }
}