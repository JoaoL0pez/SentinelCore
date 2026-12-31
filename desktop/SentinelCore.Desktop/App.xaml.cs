using System.Windows;
using System.Security.Principal;

namespace SentinelCore.Desktop;

public partial class App : Application
{
    private SingleInstanceGuard? _singleInstance;

    protected override void OnExit(ExitEventArgs e)
    {
        _singleInstance?.Dispose();
        base.OnExit(e);
    }

    protected override void OnStartup(StartupEventArgs e)
    {
        // DESK-25 elevated helper: fixed closed-catalog service action only,
        // no UI, reached after in-app confirmation + UAC consent.
        if (e.Args.Length == 3 && e.Args[0] == RepairProduction.HelperFlag)
        {
            Shutdown(RepairProduction.RunElevatedHelper(e.Args) ? 0 : 1);
            return;
        }
        if (e.Args.Length == 2 &&
            (e.Args[0] == DeepCleanup.SystemFlag ||
             e.Args[0] == DeepCleanup.SystemUndoFlag ||
             e.Args[0] == DeepCleanup.SystemPurgeFlag))
        {
            Shutdown(DeepCleanup.RunSystemHelper(e.Args));
            return;
        }
        if (e.Args.Length == 2 && e.Args[0] == GuidedRepairs.HelperFlag)
        {
            Shutdown(GuidedRepairs.RunElevatedHelper(e.Args));
            return;
        }
        if (e.Args.Length == 1 && e.Args[0] == AntivirusRulesSchedule.ScheduledFlag)
        {
            var config = AntivirusRulesSchedule.LoadConfig(
                AntivirusRulesSchedule.ProductionSchedulePath());
            var report = AntivirusRulesSchedule.ProductionReportPath();
            if (config is { Enabled: true } && report is not null)
            {
                var result = AntivirusRulesSchedule.RunScheduledScan(config.Folder, report,
                    AntivirusScan.LoadAllProductionSignatures().Items,
                    AntivirusRulesSchedule.LoadLocalRules(AntivirusRulesSchedule.ProductionRulesPath()),
                    default);
                ActionHistory.RecordProduction("varredura", "varredura-agendada",
                    result.State, result.Folder, null, result.Flagged);
            }
            Shutdown(0);
            return;
        }
        if (e.Args.Length == 1 && e.Args[0] == ScheduledMaintenance.ScheduledFlag)
        {
            // DESK-57 report-only scheduled maintenance: off unless the
            // user enabled it; never cleans, quarantines or repairs.
            var config = ScheduledMaintenance.LoadConfig(
                ScheduledMaintenance.ProductionConfigPath());
            if (config.Enabled)
            {
                try { ScheduledMaintenance.RunProductionReportOnly(default); }
                catch { /* report failure never becomes an action */ }
            }
            Shutdown(0);
            return;
        }
        if (e.Args.Length == 1 && e.Args[0] == RealtimeMonitor.AgentFlag)
        {
            // DESK-38 per-user real-time agent: no UI window, no elevation.
            // Flagged files alert and ask consent before reversible
            // quarantine; cancelling keeps the file where it is.
            using var agentIdentity = WindowsIdentity.GetCurrent();
            if (new WindowsPrincipal(agentIdentity).IsInRole(WindowsBuiltInRole.Administrator))
            { Shutdown(1); return; }
            RealtimeAgent.Run(alert =>
            {
                var findings = string.Join("\n", alert.Findings);
                var answer = SentinelDialog.Show(null,
                    $"Arquivo sinalizado pelo monitoramento em tempo real: {alert.Name} — {alert.Verdict}.\n{alert.Path}\n{findings}\n\nMover para quarentena reversível? Nada é excluído; há Desfazer na janela do antivírus. Cancelar mantém o arquivo onde está.",
                    "SentinelCore · Alerta em tempo real",
                    MessageBoxButton.OKCancel, MessageBoxImage.Warning);
                if (answer == MessageBoxResult.OK)
                {
                    var moved = AntivirusScan.QuarantineProduction(alert.Path, alert.Sha256, default);
                    ActionHistory.RecordProduction("quarentena", "tempo-real",
                        moved.State, alert.Name);
                }
            });
            Shutdown(0);
            return;
        }
        using var identity = WindowsIdentity.GetCurrent();
        if (new WindowsPrincipal(identity).IsInRole(WindowsBuiltInRole.Administrator))
        {
            SentinelDialog.Show(null, "Abra o SentinelCore sem privilégios administrativos. Reparos de serviço pedem UAC apenas no item confirmado.", "SentinelCore", MessageBoxButton.OK, MessageBoxImage.Warning);
            Shutdown(1);
            return;
        }
        base.OnStartup(e);
        if (e.Args.Length == 2 && e.Args[0] == AntivirusExtras.ScanFlag)
        {
            new AntivirusWindow(null, CancellationToken.None, false, e.Args[1]).Show();
            return;
        }
        // DESK-68/AUD-15: janela principal unica por sessao. A segunda
        // abertura traz a existente para a frente e encerra sem janela.
        var main = new MainWindow();
        _singleInstance = SingleInstanceGuard.TryAcquire(() =>
            Dispatcher.BeginInvoke(() =>
            {
                if (main.WindowState == WindowState.Minimized)
                    main.WindowState = WindowState.Normal;
                main.Show();
                main.Activate();
                main.Focus();
            }));
        if (_singleInstance is null)
        {
            Shutdown(0);
            return;
        }
        main.Show();
    }
}

