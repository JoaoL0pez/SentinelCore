using System.Windows;
using System.Windows.Controls;
using System.Windows.Media;
using System.Windows.Threading;

namespace SentinelCore.Desktop;

// DESK-16C: UI seletiva honesta de reparos da Central de Solucoes
// Rapidas. DESK-21C: coletor somente leitura fixture-first existe, mas
// producao e Unavailable sem fonte real ligada: o plano 16A nasce sem
// observacoes e todos os itens do catalogo fechado
// aparecem inelegiveis com motivo explicito (nao-observado), selecao
// inicialmente vazia e nenhuma recomendacao automatica. Preparar/
// confirmar passa pelo RepairFlow; producao e Unavailable sem fallback
// (execucao real de reparo continua gate pos-16D), sem painel de
// confirmacao sobre sessao inexistente e sem promessa de correcao:
// reiniciar pode restabelecer, nao comprova causa. Cartoes fora do
// catalogo (Defender, DNS, Windows Update, horario) permanecem
// indisponiveis com motivo e gate proprio. Desfazer proprio so existe
// apos execucao aplicada de servico (fixture); Explorer nao tem
// Desfazer exato e em producao o Desfazer permanece desabilitado.
internal sealed class RepairWindow : Window
{
    private static string Reason(string motivo) => motivo switch
    {
        "elegivel" => "elegível",
        "nao-observado" => "estado não observado na coleta",
        "duplicado" => "duplicado",
        "estado-desconhecido" => "estado desconhecido",
        "estado-transitorio" => "estado transitório",
        "estado-inesperado" => "estado inesperado",
        "escopo-divergente" => "escopo divergente",
        "fonte-nao-consultada" => "fonte não consultada",
        "snapshot-expirado" => "coleta expirada; recolher",
        "tipo-inicializacao-desabilitado" => "serviço desabilitado (fora do escopo)",
        "tipo-inicializacao-desconhecido" => "tipo de inicialização desconhecido",
        "tipo-inicializacao-incompativel" => "tipo de inicialização incompatível",
        "tipo-inicializacao-inesperado" => "tipo de inicialização inesperado",
        _ => "indisponível"
    };

    internal RepairWindow(Window owner, CancellationToken lifetime, bool dark)
    {
        Owner = owner; Title = "SentinelCore · Soluções rápidas · Reparos seletivos"; Width = 740; Height = 720;
        MinWidth = 460; MinHeight = 400; ShowInTaskbar = false; WindowStartupLocation = WindowStartupLocation.CenterOwner;
        var panel = new StackPanel { Margin = new Thickness(20) };
        void Label(string text, bool heading = false) => panel.Children.Add(new TextBlock
        { Text = text, TextWrapping = TextWrapping.Wrap, FontWeight = heading ? FontWeights.SemiBold : FontWeights.Normal, Margin = new Thickness(0, 4, 0, 8) });
        Label("Reparos seletivos · confirmação obrigatória", true);
        Label("Catálogo fechado: spooler de impressão, serviço de áudio e Explorer do usuário atual. Nada vem pré-marcado e nenhum reparo é recomendado. Reiniciar pode restabelecer; não comprova causa nem garante correção. Serviços podem pedir confirmação do Windows (UAC); Explorer fecha as janelas do shell.");
        Label("Central de Soluções Rápidas", true);
        foreach (var card in RepairFlow.Cards)
            Label($"· {card.Titulo} — {card.Motivo}");
        var collect = new Button { Content = "Coletar elegibilidade de reparos", Padding = new Thickness(10, 6, 10, 6), Margin = new Thickness(0, 3, 0, 3) };
        var cancel = new Button { Content = "Cancelar consulta", IsEnabled = false, Padding = new Thickness(10, 6, 10, 6), Margin = new Thickness(0, 3, 0, 3) };
        var close = new Button { Content = "Fechar", Padding = new Thickness(10, 6, 10, 6), Margin = new Thickness(0, 3, 0, 3) };
        panel.Children.Add(collect); panel.Children.Add(cancel);
        var counts = new TextBlock { TextWrapping = TextWrapping.Wrap, Margin = new Thickness(0, 4, 0, 8) };
        panel.Children.Add(counts);
        var list = new ListBox { SelectionMode = SelectionMode.Multiple, MaxHeight = 200, MinHeight = 80 };
        System.Windows.Automation.AutomationProperties.SetName(list, "Reparos do catálogo fechado, seleção apenas de itens elegíveis");
        panel.Children.Add(list);
        var selectedSummary = new TextBlock { TextWrapping = TextWrapping.Wrap, Margin = new Thickness(0, 4, 0, 8) };
        panel.Children.Add(selectedSummary);
        var prepareButton = new Button { Content = "Preparar reparo da seleção", IsEnabled = false, Padding = new Thickness(10, 6, 10, 6), Margin = new Thickness(0, 3, 0, 3) };
        var flowSummary = new TextBlock { TextWrapping = TextWrapping.Wrap, Margin = new Thickness(0, 4, 0, 8) };
        panel.Children.Add(prepareButton); panel.Children.Add(flowSummary);
        var progressBar = new ProgressBar { Minimum = 0, Maximum = 1, Value = 0, Height = 14, Visibility = Visibility.Collapsed, Margin = new Thickness(0, 4, 0, 4) };
        var resultSummary = new TextBlock { TextWrapping = TextWrapping.Wrap, Margin = new Thickness(0, 4, 0, 8) };
        panel.Children.Add(progressBar); panel.Children.Add(resultSummary);
        var confirmPanel = new StackPanel { Visibility = Visibility.Collapsed };
        var confirmSummary = new TextBlock { TextWrapping = TextWrapping.Wrap, Margin = new Thickness(0, 4, 0, 4) };
        var confirmButton = new Button { Content = "Confirmar reparo destes itens", Padding = new Thickness(10, 6, 10, 6), Margin = new Thickness(0, 3, 0, 3) };
        var refuseButton = new Button { Content = "Cancelar (não executar)", Padding = new Thickness(10, 6, 10, 6), Margin = new Thickness(0, 3, 0, 3) };
        confirmPanel.Children.Add(confirmSummary); confirmPanel.Children.Add(confirmButton); confirmPanel.Children.Add(refuseButton);
        panel.Children.Add(confirmPanel);
        var undoButton = new Button { Content = "Desfazer reparo aplicado", IsEnabled = false, Padding = new Thickness(10, 6, 10, 6), Margin = new Thickness(0, 3, 0, 3) };
        panel.Children.Add(undoButton);
        var undoPanel = new StackPanel { Visibility = Visibility.Collapsed };
        var undoSummary = new TextBlock { TextWrapping = TextWrapping.Wrap, Margin = new Thickness(0, 4, 0, 4) };
        var undoConfirmButton = new Button { Content = "Confirmar Desfazer destes itens", Padding = new Thickness(10, 6, 10, 6), Margin = new Thickness(0, 3, 0, 3) };
        var undoRefuseButton = new Button { Content = "Cancelar Desfazer (não executar)", Padding = new Thickness(10, 6, 10, 6), Margin = new Thickness(0, 3, 0, 3) };
        undoPanel.Children.Add(undoSummary); undoPanel.Children.Add(undoConfirmButton); undoPanel.Children.Add(undoRefuseButton);
        panel.Children.Add(undoPanel);
        var advancedButton = new Button { Content = "Central avançada completa…", Padding = new Thickness(10, 6, 10, 6), Margin = new Thickness(0, 3, 0, 3) };
        advancedButton.Click += (_, _) => new AdvancedMaintenanceWindow(this, lifetime, dark, "reparos").ShowDialog();
        panel.Children.Add(advancedButton);
        panel.Children.Add(close);

        var flow = RepairFlow.CreateProduction();
        var countdown = new DispatcherTimer { Interval = TimeSpan.FromMilliseconds(250) };
        CancellationTokenSource? active = null;
        bool userCancelled = false, pendingClose = false, runningFlow = false;
        RepairPlanItem[] rows = [];
        string[] SelectedIds() => list.SelectedItems.Cast<ListBoxItem>().Select(i => (int)i.Tag)
            .Where(i => i >= 0 && i < rows.Length && rows[i].Elegivel).Select(i => rows[i].Identidade).ToArray();
        void RefreshSelection()
        {
            var ids = SelectedIds();
            selectedSummary.Text = $"Selecionados: {ids.Length} de até 3. Nenhuma autorização de reparo.";
            countdown.Stop(); confirmPanel.Visibility = Visibility.Collapsed; undoPanel.Visibility = Visibility.Collapsed; flowSummary.Text = "";
            bool hadUndo = flow.CanUndo;
            flow.SetSelection(ids);
            if (hadUndo && flow.UndoLostWarning)
                flowSummary.Text = "Aviso: mudar a seleção descartou a sessão aplicada e o Desfazer não está mais disponível. Nenhum novo reparo foi feito.";
            prepareButton.IsEnabled = active is null && flow.State == RepairFlowState.Selected;
            undoButton.IsEnabled = flow.CanUndo;
        }
        list.SelectionChanged += (_, _) => RefreshSelection();
        collect.Click += async (_, _) =>
        {
            if (active is not null || lifetime.IsCancellationRequested) return;
            using var source = CancellationTokenSource.CreateLinkedTokenSource(lifetime);
            active = source; userCancelled = false;
            collect.IsEnabled = close.IsEnabled = list.IsEnabled = prepareButton.IsEnabled = false;
            cancel.IsEnabled = true; counts.Text = "Coletando estado atual…";
            try
            {
                // DESK-21C: producao Unavailable sem fallback e sem
                // elevacao; snapshot sem fontes nem observacoes torna
                // todo o catalogo inelegivel com motivo explicito,
                // nunca elegivel por ausencia de dados.
                var now = DateTimeOffset.UtcNow;
                var plan = await Task.Run(
                    () => RepairStateCollector.CollectProduction(now).Plan, source.Token);
                source.Token.ThrowIfCancellationRequested();
                flow.SetPlan(plan);
                rows = plan.Itens;
                list.Items.Clear();
                for (int i = 0; i < rows.Length; i++)
                {
                    var row = rows[i];
                    list.Items.Add(new ListBoxItem
                    {
                        Tag = i,
                        IsEnabled = row.Elegivel,
                        Content = new TextBlock
                        {
                            TextWrapping = TextWrapping.Wrap,
                            Text = $"{row.Nome} · estado: {row.EstadoAtual} · inicialização: {row.TipoInicializacao} · " +
                                (row.Elegivel ? $"ação proposta: {row.AcaoProposta}" : Reason(row.Motivo)) +
                                $"\nAviso: {row.Aviso}"
                        }
                    });
                }
                counts.Text = $"Elegíveis: {plan.Contagens.Elegiveis} · inelegíveis: {plan.Contagens.Inelegiveis} · " +
                    $"inesperados: {plan.Contagens.Inesperados} · fora do catálogo: {plan.Contagens.ForaDoCatalogo}.\n" +
                    "Estado antes/depois é estado relido apenas; não comprova causa nem problema resolvido.";
                selectedSummary.Text = "Selecionados: 0 de até 3. Nenhuma autorização de reparo.";
                flowSummary.Text = ""; resultSummary.Text = "";
            }
            catch (OperationCanceledException) { counts.Text = userCancelled || lifetime.IsCancellationRequested ? "Coleta cancelada. Nenhum resultado publicado." : "Prazo atingido. Nenhum resultado publicado."; }
            catch (Exception) { counts.Text = "Elegibilidade indisponível. Nenhum resultado publicado."; }
            finally { active = null; collect.IsEnabled = close.IsEnabled = list.IsEnabled = true; cancel.IsEnabled = false; prepareButton.IsEnabled = flow.State == RepairFlowState.Selected; }
        };
        void ShowConfirmation()
        {
            var ids = flow.Selection;
            confirmSummary.Text = $"Confirmar exatamente estes {ids.Count} item(ns) do catálogo fechado (até 3), com ação, estado, avisos e dependências por item:\n" +
                string.Join("\n", flow.ConfirmationSummaryLines().Select(l => "· " + l)) +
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
                prepareButton.IsEnabled = active is null && flow.State == RepairFlowState.Selected;
                return;
            }
            if (flow.State == RepairFlowState.AwaitingConfirmation)
                flowSummary.Text = $"Aguardando confirmação · restam {Math.Ceiling(flow.ConfirmationRemaining.TotalSeconds):0} segundo(s).";
        };
        prepareButton.Click += async (_, _) =>
        {
            if (active is not null || lifetime.IsCancellationRequested) return;
            flow.SetSelection(SelectedIds());
            prepareButton.IsEnabled = false; flowSummary.Text = "Preparando…"; resultSummary.Text = "";
            var state = await Task.Run(() => flow.Prepare(), lifetime);
            if (state == RepairFlowState.Prepared && flow.RequestConfirmation()) { flowSummary.Text = ""; ShowConfirmation(); }
            else if (state == RepairFlowState.Unavailable)
                flowSummary.Text = "Reparo indisponível: estado divergiu ou não pôde ser conferido. Nenhum item foi alterado.";
            else flowSummary.Text = "Preparação recusada. Nenhum item foi alterado.";
            prepareButton.IsEnabled = active is null && flow.State == RepairFlowState.Selected;
        };
        refuseButton.Click += (_, _) =>
        {
            countdown.Stop(); flow.Refuse(); confirmPanel.Visibility = Visibility.Collapsed;
            flowSummary.Text = "Cancelado. Nada foi executado; uma nova tentativa exige preparar e confirmar novamente.";
            prepareButton.IsEnabled = active is null && flow.State == RepairFlowState.Selected;
        };
        confirmButton.Click += async (_, _) =>
        {
            if (active is not null || !flow.Confirm()) { flowSummary.Text = "Confirmação expirada ou inválida. Nada foi executado."; confirmPanel.Visibility = Visibility.Collapsed; countdown.Stop(); return; }
            countdown.Stop(); confirmPanel.Visibility = Visibility.Collapsed;
            using var source = CancellationTokenSource.CreateLinkedTokenSource(lifetime);
            active = source; userCancelled = false;
            collect.IsEnabled = close.IsEnabled = list.IsEnabled = prepareButton.IsEnabled = undoButton.IsEnabled = false;
            cancel.IsEnabled = true; runningFlow = true; progressBar.Value = 0; progressBar.Visibility = Visibility.Visible;
            resultSummary.Text = ""; flowSummary.Text = "Aplicando itens confirmados…";
            try
            {
                var result = await Task.Run(() => flow.RunConfirmed((applied, total) =>
                    Dispatcher.InvokeAsync(() =>
                    {
                        progressBar.Value = total == 0 ? 0 : (double)applied / total;
                        flowSummary.Text = $"Aplicando itens confirmados: {applied} de {total}.";
                    }), source.Token), source.Token);
                progressBar.Value = result.Outcomes.Length == 0 ? 0 : (double)result.Applied / result.Outcomes.Length;
                flowSummary.Text = result.State switch
                {
                    RepairFlowState.Completed => $"Concluído: {result.Applied} item(ns) aplicado(s) e verificado(s). Estado relido apenas; não comprova problema resolvido.",
                    RepairFlowState.Cancelled => $"Cancelado: {result.Applied} aplicado(s), {result.CancelledCount} cancelado(s). Parcial não é conclusão.",
                    RepairFlowState.Unavailable => "Reparo indisponível nesta versão. Nenhum item foi alterado.",
                    _ => $"Bloqueado: {result.Applied} aplicado(s), {result.BlockedCount} bloqueado(s), {result.Pending} pendente(s). Sem nova tentativa automática."
                };
                resultSummary.Text = string.Join("\n", result.Lines);
            }
            catch (OperationCanceledException) { flowSummary.Text = "Cancelado. Itens já aplicados permanecem; use Desfazer se disponível."; }
            catch (Exception) { flowSummary.Text = "Indisponível. Nenhuma nova tentativa automática."; }
            finally
            {
                active = null; runningFlow = false;
                collect.IsEnabled = close.IsEnabled = list.IsEnabled = true; cancel.IsEnabled = false;
                prepareButton.IsEnabled = flow.State == RepairFlowState.Selected;
                undoButton.IsEnabled = flow.CanUndo;
                if (pendingClose) { pendingClose = false; Close(); }
            }
        };
        undoButton.Click += (_, _) =>
        {
            if (active is not null || !flow.RequestUndoConfirmation()) return;
            undoSummary.Text = "Desfazer exatamente estes itens aplicados, restaurando o estado original de cada serviço (Explorer não tem Desfazer exato):\n" +
                string.Join("\n", flow.UndoSummaryLines().Select(l => "· " + l)) +
                "\nCancelar significa não desfazer; o Desfazer continua disponível.";
            undoPanel.Visibility = Visibility.Visible;
        };
        undoRefuseButton.Click += (_, _) =>
        {
            flow.RefuseUndo(); undoPanel.Visibility = Visibility.Collapsed;
            flowSummary.Text = "Desfazer cancelado. Nada foi alterado; o Desfazer continua disponível.";
            undoButton.IsEnabled = flow.CanUndo;
        };
        undoConfirmButton.Click += async (_, _) =>
        {
            if (active is not null || !flow.UndoConfirmationPending) return;
            undoPanel.Visibility = Visibility.Collapsed;
            undoButton.IsEnabled = false; flowSummary.Text = "Desfazendo reparo aplicado…";
            var result = await Task.Run(() => flow.Undo(), lifetime);
            flowSummary.Text = result.State == RepairFlowState.Undone
                ? "Desfeito: estado original do serviço restaurado e verificado."
                : "Desfazer bloqueado: divergência ou indisponibilidade. Sem nova tentativa automática.";
            resultSummary.Text = string.Join("\n", result.Lines);
            undoButton.IsEnabled = flow.CanUndo;
        };
        cancel.Click += (_, _) => { userCancelled = true; cancel.IsEnabled = false; active?.Cancel(); flowSummary.Text = "Cancelamento solicitado; aguardando a tarefa terminar."; };
        Deactivated += (_, _) =>
        {
            if (flow.State == RepairFlowState.AwaitingConfirmation && !runningFlow)
            {
                countdown.Stop(); flow.Refuse(); confirmPanel.Visibility = Visibility.Collapsed;
                flowSummary.Text = "Confirmação cancelada por perda de foco. Nada foi executado; prepare e confirme novamente.";
                prepareButton.IsEnabled = active is null && flow.State == RepairFlowState.Selected;
            }
        };
        Closing += (_, e) =>
        {
            if (active is not null) { e.Cancel = true; pendingClose = runningFlow; userCancelled = true; cancel.IsEnabled = false; active.Cancel(); flowSummary.Text = "Cancelamento solicitado; a janela fecha quando a tarefa terminar."; }
            else { countdown.Stop(); flow.Refuse(); flow.Dispose(); }
        };
        close.Click += (_, _) => Close();
        Content = new ScrollViewer { Content = panel, VerticalScrollBarVisibility = ScrollBarVisibility.Auto };
        SentinelTheme.Apply(this, dark);
        if (dark && !SystemParameters.HighContrast)
        {
            Background = new SolidColorBrush(Color.FromRgb(16, 28, 41)); Foreground = new SolidColorBrush(Color.FromRgb(235, 245, 255));
            list.Background = new SolidColorBrush(Color.FromRgb(29, 47, 65)); list.Foreground = Foreground;
            if (owner.TryFindResource("ToolbarButtonStyle") is Style style)
                foreach (var button in new[] { collect, cancel, close, prepareButton, confirmButton, refuseButton, undoButton, undoConfirmButton, undoRefuseButton }) button.Style = style;
        }
    }
}
