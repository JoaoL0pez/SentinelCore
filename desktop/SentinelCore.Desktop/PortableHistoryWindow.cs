using System;
using System.Collections.Generic;
using System.Threading.Tasks;
using System.Text.Json;
using System.Windows;
using System.Windows.Controls;

namespace SentinelCore.Desktop;

public partial class MainWindow
{
    private readonly List<PortableCycle> portableHistory = new();
    private PortableTimingReport? lastCycleTiming;
    private PortableAutoHistoryFile? autoHistory;
    private bool autoHistoryFailed;

    private string AutoHistoryState => autoHistory is not null ? "active" : autoHistoryFailed ? "failed" : "off";

    private void ToggleAutoHistory()
    {
        if (closed || panelFailed || collecting || monitorModal || !HistoryButton.IsEnabled) return;
        if (autoHistory is not null) { autoHistory = null; autoHistoryFailed = false; return; }
        if (portableHistory.Count == 0) return;
        RunMonitorModal(() =>
        {
            var choice = SentinelDialog.Show(this,
                "Salvar automaticamente até 20 resumos em um JSON local nesta sessão?\n\nSim: criar arquivo novo com a última coleta.\nNão: selecionar um histórico existente para acrescentar as próximas coletas (substituição do JSON).\nCancelar: não ativar.\n\nO arquivo não é autenticado. O consentimento termina ao fechar o aplicativo.",
                "SentinelCore — histórico automático", MessageBoxButton.YesNoCancel, MessageBoxImage.Question, MessageBoxResult.Cancel);
            if (choice == MessageBoxResult.Cancel) return;
            try
            {
                if (choice == MessageBoxResult.Yes)
                {
                    var dialog = new Microsoft.Win32.SaveFileDialog { Title = "Criar histórico automático local (nome novo)",
                        Filter = "Histórico JSON (*.json)|*.json", FileName = "SentinelCore-historico-" + Guid.NewGuid().ToString("N"),
                        AddExtension = true, CheckPathExists = true, OverwritePrompt = true };
                    if (dialog.ShowDialog(this) != true || closed || panelFailed) return;
                    autoHistory = PortableAutoHistoryFile.Create(dialog.FileName, portableHistory[0]);
                }
                else if (choice == MessageBoxResult.No)
                {
                    var dialog = new Microsoft.Win32.OpenFileDialog { Title = "Selecionar histórico existente para atualizar nesta sessão",
                        Filter = "Histórico JSON (*.json)|*.json", CheckFileExists = true, Multiselect = false };
                    if (dialog.ShowDialog(this) != true || closed || panelFailed) return;
                    autoHistory = PortableAutoHistoryFile.Open(dialog.FileName);
                }
                autoHistoryFailed = false;
            }
            catch (Exception)
            {
                autoHistory = null; autoHistoryFailed = true;
                if (!closed) SentinelDialog.Show(this, "Não foi possível ativar o histórico automático. Confira o formato, ordem, permissões e local do arquivo.",
                    "SentinelCore", MessageBoxButton.OK, MessageBoxImage.Warning);
            }
        });
    }

    private void PersistPortableCycle(PortableCycle summary)
    {
        if (autoHistory is null || closed || panelFailed) return;
        try { autoHistory.Append(summary); }
        catch (Exception) { autoHistory = null; autoHistoryFailed = true; }
    }

    private void RememberPortableCycle(PortableCycle summary)
    {
        portableHistory.Insert(0, summary);
        if (portableHistory.Count > PortableHistory.Limit) portableHistory.RemoveAt(PortableHistory.Limit);
    }

    private async Task OpenPortableHistoryAsync()
    {
        var dialog = new Microsoft.Win32.OpenFileDialog { Title = "Abrir histórico exportado (dados não autenticados)",
            Filter = "Histórico JSON (*.json)|*.json", CheckFileExists = true, Multiselect = false };
        if (dialog.ShowDialog(this) != true) return;
        var archive = PortableHistory.Load(dialog.FileName);
        if (closed || panelFailed || !string.Equals(Panel.CoreWebView2.Source, PanelUri, StringComparison.Ordinal)) return;
        await Panel.CoreWebView2.ExecuteScriptAsync("window.setDesktopArchive(" + JsonSerializer.Serialize(archive.Registros) + ");");
    }

    private void SavePortableHistory()
    {
        if (portableHistory.Count == 0) return;
        var dialog = new Microsoft.Win32.SaveFileDialog { Title = "Salvar histórico minimizado da sessão — revise antes de compartilhar",
            Filter = "Histórico JSON (*.json)|*.json", FileName = "SentinelCore-historico-" + Guid.NewGuid().ToString("N"),
            AddExtension = true, CheckPathExists = true, OverwritePrompt = true };
        if (dialog.ShowDialog(this) != true) return;
        PortableHistory.SaveNew(dialog.FileName, portableHistory.ToArray());
        SentinelDialog.Show(this, "Histórico salvo. Não é um registro de auditoria autenticado.", "SentinelCore", MessageBoxButton.OK, MessageBoxImage.Information);
    }

    private async Task HistoryActionAsync(bool open)
    {
        if (closed || panelFailed || collecting || monitorModal || !HistoryButton.IsEnabled) return;
        monitorModal = true;
        monitorTimer?.Stop();
        PublishPageActions();
        try { if (open) await OpenPortableHistoryAsync(); else SavePortableHistory(); }
        catch (Exception) { if (!closed) SentinelDialog.Show(this, "Não foi possível abrir ou salvar o histórico. Confira o formato, tamanho e local; use um nome novo para salvar.", "SentinelCore", MessageBoxButton.OK, MessageBoxImage.Warning); }
        finally { monitorModal = false; ArmAutomaticMonitoring(); PublishPageActions(); }
    }

    private void ShowLastCycleTiming()
    {
        if (closed || panelFailed || collecting || monitorModal || !HistoryButton.IsEnabled || lastCycleTiming is null) return;
        var current = lastCycleTiming;
        RunMonitorModal(() =>
        {
            var content = new DockPanel { Margin = new Thickness(16) };
            var note = new TextBlock { Text = "Duração de espera por fonte (não CPU ou I/O). Resultado de leitura, não avaliação de saúde. Selecione e copie o JSON se desejar compartilhar.",
                TextWrapping = TextWrapping.Wrap, Margin = new Thickness(0, 0, 0, 12) };
            DockPanel.SetDock(note, Dock.Top); content.Children.Add(note);
            var text = new TextBox { IsReadOnly = true, AcceptsReturn = true, TextWrapping = TextWrapping.Wrap,
                VerticalScrollBarVisibility = ScrollBarVisibility.Auto,
                Text = JsonSerializer.Serialize(current, new JsonSerializerOptions { WriteIndented = true }) };
            content.Children.Add(text);
            var dialog = new Window { Owner = this, Title = "SentinelCore — duração da última coleta",
                Width = 680, Height = 540, MinWidth = 360, MinHeight = 300,
                WindowStartupLocation = WindowStartupLocation.CenterOwner, ShowInTaskbar = false, Content = content };
            dialog.ShowDialog();
        });
    }

    private void OpenHistoryMenu()
    {
        var menu = new ContextMenu { PlacementTarget = HistoryButton,
            Placement = System.Windows.Controls.Primitives.PlacementMode.Bottom };
        var save = new MenuItem { Header = "Salvar histórico da sessão…", IsEnabled = portableHistory.Count > 0 };
        var open = new MenuItem { Header = "Abrir histórico salvo…" };
        save.Click += async (_, _) => await HistoryActionAsync(false);
        open.Click += async (_, _) => await HistoryActionAsync(true);
        var timing = new MenuItem { Header = "Duração da última coleta…", IsEnabled = lastCycleTiming is not null };
        timing.Click += (_, _) => ShowLastCycleTiming();
        menu.Items.Add(save); menu.Items.Add(open); menu.Items.Add(timing);
        // Reuse existing monitor menu guard while the user chooses an action.
        monitorMenu = menu;
        menu.IsOpen = true;
    }
}
