using System.Diagnostics;
using System.IO;
using System.Windows;
using System.Windows.Controls;

namespace SentinelCore.Desktop;

// DESK-26: janela do atualizador real. Nada roda ao abrir. Etapa 1:
// consentimento explicito para consultar as releases oficiais no
// GitHub. Etapa 2 (so se houver versao maior): consentimento separado
// para baixar o instalador, conferir o SHA-256 e abrir o instalador.
// Sem downgrade, sem verificacao automatica, sem token.
internal sealed class UpdateRealWindow : Window
{
    internal UpdateRealWindow(Window owner, bool dark, UpdateCandidate? initialCandidate = null)
    {
        Owner = owner;
        Title = "SentinelCore · Atualizações";
        Width = 640; Height = 600; MinWidth = 440; MinHeight = 380;
        ShowInTaskbar = false;
        WindowStartupLocation = WindowStartupLocation.CenterOwner;
        var panel = new StackPanel { Margin = new Thickness(20) };
        Content = new ScrollViewer { Content = panel, VerticalScrollBarVisibility = ScrollBarVisibility.Auto };
        SentinelTheme.Apply(this, dark);
        void Label(string text, bool heading = false) => panel.Children.Add(new TextBlock
        {
            Text = text, TextWrapping = TextWrapping.Wrap,
            FontWeight = heading ? FontWeights.SemiBold : FontWeights.Normal,
            Margin = new Thickness(0, 4, 0, 8)
        });
        var installed = UpdateProduction.InstalledVersionHere();
        Label("Atualizações do SentinelCore", true);
        Label(installed is null
            ? "Versão instalada não identificada neste pacote; a verificação fica indisponível. Nenhuma conclusão é extraída."
            : $"Versão instalada: {installed}. Fonte oficial: github.com/{UpdateCatalogue.OfficialRepository} (releases).");
        Label("Ao verificar, o aplicativo consulta somente a lista pública de releases no GitHub. " +
              "Nenhum dado do computador é enviado. Nada é baixado ou instalado nesta etapa.");
        var check = new Button
        {
            Content = "Verificar atualizações agora", IsEnabled = installed is not null,
            Padding = new Thickness(10, 6, 10, 6), Margin = new Thickness(0, 3, 0, 3)
        };
        var status = new TextBlock { TextWrapping = TextWrapping.Wrap, Margin = new Thickness(0, 4, 0, 8) };
        var install = new Button
        {
            Content = "Baixar, conferir SHA-256 e instalar…", IsEnabled = false,
            Padding = new Thickness(10, 6, 10, 6), Margin = new Thickness(0, 3, 0, 3)
        };
        var close = new Button
        {
            Content = "Fechar", Padding = new Thickness(10, 6, 10, 6), Margin = new Thickness(0, 3, 0, 3)
        };
        panel.Children.Add(check);
        panel.Children.Add(status);
        var noticePrefs = UpdateNotice.Load(UpdateNotice.ProductionPrefsPath());
        var notice = new CheckBox
        {
            Content = "Avisar quando houver nova versão (consulta no máximo 1x por dia ao abrir; nada é baixado automaticamente)",
            IsChecked = noticePrefs.Enabled,
            Margin = new Thickness(0, 3, 0, 8)
        };
        notice.Checked += (_, _) => UpdateNotice.Save(UpdateNotice.ProductionPrefsPath(),
            UpdateNotice.Load(UpdateNotice.ProductionPrefsPath()) with { Enabled = true });
        notice.Unchecked += (_, _) => UpdateNotice.Save(UpdateNotice.ProductionPrefsPath(),
            UpdateNotice.Load(UpdateNotice.ProductionPrefsPath()) with { Enabled = false });
        panel.Children.Add(notice);
        Label("Se houver versão mais nova, o instalador oficial é baixado e o SHA-256 é conferido " +
              "contra o SHA256SUMS.txt da própria release antes de qualquer execução. " +
              "Versões iguais ou mais antigas nunca são instaladas (sem downgrade). " +
              "O instalador não é assinado digitalmente; o Windows pode exibir o aviso do SmartScreen.");
        panel.Children.Add(install);
        panel.Children.Add(close);
        close.Click += (_, _) => Close();

        UpdateCandidate? candidate = initialCandidate;
        if (candidate is not null)
        {
            status.Text = $"Nova versão disponível: {candidate.Version} " +
                          $"(instalador de {candidate.SetupSize / (1024 * 1024)} MB).\n{candidate.Notes}";
            install.IsEnabled = true;
        }
        check.Click += async (_, _) =>
        {
            check.IsEnabled = false; install.IsEnabled = false; candidate = null;
            status.Text = "Consultando releases oficiais no GitHub…";
            try
            {
                candidate = await UpdateProduction.CheckAsync(installed!, CancellationToken.None);
                if (candidate is null)
                {
                    status.Text = "Nenhuma versão mais nova encontrada nas releases oficiais consultadas, " +
                                  "ou a consulta ficou indisponível. Nada foi baixado.";
                }
                else
                {
                    status.Text = $"Nova versão disponível: {candidate.Version} " +
                                  $"(instalador de {candidate.SetupSize / (1024 * 1024)} MB).\n{candidate.Notes}";
                    install.IsEnabled = true;
                }
            }
            catch (Exception ex)
            {
                status.Text = "Verificação indisponível: " + ex.Message + " Nada foi baixado.";
            }
            finally { check.IsEnabled = true; }
        };
        install.Click += async (_, _) =>
        {
            if (candidate is null) return;
            var confirm = SentinelDialog.Show(this,
                $"Baixar o instalador oficial {candidate.Version}, conferir o SHA-256 e abri-lo?\n\n" +
                "O SentinelCore será fechado para o instalador substituir os arquivos. " +
                "Se o hash divergir, o download é apagado e nada é executado.",
                "Confirmar atualização", MessageBoxButton.OKCancel, MessageBoxImage.Question);
            if (confirm != MessageBoxResult.OK) return;
            install.IsEnabled = false; check.IsEnabled = false;
            status.Text = "Baixando e conferindo o SHA-256…";
            try
            {
                var directory = Path.Combine(
                    Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData),
                    "SentinelCore", "Atualizacoes", candidate.Version);
                var setup = await UpdateProduction.DownloadVerifiedAsync(candidate, directory, CancellationToken.None);
                if (setup is null)
                {
                    status.Text = "Download recusado: tamanho ou SHA-256 divergente, ou fonte indisponível. " +
                                  "Nada foi executado.";
                    install.IsEnabled = true; check.IsEnabled = true;
                    return;
                }
                // Re-hash imediatamente antes de executar (anti-troca).
                if (!UpdateProduction.ReverifySetup(setup))
                {
                    status.Text = "Instalador divergiu na re-conferencia e foi apagado. Nada foi executado.";
                    install.IsEnabled = true; check.IsEnabled = true;
                    return;
                }
                status.Text = "SHA-256 conferido. Abrindo o instalador…";
                Process.Start(new ProcessStartInfo(setup.Path) { UseShellExecute = true });
                owner.Close();
                Close();
            }
            catch (Exception ex)
            {
                status.Text = "Atualização indisponível: " + ex.Message + " Nada foi executado.";
                install.IsEnabled = true; check.IsEnabled = true;
            }
        };
    }
}
