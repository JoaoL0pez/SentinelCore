using System.Windows;
using System.Security.Principal;

namespace SentinelCore.Desktop;

public partial class App : Application
{
    protected override void OnStartup(StartupEventArgs e)
    {
        using var identity = WindowsIdentity.GetCurrent();
        if (new WindowsPrincipal(identity).IsInRole(WindowsBuiltInRole.Administrator))
        {
            MessageBox.Show("Abra o protótipo sem privilégios administrativos.", "SentinelCore", MessageBoxButton.OK, MessageBoxImage.Warning);
            Shutdown(1);
            return;
        }
        base.OnStartup(e);
    }
}
