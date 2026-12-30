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
        // AUD-40 (DESK-67): cancelar de verdade. Fechar a janela ou
        // clicar Cancelar interrompe consulta/download; instalador
        // nunca abre depois de cancelar/fechar.
        var cancel = new Button
        {
            Content = "Cancelar", IsEnabled = false,
            Padding = new Thickness(10, 6, 10, 6), Margin = new Thickness(0, 3, 0, 3)
        };
        CancellationTokenSource? active = null;
        var windowClosed = false;
        cancel.Click += (_, _) => active?.Cancel();
        Closing += (_, _) => { windowClosed = true; active?.Cancel(); };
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
        Label("Se você abriu a versão portátil (ZIP), instalar aqui troca para a " +
              "versão instalada neste computador; a pasta portátil não é atualizada.");
        panel.Children.Add(install);
        panel.Children.Add(cancel);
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
            if (active is not null) return;
            check.IsEnabled = false; install.IsEnabled = false; candidate = null;
            status.Text = "Consultando releases oficiais no GitHub… Você pode cancelar.";
            using var source = new CancellationTokenSource();
            active = source; cancel.IsEnabled = true;
            try
            {
                candidate = await UpdateProduction.CheckAsync(installed!, source.Token);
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
            catch (OperationCanceledException)
            {
                candidate = null;
                if (!windowClosed)
                    status.Text = "Verificação cancelada. Nada foi baixado.";
            }
            catch (Exception ex)
            {
                status.Text = "Verificação indisponível. " +
                    FriendlyError.Describe(ex) + " Nada foi baixado.";
            }
            finally
            {
                active = null; cancel.IsEnabled = false;
                if (!windowClosed) check.IsEnabled = true;
            }
        };
        install.Click += async (_, _) =>
        {
            if (candidate is null) return;
            var confirm = SentinelDialog.Show(this,
                $"Baixar o instalador oficial {candidate.Version}, conferir o SHA-256 e abri-lo?\n\n" +
                "O SentinelCore será fechado para o instalador substituir os arquivos. " +
                "Se o hash divergir, o download é apagado e nada é executado.",
                "Confirmar atualização", MessageBoxButton.OKCancel, MessageBoxImage.Question);
            if (confirm != MessageBoxResult.OK || active is not null) return;
            install.IsEnabled = false; check.IsEnabled = false;
            var setupSize = candidate.SetupSize;
            var totalMb = Math.Max(1, setupSize / (1024 * 1024));
            status.Text = $"Baixando o instalador (0 de {totalMb} MB)… " +
                          "Você pode cancelar; nada é executado até o SHA-256 conferir.";
            using var source = new CancellationTokenSource();
            active = source; cancel.IsEnabled = true;
            var lastMb = -1L;
            var progress = new Progress<long>(done =>
            {
                var mb = done / (1024 * 1024);
                if (mb == lastMb || windowClosed) return;
                lastMb = mb;
                var pct = setupSize <= 0 ? 0
                    : Math.Min(100, done * 100 / setupSize);
                status.Text = $"Baixando o instalador ({mb} de {totalMb} MB, {pct}%)… " +
                              "Você pode cancelar; nada é executado até o SHA-256 conferir.";
            });
            try
            {
                var directory = Path.Combine(
                    Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData),
                    "SentinelCore", "Atualizacoes", candidate.Version);
                var setup = await UpdateProduction.DownloadVerifiedAsync(
                    candidate, directory, source.Token, progress);
                if (setup is null)
                {
                    status.Text = "Download recusado: tamanho ou SHA-256 divergente, ou fonte indisponível. " +
                                  "Nada foi executado.";
                    install.IsEnabled = true; check.IsEnabled = true;
                    return;
                }
                // Cancelar/fechar durante o download nunca abre o
                // instalador depois (AUD-40), mesmo se ele já baixou.
                if (source.IsCancellationRequested || windowClosed)
                {
                    if (!windowClosed)
                    {
                        status.Text = "Atualização cancelada. Nada foi executado.";
                        install.IsEnabled = true; check.IsEnabled = true;
                    }
                    return;
                }
                // Re-hash imediatamente antes de executar (anti-troca).
                if (!UpdateProduction.ReverifySetup(setup))
                {
                    status.Text = "Instalador divergiu na re-conferencia e foi apagado. Nada foi executado.";
                    install.IsEnabled = true; check.IsEnabled = true;
                    return;
                }
                if (source.IsCancellationRequested || windowClosed) return;
                status.Text = "SHA-256 conferido. Abrindo o instalador…";
                Process.Start(new ProcessStartInfo(setup.Path) { UseShellExecute = true });
                owner.Close();
                Close();
            }
            catch (OperationCanceledException)
            {
                if (!windowClosed)
                {
                    status.Text = "Atualização cancelada. Nada foi executado.";
                    install.IsEnabled = true; check.IsEnabled = true;
                }
            }
            catch (Exception ex)
            {
                if (!windowClosed)
                {
                    status.Text = "Atualização indisponível. " +
                        FriendlyError.Describe(ex) + " Nada foi executado.";
                    install.IsEnabled = true; check.IsEnabled = true;
                }
            }
            finally { active = null; cancel.IsEnabled = false; }
        };
    }
}
