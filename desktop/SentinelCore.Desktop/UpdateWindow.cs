using System.Reflection;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Media;

namespace SentinelCore.Desktop;

// Preview only: no HTTP, download, installer, persistence or elevation.
internal sealed class UpdateWindow : Window
{
    internal UpdateWindow(Window owner, bool dark)
    {
        Owner = owner; Title = "SentinelCore · Atualizações"; Width = 620; Height = 590;
        MinWidth = 440; MinHeight = 380; ShowInTaskbar = false; WindowStartupLocation = WindowStartupLocation.CenterOwner;
        var panel = new StackPanel { Margin = new Thickness(20) };
        void Label(string text) => panel.Children.Add(new TextBlock { Text = text, TextWrapping = TextWrapping.Wrap, Margin = new Thickness(0,4,0,8) });
        Label("Atualizações do aplicativo · prévia offline");
        Label("Compilação de desenvolvimento: " + (Assembly.GetExecutingAssembly().GetName().Version?.ToString() ?? "indisponível") + ". Versão pública ainda não atribuída.");
        Label("Repositório oficial previsto: " + UpdateCatalogue.OfficialRepository + ". Nenhuma consulta externa habilitada.");
        Label("Simulação com versão fictícia instalada: " + UpdatePreview.FixtureInstalled);
        var stable = new RadioButton { Content = "Canal estável", IsChecked = true, GroupName = "update-channel", Margin = new Thickness(0,4,0,4) };
        var beta = new RadioButton { Content = "Canal beta (inclui versões estáveis)", GroupName = "update-channel", Margin = new Thickness(0,4,0,8) };
        panel.Children.Add(stable); panel.Children.Add(beta);
        var output = new TextBox { IsReadOnly = true, TextWrapping = TextWrapping.Wrap, Height = 125, VerticalScrollBarVisibility = ScrollBarVisibility.Auto, Margin = new Thickness(0,8,0,8) };
        const string empty = "Nenhuma simulação executada. A versão real disponível é desconhecida.";
        output.Text = empty;
        stable.Checked += (_, _) => output.Text = empty;
        beta.Checked += (_, _) => output.Text = empty;
        var buttons = new List<Button>();
        void AddButton(string caption, Action action)
        {
            var b = new Button { Content = caption, Padding = new Thickness(10,6,10,6), Margin = new Thickness(0,3,0,3) };
            b.Click += (_, _) => action(); panel.Children.Add(b); buttons.Add(b);
        }
        void Check(int scenario)
        {
            output.Text = empty;
            var result = UpdatePreview.Check(scenario, beta.IsChecked == true ? UpdateChannel.Beta : UpdateChannel.Stable);
            output.Text = result.State switch
            {
                "nova_versao" => "SIMULAÇÃO: nova versão " + result.Version + "\n" + result.Notes + "\nNenhum pacote autorizado.",
                "sem_nova_versao" => "SIMULAÇÃO: nenhuma versão mais recente no catálogo fictício deste canal.",
                _ => "SIMULAÇÃO: consulta indisponível. Não é possível afirmar que o aplicativo esteja atualizado."
            };
        }
        AddButton("Simular consulta — catálogo de exemplo", () => Check(0));
        AddButton("Simular sem versão mais recente", () => Check(1));
        AddButton("Simular consulta indisponível", () => Check(2));
        panel.Children.Add(output);
        Label("A consulta real, a verificação automática, o download e a instalação serão habilitados somente após os gates de distribuição e confiança. Nenhum arquivo será baixado ou alterado por esta janela.");
        AddButton("Fechar", Close);
        Content = new ScrollViewer { Content = panel, VerticalScrollBarVisibility = ScrollBarVisibility.Auto };
        System.Windows.Automation.AutomationProperties.SetName(output, "Resultado da simulação de atualizações");
        if (dark && !SystemParameters.HighContrast)
        {
            Background = new SolidColorBrush(Color.FromRgb(16,28,41)); Foreground = new SolidColorBrush(Color.FromRgb(235,245,255));
            output.Background = new SolidColorBrush(Color.FromRgb(29,47,65)); output.Foreground = Foreground;
            stable.Foreground = beta.Foreground = Foreground;
            if (owner.TryFindResource("ToolbarButtonStyle") is Style style) foreach (var button in buttons) button.Style = style;
        }
    }
}
