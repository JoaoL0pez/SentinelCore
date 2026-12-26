using System.Windows;
using System.Windows.Controls;
using System.Windows.Media;
using System.Windows.Threading;

namespace SentinelCore.Desktop;

// DESK-15C/D: UI seletiva honesta de inicializacao. Coleta somente leitura
// (ReadStartup), plano 15A com selecao inicialmente vazia e nenhuma
// recomendacao automatica; itens inelegiveis aparecem desabilitados com o
// motivo. Preparar/confirmar passa pelo StartupFlow; producao e
// Unavailable sem fallback (escrita real em registro continua gate), sem
// painel de confirmacao sobre sessao inexistente e sem promessa de
// desempenho. Contagens antes/depois sao contagem de entradas apenas.
// Desfazer proprio so existe apos execucao aplicada (fixture); em
// producao permanece desabilitado.
internal sealed class StartupWindow : Window
{
    private static string Reason(string motivo) => motivo switch
    {
        "elegivel" => "elegível",
        "origem-maquina" => "origem máquina (fora do escopo)",
        "duplicado" => "duplicado",
        "estado-desconhecido" => "estado desconhecido",
        _ => "fonte parcial ou indisponível"
    };

    internal StartupWindow(Window owner, CancellationToken lifetime, bool dark)
    {
        Owner = owner; Title = "SentinelCore · Inicialização seletiva"; Width = 740; Height = 690;
        MinWidth = 460; MinHeight = 400; ShowInTaskbar = false; WindowStartupLocation = WindowStartupLocation.CenterOwner;
        var panel = new StackPanel { Margin = new Thickness(20) };
        void Label(string text, bool heading = false) => panel.Children.Add(new TextBlock
        { Text = text, TextWrapping = TextWrapping.Wrap, FontWeight = heading ? FontWeights.SemiBold : FontWeights.Normal, Margin = new Thickness(0, 4, 0, 8) });
        Label("Inicialização seletiva · usuário atual, reversível", true);
        Label("Lista as entradas de inicialização sem ler comandos. Somente itens do usuário atual com estado conhecido podem ser selecionados (até 32); nada vem pré-marcado e nenhuma entrada é recomendada. Entradas de máquina, desconhecidas ou duplicadas ficam fora do escopo. Sem promessa de desempenho.");
        var collect = new Button { Content = "Coletar inventário de inicialização", Padding = new Thickness(10, 6, 10, 6), Margin = new Thickness(0, 3, 0, 3) };
        var cancel = new Button { Content = "Cancelar consulta", IsEnabled = false, Padding = new Thickness(10, 6, 10, 6), Margin = new Thickness(0, 3, 0, 3) };
        var close = new Button { Content = "Fechar", Padding = new Thickness(10, 6, 10, 6), Margin = new Thickness(0, 3, 0, 3) };
        panel.Children.Add(collect); panel.Children.Add(cancel);
        var counts = new TextBlock { TextWrapping = TextWrapping.Wrap, Margin = new Thickness(0, 4, 0, 8) };
        panel.Children.Add(counts);
        var list = new ListBox { SelectionMode = SelectionMode.Multiple, MaxHeight = 240, MinHeight = 80 };
        System.Windows.Automation.AutomationProperties.SetName(list, "Entradas de inicialização, seleção apenas de itens elegíveis do usuário atual");
        panel.Children.Add(list);
        var selectedSummary = new TextBlock { TextWrapping = TextWrapping.Wrap, Margin = new Thickness(0, 4, 0, 8) };
        panel.Children.Add(selectedSummary);
        var prepareButton = new Button { Content = "Preparar alteração da seleção", IsEnabled = false, Padding = new Thickness(10, 6, 10, 6), Margin = new Thickness(0, 3, 0, 3) };
        var flowSummary = new TextBlock { TextWrapping = TextWrapping.Wrap, Margin = new Thickness(0, 4, 0, 8) };
        panel.Children.Add(prepareButton); panel.Children.Add(flowSummary);
        var progressBar = new ProgressBar { Minimum = 0, Maximum = 1, Value = 0, Height = 14, Visibility = Visibility.Collapsed, Margin = new Thickness(0, 4, 0, 4) };
        var resultSummary = new TextBlock { TextWrapping = TextWrapping.Wrap, Margin = new Thickness(0, 4, 0, 8) };
        panel.Children.Add(progressBar); panel.Children.Add(resultSummary);
        var confirmPanel = new StackPanel { Visibility = Visibility.Collapsed };
        var confirmSummary = new TextBlock { TextWrapping = TextWrapping.Wrap, Margin = new Thickness(0, 4, 0, 4) };
        var confirmButton = new Button { Content = "Confirmar alteração destes itens", Padding = new Thickness(10, 6, 10, 6), Margin = new Thickness(0, 3, 0, 3) };
        var refuseButton = new Button { Content = "Cancelar (não executar)", Padding = new Thickness(10, 6, 10, 6), Margin = new Thickness(0, 3, 0, 3) };
        confirmPanel.Children.Add(confirmSummary); confirmPanel.Children.Add(confirmButton); confirmPanel.Children.Add(refuseButton);
        panel.Children.Add(confirmPanel);
        var undoButton = new Button { Content = "Desfazer alteração aplicada", IsEnabled = false, Padding = new Thickness(10, 6, 10, 6), Margin = new Thickness(0, 3, 0, 3) };
        panel.Children.Add(undoButton);
        var undoPanel = new StackPanel { Visibility = Visibility.Collapsed };
        var undoSummary = new TextBlock { TextWrapping = TextWrapping.Wrap, Margin = new Thickness(0, 4, 0, 4) };
        var undoConfirmButton = new Button { Content = "Confirmar Desfazer destes itens", Padding = new Thickness(10, 6, 10, 6), Margin = new Thickness(0, 3, 0, 3) };
        var undoRefuseButton = new Button { Content = "Cancelar Desfazer (não executar)", Padding = new Thickness(10, 6, 10, 6), Margin = new Thickness(0, 3, 0, 3) };
        undoPanel.Children.Add(undoSummary); undoPanel.Children.Add(undoConfirmButton); undoPanel.Children.Add(undoRefuseButton);
        panel.Children.Add(undoPanel);
        var advancedButton = new Button { Content = "Central avançada completa…", Padding = new Thickness(10, 6, 10, 6), Margin = new Thickness(0, 3, 0, 3) };
        advancedButton.Click += (_, _) => new AdvancedMaintenanceWindow(this, lifetime, dark, "inicializacao").ShowDialog();
        panel.Children.Add(advancedButton);
        panel.Children.Add(close);

        var flow = StartupFlow.CreateProduction();
        var countdown = new DispatcherTimer { Interval = TimeSpan.FromMilliseconds(250) };
        CancellationTokenSource? active = null;
        bool userCancelled = false, pendingClose = false, runningFlow = false;
        StartupPlanItem[] rows = [];
        string[] SelectedNames() => list.SelectedItems.Cast<ListBoxItem>().Select(i => (int)i.Tag)
            .Where(i => i >= 0 && i < rows.Length && rows[i].Elegivel).Select(i => rows[i].Nome).ToArray();
        void RefreshSelection()
        {
            var names = SelectedNames();
            selectedSummary.Text = $"Selecionados: {names.Length} de até 32. Nenhuma autorização de alteração.";
            countdown.Stop(); confirmPanel.Visibility = Visibility.Collapsed; undoPanel.Visibility = Visibility.Collapsed; flowSummary.Text = "";
            bool hadUndo = flow.CanUndo;
            flow.SetSelection(names);
            if (hadUndo && flow.UndoLostWarning)
                flowSummary.Text = "Aviso: mudar a seleção descartou a sessão aplicada e o Desfazer não está mais disponível. Nenhuma nova alteração foi feita.";
            prepareButton.IsEnabled = active is null && flow.State == StartupFlowState.Selected;
            undoButton.IsEnabled = flow.CanUndo;
        }
        list.SelectionChanged += (_, _) => RefreshSelection();
        collect.Click += async (_, _) =>
        {
            if (active is not null || lifetime.IsCancellationRequested) return;
            using var source = CancellationTokenSource.CreateLinkedTokenSource(lifetime);
            active = source; userCancelled = false;
            collect.IsEnabled = close.IsEnabled = list.IsEnabled = prepareButton.IsEnabled = false;
            cancel.IsEnabled = true; counts.Text = "Verificando programas de inicialização…";
            try
            {
                var snapshot = await ReadStartup.CollectAsync(source.Token);
                source.Token.ThrowIfCancellationRequested();
                var plan = StartupPlanBuilder.Build(snapshot);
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
                            Text = $"{row.Nome} · {row.Origem} · {row.EstadoAtual} · " +
                                (row.Elegivel ? $"ação proposta: {row.AcaoProposta}" : Reason(row.Motivo))
                        }
                    });
                }
                counts.Text = string.Join("\n", plan.Contagens.Select(c =>
                    $"Antes · {c.Origem}: {c.Habilitados} habilitado(s), {c.Desabilitados} desabilitado(s), {c.Desconhecidos} desconhecido(s), {c.Inesperados} inesperado(s)")) +
                    "\nContagem de entradas apenas; sem medição de tempo de inicialização nem promessa de desempenho.";
                selectedSummary.Text = "Selecionados: 0 de até 32. Nenhuma autorização de alteração.";
                flowSummary.Text = ""; resultSummary.Text = "";
            }
            catch (OperationCanceledException) { counts.Text = userCancelled || lifetime.IsCancellationRequested ? "Coleta cancelada. Nenhum resultado publicado." : "Prazo atingido. Nenhum resultado publicado."; }
            catch (Exception) { counts.Text = "Inventário indisponível. Nenhum resultado publicado."; }
            finally { active = null; collect.IsEnabled = close.IsEnabled = list.IsEnabled = true; cancel.IsEnabled = false; prepareButton.IsEnabled = flow.State == StartupFlowState.Selected; }
        };
        void ShowConfirmation()
        {
            var names = flow.Selection;
            confirmSummary.Text = $"Confirmar exatamente estes {names.Count} item(ns) do usuário atual (até 32), com estado atual e ação por item:\n" +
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
                prepareButton.IsEnabled = active is null && flow.State == StartupFlowState.Selected;
                return;
            }
            if (flow.State == StartupFlowState.AwaitingConfirmation)
                flowSummary.Text = $"Aguardando confirmação · restam {Math.Ceiling(flow.ConfirmationRemaining.TotalSeconds):0} segundo(s).";
        };
        prepareButton.Click += async (_, _) =>
        {
            if (active is not null || lifetime.IsCancellationRequested) return;
            flow.SetSelection(SelectedNames());
            prepareButton.IsEnabled = false; flowSummary.Text = "Preparando…"; resultSummary.Text = "";
            var state = await Task.Run(() => flow.Prepare(), lifetime);
            if (state == StartupFlowState.Prepared && flow.RequestConfirmation()) { flowSummary.Text = ""; ShowConfirmation(); }
            else if (state == StartupFlowState.Unavailable)
                flowSummary.Text = "Alteração indisponível: entrada divergiu ou fonte não pôde ser conferida. Nenhuma entrada foi alterada.";
            else flowSummary.Text = "Preparação recusada. Nenhuma entrada foi alterada.";
            prepareButton.IsEnabled = active is null && flow.State == StartupFlowState.Selected;
        };
        refuseButton.Click += (_, _) =>
        {
            countdown.Stop(); flow.Refuse(); confirmPanel.Visibility = Visibility.Collapsed;
            flowSummary.Text = "Cancelado. Nada foi executado; uma nova tentativa exige preparar e confirmar novamente.";
            prepareButton.IsEnabled = active is null && flow.State == StartupFlowState.Selected;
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
                    StartupFlowState.Completed => $"Concluído: {result.Applied} item(ns) aplicado(s) e verificado(s).",
                    StartupFlowState.Cancelled => $"Cancelado: {result.Applied} aplicado(s), {result.CancelledCount} cancelado(s). Parcial não é conclusão.",
                    StartupFlowState.Unavailable => "Alteração indisponível nesta versão. Nenhuma entrada foi alterada.",
                    _ => $"Bloqueado: {result.Applied} aplicado(s), {result.BlockedCount} bloqueado(s), {result.Pending} pendente(s). Sem nova tentativa automática."
                };
                resultSummary.Text = string.Join("\n", StartupFlow.CountLines(result));
            }
            catch (OperationCanceledException) { flowSummary.Text = "Cancelado. Itens já aplicados permanecem; use Desfazer se disponível."; }
            catch (Exception) { flowSummary.Text = "Indisponível. Nenhuma nova tentativa automática."; }
            finally
            {
                active = null; runningFlow = false;
                collect.IsEnabled = close.IsEnabled = list.IsEnabled = true; cancel.IsEnabled = false;
                prepareButton.IsEnabled = flow.State == StartupFlowState.Selected;
                undoButton.IsEnabled = flow.CanUndo;
                if (pendingClose) { pendingClose = false; Close(); }
            }
        };
        undoButton.Click += (_, _) =>
        {
            if (active is not null || !flow.RequestUndoConfirmation()) return;
            undoSummary.Text = "Desfazer exatamente estes itens aplicados, restaurando o estado original de cada um:\n" +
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
            undoButton.IsEnabled = false; flowSummary.Text = "Desfazendo alteração aplicada…";
            var result = await Task.Run(() => flow.Undo(), lifetime);
            flowSummary.Text = result.State == StartupFlowState.Undone
                ? "Desfeito: estado original restaurado e verificado."
                : "Desfazer bloqueado: divergência ou indisponibilidade. Sem nova tentativa automática.";
            resultSummary.Text = string.Join("\n", StartupFlow.CountLines(result));
            undoButton.IsEnabled = flow.CanUndo;
        };
        cancel.Click += (_, _) => { userCancelled = true; cancel.IsEnabled = false; active?.Cancel(); flowSummary.Text = "Cancelamento solicitado; aguardando a tarefa terminar."; };
        Deactivated += (_, _) =>
        {
            if (flow.State == StartupFlowState.AwaitingConfirmation && !runningFlow)
            {
                countdown.Stop(); flow.Refuse(); confirmPanel.Visibility = Visibility.Collapsed;
                flowSummary.Text = "Confirmação cancelada por perda de foco. Nada foi executado; prepare e confirme novamente.";
                prepareButton.IsEnabled = active is null && flow.State == StartupFlowState.Selected;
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
