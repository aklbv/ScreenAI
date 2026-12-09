using System.Windows;
using ScreenAI.Views;

namespace ScreenAI;

public partial class App : Application
{
    protected override void OnStartup(StartupEventArgs e)
    {
        base.OnStartup(e);
        bool isPortable = e.Args.Any(a =>
            a.Equals("--portable", StringComparison.OrdinalIgnoreCase) ||
            a.Equals("/portable", StringComparison.OrdinalIgnoreCase));

        var mainWindow = new MainWindow(isPortable);
        MainWindow = mainWindow;
        mainWindow.Show();
    }
}
