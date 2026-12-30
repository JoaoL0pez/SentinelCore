using System.Windows;
using System.Windows.Controls;
using System.Windows.Threading;

namespace SentinelCore.Desktop;

public partial class MainWindow
{
    // Foreground-only, in-memory opt-in. One dispatcher timer; never a worker or service.
    private DispatcherTimer? monitorTimer;
    private ContextMenu? monitorMenu;
    private int monitorMinutes;
    private bool monitorModal;

    private void OpenMonitorMenu()
    {
        if (monitorMenu?.IsOpen == true) return;
        var menu = new ContextMenu { PlacementTarget = MonitorButton,
            Placement = System.Windows.Controls.Primitives.PlacementMode.Bottom };
        foreach (var minutes in new[] { 0, 5, 15 })
        {
            var item = new MenuItem
            {
                Header = minutes == 0 ? "Desligado" : $"A cada {minutes} minutos após a coleta",
                IsCheckable = true, IsChecked = monitorMinutes == minutes
            };
            item.Click += (_, _) => SetAutomaticMinutes(minutes);
            menu.Items.Add(item);
        }
        monitorMenu = menu;
        menu.IsOpen = true;
    }

    private void SetAutomaticMinutes(int minutes)
    {
        if (closed || panelFailed || refreshBlocked || !MonitorButton.IsEnabled ||
            minutes is not (0 or 5 or 15) || (minutes != 0 && (report is null || report.RegrasConhecidas == 0))) return;
        monitorMinutes = minutes;
        UpdateMonitorLabel();
        ArmAutomaticMonitoring();
    }

    private void UpdateMonitorLabel() =>
        MonitorButton.Content = monitorMinutes == 0 ? "Auto: desligado…" : $"Auto: {monitorMinutes} min…";

    private void StopAutomaticMonitoring()
    {
        monitorTimer?.Stop();
        monitorMinutes = 0;
        UpdateMonitorLabel();
    }

    private void AfterMonitorCycle(bool complete)
    {
        MonitorButton.IsEnabled = RefreshButton.IsEnabled;
        if (!complete || !MonitorButton.IsEnabled || report is null || report.RegrasConhecidas == 0)
            StopAutomaticMonitoring();
        else ArmAutomaticMonitoring();
    }

    private void ArmAutomaticMonitoring()
    {
        monitorTimer?.Stop();
        if (closed || panelFailed || refreshBlocked || collecting || monitorModal ||
            !RefreshButton.IsEnabled || monitorMinutes == 0) return;
        if (monitorTimer is null)
        {
            monitorTimer = new DispatcherTimer(DispatcherPriority.Background);
            monitorTimer.Tick += OnAutomaticTick;
        }
        monitorTimer.Interval = TimeSpan.FromMinutes(monitorMinutes);
        monitorTimer.Start();
    }

    private async void OnAutomaticTick(object? sender, EventArgs e)
    {
        monitorTimer?.Stop();
        if (closed || panelFailed || refreshBlocked || collecting || monitorMinutes == 0 ||
            !RefreshButton.IsEnabled) return;
        if (!IsActive || WindowState == WindowState.Minimized || monitorModal || monitorMenu?.IsOpen == true || pageActionPending)
        {
            ArmAutomaticMonitoring();
            return;
        }
        try { await CollectDesktopAsync(Panel.CoreWebView2, automatic: true); }
        catch (Exception ex) { if (!closed) ShowError("Falha na atualização periódica local: " + FriendlyError.Describe(ex)); }
    }

    private void RunMonitorModal(Action action)
    {
        monitorModal = true;
        monitorTimer?.Stop();
        PublishPageActions();
        try { action(); }
        finally
        {
            monitorModal = false;
            ArmAutomaticMonitoring();
            PublishPageActions();
        }
    }
}
