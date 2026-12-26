using System.Windows;
using System.Windows.Controls;
using System.Windows.Media;
using System.Windows.Threading;

namespace SentinelCore.Desktop;

// DESK-17C: UI honesta de vistoria de seguranca SOMENTE LEITURA. Nada
// roda ao abrir: a coleta so comeca no botao explicito, com progresso
// por fonte e cancelamento; cancelar/fechar nao publica resultado
// parcial como conclusao e o resultado e volatil (some ao fechar).
// Alertas com motivo/orientacao para a Seguranca do Windows, historico
// do Defender apenas descrito e nenhum botao de acao sobre ameaca:
// complementar ao Defender/antivirus principal, nunca substituto.
internal sealed class SecurityInspectionWindow : Window
{
    internal SecurityInspectionWindow(Window owner, CancellationToken lifetime, bool dark)
    {
        Owner = owner; Title = "SentinelCore · Segurança · Vistoria somente leitura"; Width = 740; Height = 720;
        MinWidth = 460; MinHeight = 400; ShowInTaskbar = false; WindowStartupLocation = WindowStartupLocation.CenterOwner;
        var panel = new StackPanel { Margin = new Thickness(20) };
        void Label(string text, bool heading = false) => panel.Children.Add(new TextBlock
        { Text = text, TextWrapping = TextWrapping.Wrap, FontWeight = heading ? FontWeights.SemiBold : FontWeights.Normal, Margin = new Thickness(0, 4, 0, 8) });
        Label("Vistoria de segurança · somente leitura", true);
        Label("Lê a postura do Defender, as categorias da Central de Segurança, BitLocker e UAC, e o histórico de detecções apenas do Defender, e mostra alertas com motivo e orientação. O antivírus principal não é identificado por nome e o histórico dele não é consultado aqui. Não substitui a verificação do antivírus e não altera nenhuma proteção. Nada é salvo: o resultado vale só nesta janela.");
        var run = new Button { Content = "Fazer vistoria (somente leitura)", Padding = new Thickness(10, 6, 10, 6), Margin = new Thickness(0, 3, 0, 3) };
        // Confirmacao em dois gestos: o primeiro abre o painel de
        // escopo; so o botao de confirmar emite a confirmacao
        // vinculada e inicia a coleta. Voltar nao coleta nada.
        var confirmPanel = new StackPanel { Visibility = Visibility.Collapsed, Margin = new Thickness(0, 4, 0, 4) };
        confirmPanel.Children.Add(new TextBlock { Text = "Confirmar escopo da vistoria", FontWeight = FontWeights.SemiBold, TextWrapping = TextWrapping.Wrap, Margin = new Thickness(0, 4, 0, 8) });
        foreach (var line in SecurityInspectionPresentation.ConfirmationLines())
            confirmPanel.Children.Add(new TextBlock { Text = "· " + line, TextWrapping = TextWrapping.Wrap, Margin = new Thickness(0, 4, 0, 8) });
        var confirm = new Button { Content = "Confirmar e fazer vistoria", Padding = new Thickness(10, 6, 10, 6), Margin = new Thickness(0, 3, 0, 3) };
        var back = new Button { Content = "Voltar sem fazer vistoria", Padding = new Thickness(10, 6, 10, 6), Margin = new Thickness(0, 3, 0, 3) };
        confirmPanel.Children.Add(confirm); confirmPanel.Children.Add(back);
        var cancel = new Button { Content = "Cancelar vistoria", IsEnabled = false, Padding = new Thickness(10, 6, 10, 6), Margin = new Thickness(0, 3, 0, 3) };
        var close = new Button { Content = "Fechar", Padding = new Thickness(10, 6, 10, 6), Margin = new Thickness(0, 3, 0, 3) };
        panel.Children.Add(run); panel.Children.Add(confirmPanel); panel.Children.Add(cancel);
        var progressBar = new ProgressBar { Minimum = 0, Maximum = 1, Value = 0, Height = 14, Visibility = Visibility.Collapsed, Margin = new Thickness(0, 4, 0, 4) };
        var progressText = new TextBlock { TextWrapping = TextWrapping.Wrap, Margin = new Thickness(0, 4, 0, 8) };
        panel.Children.Add(progressBar); panel.Children.Add(progressText);
        Label("Resumo", true);
        var summary = new TextBlock { TextWrapping = TextWrapping.Wrap, Margin = new Thickness(0, 4, 0, 8), Text = "Nenhuma vistoria feita nesta janela ainda." };
        panel.Children.Add(summary);
        Label("Alertas — motivo e orientação", true);
        var alerts = new TextBlock { TextWrapping = TextWrapping.Wrap, Margin = new Thickness(0, 4, 0, 8) };
        panel.Children.Add(alerts);
        Label("Histórico de detecções do Defender", true);
        var history = new TextBlock { TextWrapping = TextWrapping.Wrap, Margin = new Thickness(0, 4, 0, 8) };
        panel.Children.Add(history);
        var details = new Expander { Header = "Detalhes técnicos por achado", Margin = new Thickness(0, 4, 0, 8) };
        var detailText = new TextBlock { TextWrapping = TextWrapping.Wrap };
        details.Content = detailText;
        panel.Children.Add(details);
        panel.Children.Add(close);
        System.Windows.Automation.AutomationProperties.SetName(summary, "Resumo da vistoria somente leitura");
        System.Windows.Automation.AutomationProperties.SetName(alerts, "Alertas da vistoria com motivo e orientação");
        System.Windows.Automation.AutomationProperties.SetName(history, "Histórico de detecções do Defender apenas descrito");

        var flow = SecurityInspectionFlow.CreateProduction();
        void ClearDisplayedResult(string summaryText)
        {
            summary.Text = summaryText; alerts.Text = ""; history.Text = "";
            detailText.Text = ""; details.IsExpanded = false;
        }
        // Expiracao visual alinhada a retencao do fluxo (5 minutos).
        var retentionTimer = new DispatcherTimer
            { Interval = SecurityInspectionFlow.ResultRetention };
        retentionTimer.Tick += (_, _) =>
        {
            retentionTimer.Stop(); flow.Clear();
            ClearDisplayedResult("Resultado expirado e descartado. Faca uma nova vistoria.");
            progressText.Text = "Resultado temporario expirado; nada foi salvo.";
        };
        CancellationTokenSource? active = null;
        SecurityInspectionConfirmation? pendingConfirmation = null;
        bool userCancelled = false, pendingClose = false;
        run.Click += (_, _) =>
        {
            if (active is not null || lifetime.IsCancellationRequested) return;
            // Nova vistoria descarta ja o resultado anterior exibido,
            // mesmo se voltar/expirar a confirmacao.
            retentionTimer.Stop(); flow.Clear();
            ClearDisplayedResult("Nenhuma vistoria concluida nesta janela.");
            progressText.Text = "";
            run.IsEnabled = false;
            // Confirmacao emitida ao exibir o escopo: expira em
            // 2 minutos a partir da exibicao, nao do clique final.
            pendingConfirmation = flow.CreateConfirmation();
            confirmPanel.Visibility = Visibility.Visible;
        };
        back.Click += (_, _) =>
        {
            confirmPanel.Visibility = Visibility.Collapsed;
            pendingConfirmation = null;
            flow.InvalidateConfirmation();
            run.IsEnabled = true;
        };
        confirm.Click += async (_, _) =>
        {
            if (active is not null || lifetime.IsCancellationRequested) return;
            var confirmation = pendingConfirmation;
            pendingConfirmation = null;
            confirmPanel.Visibility = Visibility.Collapsed;
            if (confirmation is null
                || DateTimeOffset.UtcNow - confirmation.ConfirmadoEm > TimeSpan.FromMinutes(2))
            {
                flow.InvalidateConfirmation();
                run.IsEnabled = true;
                progressText.Text = "Confirmação de escopo expirada. Abra a vistoria novamente para reler o escopo.";
                return;
            }
            using var source = CancellationTokenSource.CreateLinkedTokenSource(lifetime);
            active = source; userCancelled = false;
            run.IsEnabled = confirm.IsEnabled = back.IsEnabled = close.IsEnabled = false; cancel.IsEnabled = true;
            progressBar.Value = 0; progressBar.Visibility = Visibility.Visible;
            ClearDisplayedResult("Vistoria em andamento…");
            try
            {
                var state = await flow.RunAsync(confirmation, progress =>
                    Dispatcher.InvokeAsync(() =>
                    {
                        progressBar.Value = progress.Total == 0 ? 0 : (double)progress.Concluidas / progress.Total;
                        progressText.Text = progress.Terminou
                            ? $"Fonte concluída: {progress.Rotulo} ({progress.Concluidas} de {progress.Total})."
                            : $"Consultando somente leitura: {progress.Rotulo}…";
                    }), source.Token);
                if (state == SecurityInspectionFlowState.Completed && flow.Result is { } result)
                {
                    progressBar.Value = 1;
                    progressText.Text = "Vistoria concluída. Coleta parcial aparece rotulada na cobertura e nas fontes.";
                    summary.Text = string.Join("\n", SecurityInspectionPresentation.SummaryLines(result));
                    alerts.Text = string.Join("\n", SecurityInspectionPresentation.AlertLines(result).Select(l => "· " + l));
                    history.Text = string.Join("\n", SecurityInspectionPresentation.HistoryLines(result).Select(l => "· " + l));
                    detailText.Text = string.Join("\n", SecurityInspectionPresentation.DetailLines(result).Select(l => "· " + l));
                    retentionTimer.Stop(); retentionTimer.Start();
                }
                else
                {
                    progressText.Text = "Vistoria cancelada. Nenhum resultado publicado.";
                    summary.Text = "Nenhuma vistoria concluída nesta janela.";
                }
            }
            catch (OperationCanceledException)
            {
                progressText.Text = userCancelled || lifetime.IsCancellationRequested
                    ? "Vistoria cancelada. Nenhum resultado publicado."
                    : "Prazo atingido. Nenhum resultado publicado.";
                summary.Text = "Nenhuma vistoria concluída nesta janela.";
            }
            catch (Exception)
            {
                progressText.Text = "Vistoria indisponível. Nenhum resultado publicado.";
                summary.Text = "Nenhuma vistoria concluída nesta janela.";
            }
            finally
            {
                active = null;
                run.IsEnabled = confirm.IsEnabled = back.IsEnabled = close.IsEnabled = true; cancel.IsEnabled = false;
                if (pendingClose) { pendingClose = false; Close(); }
            }
        };
        cancel.Click += (_, _) => { userCancelled = true; cancel.IsEnabled = false; active?.Cancel(); progressText.Text = "Cancelamento solicitado; aguardando a coleta terminar."; };
        Closing += (_, e) =>
        {
            if (active is not null) { e.Cancel = true; pendingClose = true; userCancelled = true; cancel.IsEnabled = false; active.Cancel(); progressText.Text = "Cancelamento solicitado; a janela fecha quando a coleta terminar."; }
            else
            {
                retentionTimer.Stop();
                ClearDisplayedResult(""); progressText.Text = "";
                pendingConfirmation = null;
                flow.Clear(); flow.Dispose();
            }
        };
        close.Click += (_, _) => Close();
        Content = new ScrollViewer { Content = panel, VerticalScrollBarVisibility = ScrollBarVisibility.Auto };
        SentinelTheme.Apply(this, dark);
        if (dark && !SystemParameters.HighContrast)
        {
            Background = new SolidColorBrush(Color.FromRgb(16, 28, 41)); Foreground = new SolidColorBrush(Color.FromRgb(235, 245, 255));
            if (owner.TryFindResource("ToolbarButtonStyle") is Style style)
                foreach (var button in new[] { run, confirm, back, cancel, close }) button.Style = style;
        }
    }
}
