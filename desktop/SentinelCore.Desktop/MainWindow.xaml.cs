using System.IO;
using System.Diagnostics;
using System.Reflection;
using System.Windows;
using System.Text.Json;
using System.Threading;
using Microsoft.Web.WebView2.Core;

namespace SentinelCore.Desktop;

public partial class MainWindow : Window
{
    private const string PanelUri = "https://sentinelcore.invalid/index.html";
    private bool started, navigating, closed, documentServed;
    private bool collecting, refreshBlocked, panelFailed;
    private ulong? initialNavigationId;
    private ReportSnapshot? report;
    private readonly CancellationTokenSource closing = new();

    public MainWindow() => InitializeComponent();

    private async void OnLoaded(object sender, RoutedEventArgs e)
    {
        if (started) return;
        started = true;
        try
        {
            StartStartupVisual();
            var folder = Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData), "SentinelCore", "DesktopMockWebView2");
            var environment = await CoreWebView2Environment.CreateAsync(userDataFolder: folder);
            if (closed) return;
            await Panel.EnsureCoreWebView2Async(environment);
            if (closed) return;
            var core = Panel.CoreWebView2;
            core.Settings.AreDevToolsEnabled = false;
            core.Settings.AreDefaultContextMenusEnabled = false;
            core.Settings.AreBrowserAcceleratorKeysEnabled = false;
            core.Settings.AreHostObjectsAllowed = false;
            core.Settings.IsWebMessageEnabled = false;
            core.Settings.IsStatusBarEnabled = false;
            core.Settings.IsPasswordAutosaveEnabled = false;
            core.Settings.IsGeneralAutofillEnabled = false;
            core.NewWindowRequested += (_, args) => args.Handled = true;
            core.PermissionRequested += (_, args) => args.State = CoreWebView2PermissionState.Deny;
            core.DownloadStarting += (_, args) => args.Cancel = true;
            core.FrameNavigationStarting += (_, args) => args.Cancel = true;
            using var stream = Assembly.GetExecutingAssembly().GetManifestResourceStream("SentinelCore.Desktop.Mock.html")
                ?? throw new InvalidOperationException("Recurso HTML não encontrado. Execute tools/build_desktop.py.");
            using var buffer = new MemoryStream();
            stream.CopyTo(buffer);
            var document = buffer.ToArray();
            core.NavigationStarting += (_, args) =>
            {
                // Consume the bootstrap permission only for the exact local document.
                if (navigating && !args.IsRedirected && string.Equals(args.Uri, PanelUri, StringComparison.Ordinal))
                {
                    navigating = false;
                    initialNavigationId = args.NavigationId;
                }
                else args.Cancel = true;
            };
            core.AddWebResourceRequestedFilter("*", CoreWebView2WebResourceContext.All, CoreWebView2WebResourceRequestSourceKinds.All);
            core.WebResourceRequested += (_, args) =>
            {
                // Fulfill only the initial document in memory; never forward requests.
                if (initialNavigationId.HasValue && !documentServed &&
                    args.ResourceContext == CoreWebView2WebResourceContext.Document &&
                    string.Equals(args.Request.Method, "GET", StringComparison.Ordinal) &&
                    string.Equals(args.Request.Uri, PanelUri, StringComparison.Ordinal))
                {
                    args.Response = environment.CreateWebResourceResponse(new MemoryStream(document, writable: false), 200, "OK",
                        "Content-Type: text/html; charset=utf-8\r\nCache-Control: no-store\r\nX-Content-Type-Options: nosniff");
                    documentServed = true;
                }
                else
                {
                    args.Response = environment.CreateWebResourceResponse(new MemoryStream(Array.Empty<byte>()), 403, "Blocked", "Content-Type: text/plain");
                }
            };
            core.NavigationCompleted += async (_, args) =>
            {
                if (closed || args.NavigationId != initialNavigationId) return;
                if (!args.IsSuccess || !documentServed)
                {
                    ShowError("Falha ao carregar o painel local: " + args.WebErrorStatus);
                    return;
                }
                try
                {
                    var ready = await core.ExecuteScriptAsync("Boolean(document.getElementById('nav')?.children.length && document.getElementById('conteudo')?.children.length && window.desktopReady === true)");
                    if (closed) return;
                    if (ready == "true")
                    {
                        FinishStartupVisual();
                        Notice.Visibility = Visibility.Collapsed; Panel.Visibility = Visibility.Visible; NetworkToolsButton.IsEnabled = true; OperationLabButton.IsEnabled = true;
                        EnablePageActions(core);
                        await CollectDesktopAsync(core);
                        await MaybeShowUpdateNoticeAsync();
                    }
                    else ShowError("O documento local abriu, mas a interface não foi inicializada.");
                }
                catch (Exception ex)
                {
                    if (!closed) ShowError("Falha ao verificar o painel local: " + FriendlyError.Describe(ex));
                }
            };
            core.ProcessFailed += (_, _) => { if (!closed) ShowError("O WebView2 falhou. Feche e reabra o SentinelCore."); };
            PreparePageActions(core);
            navigating = true;
            core.Navigate(PanelUri);
        }
        catch (Exception ex)
        {
            if (!closed) ShowError("Não foi possível iniciar o painel. Confira o WebView2 Runtime Evergreen e execute sem elevação.\n" + FriendlyError.Describe(ex));
        }
    }

    // DESK-50: aviso opcional de nova versao, desligado por padrao.
    // Sem aceite, nenhuma rede ao abrir. Com aceite, no maximo uma
    // consulta por dia (registrada antes da consulta, mesmo se falhar);
    // falha e silenciosa e nunca declara "atualizado". O popup nao
    // baixa nem instala: "Atualizar agora" abre o fluxo de duas etapas.
    private async Task MaybeShowUpdateNoticeAsync()
    {
        try
        {
            if (closed || panelFailed || collecting || monitorModal || refreshBlocked) return;
            var path = UpdateNotice.ProductionPrefsPath();
            var prefs = UpdateNotice.Load(path);
            var installed = UpdateProduction.InstalledVersionHere();
            var now = DateTimeOffset.UtcNow;
            if (!UpdateNotice.ShouldCheck(prefs, installed, now)) return;
            prefs = prefs with { LastCheckUtc = now };
            UpdateNotice.Save(path, prefs);
            using var timeout = CancellationTokenSource.CreateLinkedTokenSource(closing.Token);
            timeout.CancelAfter(TimeSpan.FromSeconds(30));
            var candidate = await UpdateProduction.CheckAsync(installed!, timeout.Token);
            if (closed || panelFailed || collecting || monitorModal) return;
            if (candidate is null ||
                !UpdateNotice.ShouldShow(prefs, candidate.Version, installed)) return;
            var dark = false;
            try { dark = await ReadModalPaletteAsync(Panel.CoreWebView2); }
            catch (Exception) { /* tema e apresentacao; popup segue no padrao */ }
            if (closed || panelFailed || collecting || monitorModal) return;
            var popup = new UpdateNoticeWindow(this, installed!, candidate);
            RunMonitorModal(() => popup.ShowDialog());
            if (popup.Choice == UpdateNoticeChoice.DismissVersion)
                UpdateNotice.Save(path, UpdateNotice.Load(path) with
                    { DismissedVersion = candidate.Version });
            else if (popup.Choice == UpdateNoticeChoice.UpdateNow && !closed && !panelFailed)
                RunMonitorModal(() => new UpdateRealWindow(this, dark, candidate).ShowDialog());
        }
        catch (Exception)
        {
            // Silencioso por desenho: sem popup e sem conclusao alguma.
        }
    }

    private async Task CollectDesktopAsync(CoreWebView2 core, bool automatic = false)
    {
        if (closed || panelFailed || collecting || refreshBlocked || !string.Equals(core.Source, PanelUri, StringComparison.Ordinal)) return;
        collecting = true;
        monitorTimer?.Stop();
        var elapsed = Stopwatch.StartNew();
        lastCycleTiming = null;
        var timing = new PortableCycleTiming(() => elapsed.ElapsedMilliseconds);
        SecuritySourceTiming[]? securityDetails = null;
        bool cycleComplete = false;
        RefreshButton.IsEnabled = false;
        HistoryButton.IsEnabled = false;
        ExportReportButton.IsEnabled = false;
        report = null;
        ToolbarStatus.Text = "Leitura local · coletando…";
        PublishPageActions();
        try
        {
            await core.ExecuteScriptAsync("window.setDesktopCycle(null);");
            if (closed || panelFailed) return;
            StatusSnapshot? snapshot = null;
            string? failure = null;
            try { snapshot = await timing.MeasureAsync("status", () => ReadStatus.CollectAsync(closing.Token)); }
            catch (OperationCanceledException) when (closed) { return; }
            catch (TimeoutException) { refreshBlocked = true; failure = "timeout"; }
            catch (Exception) { failure = "unavailable"; }
            if (!closed && !panelFailed && string.Equals(core.Source, PanelUri, StringComparison.Ordinal))
            {
                var diagnosis = snapshot is null ? null : ReadDiagnosis.Evaluate(snapshot);
                await core.ExecuteScriptAsync("window.setDesktopSnapshot(" + JsonSerializer.Serialize(snapshot) + "," + JsonSerializer.Serialize(failure) + "," + JsonSerializer.Serialize(diagnosis) + ");");
                if (closed || panelFailed) return;
                EnvironmentDiagnosis? environmentDiagnosis = null;
                bool environmentTimedOut = false;
                // Do not start another WMI worker if the original sample timed out.
                if (failure != "timeout")
                {
                    try { environmentDiagnosis = ReadEnvironment.Evaluate(await timing.MeasureAsync("environment", () => ReadEnvironment.CollectAsync(closing.Token))); }
                    catch (OperationCanceledException) when (closed) { return; }
                    catch (TimeoutException) { refreshBlocked = true; environmentTimedOut = true; }
                    catch (Exception) { /* unavailable; keep original snapshot */ }
                }
                if (!closed && !panelFailed && string.Equals(core.Source, PanelUri, StringComparison.Ordinal))
                    await core.ExecuteScriptAsync("window.setDesktopEnvironment(" + JsonSerializer.Serialize(environmentDiagnosis) + ");");
                if (closed || panelFailed) return;
                EnvironmentDiagnosis? securityDiagnosis = null;
                SecuritySample? securitySample = null;
                bool securityTimedOut = false;
                if (failure != "timeout" && !environmentTimedOut)
                {
                    try { securitySample = await timing.MeasureAsync("security", () => ReadSecurity.CollectAsync(closing.Token, details => securityDetails = details)); securityDiagnosis = ReadSecurity.Evaluate(securitySample); }
                    catch (OperationCanceledException) when (closed) { return; }
                    catch (TimeoutException) { refreshBlocked = true; securityTimedOut = true; }
                    catch (Exception) { /* unavailable; preserve earlier samples */ }
                }
                if (!closed && !panelFailed && string.Equals(core.Source, PanelUri, StringComparison.Ordinal))
                    await core.ExecuteScriptAsync("window.setDesktopSecurity(" + JsonSerializer.Serialize(securityDiagnosis) + ");");
                if (closed || panelFailed) return;
                EnvironmentDiagnosis? networkDiagnosis = null;
                // Local adapter configuration only; independent of WMI and WSC.
                try { networkDiagnosis = ReadNetwork.Evaluate(await timing.MeasureAsync("network", () => ReadNetwork.CollectAsync(closing.Token))); }
                    catch (TimeoutException) { refreshBlocked = true; }
                catch (OperationCanceledException) when (closed) { return; }
                catch (Exception) { /* unavailable; preserve earlier samples */ }
                if (!closed && !panelFailed && string.Equals(core.Source, PanelUri, StringComparison.Ordinal))
                    await core.ExecuteScriptAsync("window.setDesktopNetwork(" + JsonSerializer.Serialize(networkDiagnosis) + ");");
                if (closed || panelFailed) return;
                HardwareSnapshot? hardware = null;
                string? hardwareFailure = "skipped";
                // Do not start another WMI worker after an earlier deadline.
                if (failure != "timeout" && !environmentTimedOut && !securityTimedOut)
                {
                    try { hardware = await timing.MeasureAsync("hardware", () => ReadHardware.CollectAsync(closing.Token)); hardwareFailure = null; }
                    catch (OperationCanceledException) when (closed) { return; }
                    catch (TimeoutException) { refreshBlocked = true; hardwareFailure = "timeout"; }
                    catch (Exception) { hardwareFailure = "unavailable"; }
                }
                if (!closed && !panelFailed && string.Equals(core.Source, PanelUri, StringComparison.Ordinal))
                    await core.ExecuteScriptAsync("window.setDesktopHardware(" + JsonSerializer.Serialize(hardware) + "," + JsonSerializer.Serialize(hardwareFailure) + ");");
                if (closed || panelFailed) return;
                SoftwareSnapshot? software = null;
                string? softwareFailure = null;
                // Independent local registry collection; no WMI or page-to-host requests.
                try { software = await timing.MeasureAsync("software", () => ReadSoftware.CollectAsync(closing.Token)); }
                catch (OperationCanceledException) when (closed) { return; }
                catch (TimeoutException) { refreshBlocked = true; softwareFailure = "timeout"; }
                catch (Exception) { softwareFailure = "unavailable"; }
                if (!closed && !panelFailed && string.Equals(core.Source, PanelUri, StringComparison.Ordinal))
                    await core.ExecuteScriptAsync("window.setDesktopSoftware(" + JsonSerializer.Serialize(software) + "," + JsonSerializer.Serialize(softwareFailure) + ");");
                if (closed || panelFailed) return;
                EventSnapshot? events = null;
                string? eventsFailure = null;
                try { events = await timing.MeasureAsync("events", () => ReadEvents.CollectAsync(closing.Token)); }
                catch (OperationCanceledException) when (closed) { return; }
                catch (TimeoutException) { refreshBlocked = true; eventsFailure = "timeout"; }
                catch (Exception) { eventsFailure = "unavailable"; }
                if (!closed && !panelFailed && string.Equals(core.Source, PanelUri, StringComparison.Ordinal))
                    await core.ExecuteScriptAsync("window.setDesktopEvents(" + JsonSerializer.Serialize(events) + "," + JsonSerializer.Serialize(eventsFailure) + ");");
                if (closed || panelFailed) return;
                StartupSnapshot? startup = null;
                string? startupFailure = null;
                try { startup = await timing.MeasureAsync("startup", () => ReadStartup.CollectAsync(closing.Token)); }
                catch (OperationCanceledException) when (closed) { return; }
                catch (TimeoutException) { refreshBlocked = true; startupFailure = "timeout"; }
                catch (Exception) { startupFailure = "unavailable"; }
                if (!closed && !panelFailed && string.Equals(core.Source, PanelUri, StringComparison.Ordinal))
                    await core.ExecuteScriptAsync("window.setDesktopStartup(" + JsonSerializer.Serialize(startup) + "," + JsonSerializer.Serialize(startupFailure) + ");");
                if (closed || panelFailed) return;
                NetworkDetailsSnapshot? details = null;
                string? detailsFailure = null;
                try { details = await timing.MeasureAsync("network_details", () => ReadNetworkDetails.CollectAsync(closing.Token)); }
                catch (OperationCanceledException) when (closed) { return; }
                catch (TimeoutException) { refreshBlocked = true; detailsFailure = "timeout"; }
                catch (Exception) { detailsFailure = "unavailable"; }
                if (!closed && !panelFailed && string.Equals(core.Source, PanelUri, StringComparison.Ordinal))
                    await core.ExecuteScriptAsync("window.setDesktopNetworkDetails(" + JsonSerializer.Serialize(details) + "," + JsonSerializer.Serialize(detailsFailure) + ");");
                if (closed || panelFailed || !string.Equals(core.Source, PanelUri, StringComparison.Ordinal)) return;
                report = ReadReport.Create(DateTimeOffset.UtcNow, diagnosis, environmentDiagnosis, securityDiagnosis,
                    networkDiagnosis, hardware, hardwareFailure, software, softwareFailure, events, eventsFailure,
                    startup, startupFailure, details, detailsFailure);
                // Supplemental local WMI read; not part of the rule catalogue or report schema.
                DefenderSnapshot? defender = null;
                string? defenderFailure = "skipped";
                if (failure != "timeout" && !environmentTimedOut && !securityTimedOut && hardwareFailure != "timeout")
                {
                    try { defender = await timing.MeasureAsync("defender", () => ReadDefender.CollectAsync(closing.Token)); defenderFailure = defender is null ? "unavailable" : null; }
                    catch (OperationCanceledException) when (closed) { return; }
                    catch (TimeoutException) { refreshBlocked = true; defenderFailure = "timeout"; }
                    catch (Exception) { defenderFailure = "unavailable"; }
                }
                if (!closed && !panelFailed && string.Equals(core.Source, PanelUri, StringComparison.Ordinal))
                {
                    await core.ExecuteScriptAsync("window.setDesktopDefender(" + JsonSerializer.Serialize(defender) + "," + JsonSerializer.Serialize(defenderFailure) + ");");
                    // AUD-71: o host combina WSC + Defender; a pagina so exibe.
                    var protection = ProtectionStateEvaluator.Evaluate(securitySample?.Antivirus, defender, DateTimeOffset.UtcNow);
                    await core.ExecuteScriptAsync("window.setDesktopProtection(" + JsonSerializer.Serialize(ProtectionStateEvaluator.WireName(protection)) + ");");
                }
            }
            if (closed || panelFailed || !string.Equals(core.Source, PanelUri, StringComparison.Ordinal) || report is null) return;
            var summary = new PortableCycle(
                Schema: 2, ColetaUtc: report.ConsolidadoUtc, MedidaUtc: snapshot?.ColetaUtc,
                CpuPct: snapshot?.CpuPct, RamPct: snapshot?.RamPct, DiscoPctLivre: snapshot?.DiscoPctLivre,
                DuracaoMs: elapsed.ElapsedMilliseconds, Origem: automatic ? "periodica" : "manual",
                TempoLimite: refreshBlocked, Conhecidas: report.RegrasConhecidas,
                SemAlerta: report.Regras.Count(x => x.Estado == "saudavel"),
                Atencao: report.Regras.Count(x => x.Estado == "atencao"),
                Critico: report.Regras.Count(x => x.Estado == "critico"));
            await core.ExecuteScriptAsync("window.setDesktopCycle(" + JsonSerializer.Serialize(summary) + ");");
            if (closed || panelFailed) return;
            RememberPortableCycle(summary);
            lastCycleTiming = timing.Complete(automatic ? "periodica" : "manual", refreshBlocked, securityDetails);
            cycleComplete = true;
            PersistPortableCycle(summary);
            HistoryButton.IsEnabled = true;
            ExportReportButton.IsEnabled = true;
            ToolbarStatus.Text = refreshBlocked ? "Tempo limite · reabra para nova coleta" : "Leitura local · coleta finalizada";
        }
        finally
        {
            collecting = false;
            RefreshButton.IsEnabled = !closed && !panelFailed && !refreshBlocked && cycleComplete && report is not null;
            AfterMonitorCycle(cycleComplete);
            PublishPageActions();
        }
    }

    private async void OnRefreshClick(object sender, RoutedEventArgs e)
    {
        if (closed || !RefreshButton.IsEnabled || collecting || refreshBlocked || panelFailed) return;
        try { await CollectDesktopAsync(Panel.CoreWebView2); }
        catch (Exception ex) { if (!closed) ShowError("Falha na atualização local: " + FriendlyError.Describe(ex)); }
    }

    private void OnHistoryClick(object sender, RoutedEventArgs e)
    {
        if (closed || !HistoryButton.IsEnabled || panelFailed || collecting || monitorModal) return;
        OpenHistoryMenu();
    }

    private void OnMonitorClick(object sender, RoutedEventArgs e)
    {
        if (closed || !MonitorButton.IsEnabled || panelFailed || refreshBlocked) return;
        OpenMonitorMenu();
    }

    private void OnNetworkToolsClick(object sender, RoutedEventArgs e)
    {
        if (closed || !NetworkToolsButton.IsEnabled) return;
        RunMonitorModal(() => new NetworkProbeWindow(this, closing.Token).ShowDialog());
    }

    private void OnOperationLabClick(object sender, RoutedEventArgs e)
    {
        if (closed || !OperationLabButton.IsEnabled || OperationLabButton.Visibility != Visibility.Visible || collecting || monitorModal || pageActionPending) return;
        RunMonitorModal(() => new OperationSimulationWindow(this).ShowDialog());
    }

    private void OnExportReportClick(object sender, RoutedEventArgs e)
    {
        if (closed || !ExportReportButton.IsEnabled || report is null) return;
        var currentReport = report;
        RunMonitorModal(() => ExportCurrentReport(currentReport));
    }

    private void ExportCurrentReport(ReportSnapshot currentReport)
    {
        var dialog = new Microsoft.Win32.SaveFileDialog
        {
            Title = "Exportar resumo minimizado (sem identificadores diretos) — revise antes de compartilhar",
            Filter = "Relatório HTML (*.html)|*.html|Dados JSON (*.json)|*.json",
            FileName = "SentinelCore-relatorio-" + currentReport.IdColeta.ToString("N"),
            AddExtension = true, CheckPathExists = true, OverwritePrompt = true
        };
        if (dialog.ShowDialog(this) != true) return;
        try
        {
            ReadReport.SaveNew(dialog.FileName, dialog.FilterIndex == 1, currentReport);
            SentinelDialog.Show(this, "Relatório salvo. Revise antes de compartilhar.", "SentinelCore", MessageBoxButton.OK, MessageBoxImage.Information);
        }
        catch (Exception)
        {
            SentinelDialog.Show(this, "Não foi possível salvar o relatório. Escolha um arquivo novo e um local permitido.", "SentinelCore", MessageBoxButton.OK, MessageBoxImage.Warning);
        }
    }

    private void ShowError(string message)
    {
        panelFailed = true;
        DisablePageActions();
        StopAutomaticMonitoring();
        MonitorButton.IsEnabled = false;
        HistoryButton.IsEnabled = false;
        RefreshButton.IsEnabled = false;
        NetworkToolsButton.IsEnabled = false;
        OperationLabButton.IsEnabled = false;
        ExportReportButton.IsEnabled = false;
        report = null;
        lastCycleTiming = null;
        FinishStartupVisual();
        Panel.Visibility = Visibility.Hidden;
        Notice.Text = message;
        Notice.Visibility = Visibility.Visible;
    }

    protected override void OnClosed(EventArgs e)
    {
        closed = true;
        DisablePageActions();
        StopAutomaticMonitoring();
        FinishStartupVisual();
        SystemParameters.StaticPropertyChanged -= OnAppearanceChanged;
        closing.Cancel();
        Panel.Dispose();
        base.OnClosed(e);
    }
}
