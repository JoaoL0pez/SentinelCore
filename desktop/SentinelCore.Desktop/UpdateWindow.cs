using System;
using System.Linq;
using System.Threading;
using System.Threading.Tasks;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Media;
using System.Windows.Threading;

namespace SentinelCore.Desktop;

// DESK-18C: UI honesta de verificacao de versao SOMENTE LEITURA.
// Nada roda ao abrir; dois gestos (abrir escopo, confirmar) com
// consentimento vinculado emitido ao exibir o escopo. Sem rede,
// sem botao de baixar/instalar, resultado volatil de ate 5 minutos
// descartado ao expirar, trocar canal, nova verificacao ou fechar.
// Versao publica nao atribuida: fluxo indisponivel sem consultar
// fonte; desconhecido nunca e apresentado como conclusao.
internal sealed class UpdateWindow : Window
{
    internal UpdateWindow(Window owner, bool dark)
    {
        Owner = owner; Title = "SentinelCore · Atualizações · Verificação somente leitura";
        Width = 640; Height = 620; MinWidth = 440; MinHeight = 380;
        ShowInTaskbar = false; WindowStartupLocation = WindowStartupLocation.CenterOwner;
        var panel = new StackPanel { Margin = new Thickness(20) };
        void Label(string text, bool heading = false) => panel.Children.Add(new TextBlock
        { Text = text, TextWrapping = TextWrapping.Wrap, FontWeight = heading ? FontWeights.SemiBold : FontWeights.Normal, Margin = new Thickness(0, 4, 0, 8) });
        Label("Atualizações do aplicativo · verificação somente leitura", true);
        foreach (var line in UpdateCheckUi.InitialLines()) Label(line);
        var stable = new RadioButton { Content = "Canal estável", IsChecked = true, GroupName = "update-channel", Margin = new Thickness(0, 4, 0, 4) };
        var beta = new RadioButton { Content = "Canal beta (inclui versões estáveis)", GroupName = "update-channel", Margin = new Thickness(0, 4, 0, 8) };
        panel.Children.Add(stable); panel.Children.Add(beta);
        var run = new Button { Content = UpdateCheckUi.ButtonCaptions[0], Padding = new Thickness(10, 6, 10, 6), Margin = new Thickness(0, 3, 0, 3) };
        var confirmPanel = new StackPanel { Visibility = Visibility.Collapsed, Margin = new Thickness(0, 4, 0, 4) };
        var scopeText = new TextBlock { TextWrapping = TextWrapping.Wrap, Margin = new Thickness(0, 4, 0, 8) };
        var confirm = new Button { Content = UpdateCheckUi.ButtonCaptions[1], Padding = new Thickness(10, 6, 10, 6), Margin = new Thickness(0, 3, 0, 3) };
        var back = new Button { Content = UpdateCheckUi.ButtonCaptions[2], Padding = new Thickness(10, 6, 10, 6), Margin = new Thickness(0, 3, 0, 3) };
        confirmPanel.Children.Add(new TextBlock { Text = "Confirmar escopo da verificação", FontWeight = FontWeights.SemiBold, TextWrapping = TextWrapping.Wrap, Margin = new Thickness(0, 4, 0, 8) });
        confirmPanel.Children.Add(scopeText); confirmPanel.Children.Add(confirm); confirmPanel.Children.Add(back);
        var cancel = new Button { Content = UpdateCheckUi.ButtonCaptions[3], IsEnabled = false, Padding = new Thickness(10, 6, 10, 6), Margin = new Thickness(0, 3, 0, 3) };
        var close = new Button { Content = UpdateCheckUi.ButtonCaptions[4], Padding = new Thickness(10, 6, 10, 6), Margin = new Thickness(0, 3, 0, 3) };
        panel.Children.Add(run); panel.Children.Add(confirmPanel); panel.Children.Add(cancel);
        var status = new TextBlock { TextWrapping = TextWrapping.Wrap, Margin = new Thickness(0, 4, 0, 8) };
        panel.Children.Add(status);
        Label("Resultado temporário", true);
        var output = new TextBox { IsReadOnly = true, TextWrapping = TextWrapping.Wrap, Height = 150, VerticalScrollBarVisibility = ScrollBarVisibility.Auto, Margin = new Thickness(0, 8, 0, 8), Text = "Nenhuma verificação feita nesta janela ainda. A versão disponível é desconhecida." };
        panel.Children.Add(output);
        Label("A consulta real, o download e a instalação dependem de gates separados de distribuição e confiança. Nenhum arquivo será baixado ou alterado por esta janela.");
        panel.Children.Add(close);
        System.Windows.Automation.AutomationProperties.SetName(output, "Resultado temporário da verificação de versão somente leitura");

        // Fixture declarada como unica fonte; com versao publica nao
        // atribuida o fluxo nem a consulta. Nenhuma rede aqui.
        var flow = new UpdateCheckFlow(
            UpdateCheckPresentation.PublicVersion,
            (_, token) => Task.FromException<UpdateCheckSnapshot>(
                new OperationCanceledException(token)));
        var retentionTimer = new DispatcherTimer { Interval = UpdateCheckFlow.ResultRetention };
        CancellationTokenSource? active = null;
        UpdateCheckConfirmation? pendingConfirmation = null;
        bool userCancelled = false, pendingClose = false;
        UpdateChannel Channel() => beta.IsChecked == true ? UpdateChannel.Beta : UpdateChannel.Stable;
        void Discard(string statusText)
        {
            retentionTimer.Stop(); flow.Clear();
            pendingConfirmation = null;
            confirmPanel.Visibility = Visibility.Collapsed;
            output.Text = "Nenhum resultado retido nesta janela. A versão disponível é desconhecida.";
            status.Text = statusText;
        }
        retentionTimer.Tick += (_, _) => Discard("Resultado expirado e descartado; nada foi salvo.");
        void ChannelChanged()
        {
            if (active is not null) return;
            Discard("Canal alterado: confirmação invalidada e resultado descartado.");
            run.IsEnabled = true;
        }
        stable.Checked += (_, _) => ChannelChanged();
        beta.Checked += (_, _) => ChannelChanged();
        run.Click += (_, _) =>
        {
            if (active is not null) return;
            Discard("");
            run.IsEnabled = false;
            scopeText.Text = string.Join("\n", UpdateCheckUi.ScopeLines(Channel()).Select(l => "· " + l));
            pendingConfirmation = flow.CreateConfirmation(Channel());
            confirmPanel.Visibility = Visibility.Visible;
            status.Text = "Leia o escopo e confirme para verificar; a confirmação expira em 2 minutos.";
        };
        back.Click += (_, _) =>
        {
            pendingConfirmation = null;
            flow.InvalidateConfirmation();
            confirmPanel.Visibility = Visibility.Collapsed;
            run.IsEnabled = true;
            status.Text = "Verificação não feita; nenhuma fonte consultada.";
        };
        confirm.Click += async (_, _) =>
        {
            if (active is not null) return;
            var confirmation = pendingConfirmation;
            pendingConfirmation = null;
            confirmPanel.Visibility = Visibility.Collapsed;
            if (confirmation is null
                || DateTimeOffset.UtcNow - confirmation.ConfirmadoEm > UpdateCheckFlow.ConfirmationValidity)
            {
                flow.InvalidateConfirmation();
                run.IsEnabled = true;
                status.Text = "Confirmação de escopo expirada. Abra a verificação novamente para reler o escopo.";
                return;
            }
            using var source = new CancellationTokenSource();
            active = source; userCancelled = false;
            run.IsEnabled = confirm.IsEnabled = back.IsEnabled = close.IsEnabled = stable.IsEnabled = beta.IsEnabled = false;
            cancel.IsEnabled = true;
            status.Text = "Verificando somente leitura…";
            output.Text = "Verificação em andamento; nenhum resultado publicado ainda.";
            try
            {
                var result = await flow.RunAsync(confirmation, Channel(), source.Token);
                if (result is not null)
                {
                    output.Text = string.Join("\n", UpdateCheckUi.ResultLines(result, DateTimeOffset.UtcNow));
                    status.Text = "Verificação concluída. Resultado temporário por até 5 minutos.";
                    retentionTimer.Stop(); retentionTimer.Start();
                }
                else
                {
                    output.Text = "Nenhum resultado publicado. A versão disponível é desconhecida.";
                    status.Text = "Verificação sem resultado publicado.";
                }
            }
            catch (OperationCanceledException)
            {
                output.Text = "Nenhum resultado publicado. A versão disponível é desconhecida.";
                status.Text = userCancelled ? "Verificação cancelada." : "Verificação interrompida.";
            }
            catch (Exception)
            {
                output.Text = "Verificação indisponível. Nenhuma conclusão sobre versão é extraída.";
                status.Text = "Verificação indisponível.";
            }
            finally
            {
                active = null;
                run.IsEnabled = confirm.IsEnabled = back.IsEnabled = close.IsEnabled = stable.IsEnabled = beta.IsEnabled = true;
                cancel.IsEnabled = false;
                if (pendingClose) { pendingClose = false; Close(); }
            }
        };
        cancel.Click += (_, _) => { userCancelled = true; cancel.IsEnabled = false; active?.Cancel(); status.Text = "Cancelamento solicitado."; };
        Closing += (_, e) =>
        {
            if (active is not null)
            {
                e.Cancel = true; pendingClose = true; userCancelled = true;
                cancel.IsEnabled = false; active.Cancel();
                status.Text = "Cancelamento solicitado; a janela fecha quando a verificação terminar.";
            }
            else
            {
                retentionTimer.Stop();
                pendingConfirmation = null;
                output.Text = ""; status.Text = "";
                flow.Clear(); flow.Dispose();
            }
        };
        close.Click += (_, _) => Close();
        Content = new ScrollViewer { Content = panel, VerticalScrollBarVisibility = ScrollBarVisibility.Auto };
        SentinelTheme.Apply(this, dark);
        if (dark && !SystemParameters.HighContrast)
        {
            Background = new SolidColorBrush(Color.FromRgb(16, 28, 41)); Foreground = new SolidColorBrush(Color.FromRgb(235, 245, 255));
            output.Background = new SolidColorBrush(Color.FromRgb(29, 47, 65)); output.Foreground = Foreground;
            stable.Foreground = beta.Foreground = Foreground;
            if (owner.TryFindResource("ToolbarButtonStyle") is Style style)
                foreach (var button in new[] { run, confirm, back, cancel, close }) button.Style = style;
        }
    }
}
