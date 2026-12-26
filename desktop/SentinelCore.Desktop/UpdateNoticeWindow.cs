using System.Windows;
using System.Windows.Controls;

namespace SentinelCore.Desktop;

// DESK-50: popup somente informativo de nova versao. Nenhum botao
// baixa ou instala: "Atualizar agora" apenas abre a janela de
// atualizacoes com a candidata ja consultada, onde o fluxo de duas
// etapas (confirmar, baixar, conferir SHA-256, abrir instalador)
// continua exigindo o gesto do usuario.
internal enum UpdateNoticeChoice { Later, UpdateNow, DismissVersion }

internal sealed class UpdateNoticeWindow : Window
{
    internal UpdateNoticeChoice Choice { get; private set; } = UpdateNoticeChoice.Later;

    internal UpdateNoticeWindow(Window owner, string installed, UpdateCandidate candidate)
    {
        Owner = owner;
        Title = "SentinelCore · Nova versão disponível";
        Width = 520; Height = 340; MinWidth = 420; MinHeight = 300;
        ShowInTaskbar = false;
        WindowStartupLocation = WindowStartupLocation.CenterOwner;
        var panel = new StackPanel { Margin = new Thickness(20) };
        Content = new ScrollViewer { Content = panel, VerticalScrollBarVisibility = ScrollBarVisibility.Auto };
        SentinelTheme.Apply(this, SentinelTheme.CurrentDark);
        void Label(string text, bool heading = false) => panel.Children.Add(new TextBlock
        {
            Text = text, TextWrapping = TextWrapping.Wrap,
            FontWeight = heading ? FontWeights.SemiBold : FontWeights.Normal,
            Margin = new Thickness(0, 4, 0, 8)
        });
        Label("Nova versão do SentinelCore disponível", true);
        Label($"Versão instalada: {installed}. Nova versão: {candidate.Version} " +
              $"(instalador oficial de {candidate.SetupSize / (1024 * 1024)} MB).");
        if (!string.IsNullOrWhiteSpace(candidate.Notes)) Label(candidate.Notes);
        Label("Nada foi baixado ou instalado. \"Atualizar agora\" abre a janela de " +
              "atualizações para você confirmar, baixar e conferir o SHA-256 antes " +
              "de qualquer execução. O instalador não é assinado digitalmente; o " +
              "Windows pode exibir o aviso do SmartScreen.");
        var buttons = new StackPanel { Orientation = Orientation.Horizontal };
        Button Make(string text, UpdateNoticeChoice choice)
        {
            var button = new Button
            {
                Content = text, Padding = new Thickness(10, 6, 10, 6),
                Margin = new Thickness(0, 3, 8, 3)
            };
            button.Click += (_, _) => { Choice = choice; Close(); };
            buttons.Children.Add(button);
            return button;
        }
        Make("Atualizar agora", UpdateNoticeChoice.UpdateNow);
        Make("Depois", UpdateNoticeChoice.Later);
        Make("Não mostrar esta versão", UpdateNoticeChoice.DismissVersion);
        panel.Children.Add(buttons);
    }
}
