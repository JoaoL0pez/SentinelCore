using System.Windows;
using System.Windows.Controls;
using System.Windows.Media;
using System.Globalization;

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
        Label("Limpeza inteligente · temporários antigos reversíveis", true);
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
        // DESK-24: real cleanup, narrow and reversible. Only physically
        // rechecked current-user Temp .tmp/.temp >=7 days, moved to
        // quarantine (never deleted), with undo. Everything else stays out.
        var cleanButton = new Button { Content = "Mover selecionados para quarentena (reversível)", IsEnabled = false, Padding = new Thickness(10,6,10,6), Margin = new Thickness(0,3,0,3) };
        var undoButton = new Button { Content = "Desfazer última limpeza", IsEnabled = false, Padding = new Thickness(10,6,10,6), Margin = new Thickness(0,3,0,3) };
        var cleanSummary = new TextBlock { TextWrapping = TextWrapping.Wrap, Margin = new Thickness(0,4,0,8) };
        reviewPanel.Children.Add(cleanButton); reviewPanel.Children.Add(undoButton); reviewPanel.Children.Add(cleanSummary);
        string? lastQuarantine = null;
        CancellationTokenSource? active = null;
        bool userCancelled = false, checkingPhysical = false, pendingClose = false;
        TemporaryReviewRow[] reviewRows = [];
        TemporaryReviewRow[] SelectedRows() => reviewList.SelectedItems.Cast<ListBoxItem>().Select(i => (int)i.Tag)
            .Where(i => i >= 0 && i < reviewRows.Length).Select(i => reviewRows[i]).ToArray();
        System.Windows.Automation.AutomationProperties.SetName(reviewList, "Candidatos observados, seleção apenas informativa");
        int totalCandidates = 0;
        void ClearReview()
        {
            reviewRows = []; totalCandidates = 0; reviewButton.IsEnabled = false;
            reviewPanel.Visibility = Visibility.Collapsed; reviewList.Items.Clear(); selectedSummary.Text = ""; physicalSummary.Text = ""; physicalButton.IsEnabled = false;
        }
        reviewList.SelectionChanged += (_, _) =>
        {
            var indices = reviewList.SelectedItems.Cast<ListBoxItem>().Select(i => (int)i.Tag).Where(i => i >= 0 && i < reviewRows.Length).ToArray();
            selectedSummary.Text = $"Selecionados para revisão: {indices.Length} · " + Bytes(indices.Sum(i => reviewRows[i].LogicalBytes)) + ". Nenhuma autorização de limpeza.";
            physicalSummary.Text = ""; physicalButton.IsEnabled = active is null && MaintenancePhysicalSelection.Eligible(SelectedRows()); cleanButton.IsEnabled = physicalButton.IsEnabled;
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
            finally { active = null; checkingPhysical = false; user.IsEnabled = windows.IsEnabled = expanded.IsEnabled = close.IsEnabled = reviewList.IsEnabled = true; analyze.IsEnabled = user.IsChecked == true || windows.IsChecked == true; cancel.IsEnabled = false; physicalButton.IsEnabled = MaintenancePhysicalSelection.Eligible(SelectedRows()); if (pendingClose) { pendingClose = false; Close(); } }
        };
        cleanButton.Click += async (_, _) =>
        {
            var selection = SelectedRows();
            if (active is not null || !MaintenancePhysicalSelection.Eligible(selection)) return;
            var confirm = SentinelDialog.Show(this,
                $"Mover {selection.Length} arquivo(s) temporário(s) antigo(s) ({Bytes(selection.Sum(r => r.LogicalBytes))}) para a quarentena do SentinelCore?\n\nNada é excluído de forma permanente: você poderá desfazer. Somente temporários do usuário atual com pelo menos 7 dias.",
                "Confirmar limpeza reversível", MessageBoxButton.OKCancel, MessageBoxImage.Question);
            if (confirm != MessageBoxResult.OK) return;
            using var source = CancellationTokenSource.CreateLinkedTokenSource(lifetime);
            active = source; source.CancelAfter(TimeSpan.FromSeconds(60));
            cleanButton.IsEnabled = physicalButton.IsEnabled = reviewList.IsEnabled = false;
            cleanSummary.Text = "Movendo para quarentena…";
            try
            {
                var result = await Task.Run(() => SafeCleanup.ExecuteProduction(selection, source.Token), source.Token);
                lastQuarantine = result.QuarantineId;
                undoButton.IsEnabled = result.Moved.Length > 0 && lastQuarantine is not null;
                cleanSummary.Text = result.Accepted
                    ? $"Limpeza {result.State}: {result.Moved.Length} movido(s) ({Bytes(result.MovedBytes)}), {result.Skipped.Length} ignorado(s). Nada foi excluído; use Desfazer para restaurar."
                    : "Limpeza indisponível ou recusada. Nenhum arquivo foi movido.";
                if (result.Moved.Length > 0) ClearReview();
            }
            catch (OperationCanceledException) { cleanSummary.Text = "Limpeza cancelada ou prazo atingido."; }
            catch (Exception) { cleanSummary.Text = "Limpeza indisponível."; }
            finally { active = null; reviewList.IsEnabled = true; cleanButton.IsEnabled = MaintenancePhysicalSelection.Eligible(SelectedRows()); physicalButton.IsEnabled = cleanButton.IsEnabled; }
        };
        undoButton.Click += async (_, _) =>
        {
            if (active is not null || lastQuarantine is null) return;
            using var source = CancellationTokenSource.CreateLinkedTokenSource(lifetime);
            active = source; source.CancelAfter(TimeSpan.FromSeconds(60));
            undoButton.IsEnabled = false; cleanSummary.Text = "Restaurando arquivos…";
            try
            {
                var session = lastQuarantine;
                var result = await Task.Run(() => SafeCleanup.UndoProduction(session, source.Token), source.Token);
                cleanSummary.Text = result.Accepted
                    ? $"Desfazer {result.State}: {result.Restored.Length} restaurado(s), {result.Skipped.Length} ignorado(s)."
                    : "Desfazer indisponível.";
                if (result.Accepted && result.Skipped.Length == 0) lastQuarantine = null;
                undoButton.IsEnabled = lastQuarantine is not null;
            }
            catch (OperationCanceledException) { cleanSummary.Text = "Desfazer cancelado ou prazo atingido."; undoButton.IsEnabled = true; }
            catch (Exception) { cleanSummary.Text = "Desfazer indisponível."; undoButton.IsEnabled = true; }
            finally { active = null; }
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
            finally { active = null; user.IsEnabled = windows.IsEnabled = expanded.IsEnabled = close.IsEnabled = true; analyze.IsEnabled = user.IsChecked == true || windows.IsChecked == true; cancel.IsEnabled = false; if (pendingClose) { pendingClose = false; Close(); } }
        };
        Closing += (_, e) =>
        {
            if (active is not null) { e.Cancel = true; pendingClose = true; userCancelled = true; cancel.IsEnabled = false; active.Cancel(); if (checkingPhysical) physicalSummary.Text = "Cancelamento solicitado; feche após a consulta terminar."; else output.Text = "Cancelamento solicitado; feche após a consulta terminar."; }
        };
        close.Click += (_, _) => Close();

        // DESK-27: expanded cache cleanup, closed categories, quarantine.
        Label("Limpeza ampliada · caches do usuário reversíveis", true);
        Label("Categorias fechadas do usuário atual: relatórios de falha antigos (30 dias), cache de internet, cache de shaders DirectX e cache de miniaturas/ícones (7 dias), somente primeiro nível. Nada é excluído: arquivos selecionados vão para a quarentena com desfazer. Documentos, perfis de navegador e executáveis ficam fora.");
        var cacheScanButton = new Button { Content = "Analisar caches do usuário", Padding = new Thickness(10,6,10,6), Margin = new Thickness(0,3,0,3) };
        var cacheList = new ListBox { SelectionMode = SelectionMode.Multiple, MaxHeight = 180, MinHeight = 60, Visibility = Visibility.Collapsed };
        var cacheSummary = new TextBlock { TextWrapping = TextWrapping.Wrap, Margin = new Thickness(0,4,0,8) };
        var cacheCleanButton = new Button { Content = "Mover caches selecionados para quarentena (reversível)", IsEnabled = false, Padding = new Thickness(10,6,10,6), Margin = new Thickness(0,3,0,3) };
        var cacheUndoButton = new Button { Content = "Desfazer última limpeza de caches", IsEnabled = false, Padding = new Thickness(10,6,10,6), Margin = new Thickness(0,3,0,3) };
        panel.Children.Add(cacheScanButton); panel.Children.Add(cacheList);
        panel.Children.Add(cacheSummary); panel.Children.Add(cacheCleanButton); panel.Children.Add(cacheUndoButton);
        CacheCandidate[] cacheCandidates = [];
        string? lastCacheQuarantine = null;
        CacheCandidate[] SelectedCache() => cacheList.SelectedItems.Cast<ListBoxItem>().Select(i => (int)i.Tag)
            .Where(i => i >= 0 && i < cacheCandidates.Length).Select(i => cacheCandidates[i]).ToArray();
        cacheList.SelectionChanged += (_, _) =>
        {
            var sel = SelectedCache();
            cacheCleanButton.IsEnabled = active is null && sel.Length is >= 1 and <= CacheCleanup.MaxFiles &&
                sel.Sum(s => s.Bytes) <= CacheCleanup.MaxBytes;
            cacheSummary.Text = $"Selecionados: {sel.Length} · {Bytes(sel.Sum(s => s.Bytes))}. Limite por sessão: {CacheCleanup.MaxFiles} arquivos, até 64 MiB.";
        };
        cacheScanButton.Click += async (_, _) =>
        {
            if (active is not null || lifetime.IsCancellationRequested) return;
            using var source = CancellationTokenSource.CreateLinkedTokenSource(lifetime);
            active = source; source.CancelAfter(TimeSpan.FromSeconds(30));
            cacheScanButton.IsEnabled = false; cacheSummary.Text = "Analisando caches locais…";
            try
            {
                var result = await Task.Run(() => CacheCleanup.ScanProduction(source.Token), source.Token);
                cacheCandidates = result.Candidates;
                cacheList.Items.Clear();
                for (int i = 0; i < cacheCandidates.Length; i++)
                {
                    var c = cacheCandidates[i];
                    var label = CacheCleanup.Category(c.CategoryId)?.Label ?? c.CategoryId;
                    cacheList.Items.Add(new ListBoxItem { Tag = i, Content = new TextBlock { TextWrapping = TextWrapping.Wrap,
                        Text = $"{i+1}. {label} · {c.Name} · {Bytes(c.Bytes)}" } });
                }
                cacheList.Visibility = cacheCandidates.Length > 0 ? Visibility.Visible : Visibility.Collapsed;
                cacheSummary.Text = result.Accepted
                    ? $"{cacheCandidates.Length} candidato(s) antigo(s) observado(s), {Bytes(cacheCandidates.Sum(c => c.Bytes))} no total." +
                      (result.UnavailableCategories.Length > 0 ? $" Categorias indisponíveis: {result.UnavailableCategories.Length}." : "") +
                      " Selecione para mover à quarentena; nada é excluído."
                    : "Análise de caches indisponível.";
            }
            catch (OperationCanceledException) { cacheSummary.Text = "Análise de caches cancelada ou prazo atingido."; }
            catch (Exception) { cacheSummary.Text = "Análise de caches indisponível."; }
            finally { active = null; cacheScanButton.IsEnabled = true; }
        };
        cacheCleanButton.Click += async (_, _) =>
        {
            var selection = SelectedCache();
            if (active is not null || selection.Length == 0) return;
            var confirm = SentinelDialog.Show(this,
                $"Mover {selection.Length} arquivo(s) de cache antigo(s) ({Bytes(selection.Sum(s => s.Bytes))}) para a quarentena do SentinelCore?\n\nNada é excluído de forma permanente: você poderá desfazer.",
                "Confirmar limpeza de caches reversível", MessageBoxButton.OKCancel, MessageBoxImage.Question);
            if (confirm != MessageBoxResult.OK) return;
            using var source = CancellationTokenSource.CreateLinkedTokenSource(lifetime);
            active = source; source.CancelAfter(TimeSpan.FromSeconds(60));
            cacheCleanButton.IsEnabled = cacheList.IsEnabled = false;
            cacheSummary.Text = "Movendo caches para quarentena…";
            try
            {
                var result = await Task.Run(() => CacheCleanup.ExecuteProduction(selection, source.Token), source.Token);
                lastCacheQuarantine = result.QuarantineId;
                cacheUndoButton.IsEnabled = result.Moved.Length > 0 && lastCacheQuarantine is not null;
                cacheSummary.Text = result.Accepted
                    ? $"Limpeza de caches {result.State}: {result.Moved.Length} movido(s) ({Bytes(result.MovedBytes)}), {result.Skipped.Length} ignorado(s). Nada foi excluído; use Desfazer para restaurar."
                    : "Limpeza de caches indisponível ou recusada. Nenhum arquivo foi movido.";
                if (result.Moved.Length > 0) { cacheCandidates = []; cacheList.Items.Clear(); cacheList.Visibility = Visibility.Collapsed; }
            }
            catch (OperationCanceledException) { cacheSummary.Text = "Limpeza de caches cancelada ou prazo atingido."; }
            catch (Exception) { cacheSummary.Text = "Limpeza de caches indisponível."; }
            finally { active = null; cacheList.IsEnabled = true; }
        };
        cacheUndoButton.Click += async (_, _) =>
        {
            if (active is not null || lastCacheQuarantine is null) return;
            using var source = CancellationTokenSource.CreateLinkedTokenSource(lifetime);
            active = source; source.CancelAfter(TimeSpan.FromSeconds(60));
            cacheUndoButton.IsEnabled = false; cacheSummary.Text = "Restaurando caches…";
            try
            {
                var session = lastCacheQuarantine;
                var result = await Task.Run(() => CacheCleanup.UndoProduction(session, source.Token), source.Token);
                cacheSummary.Text = result.Accepted
                    ? $"Desfazer {result.State}: {result.Restored.Length} restaurado(s), {result.Skipped.Length} ignorado(s)."
                    : "Desfazer indisponível.";
                if (result.Accepted && result.Skipped.Length == 0) lastCacheQuarantine = null;
                cacheUndoButton.IsEnabled = lastCacheQuarantine is not null;
            }
            catch (OperationCanceledException) { cacheSummary.Text = "Desfazer cancelado ou prazo atingido."; cacheUndoButton.IsEnabled = true; }
            catch (Exception) { cacheSummary.Text = "Desfazer indisponível."; cacheUndoButton.IsEnabled = true; }
            finally { active = null; }
        };

        Label("Otimização · orientações de desempenho", true);
        Label(report is null ? "Sem coleta concluída disponível. As métricas permanecem desconhecidas." :
            "Base: último diagnóstico consolidado em " + report.ConsolidadoUtc.ToLocalTime().ToString("g", CultureInfo.GetCultureInfo("pt-BR")) + ". Amostra anterior, não medição contínua. Energia e política não consultadas nesta janela.");
        foreach (var advice in MaintenanceRead.Advice(report)) Label(advice.Id + " · " + State(advice.State) + "\n" + advice.Message);
        Label("Sem alteração de plano de energia, inicialização, memória ou registro. Sem promessa de aceleração.");
        // REL-01: selective startup/repair execution flows are outside
        // the normal beta flow until their own real-execution gates.
        // DESK-17C: honest read-only security inspection UI (explicit
        // gesture, per-source progress, volatile result, no threat action).
        Label("Segurança · vistoria somente leitura", true);
        Label("Postura e histórico do Defender ou antivírus principal, com alertas e orientação para a Segurança do Windows. Complementar ao antivírus, nunca substituto; nenhuma ação sobre ameaça.");
        var inspectionButton = new Button { Content = "Vistoria de segurança (somente leitura)", Padding = new Thickness(10,6,10,6), Margin = new Thickness(0,3,0,3) };
        inspectionButton.Click += (_, _) => new SecurityInspectionWindow(this, lifetime, dark).ShowDialog();
        panel.Children.Add(inspectionButton);
        var advancedButton = new Button { Content = "Central avançada completa…", Padding = new Thickness(10, 6, 10, 6), Margin = new Thickness(0, 3, 0, 3) };
        advancedButton.Click += (_, _) => new AdvancedMaintenanceWindow(this, lifetime, dark, "limpeza").ShowDialog();
        panel.Children.Add(advancedButton);
        panel.Children.Add(close);
        Content = new ScrollViewer { Content = panel, VerticalScrollBarVisibility = ScrollBarVisibility.Auto };
        SentinelTheme.Apply(this, dark);
        System.Windows.Automation.AutomationProperties.SetName(output, "Resultado da análise de temporários");
        if (dark && !SystemParameters.HighContrast)
        {
            Background = new SolidColorBrush(Color.FromRgb(16,28,41)); Foreground = new SolidColorBrush(Color.FromRgb(235,245,255));
            output.Background = new SolidColorBrush(Color.FromRgb(29,47,65)); output.Foreground = Foreground;
            user.Foreground = windows.Foreground = expanded.Foreground = Foreground;
            reviewList.Background = output.Background; reviewList.Foreground = Foreground;
            cacheList.Background = output.Background; cacheList.Foreground = Foreground;
            if (owner.TryFindResource("ToolbarButtonStyle") is Style style) foreach (var button in new[] { analyze, cancel, close, reviewButton, physicalButton, cleanButton, undoButton, inspectionButton, cacheScanButton, cacheCleanButton, cacheUndoButton }) button.Style = style;
        }
    }
}
