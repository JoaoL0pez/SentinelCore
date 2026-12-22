using System.Windows;
using System.Windows.Controls;
using System.Windows.Media;
using System.Globalization;
using System.Windows.Threading;

namespace SentinelCore.Desktop;

internal sealed class MaintenanceWindow : Window
{
    private static string State(string value) => value switch
    {
        "completa" => "Completa no escopo limitado", "parcial" => "Parcial", "indisponivel" => "Indisponível",
        "saudavel" => "Sem alerta na amostra", "elevado" => "Elevado (sem alerta)", "atencao" => "Atenção", "critico" => "Crítico",
        "revisar" => "Revisar", _ => "Desconhecido"
    };
    private static string Bytes(long? bytes)
    {
        if (bytes is not long b) return "Indisponível";
        var culture = CultureInfo.GetCultureInfo("pt-BR");
        string exact = b.ToString("N0", culture) + " bytes";
        if (b >= 1L << 30) return (b / (double)(1L << 30)).ToString("N2", culture) + " GiB (" + exact + ")";
        if (b >= 1L << 20) return (b / (double)(1L << 20)).ToString("N2", culture) + " MiB (" + exact + ")";
        if (b >= 1024) return (b / 1024d).ToString("N2", culture) + " KiB (" + exact + ")";
        return exact;
    }

    internal MaintenanceWindow(Window owner, CancellationToken lifetime, bool dark, ReportSnapshot? report)
    {
        Owner = owner; Title = "SentinelCore · Análise de manutenção"; Width = 740; Height = 690;
        MinWidth = 460; MinHeight = 400; ShowInTaskbar = false; WindowStartupLocation = WindowStartupLocation.CenterOwner;
        var panel = new StackPanel { Margin = new Thickness(20) };
        void Label(string text, bool heading = false) => panel.Children.Add(new TextBlock
        { Text = text, TextWrapping = TextWrapping.Wrap, FontWeight = heading ? FontWeights.SemiBold : FontWeights.Normal, Margin = new Thickness(0,4,0,8) });
        Label("Limpeza inteligente · análise somente leitura", true);
        Label("Estima o tamanho lógico de arquivos .tmp e .temp com criação e modificação há pelo menos 7 dias, nas pastas conhecidas. Por padrão, somente o primeiro nível; a opção ampliada permite até dois níveis de subpastas. Pastas protegidas são ignoradas. Não lê conteúdo, não exclui e não garante espaço recuperável.");
        var user = new CheckBox { Content = "Temporários do usuário atual", IsChecked = true, Margin = new Thickness(0,3,0,3) };
        var windows = new CheckBox { Content = "Temporários do Windows", Margin = new Thickness(0,3,0,8) };
        panel.Children.Add(user); panel.Children.Add(windows);
        var expanded = new CheckBox { Content = "Incluir até dois níveis de subpastas (análise ampliada)", Margin = new Thickness(0,3,0,8) };
        panel.Children.Add(expanded);
        var analyze = new Button { Content = "Analisar temporários", Padding = new Thickness(10,6,10,6), Margin = new Thickness(0,3,0,3) };
        var cancel = new Button { Content = "Cancelar consulta", IsEnabled = false, Padding = new Thickness(10,6,10,6), Margin = new Thickness(0,3,0,3) };
        var close = new Button { Content = "Fechar", Padding = new Thickness(10,6,10,6), Margin = new Thickness(0,3,0,3) };
        panel.Children.Add(analyze); panel.Children.Add(cancel);
        var output = new TextBox { IsReadOnly = true, TextWrapping = TextWrapping.Wrap, MinHeight = 130, MaxHeight = 230,
            VerticalScrollBarVisibility = ScrollBarVisibility.Auto, Margin = new Thickness(0,8,0,8) };
        panel.Children.Add(output);
        var reviewButton = new Button { Content = "Revisar candidatos observados", IsEnabled = false, Padding = new Thickness(10,6,10,6), Margin = new Thickness(0,3,0,3) };
        var reviewPanel = new StackPanel { Visibility = Visibility.Collapsed };
        var reviewSummary = new TextBlock { TextWrapping = TextWrapping.Wrap, Margin = new Thickness(0,4,0,4) };
        var reviewList = new ListBox { SelectionMode = SelectionMode.Multiple, MaxHeight = 200, MinHeight = 70 };
        var selectedSummary = new TextBlock { TextWrapping = TextWrapping.Wrap, Margin = new Thickness(0,4,0,8) };
        panel.Children.Add(reviewButton); panel.Children.Add(reviewPanel);
        reviewPanel.Children.Add(reviewSummary); reviewPanel.Children.Add(reviewList); reviewPanel.Children.Add(selectedSummary);
        var physicalButton = new Button { Content = "Conferir identidade física da seleção", IsEnabled = false, Padding = new Thickness(10,6,10,6) };
        var physicalSummary = new TextBlock { TextWrapping = TextWrapping.Wrap, Margin = new Thickness(0,4,0,8) };
        reviewPanel.Children.Add(physicalButton); reviewPanel.Children.Add(physicalSummary);
        // DESK-14B: preparation/confirmation panel. Production opening
        // always refuses today, so this lands in an honest unavailable
        // state; no confirmation is ever shown over a nonexistent session,
        // and nothing here deletes files or promises future availability.
        var prepareButton = new Button { Content = "Preparar limpeza da seleção", IsEnabled = false, Padding = new Thickness(10,6,10,6), Margin = new Thickness(0,3,0,3) };
        var flowSummary = new TextBlock { TextWrapping = TextWrapping.Wrap, Margin = new Thickness(0,4,0,8) };
        var confirmPanel = new StackPanel { Visibility = Visibility.Collapsed };
        var confirmSummary = new TextBlock { TextWrapping = TextWrapping.Wrap, Margin = new Thickness(0,4,0,4) };
        var confirmButton = new Button { Content = "Confirmar limpeza destes itens", Padding = new Thickness(10,6,10,6), Margin = new Thickness(0,3,0,3) };
        var refuseButton = new Button { Content = "Cancelar (não executar)", Padding = new Thickness(10,6,10,6), Margin = new Thickness(0,3,0,3) };
        reviewPanel.Children.Add(prepareButton); reviewPanel.Children.Add(flowSummary);
        // DESK-14C: monotonic progress + reconciled per-target results.
        // Bytes are observed/confirmed logical bytes, never "freed".
        var progressBar = new ProgressBar { Minimum = 0, Maximum = 1, Value = 0, Height = 14,
            Visibility = Visibility.Collapsed, Margin = new Thickness(0,4,0,4) };
        var resultSummary = new TextBlock { TextWrapping = TextWrapping.Wrap, Margin = new Thickness(0,4,0,8) };
        reviewPanel.Children.Add(progressBar); reviewPanel.Children.Add(resultSummary);
        reviewPanel.Children.Add(confirmPanel);
        confirmPanel.Children.Add(confirmSummary); confirmPanel.Children.Add(confirmButton); confirmPanel.Children.Add(refuseButton);
        var flow = MaintenanceCleanupFlow.CreateProduction();
        var countdown = new DispatcherTimer { Interval = TimeSpan.FromMilliseconds(250) };
        CancellationTokenSource? active = null;
        bool userCancelled = false, checkingPhysical = false, pendingClose = false, runningFlow = false;
        TemporaryReviewRow[] reviewRows = [];
        TemporaryReviewRow[] SelectedRows() => reviewList.SelectedItems.Cast<ListBoxItem>().Select(i => (int)i.Tag)
            .Where(i => i >= 0 && i < reviewRows.Length).Select(i => reviewRows[i]).ToArray();
        System.Windows.Automation.AutomationProperties.SetName(reviewList, "Candidatos observados, seleção apenas informativa");
        int totalCandidates = 0;
        void ClearReview()
        {
            reviewRows = []; totalCandidates = 0; reviewButton.IsEnabled = false;
            reviewPanel.Visibility = Visibility.Collapsed; reviewList.Items.Clear(); selectedSummary.Text = ""; physicalSummary.Text = ""; physicalButton.IsEnabled = false;
            countdown.Stop(); flow.SetSelection([]); confirmPanel.Visibility = Visibility.Collapsed; flowSummary.Text = ""; prepareButton.IsEnabled = false;
        }
        reviewList.SelectionChanged += (_, _) =>
        {
            var indices = reviewList.SelectedItems.Cast<ListBoxItem>().Select(i => (int)i.Tag).Where(i => i >= 0 && i < reviewRows.Length).ToArray();
            selectedSummary.Text = $"Selecionados para revisão: {indices.Length} · " + Bytes(indices.Sum(i => reviewRows[i].LogicalBytes)) + ". Nenhuma autorização de limpeza.";
            physicalSummary.Text = ""; physicalButton.IsEnabled = active is null && MaintenancePhysicalSelection.Eligible(SelectedRows());
            // Selection change invalidates any preparation/confirmation.
            countdown.Stop(); confirmPanel.Visibility = Visibility.Collapsed; flowSummary.Text = "";
            flow.SetSelection(SelectedRows().Select(r => new CleanupSelectionItem(r.Name, r.LogicalBytes, r.Scope)).ToArray());
            prepareButton.IsEnabled = active is null && MaintenancePhysicalSelection.Eligible(SelectedRows());
            if (indices.Length > 0 && !MaintenancePhysicalSelection.Eligible(SelectedRows()))
                flowSummary.Text = "Seleção fora dos limites de preparação: somente até 32 arquivos do primeiro nível do usuário atual, até 64 MiB no total, com identidade física conferível.";
        };
        reviewButton.Click += (_, _) =>
        {
            if (reviewRows.Length == 0 || reviewPanel.Visibility == Visibility.Visible) return;
            reviewSummary.Text = $"Mostrando {reviewRows.Length} de {totalCandidates} candidato(s) observado(s). Nomes locais sem caminhos completos; metadados não provam segurança para exclusão. A conferência física está limitada a 32 arquivos do primeiro nível do usuário atual, até 64 MiB.";
            for (int i = 0; i < reviewRows.Length; i++)
            {
                var row = reviewRows[i];
                reviewList.Items.Add(new ListBoxItem { Tag = i, Content = new TextBlock { TextWrapping = TextWrapping.Wrap,
                    Text = $"{i+1}. {(row.Scope == TemporaryScope.Windows ? "Windows" : "Usuário atual")} · nível {row.Depth} · {row.Name} · {Bytes(row.LogicalBytes)} · {(row.Physical is null ? "somente estimativa" : "conferência física disponível")}" } });
            }
            reviewPanel.Visibility = Visibility.Visible; reviewButton.IsEnabled = false;
            selectedSummary.Text = "Selecionados para revisão: 0 · 0 bytes. Nenhuma autorização de limpeza.";
        };
        const string initial = "Nenhuma análise executada. Selecione as categorias e clique em Analisar temporários.";
        output.Text = initial;
        void ShowConfirmation()
        {
            var items = flow.Selection;
            confirmSummary.Text = $"Confirmar exatamente estes {items.Count} item(ns) do usuário atual, total " + Bytes(flow.SelectionBytes) +
                " (limites: até 32 itens, até 64 MiB, somente usuário atual):\n" +
                string.Join("\n", items.Select(i => "· " + i.Name + " · " + Bytes(i.Bytes))) +
                "\nA confirmação vale por no máximo 2 minutos e uma única vez. Cancelar, fechar ou deixar expirar significa não executar.";
            confirmPanel.Visibility = Visibility.Visible;
            countdown.Start();
        }
        countdown.Tick += (_, _) =>
        {
            if (flow.ExpireIfNeeded())
            {
                countdown.Stop(); confirmPanel.Visibility = Visibility.Collapsed;
                flowSummary.Text = "Confirmação expirada. Nada foi executado; prepare novamente para uma nova confirmação.";
                prepareButton.IsEnabled = active is null && MaintenancePhysicalSelection.Eligible(SelectedRows());
                return;
            }
            if (flow.State == CleanupFlowState.AwaitingConfirmation)
                flowSummary.Text = $"Aguardando confirmação · restam {Math.Ceiling(flow.ConfirmationRemaining.TotalSeconds):0} segundo(s).";
        };
        prepareButton.Click += async (_, _) =>
        {
            if (active is not null || lifetime.IsCancellationRequested) return;
            if (!MaintenancePhysicalSelection.Eligible(SelectedRows())) return;
            flow.SetSelection(SelectedRows().Select(r => new CleanupSelectionItem(r.Name, r.LogicalBytes, r.Scope)).ToArray());
            prepareButton.IsEnabled = false; flowSummary.Text = "Preparando…"; resultSummary.Text = "";
            var state = await Task.Run(() => flow.Prepare(lifetime), lifetime);
            if (state == CleanupFlowState.Prepared && flow.RequestConfirmation()) { flowSummary.Text = ""; ShowConfirmation(); }
            else if (state == CleanupFlowState.Unavailable)
                flowSummary.Text = "Execução de limpeza indisponível nesta versão: autoridade de produção não provisionada. Nenhum arquivo foi excluído.";
            else flowSummary.Text = "Preparação recusada. Nenhum arquivo foi excluído.";
            prepareButton.IsEnabled = active is null && MaintenancePhysicalSelection.Eligible(SelectedRows());
        };
        refuseButton.Click += (_, _) =>
        {
            countdown.Stop(); flow.Refuse(); confirmPanel.Visibility = Visibility.Collapsed;
            flowSummary.Text = "Cancelado. Nada foi executado; uma nova tentativa exige preparar e confirmar novamente.";
            prepareButton.IsEnabled = active is null && MaintenancePhysicalSelection.Eligible(SelectedRows());
        };
        confirmButton.Click += async (_, _) =>
        {
            if (active is not null || !flow.Confirm()) { flowSummary.Text = "Confirmação expirada ou inválida. Nada foi executado."; confirmPanel.Visibility = Visibility.Collapsed; countdown.Stop(); return; }
            countdown.Stop(); confirmPanel.Visibility = Visibility.Collapsed;
            using var source = CancellationTokenSource.CreateLinkedTokenSource(lifetime);
            active = source; userCancelled = false;
            user.IsEnabled = windows.IsEnabled = expanded.IsEnabled = analyze.IsEnabled = close.IsEnabled = reviewList.IsEnabled = physicalButton.IsEnabled = prepareButton.IsEnabled = false;
            cancel.IsEnabled = true; runningFlow = true; progressBar.Value = 0; progressBar.Visibility = Visibility.Visible;
            resultSummary.Text = ""; flowSummary.Text = "Reobservando itens confirmados…";
            try
            {
                var result = await Task.Run(() => flow.RunConfirmed(p =>
                    Dispatcher.InvokeAsync(() =>
                    {
                        progressBar.Value = p.Fraction;
                        flowSummary.Text = $"Reobservando itens confirmados: {p.Completed} de {p.Total} · " + Bytes(p.ObservedBytes) + " observados/confirmados.";
                    }), source.Token), source.Token);
                progressBar.Value = result.Summary.Total == 0 ? 0 :
                    (double)result.Summary.ObservedCount / result.Summary.Total;
                flowSummary.Text = result.Summary.Headline;
                resultSummary.Text = string.Join("\n", result.Summary.Lines(flow.Selection, b => Bytes(b)));
            }
            catch (OperationCanceledException) { flowSummary.Text = "Cancelado. Nenhum arquivo foi excluído."; }
            catch (Exception) { flowSummary.Text = "Indisponível. Nenhum arquivo foi excluído."; }
            finally { active = null; runningFlow = false; user.IsEnabled = windows.IsEnabled = expanded.IsEnabled = close.IsEnabled = reviewList.IsEnabled = true; analyze.IsEnabled = user.IsChecked == true || windows.IsChecked == true; cancel.IsEnabled = false; physicalButton.IsEnabled = MaintenancePhysicalSelection.Eligible(SelectedRows()); prepareButton.IsEnabled = MaintenancePhysicalSelection.Eligible(SelectedRows());
                // Closing during the run only cancelled and waited; now
                // that the task ended deterministically, close for real.
                if (pendingClose) { pendingClose = false; Close(); } }
        };
        physicalButton.Click += async (_, _) =>
        {
            if (active is not null || lifetime.IsCancellationRequested) return;
            var selection = SelectedRows();
            if (!MaintenancePhysicalSelection.Eligible(selection)) return;
            using var source = CancellationTokenSource.CreateLinkedTokenSource(lifetime);
            active = source; userCancelled = false; checkingPhysical = true; source.CancelAfter(TimeSpan.FromSeconds(15));
            user.IsEnabled = windows.IsEnabled = expanded.IsEnabled = analyze.IsEnabled = close.IsEnabled = reviewList.IsEnabled = physicalButton.IsEnabled = false;
            cancel.IsEnabled = true; physicalSummary.Text = "Conferindo metadados físicos…";
            try
            {
                bool verified = await Task.Run(() => MaintenancePhysicalSelection.Check(selection, source.Token), source.Token);
                source.Token.ThrowIfCancellationRequested();
                physicalSummary.Text = verified ? "Identidade física conferida na amostra. Nenhuma autorização de limpeza." : "Identidade alterada ou indisponível. Faça nova análise.";
            }
            catch (OperationCanceledException) { physicalSummary.Text = "Conferência cancelada ou prazo atingido. Nenhum resultado publicado."; }
            catch (Exception) { physicalSummary.Text = "Conferência indisponível."; }
            finally { active = null; checkingPhysical = false; user.IsEnabled = windows.IsEnabled = expanded.IsEnabled = close.IsEnabled = reviewList.IsEnabled = true; analyze.IsEnabled = user.IsChecked == true || windows.IsChecked == true; cancel.IsEnabled = false; physicalButton.IsEnabled = MaintenancePhysicalSelection.Eligible(SelectedRows()); }
        };
        void SelectionChanged(object sender, RoutedEventArgs args)
        {
            ClearReview(); output.Text = initial; analyze.IsEnabled = active is null && (user.IsChecked == true || windows.IsChecked == true);
        }
        user.Checked += SelectionChanged; user.Unchecked += SelectionChanged;
        windows.Checked += SelectionChanged; windows.Unchecked += SelectionChanged;
        expanded.Checked += SelectionChanged; expanded.Unchecked += SelectionChanged;
        cancel.Click += (_, _) => { userCancelled = true; cancel.IsEnabled = false; active?.Cancel(); if (checkingPhysical) physicalSummary.Text = "Cancelamento solicitado; aguardando a consulta terminar."; else output.Text = "Cancelamento solicitado; aguardando a consulta terminar."; };
        analyze.Click += async (_, _) =>
        {
            if (active is not null || lifetime.IsCancellationRequested) return;
            var selected = new List<TemporaryScope>();
            if (user.IsChecked == true) selected.Add(TemporaryScope.CurrentUser);
            if (windows.IsChecked == true) selected.Add(TemporaryScope.Windows);
            if (selected.Count == 0) return;
            bool includeSubfolders = expanded.IsChecked == true;
            using var source = CancellationTokenSource.CreateLinkedTokenSource(lifetime);
            ClearReview(); active = source; userCancelled = false; source.CancelAfter(TimeSpan.FromSeconds(15));
            user.IsEnabled = windows.IsEnabled = expanded.IsEnabled = analyze.IsEnabled = close.IsEnabled = false;
            cancel.IsEnabled = true; output.Text = "Analisando metadados locais…";
            try
            {
                var rows = new List<TemporaryReviewRow>();
                var result = await Task.Run(() => MaintenanceRead.Collect(selected.ToArray(), source.Token, includeSubfolders, rows, capturePhysical: true), source.Token);
                source.Token.ThrowIfCancellationRequested();
                output.Text = (includeSubfolders ? "Escopo ampliado (até dois níveis de subpastas)" : "Escopo inicial (primeiro nível)") + "\nCobertura: " + State(result.Coverage) + "\nTamanho lógico observado: " + Bytes(result.LogicalBytes) + "\n" +
                    string.Join("\n", result.Categories.Select(c => (c.Scope == TemporaryScope.Windows ? "Windows" : "Usuário atual") + ": " + State(c.Coverage) +
                        " · " + Bytes(c.LogicalBytes) + (c.LogicalBytes.HasValue ? $" · {c.Candidates} candidato(s), {c.Excluded} excluído(s)" : ""))) +
                    "\nNenhum arquivo foi excluído. Resultado temporário, sem autorização de limpeza.";
                reviewRows = rows.ToArray(); totalCandidates = result.Categories.Sum(c => c.Candidates);
                reviewButton.IsEnabled = reviewRows.Length > 0;
            }
            catch (OperationCanceledException) { output.Text = userCancelled || lifetime.IsCancellationRequested ? "Análise cancelada. Nenhum resultado publicado." : "Prazo cooperativo atingido. Nenhum resultado publicado."; }
            catch (Exception) { output.Text = "Análise indisponível. Nenhum resultado publicado."; }
            finally { active = null; user.IsEnabled = windows.IsEnabled = expanded.IsEnabled = close.IsEnabled = true; analyze.IsEnabled = user.IsChecked == true || windows.IsChecked == true; cancel.IsEnabled = false; }
        };
        Deactivated += (_, _) =>
        {
            // Focus loss while awaiting confirmation refuses it outright,
            // instead of relying only on the countdown timeout.
            if (flow.State == CleanupFlowState.AwaitingConfirmation && !runningFlow)
            {
                countdown.Stop(); flow.Refuse(); confirmPanel.Visibility = Visibility.Collapsed;
                flowSummary.Text = "Confirmação cancelada por perda de foco. Nada foi executado; prepare e confirme novamente.";
                prepareButton.IsEnabled = active is null && MaintenancePhysicalSelection.Eligible(SelectedRows());
            }
        };
        Closing += (_, e) =>
        {
            if (active is not null) { e.Cancel = true; pendingClose = runningFlow; userCancelled = true; cancel.IsEnabled = false; active.Cancel(); if (checkingPhysical) physicalSummary.Text = "Cancelamento solicitado; feche após a consulta terminar."; else if (runningFlow) flowSummary.Text = "Cancelamento solicitado; a janela fecha quando a tarefa terminar."; else output.Text = "Cancelamento solicitado; feche após a consulta terminar."; }
            else { countdown.Stop(); flow.Refuse(); flow.Dispose(); }
        };
        close.Click += (_, _) => Close();
        Label("Otimização · orientações de desempenho", true);
        Label(report is null ? "Sem coleta concluída disponível. As métricas permanecem desconhecidas." :
            "Base: último diagnóstico consolidado em " + report.ConsolidadoUtc.ToLocalTime().ToString("g", CultureInfo.GetCultureInfo("pt-BR")) + ". Amostra anterior, não medição contínua. Energia e política não consultadas nesta janela.");
        foreach (var advice in MaintenanceRead.Advice(report)) Label(advice.Id + " · " + State(advice.State) + "\n" + advice.Message);
        Label("Sem alteração de plano de energia, inicialização, memória ou registro. Sem promessa de aceleração.");
        // DESK-15C: selective startup UI (read-only inventory, empty
        // initial selection, production Unavailable, honest counts).
        var startupButton = new Button { Content = "Inicialização seletiva (somente leitura)", Padding = new Thickness(10,6,10,6), Margin = new Thickness(0,3,0,3) };
        startupButton.Click += (_, _) => new StartupWindow(this, lifetime, dark).ShowDialog();
        panel.Children.Add(startupButton);
        // DESK-16C: selective repairs UI from the quick-solutions central
        // (closed catalog, empty initial selection, production Unavailable).
        var repairsButton = new Button { Content = "Soluções rápidas · reparos seletivos (somente leitura)", Padding = new Thickness(10,6,10,6), Margin = new Thickness(0,3,0,3) };
        repairsButton.Click += (_, _) => new RepairWindow(this, lifetime, dark).ShowDialog();
        panel.Children.Add(repairsButton);
        // DESK-17C: honest read-only security inspection UI (explicit
        // gesture, per-source progress, volatile result, no threat action).
        Label("Segurança · vistoria somente leitura", true);
        Label("Postura e histórico do Defender ou antivírus principal, com alertas e orientação para a Segurança do Windows. Complementar ao antivírus, nunca substituto; nenhuma ação sobre ameaça.");
        var inspectionButton = new Button { Content = "Vistoria de segurança (somente leitura)", Padding = new Thickness(10,6,10,6), Margin = new Thickness(0,3,0,3) };
        inspectionButton.Click += (_, _) => new SecurityInspectionWindow(this, lifetime, dark).ShowDialog();
        panel.Children.Add(inspectionButton);
        panel.Children.Add(close);
        Content = new ScrollViewer { Content = panel, VerticalScrollBarVisibility = ScrollBarVisibility.Auto };
        System.Windows.Automation.AutomationProperties.SetName(output, "Resultado da análise de temporários");
        if (dark && !SystemParameters.HighContrast)
        {
            Background = new SolidColorBrush(Color.FromRgb(16,28,41)); Foreground = new SolidColorBrush(Color.FromRgb(235,245,255));
            output.Background = new SolidColorBrush(Color.FromRgb(29,47,65)); output.Foreground = Foreground;
            user.Foreground = windows.Foreground = expanded.Foreground = Foreground;
            reviewList.Background = output.Background; reviewList.Foreground = Foreground;
            if (owner.TryFindResource("ToolbarButtonStyle") is Style style) foreach (var button in new[] { analyze, cancel, close, reviewButton, physicalButton, prepareButton, confirmButton, refuseButton, startupButton, repairsButton, inspectionButton }) button.Style = style;
        }
    }
}
