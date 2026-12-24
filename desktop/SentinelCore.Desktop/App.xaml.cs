using System.Windows;
using System.Security.Principal;

namespace SentinelCore.Desktop;

public partial class App : Application
{
    protected override void OnStartup(StartupEventArgs e)
    {
        // DESK-25 elevated helper: fixed closed-catalog service action only,
        // no UI, reached after in-app confirmation + UAC consent.
        if (e.Args.Length == 3 && e.Args[0] == RepairProduction.HelperFlag)
        {
            Shutdown(RepairProduction.RunElevatedHelper(e.Args) ? 0 : 1);
            return;
        }
        if (e.Args.Length == 1 && e.Args[0] == AntivirusRulesSchedule.ScheduledFlag)
        {
            var config = AntivirusRulesSchedule.LoadConfig(
                AntivirusRulesSchedule.ProductionSchedulePath());
            var report = AntivirusRulesSchedule.ProductionReportPath();
            if (config is { Enabled: true } && report is not null)
                AntivirusRulesSchedule.RunScheduledScan(config.Folder, report,
                    AntivirusScan.LoadLocalSignatures(AntivirusScan.ProductionSignaturesPath()),
                    AntivirusRulesSchedule.LoadLocalRules(AntivirusRulesSchedule.ProductionRulesPath()),
                    default);
            Shutdown(0);
            return;
        }
        using var identity = WindowsIdentity.GetCurrent();
        if (new WindowsPrincipal(identity).IsInRole(WindowsBuiltInRole.Administrator))
        {
            MessageBox.Show("Abra o SentinelCore sem privilégios administrativos. Reparos de serviço pedem UAC apenas no item confirmado.", "SentinelCore", MessageBoxButton.OK, MessageBoxImage.Warning);
            Shutdown(1);
            return;
        }
        base.OnStartup(e);
        new MainWindow().Show();
    }
}
