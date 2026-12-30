using System.Text.Json;
using System.Windows;
using Microsoft.Web.WebView2.Core;

namespace SentinelCore.Desktop;

public partial class MainWindow
{
    // Renderer input is untrusted. Only fixed UI intents; never file paths,
    // query strings, scripts, elevation, service operations or authorization.
    private CoreWebView2? actionCore;
    private bool pageActionsReady, pageActionPending;

    private void PreparePageActions(CoreWebView2 core)
    {
        // Setting is applied on navigation. Requests remain disabled until readiness.
        actionCore = core;
        core.WebMessageReceived += OnPageAction;
        core.Settings.IsWebMessageEnabled = true;
    }

    private void EnablePageActions(CoreWebView2 core)
    {
        if (closed || panelFailed || !documentServed || pageActionsReady ||
            !string.Equals(core.Source, PanelUri, StringComparison.Ordinal)) return;
        if (!ReferenceEquals(actionCore, core)) return;
        pageActionsReady = true;
        OperationLabButton.Visibility = Environment.GetCommandLineArgs().Skip(1)
            .SequenceEqual(new[] { "--laboratorio" }) ? Visibility.Visible : Visibility.Collapsed;
    }

    private void DisablePageActions()
    {
        pageActionsReady = false;
        var core = actionCore;
        actionCore = null;
        if (core is null) return;
        try
        {
            core.WebMessageReceived -= OnPageAction;
            core.Settings.IsWebMessageEnabled = false;
        }
        catch (InvalidOperationException) { /* Already unavailable. */ }
        catch (System.Runtime.InteropServices.COMException) { /* Renderer unavailable. */ }
    }

    private void PublishPageActions()
    {
        var core = actionCore;
        if (!pageActionsReady || closed || panelFailed || core is null) return;
        try
        {
            if (!string.Equals(core.Source, PanelUri, StringComparison.Ordinal)) return;
            bool available = !collecting && !monitorModal && !pageActionPending;
            core.PostWebMessageAsJson(JsonSerializer.Serialize(new
            {
                schema = 1,
                refresh = available && RefreshButton.IsEnabled && !refreshBlocked,
                export = available && ExportReportButton.IsEnabled && report is not null,
                network = available && NetworkToolsButton.IsEnabled,
                integrity = available && !refreshBlocked,
                maintenance = available && !refreshBlocked,
                startup = available && !refreshBlocked,
                repairs = available && !refreshBlocked,
                antivirus = available && !refreshBlocked,
                advanced = available && !refreshBlocked,
                updates = available && !refreshBlocked,
                history = available && HistoryButton.IsEnabled,
                saveHistory = available && HistoryButton.IsEnabled && portableHistory.Count > 0,
                timing = available && HistoryButton.IsEnabled && lastCycleTiming is not null,
                autoHistory = available && HistoryButton.IsEnabled && portableHistory.Count > 0,
                autoHistoryState = AutoHistoryState,
                monitor = available && MonitorButton.IsEnabled && !refreshBlocked,
                minutes = monitorMinutes
            }));
        }
        catch (Exception ex)
        {
            if (!closed && !panelFailed) ShowError("Falha ao sincronizar os controles locais: " + FriendlyError.Describe(ex));
        }
    }

    private async void OnPageAction(object? sender, CoreWebView2WebMessageReceivedEventArgs args)
    {
        var core = actionCore;
        if (pageActionPending || !pageActionsReady || closed || panelFailed || collecting || monitorModal || !IsActive ||
            core is null || !ReferenceEquals(sender, core) ||
            !string.Equals(args.Source, PanelUri, StringComparison.Ordinal) ||
            !string.Equals(core.Source, PanelUri, StringComparison.Ordinal)) return;
        pageActionPending = true;
        try
        {
            if (args.AdditionalObjects is { Count: > 0 }) return;
            var intent = args.WebMessageAsJson;
            // Return from the WebView2 callback before opening any native modal.
            await System.Windows.Threading.Dispatcher.Yield(System.Windows.Threading.DispatcherPriority.Background);
            if (!pageActionsReady || closed || panelFailed || collecting || monitorModal || !IsActive ||
                !ReferenceEquals(actionCore, core) || !string.Equals(core.Source, PanelUri, StringComparison.Ordinal)) return;
            // Exact JSON string literals: no parsing of arbitrary arguments.
            switch (intent)
            {
                case "\"refresh\"" when RefreshButton.IsEnabled && !refreshBlocked:
                    await CollectDesktopAsync(core);
                    break;
                case "\"export\"" when ExportReportButton.IsEnabled && report is not null:
                    OnExportReportClick(ExportReportButton, new RoutedEventArgs());
                    break;
                case "\"network\"" when NetworkToolsButton.IsEnabled:
                    OnNetworkToolsClick(NetworkToolsButton, new RoutedEventArgs());
                    break;
                case "\"integrity\"" when !refreshBlocked:
                    // Fixed query only; theme is presentation data, never an inspection argument.
                    bool dark = await ReadModalPaletteAsync(core);
                    if (!pageActionsReady || closed || panelFailed || collecting || monitorModal || !IsActive || !ReferenceEquals(actionCore, core) || !string.Equals(core.Source, PanelUri, StringComparison.Ordinal)) return;
                    RunMonitorModal(() => new FileIntegrityWindow(this, closing.Token, dark).ShowDialog());
                    break;
                case "\"maintenance\"" when !refreshBlocked:
                    bool maintenanceDark = await ReadModalPaletteAsync(core);
                    if (!pageActionsReady || closed || panelFailed || collecting || monitorModal || !IsActive || !ReferenceEquals(actionCore, core) || !string.Equals(core.Source, PanelUri, StringComparison.Ordinal)) return;
                    RunMonitorModal(() => new MaintenanceWindow(this, closing.Token, maintenanceDark, report).ShowDialog());
                    break;
                case "\"startup\"" when !refreshBlocked:
                    bool startupDark = await ReadModalPaletteAsync(core);
                    if (!pageActionsReady || closed || panelFailed || collecting || monitorModal || !IsActive || !ReferenceEquals(actionCore, core) || !string.Equals(core.Source, PanelUri, StringComparison.Ordinal)) return;
                    RunMonitorModal(() => new StartupWindow(this, closing.Token, startupDark).ShowDialog());
                    break;
                case "\"repairs\"" when !refreshBlocked:
                    bool repairsDark = await ReadModalPaletteAsync(core);
                    if (!pageActionsReady || closed || panelFailed || collecting || monitorModal || !IsActive || !ReferenceEquals(actionCore, core) || !string.Equals(core.Source, PanelUri, StringComparison.Ordinal)) return;
                    RunMonitorModal(() => new RepairWindow(this, closing.Token, repairsDark).ShowDialog());
                    break;
                case "\"antivirus\"" when !refreshBlocked:
                    bool antivirusDark = await ReadModalPaletteAsync(core);
                    if (!pageActionsReady || closed || panelFailed || collecting || monitorModal || !IsActive || !ReferenceEquals(actionCore, core) || !string.Equals(core.Source, PanelUri, StringComparison.Ordinal)) return;
                    RunMonitorModal(() => new AntivirusWindow(this, closing.Token, antivirusDark).ShowDialog());
                    break;
                case "\"advanced\"" when !refreshBlocked:
                    bool advancedDark = await ReadModalPaletteAsync(core);
                    if (!pageActionsReady || closed || panelFailed || collecting || monitorModal || !IsActive || !ReferenceEquals(actionCore, core) || !string.Equals(core.Source, PanelUri, StringComparison.Ordinal)) return;
                    RunMonitorModal(() => new AdvancedMaintenanceWindow(this, closing.Token, advancedDark).ShowDialog());
                    break;
                case "\"updates\"" when !refreshBlocked:
                    bool updatesDark = await ReadModalPaletteAsync(core);
                    if (!pageActionsReady || closed || panelFailed || collecting || monitorModal || !IsActive || !ReferenceEquals(actionCore, core) || !string.Equals(core.Source, PanelUri, StringComparison.Ordinal)) return;
                    RunMonitorModal(() => new UpdateRealWindow(this, updatesDark).ShowDialog());
                    break;
                case "\"save-history\"" when HistoryButton.IsEnabled && portableHistory.Count > 0:
                    await HistoryActionAsync(false);
                    break;
                case "\"open-history\"" when HistoryButton.IsEnabled:
                    await HistoryActionAsync(true);
                    break;
                case "\"auto-history\"" when HistoryButton.IsEnabled && portableHistory.Count > 0:
                    ToggleAutoHistory();
                    break;
                case "\"timing\"" when HistoryButton.IsEnabled && lastCycleTiming is not null:
                    ShowLastCycleTiming();
                    break;
                case "\"monitor-off\"" when MonitorButton.IsEnabled && !refreshBlocked:
                    SetAutomaticMinutes(0);
                    break;
                case "\"monitor-5\"" when MonitorButton.IsEnabled && !refreshBlocked:
                    SetAutomaticMinutes(5);
                    break;
                case "\"monitor-15\"" when MonitorButton.IsEnabled && !refreshBlocked:
                    SetAutomaticMinutes(15);
                    break;
                default: return;
            }
        }
        catch (Exception ex)
        {
            if (!closed && !panelFailed) ShowError("Falha em ação local: " + FriendlyError.Describe(ex));
        }
        finally { pageActionPending = false; PublishPageActions(); }
    }
}
