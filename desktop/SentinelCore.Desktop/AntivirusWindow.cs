using System.Diagnostics;
using System.IO;
using System.Windows;
using System.Windows.Controls;
using Microsoft.Win32;

namespace SentinelCore.Desktop;

// DESK-28: user-chosen file scan with local rules and reversible
// quarantine. Nothing runs on open; complements Defender.
internal sealed class AntivirusWindow : Window
{
    internal AntivirusWindow(Window? owner, CancellationToken lifetime, bool dark, string? initialPath = null)
    {
        if (owner is not null) Owner = owner;
        Title = "SentinelCore · Antivírus · Vistoria de arquivos";
        Width = 720; Height = 640; MinWidth = 460; MinHeight = 400;
        ShowInTaskbar = owner is null;
        WindowStartupLocation = owner is null
            ? WindowStartupLocation.CenterScreen : WindowStartupLocation.CenterOwner;
        var panel = new StackPanel { Margin = new Thickness(20) };
        void Label(string text, bool heading = false) => panel.Children.Add(new TextBlock
        { Text = text, TextWrapping = TextWrapping.Wrap,
          FontWeight = heading ? FontWeights.SemiBold : FontWeights.Normal,
          Margin = new Thickness(0, 4, 0, 8) });
        Label("Vistoria antivírus de arquivos escolhidos", true);
        Label("Escolha arquivos para conferir SHA-256 e regras locais (executável disfarçado, extensão dupla, padrões de download/execução). Nada é executado; rede só nos botões opcionais por gesto (feed baixa sem enviar dados; reputação envia somente o SHA-256 após confirmação, nunca o arquivo). Sem sinais não é garantia de arquivo limpo; o Defender continua sendo a proteção principal. Arquivo suspeito pode ir para quarentena reversível, com Desfazer.");
        var choose = new Button { Content = "Escolher arquivos e vistoriar…", Padding = new Thickness(10, 6, 10, 6), Margin = new Thickness(0, 3, 0, 3) };
        var result = new TextBlock { TextWrapping = TextWrapping.Wrap, Margin = new Thickness(0, 4, 0, 8),
            Text = "Nenhuma vistoria feita nesta janela ainda." };
        var chooseFolder = new Button { Content = "Escolher pasta e varrer…", Padding = new Thickness(10, 6, 10, 6), Margin = new Thickness(0, 3, 0, 3) };
        var systemScan = new Button { Content = "Varredura completa do sistema (escolhida, com limites)…", Padding = new Thickness(10, 6, 10, 6), Margin = new Thickness(0, 3, 0, 3) };
        var cancelScan = new Button { Content = "Cancelar varredura do sistema", IsEnabled = false, Padding = new Thickness(10, 6, 10, 6), Margin = new Thickness(0, 3, 0, 3) };
        var quarantine = new Button { Content = "Mover sinalizados para quarentena reversível", IsEnabled = false, Padding = new Thickness(10, 6, 10, 6), Margin = new Thickness(0, 3, 0, 3) };
        var undo = new Button { Content = "Desfazer quarentena", IsEnabled = false, Padding = new Thickness(10, 6, 10, 6), Margin = new Thickness(0, 3, 0, 3) };
        var realtime = new Button { Content = "Tempo real em todo o sistema (opcional): alternar", Padding = new Thickness(10, 6, 10, 6), Margin = new Thickness(0, 3, 0, 3) };
        var monitor = new Button { Content = "Monitorar Downloads (opcional): desligado", Padding = new Thickness(10, 6, 10, 6), Margin = new Thickness(0, 3, 0, 3) };
        var active = new Button { Content = "Processos ativos sinalizados…", Padding = new Thickness(10, 6, 10, 6), Margin = new Thickness(0, 3, 0, 3) };
        var schedule = new Button { Content = "Varredura agendada semanal de Downloads (opcional): alternar", Padding = new Thickness(10, 6, 10, 6), Margin = new Thickness(0, 3, 0, 3) };
        var ransomwareBackup = new Button { Content = "Proteção ransomware: escolher pasta e criar backup versionado…", Padding = new Thickness(10, 6, 10, 6), Margin = new Thickness(0, 3, 0, 3) };
        var ransomwareCheck = new Button { Content = "Proteção ransomware: verificar alterações suspeitas da pasta…", Padding = new Thickness(10, 6, 10, 6), Margin = new Thickness(0, 3, 0, 3) };
        var ransomwareRestore = new Button { Content = "Proteção ransomware: restaurar último backup da pasta…", Padding = new Thickness(10, 6, 10, 6), Margin = new Thickness(0, 3, 0, 3) };
        var ransomwareExternal = new Button { Content = "Proteção ransomware: backup externo (escolher pasta e destino)…", Padding = new Thickness(10, 6, 10, 6), Margin = new Thickness(0, 3, 0, 3) };
        var ransomwareExternalRestore = new Button { Content = "Proteção ransomware: restaurar backup externo…", Padding = new Thickness(10, 6, 10, 6), Margin = new Thickness(0, 3, 0, 3) };
        var quarantineManager = new Button { Content = "Quarentena gerenciável: listar, restaurar ou excluir…", Padding = new Thickness(10, 6, 10, 6), Margin = new Thickness(0, 3, 0, 3) };
        var urlBox = new TextBox { Margin = new Thickness(0, 3, 0, 3),
            ToolTip = "Cole um link recebido para conferir antes de abrir" };
        var urlCheck = new Button { Content = "Navegação segura: conferir link colado…", Padding = new Thickness(10, 6, 10, 6), Margin = new Thickness(0, 3, 0, 3) };
        var urlOpen = new Button { Content = "Abrir link conferido no navegador…", IsEnabled = false, Padding = new Thickness(10, 6, 10, 6), Margin = new Thickness(0, 3, 0, 3) };
        var emailBox = new TextBox { Margin = new Thickness(0, 3, 0, 3), Height = 80,
            AcceptsReturn = true, TextWrapping = TextWrapping.Wrap,
            VerticalScrollBarVisibility = ScrollBarVisibility.Auto,
            ToolTip = "Cole o e-mail recebido (cabeçalhos e corpo) para conferir localmente" };
        var emailCheck = new Button { Content = "Proteção de e-mail: conferir e-mail colado…", Padding = new Thickness(10, 6, 10, 6), Margin = new Thickness(0, 3, 0, 3) };
        var emailFile = new Button { Content = "Proteção de e-mail: escolher arquivo .eml e analisar anexos…", Padding = new Thickness(10, 6, 10, 6), Margin = new Thickness(0, 3, 0, 3) };
        var feedUpdate = new Button { Content = "Feed de assinaturas: atualizar agora (só por gesto)…", Padding = new Thickness(10, 6, 10, 6), Margin = new Thickness(0, 3, 0, 3) };
        var feedStatus = new TextBlock { TextWrapping = TextWrapping.Wrap, Margin = new Thickness(0, 4, 0, 8),
            Text = SignatureFeed.DescribeStatus(SignatureFeed.LoadStatus(SignatureFeed.ProductionFeedPath())) };
        var reputation = new Button { Content = "Reputação de rede (opcional, só por gesto): escolher arquivo…", Padding = new Thickness(10, 6, 10, 6), Margin = new Thickness(0, 3, 0, 3) };
        var advanced = new Button { Content = "Central avançada: exclusões, menu do Explorador, agendamento e retenção…", Padding = new Thickness(10, 6, 10, 6), Margin = new Thickness(0, 3, 0, 3) };
        advanced.Click += (_, _) => new AdvancedMaintenanceWindow(this, lifetime, dark, "antivirus").ShowDialog();
        var close = new Button { Content = "Fechar", Padding = new Thickness(10, 6, 10, 6), Margin = new Thickness(0, 3, 0, 3) };
        panel.Children.Add(choose); panel.Children.Add(chooseFolder); panel.Children.Add(systemScan); panel.Children.Add(cancelScan); panel.Children.Add(result);
        panel.Children.Add(quarantine); panel.Children.Add(undo); panel.Children.Add(active); panel.Children.Add(realtime); panel.Children.Add(monitor); panel.Children.Add(schedule); panel.Children.Add(ransomwareBackup); panel.Children.Add(ransomwareCheck); panel.Children.Add(ransomwareRestore); panel.Children.Add(ransomwareExternal); panel.Children.Add(ransomwareExternalRestore); panel.Children.Add(quarantineManager); panel.Children.Add(urlBox); panel.Children.Add(urlCheck); panel.Children.Add(urlOpen); panel.Children.Add(emailBox); panel.Children.Add(emailCheck); panel.Children.Add(emailFile); panel.Children.Add(feedUpdate); panel.Children.Add(feedStatus); panel.Children.Add(reputation); panel.Children.Add(advanced); panel.Children.Add(close);
        var flagged = new List<(string Path, AntivirusScanResult Scan)>();
        Content = new ScrollViewer { Content = panel, VerticalScrollBarVisibility = ScrollBarVisibility.Auto };
        SentinelTheme.Apply(this, dark);
        if (!string.IsNullOrWhiteSpace(initialPath))
            Loaded += async (_, _) =>
            {
                try
                {
                    if (Directory.Exists(initialPath))
                    {
                        var folder = await Task.Run(() =>
                            AntivirusScan.ScanFolderProduction(initialPath, lifetime));
                        result.Text = $"Análise pelo Explorador: {folder.Scanned} arquivo(s), " +
                            $"{folder.Flagged.Length} sinalizado(s)" +
                            (folder.Truncated ? " (parcial)." : ".") +
                            (folder.Flagged.Length == 0
                                ? "\nSem sinais nas regras locais; não é garantia de limpo."
                                : "\n" + string.Join("\n", folder.Flagged.Select(f =>
                                    $"• {f.Scan.Name} — {f.Scan.Verdict}")));
                        flagged.AddRange(folder.Flagged);
                    }
                    else
                    {
                        var scan = await Task.Run(() =>
                            AntivirusScan.ScanProduction(initialPath, lifetime));
                        result.Text = scan.Accepted
                            ? $"Análise pelo Explorador: {scan.Name} — {scan.Verdict} · SHA-256 {scan.Sha256}" +
                              (scan.Findings.Length == 0 ? "" : "\n" + string.Join("\n",
                                  scan.Findings.Select(f => $"[{f.Severity}] {f.Rule}: {f.Detail}")))
                            : $"Análise indisponível ({scan.State}).";
                        if (scan.Accepted && scan.Verdict != "sem-sinais")
                            flagged.Add((initialPath, scan));
                    }
                    quarantine.IsEnabled = flagged.Count > 0;
                }
                catch { result.Text = "Análise pelo Explorador indisponível."; }
            };

        var sessions = new List<string>();
        choose.Click += async (_, _) =>
        {
            var dialog = new OpenFileDialog { Multiselect = true, Title = "Escolher arquivos para vistoriar" };
            if (dialog.ShowDialog(this) != true) return;
            choose.IsEnabled = false; quarantine.IsEnabled = false; flagged.Clear();
            try
            {
                var lines = new List<string>();
                foreach (var path in dialog.FileNames.Take(32))
                {
                    var scan = await Task.Run(() => AntivirusScan.ScanProduction(path, lifetime));
                    if (!scan.Accepted)
                    { lines.Add($"• {scan.Name}: indisponível ({scan.State})."); continue; }
                    lines.Add($"• {scan.Name} — {scan.Verdict} · {scan.Bytes} bytes · SHA-256 {scan.Sha256}");
                    foreach (var f in scan.Findings)
                        lines.Add($"    [{f.Severity}] {f.Rule}: {f.Detail}");
                    if (scan.Verdict != "sem-sinais") flagged.Add((path, scan));
                }
                result.Text = string.Join("\n", lines);
                quarantine.IsEnabled = flagged.Count > 0;
            }
            catch (OperationCanceledException) { result.Text = "Vistoria cancelada."; }
            finally { choose.IsEnabled = true; }
        };
        chooseFolder.Click += async (_, _) =>
        {
            var dialog = new OpenFolderDialog { Title = "Escolher pasta para varrer" };
            if (dialog.ShowDialog(this) != true) return;
            choose.IsEnabled = false; chooseFolder.IsEnabled = false;
            quarantine.IsEnabled = false; flagged.Clear();
            try
            {
                var folder = await Task.Run(() =>
                    AntivirusScan.ScanFolderProduction(dialog.FolderName, lifetime));
                var lines = new List<string>
                {
                    $"Varredura de pasta: {folder.Scanned} arquivo(s) vistoriado(s), " +
                    $"{folder.Skipped} ignorado(s), {folder.SignatureCount} assinatura(s) local(is)" +
                    (folder.Truncated ? ", limite atingido (resultado parcial)." : ".")
                };
                foreach (var (path, scan) in folder.Flagged)
                {
                    lines.Add($"• {scan.Name} — {scan.Verdict} · SHA-256 {scan.Sha256}");
                    foreach (var f in scan.Findings)
                        lines.Add($"    [{f.Severity}] {f.Rule}: {f.Detail}");
                    flagged.Add((path, scan));
                }
                if (folder.Flagged.Length == 0)
                    lines.Add("Nenhum sinal nas regras/assinaturas locais; isso não é garantia de pasta limpa.");
                result.Text = string.Join("\n", lines);
                quarantine.IsEnabled = flagged.Count > 0;
            }
            catch (OperationCanceledException) { result.Text = "Varredura cancelada."; }
            finally { choose.IsEnabled = true; chooseFolder.IsEnabled = true; }
        };

        CancellationTokenSource? systemCts = null;
        cancelScan.Click += (_, _) => systemCts?.Cancel();
        systemScan.Click += async (_, _) =>
        {
            var roots = AntivirusScan.ProductionSystemRoots();
            if (roots.Length == 0)
            { result.Text = "Nenhuma unidade local fixa pronta encontrada; varredura não iniciada."; return; }
            if (SentinelDialog.Show(this,
                    $"Varrer o sistema nas unidades locais fixas ({string.Join(", ", roots)})?\n\n" +
                    $"Limites: até {AntivirusScan.MaxSystemFiles} arquivos de risco/documento, " +
                    $"profundidade {AntivirusScan.MaxSystemDepth}, {AntivirusScan.MaxSystemEntries} entradas e " +
                    $"{AntivirusScan.MaxSystemBytes >> 30} GiB vistoriados. Links/junções, Lixeira, " +
                    "System Volume Information, Recovery e os dados do SentinelCore (quarentena/backup) são ignorados. " +
                    "Se um limite for atingido, o resultado é parcial e isso será declarado. " +
                    "Nada é executado, enviado, excluído ou movido; quarentena só depois, com sua confirmação. " +
                    "Sem sinais não é garantia de sistema limpo; o Defender continua sendo a proteção principal.",
                    "Confirmar varredura completa do sistema",
                    MessageBoxButton.OKCancel, MessageBoxImage.Question) != MessageBoxResult.OK) return;
            choose.IsEnabled = false; chooseFolder.IsEnabled = false;
            systemScan.IsEnabled = false; quarantine.IsEnabled = false; flagged.Clear();
            systemCts = CancellationTokenSource.CreateLinkedTokenSource(lifetime);
            cancelScan.IsEnabled = true;
            try
            {
                var system = await Task.Run(() => AntivirusScan.ScanSystemProduction(
                    systemCts.Token,
                    (scanned, found) => Dispatcher.Invoke(() =>
                        result.Text = $"Varrendo o sistema… {scanned} arquivo(s) vistoriado(s), {found} sinalizado(s) até agora.")));
                var lines = new List<string>
                {
                    $"Varredura do sistema ({string.Join(", ", system.Roots)}): " +
                    $"{system.Scanned} arquivo(s) vistoriado(s), {system.Skipped} ignorado(s), " +
                    $"{system.Entries} entrada(s) percorrida(s), {system.BytesScanned} bytes, " +
                    $"{system.SignatureCount} assinatura(s) local(is)" +
                    (system.Truncated ? " — LIMITE ATINGIDO: resultado PARCIAL, não cobre todo o sistema." : ".")
                };
                foreach (var (path, scan) in system.Flagged)
                {
                    lines.Add($"• {path} — {scan.Verdict} · SHA-256 {scan.Sha256}");
                    foreach (var f in scan.Findings)
                        lines.Add($"    [{f.Severity}] {f.Rule}: {f.Detail}");
                    flagged.Add((path, scan));
                }
                if (system.FlaggedOverflow > 0)
                    lines.Add($"Mais {system.FlaggedOverflow} arquivo(s) sinalizado(s) além dos {AntivirusScan.MaxFlaggedStored} listados; trate pelo Defender e repita por pastas.");
                if (system.Flagged.Length == 0 && system.FlaggedOverflow == 0)
                    lines.Add("Nenhum sinal nas regras/assinaturas locais; isso não é garantia de sistema limpo.");
                result.Text = string.Join("\n", lines);
                quarantine.IsEnabled = flagged.Count > 0;
            }
            catch (OperationCanceledException) { result.Text = "Varredura do sistema cancelada; resultado parcial não foi presumido como completo."; }
            finally
            {
                cancelScan.IsEnabled = false; systemCts.Dispose(); systemCts = null;
                choose.IsEnabled = true; chooseFolder.IsEnabled = true; systemScan.IsEnabled = true;
            }
        };
        quarantine.Click += async (_, _) =>
        {
            if (SentinelDialog.Show(this,
                    $"Mover {flagged.Count} arquivo(s) sinalizado(s) para quarentena reversível? Nada é excluído; há Desfazer.",
                    "Confirmar quarentena", MessageBoxButton.OKCancel, MessageBoxImage.Warning) != MessageBoxResult.OK)
                return;
            quarantine.IsEnabled = false;
            var lines = new List<string>();
            foreach (var (path, scan) in flagged.ToArray())
            {
                var moved = await Task.Run(() =>
                    AntivirusScan.QuarantineProduction(path, scan.Sha256, lifetime));
                lines.Add(moved.Accepted
                    ? $"• {moved.Name}: em quarentena (sessão {moved.SessionId})."
                    : $"• {moved.Name}: não movido ({moved.State}).");
                if (moved.Accepted && moved.SessionId is not null) sessions.Add(moved.SessionId);
            }
            flagged.Clear(); result.Text = string.Join("\n", lines);
            undo.IsEnabled = sessions.Count > 0;
        };
        undo.Click += async (_, _) =>
        {
            undo.IsEnabled = false;
            var lines = new List<string>();
            foreach (var session in sessions.ToArray())
            {
                var restored = await Task.Run(() => AntivirusScan.UndoProduction(session, lifetime));
                lines.Add(restored.Accepted
                    ? $"• {restored.Name}: restaurado."
                    : $"• Sessão {session}: não restaurado ({restored.State}).");
                if (restored.Accepted) sessions.Remove(session);
            }
            result.Text = string.Join("\n", lines);
            undo.IsEnabled = sessions.Count > 0;
        };

        active.Click += async (_, _) =>
        {
            active.IsEnabled = false;
            try
            {
                var flaggedProcesses = await Task.Run(() =>
                    ActiveProcessQuarantine.ListFlaggedProduction(lifetime));
                if (flaggedProcesses.Length == 0)
                { result.Text = "Nenhum processo ativo sinalizado pelas regras locais; isso não é garantia de sistema limpo."; return; }
                foreach (var proc in flaggedProcesses)
                {
                    var answer = SentinelDialog.Show(this,
                        $"Processo ativo sinalizado: {proc.Name} (PID {proc.Pid}) — {proc.Scan.Verdict}.\n{proc.Path}\n\nEncerrar somente este processo escolhido e mover o executável para quarentena reversível? Trabalho não salvo desse processo pode ser perdido e processos filhos podem encerrar ou continuar. Nada é excluído; há Desfazer do arquivo, não do trabalho perdido. Cancelar mantém o processo rodando.",
                        "Confirmar quarentena de processo ativo",
                        MessageBoxButton.OKCancel, MessageBoxImage.Warning);
                    if (answer != MessageBoxResult.OK) continue;
                    var moved = await Task.Run(() =>
                        ActiveProcessQuarantine.QuarantineChosenProduction(proc, true, lifetime));
                    result.Text = moved.Accepted
                        ? $"• {moved.Name}: encerrado e em quarentena (sessão {moved.SessionId})."
                        : $"• {moved.Name}: não removido ({moved.State}).";
                    if (moved.Accepted && moved.SessionId is not null)
                    { sessions.Add(moved.SessionId); undo.IsEnabled = true; }
                }
            }
            catch (OperationCanceledException) { result.Text = "Vistoria de processos cancelada."; }
            finally { active.IsEnabled = true; }
        };
        DownloadsWatcher? watcher = null;
        monitor.Click += (_, _) =>
        {
            if (watcher is not null)
            {
                watcher.Dispose(); watcher = null;
                monitor.Content = "Monitorar Downloads (opcional): desligado";
                result.Text = "Monitoramento de Downloads desligado.";
                return;
            }
            var downloads = DownloadsMonitorCore.ProductionDownloadsPath();
            if (downloads is null)
            {
                result.Text = "Pasta Downloads não encontrada; monitoramento não ligado.";
                return;
            }
            watcher = new DownloadsWatcher(downloads,
                alert => Dispatcher.Invoke(() =>
                {
                    var findings = string.Join("\n", alert.Scan.Findings.Select(
                        f => $"[{f.Severity}] {f.Rule}: {f.Detail}"));
                    var answer = SentinelDialog.Show(this,
                        $"Arquivo sinalizado em Downloads: {alert.Scan.Name} — {alert.Scan.Verdict}.\n{findings}\n\nMover para quarentena reversível? Nada é excluído; há Desfazer. Cancelar mantém o arquivo onde está.",
                        "SentinelCore · Alerta em Downloads",
                        MessageBoxButton.OKCancel, MessageBoxImage.Warning);
                    if (answer != MessageBoxResult.OK)
                    {
                        result.Text = $"Alerta em Downloads: {alert.Scan.Name} mantido no lugar por sua escolha.";
                        return;
                    }
                    _ = Task.Run(() =>
                    {
                        var moved = AntivirusScan.QuarantineProduction(
                            alert.Path, alert.Scan.Sha256, lifetime);
                        Dispatcher.Invoke(() =>
                        {
                            result.Text = moved.Accepted
                                ? $"• {moved.Name}: em quarentena (sessão {moved.SessionId})."
                                : $"• {moved.Name}: não movido ({moved.State}).";
                            if (moved.Accepted && moved.SessionId is not null)
                            {
                                sessions.Add(moved.SessionId);
                                undo.IsEnabled = true;
                            }
                        });
                    });
                }),
                error => Dispatcher.Invoke(() =>
                {
                    watcher?.Dispose(); watcher = null;
                    monitor.Content = "Monitorar Downloads (opcional): desligado";
                    result.Text = error;
                }));
            if (!watcher.Start())
            {
                watcher.Dispose(); watcher = null;
                result.Text = "Não foi possível monitorar Downloads; nada foi ligado.";
                return;
            }
            monitor.Content = "Monitorar Downloads (opcional): ligado — clique para desligar";
            result.Text = "Monitorando novos arquivos em Downloads enquanto esta janela estiver aberta. Arquivo sinalizado gera alerta; quarentena só com sua confirmação.";
        };
        void RefreshRealtime()
        {
            bool on = RealtimeMonitor.IsEnabledProduction();
            realtime.Content = on
                ? "Tempo real em todo o sistema (opcional): ligado — clique para desligar"
                : "Tempo real em todo o sistema (opcional): desligado — clique para ligar";
        }
        RefreshRealtime();
        realtime.Click += async (_, _) =>
        {
            bool enable = !RealtimeMonitor.IsEnabledProduction();
            var roots = string.Join(", ", AntivirusScan.ProductionSystemRoots());
            if (SentinelDialog.Show(this,
                    enable
                        ? $"Ligar o monitoramento em tempo real opcional nas unidades locais fixas ({roots})? Um agente do seu usuário (sem administrador) observa arquivos novos/alterados e alerta os sinalizados; quarentena só com sua confirmação, nada é excluído ou enviado. Limites: não intercepta execução (um arquivo pode executar antes da vistoria), não cobre áreas sem seu acesso, outros usuários nem mídia removível/rede; sem alerta não é garantia de limpo e o Defender continua principal. Ele inicia no logon até você desligar aqui."
                        : "Desligar o monitoramento em tempo real? A tarefa de logon é removida e o agente encerra.",
                    "Tempo real opcional", MessageBoxButton.OKCancel,
                    MessageBoxImage.Question) != MessageBoxResult.OK) return;
            realtime.IsEnabled = false;
            var ok = await Task.Run(() => RealtimeMonitor.SetEnabledProduction(enable));
            realtime.IsEnabled = true;
            RefreshRealtime();
            if (!ok) { result.Text = "Não foi possível alterar o tempo real; nada foi presumido."; return; }
            if (enable)
            {
                result.Text = "Tempo real ligado: agente do usuário observando as unidades locais fixas. Arquivo sinalizado gera alerta; quarentena só com sua confirmação.";
            }
            else
            {
                var status = RealtimeMonitor.LoadStatus(RealtimeMonitor.ProductionStatusPath());
                var alerts = RealtimeMonitor.LoadAlerts(RealtimeMonitor.ProductionAlertsPath());
                result.Text = "Tempo real desligado." + (status is null ? "" :
                    $" Último status: {status.Scanned} vistoriado(s), {status.Flagged} sinalizado(s), cobertura parcial: {(status.PartialCoverage ? "sim" : "não")}. Alertas registrados: {alerts.Length}.");
            }
        };
        schedule.Click += async (_, _) =>
        {
            var current = AntivirusRulesSchedule.LoadConfig(
                AntivirusRulesSchedule.ProductionSchedulePath());
            var downloads = DownloadsMonitorCore.ProductionDownloadsPath();
            if (downloads is null) { result.Text = "Pasta Downloads não encontrada; agendamento não alterado."; return; }
            bool enable = current is not { Enabled: true };
            var config = new ScheduledScanConfig(enable, downloads, DayOfWeek.Monday, 9, 0);
            if (SentinelDialog.Show(this,
                    enable
                        ? "Agendar varredura semanal de Downloads (segunda, 09:00)? Ela só gera relatório local; nunca quarentena, exclui ou executa arquivos."
                        : "Remover a varredura agendada semanal?",
                    "Varredura agendada opcional", MessageBoxButton.OKCancel,
                    MessageBoxImage.Question) != MessageBoxResult.OK) return;
            schedule.IsEnabled = false;
            var ok = await Task.Run(() =>
                AntivirusRulesSchedule.SetScheduledProduction(enable, config));
            schedule.IsEnabled = true;
            result.Text = ok
                ? enable ? $"Varredura semanal agendada. Próxima: {AntivirusRulesSchedule.NextRun(config, DateTimeOffset.Now):g}. Somente relatório local."
                         : "Varredura agendada removida."
                : "Não foi possível alterar o agendamento; nada foi presumido.";
        };

        ransomwareBackup.Click += async (_, _) =>
        {
            var dialog = new OpenFolderDialog { Title = "Escolher pasta para proteger com backup versionado" };
            if (dialog.ShowDialog(this) != true) return;
            if (SentinelDialog.Show(this,
                    "Criar backup versionado local desta pasta? Os originais não são alterados. O backup fica neste computador (mesmo disco); ele não garante recuperação se o disco de backup também for atingido. São mantidas as 5 versões completas mais recentes desta pasta (e a parcial mais recente, se houver): criar uma nova pode remover a versão completa própria mais antiga; versão parcial nunca remove uma completa.",
                    "Proteção ransomware opcional", MessageBoxButton.OKCancel,
                    MessageBoxImage.Question) != MessageBoxResult.OK) return;
            ransomwareBackup.IsEnabled = false;
            try
            {
                var snap = await Task.Run(() =>
                    RansomwareBackup.CreateSnapshotProduction(dialog.FolderName, lifetime));
                result.Text = snap.Accepted
                    ? $"Backup versionado criado: {snap.Files} arquivo(s), {snap.Bytes} bytes{(snap.Truncated ? " (parcial, limite atingido)" : "")}. Originais intactos."
                    : $"Backup não criado ({snap.State}); nada foi alterado.";
            }
            catch (OperationCanceledException) { result.Text = "Backup cancelado."; }
            finally { ransomwareBackup.IsEnabled = true; }
        };
        ransomwareCheck.Click += async (_, _) =>
        {
            var dialog = new OpenFolderDialog { Title = "Escolher pasta protegida para verificar" };
            if (dialog.ShowDialog(this) != true) return;
            var root = RansomwareBackup.ProductionBackupRoot();
            var latest = root is null ? null :
                RansomwareBackup.LatestSnapshot(dialog.FolderName, root);
            if (latest is null) { result.Text = "Nenhum backup desta pasta ainda; crie um backup versionado primeiro."; return; }
            ransomwareCheck.IsEnabled = false;
            try
            {
                var check = await Task.Run(() =>
                    RansomwareBackup.CheckChanges(dialog.FolderName, latest, lifetime));
                result.Text = check.Accepted
                    ? $"Alterações desde o último backup: {check.Changed} alterado(s), {check.Deleted} excluído(s), {check.Added} novo(s)." +
                      (check.Suspicious ? "\nSinais suspeitos: " + string.Join("; ", check.Signals) : "\nSem sinais de alteração em massa ou nota de resgate.")
                    : "Verificação indisponível; nada foi presumido.";
            }
            catch (OperationCanceledException) { result.Text = "Verificação cancelada."; }
            finally { ransomwareCheck.IsEnabled = true; }
        };
        ransomwareRestore.Click += async (_, _) =>
        {
            var dialog = new OpenFolderDialog { Title = "Escolher pasta para restaurar do backup" };
            if (dialog.ShowDialog(this) != true) return;
            var root = RansomwareBackup.ProductionBackupRoot();
            var versions = root is null ? [] :
                RansomwareBackup.ListVersions(dialog.FolderName, root);
            if (root is null || versions.Length == 0) { result.Text = "Nenhum backup desta pasta ainda; nada para restaurar."; return; }
            var picker = new BackupVersionWindow(this, versions, dark);
            if (picker.ShowDialog() != true || picker.Selected is null) return;
            var chosen = picker.Selected;
            if (SentinelDialog.Show(this,
                    $"Restaurar a versão {BackupVersionWindow.Describe(chosen)} nesta pasta? Arquivos diferentes atuais serão preservados antes de serem substituídos; nada é excluído.",
                    "Confirmar restauração", MessageBoxButton.OKCancel,
                    MessageBoxImage.Warning) != MessageBoxResult.OK) return;
            ransomwareRestore.IsEnabled = false;
            try
            {
                var restored = await Task.Run(() => RansomwareBackup.RestoreVersion(
                    dialog.FolderName, root, chosen.Id, true, DateTimeOffset.Now, lifetime));
                result.Text = restored.Accepted
                    ? $"Restauração concluída: {restored.Restored} arquivo(s) restaurado(s), {restored.Skipped} já igual(is), {restored.Preserved} atual(is) preservado(s)."
                    : $"Restauração não concluída ({restored.State}); confira antes de tentar de novo.";
            }
            catch (OperationCanceledException) { result.Text = "Restauração cancelada."; }
            finally { ransomwareRestore.IsEnabled = true; }
        };
        quarantineManager.Click += (_, _) =>
            new QuarantineWindow(this, lifetime, dark).ShowDialog();
        ransomwareExternal.Click += async (_, _) =>
        {
            var folder = new OpenFolderDialog { Title = "Escolher pasta para proteger com backup externo" };
            if (folder.ShowDialog(this) != true) return;
            var destination = new OpenFolderDialog { Title = "Escolher destino do backup externo (ex.: disco externo)" };
            if (destination.ShowDialog(this) != true) return;
            var check = RansomwareBackup.ValidateExternalDestination(
                folder.FolderName, destination.FolderName);
            if (!check.Accepted)
            { result.Text = $"Destino recusado ({check.State}); nada foi alterado."; return; }
            if (SentinelDialog.Show(this,
                    "Criar backup versionado externo desta pasta no destino escolhido? Os originais não são alterados. " +
                    (check.SameDrive
                        ? "Atenção: o destino está no mesmo disco da pasta protegida; isso não protege contra falha ou ransomware que atinja esse disco. "
                        : "O destino está em outro disco, o que protege melhor contra falha ou ransomware no disco principal. ") +
                    "São mantidas as 5 versões completas mais recentes desta pasta no destino; versão parcial nunca remove uma completa.",
                    "Backup externo opcional", MessageBoxButton.OKCancel,
                    MessageBoxImage.Question) != MessageBoxResult.OK) return;
            ransomwareExternal.IsEnabled = false;
            try
            {
                var snap = await Task.Run(() => RansomwareBackup.CreateSnapshotExternal(
                    folder.FolderName, destination.FolderName, lifetime));
                result.Text = snap.Accepted
                    ? $"Backup externo criado: {snap.Files} arquivo(s), {snap.Bytes} bytes{(snap.Truncated ? " (parcial, limite atingido)" : "")}. Originais intactos."
                    : $"Backup externo não criado ({snap.State}); nada foi alterado.";
            }
            catch (OperationCanceledException) { result.Text = "Backup externo cancelado."; }
            finally { ransomwareExternal.IsEnabled = true; }
        };
        ransomwareExternalRestore.Click += async (_, _) =>
        {
            var folder = new OpenFolderDialog { Title = "Escolher pasta para restaurar do backup externo" };
            if (folder.ShowDialog(this) != true) return;
            var destination = new OpenFolderDialog { Title = "Escolher destino onde está o backup externo" };
            if (destination.ShowDialog(this) != true) return;
            var versions = RansomwareBackup.ListExternalVersions(
                folder.FolderName, destination.FolderName);
            if (versions.Length == 0)
            { result.Text = "Nenhum backup externo desta pasta nesse destino; nada para restaurar."; return; }
            var picker = new BackupVersionWindow(this, versions, dark);
            if (picker.ShowDialog() != true || picker.Selected is null) return;
            var chosen = picker.Selected;
            if (SentinelDialog.Show(this,
                    $"Restaurar a versão externa {BackupVersionWindow.Describe(chosen)} nesta pasta? Arquivos diferentes atuais serão preservados antes de serem substituídos; nada é excluído.",
                    "Confirmar restauração externa", MessageBoxButton.OKCancel,
                    MessageBoxImage.Warning) != MessageBoxResult.OK) return;
            ransomwareExternalRestore.IsEnabled = false;
            try
            {
                var restored = await Task.Run(() => RansomwareBackup.RestoreExternalVersion(
                    folder.FolderName, destination.FolderName, chosen.Id,
                    true, DateTimeOffset.Now, lifetime));
                result.Text = restored.Accepted
                    ? $"Restauração externa concluída: {restored.Restored} arquivo(s) restaurado(s), {restored.Skipped} já igual(is), {restored.Preserved} atual(is) preservado(s)."
                    : $"Restauração externa não concluída ({restored.State}); confira antes de tentar de novo.";
            }
            catch (OperationCanceledException) { result.Text = "Restauração externa cancelada."; }
            finally { ransomwareExternalRestore.IsEnabled = true; }
        };
                SafeUrlResult? lastUrl = null; string lastUrlText = "";
        urlCheck.Click += (_, _) =>
        {
            lastUrlText = urlBox.Text.Trim();
            lastUrl = SafeUrl.Analyze(lastUrlText);
            result.Text = SafeUrl.Describe(lastUrl);
            urlOpen.IsEnabled = lastUrl.CanOpen;
        };
        urlBox.TextChanged += (_, _) => { urlOpen.IsEnabled = false; lastUrl = null; };
        urlOpen.Click += (_, _) =>
        {
            if (lastUrl is not { CanOpen: true }) return;
            var warn = lastUrl.Verdict == "alto-risco"
                ? "\n\nALTO RISCO pelos sinais acima. Abrir mesmo assim pode expor senha e dados."
                : lastUrl.Verdict == "suspeito"
                ? "\n\nHá sinais suspeitos acima; confira o domínio letra a letra."
                : "\n\nSem sinais não é garantia de site seguro.";
            if (SentinelDialog.Show(this,
                    $"Abrir no navegador o destino real {lastUrl.Scheme}://{lastUrl.Host}?{warn}",
                    "Confirmar abertura de link", MessageBoxButton.OKCancel,
                    MessageBoxImage.Warning) != MessageBoxResult.OK) return;
            var target = lastUrlText.Contains("://") ? lastUrlText : "https://" + lastUrlText;
            try { Process.Start(new ProcessStartInfo(target) { UseShellExecute = true }); }
            catch { result.Text = "Não foi possível abrir o navegador; o link não foi aberto."; }
        };
        emailCheck.Click += (_, _) =>
        {
            if (string.IsNullOrWhiteSpace(emailBox.Text))
            { result.Text = "Cole o e-mail (cabeçalhos e corpo) na caixa acima e confira de novo. Nada é enviado."; return; }
            result.Text = EmailGuard.Describe(EmailGuard.Analyze(emailBox.Text));
        };
        emailFile.Click += async (_, _) =>
        {
            var dialog = new OpenFileDialog { Title = "Escolher e-mail .eml para analisar",
                Filter = "E-mail (*.eml)|*.eml|Todos os arquivos (*.*)|*.*" };
            if (dialog.ShowDialog(this) != true) return;
            emailFile.IsEnabled = false;
            try
            {
                var info = new FileInfo(dialog.FileName);
                if (info.Length > EmailGuard.MaxEmlBytes)
                { result.Text = "Arquivo maior que o limite de análise; anexos não foram abertos nem extraídos."; return; }
                var bytes = await File.ReadAllBytesAsync(dialog.FileName, lifetime);
                result.Text = EmailGuard.Describe(EmailGuard.AnalyzeEmlBytes(bytes));
            }
            catch (OperationCanceledException) { result.Text = "Análise de e-mail cancelada."; }
            catch { result.Text = "Não foi possível ler o arquivo; nada foi aberto nem presumido."; }
            finally { emailFile.IsEnabled = true; }
        };
        feedUpdate.Click += async (_, _) =>
        {
            if (SentinelDialog.Show(this,
                    "Baixar o feed de assinaturas da origem oficial?\n\n" +
                    SignatureFeed.FeedUrl + "\n\n" +
                    "Só acontece agora, pelo seu clique: nada é baixado ao abrir, em segundo plano ou por agendamento, e nenhum arquivo, hash ou dado pessoal é enviado — a requisição só baixa o feed. " +
                    "O feed é dado validado (formato, tamanho e cada assinatura), nunca código; feed inválido ou mais antigo é recusado e o feed local anterior é mantido. " +
                    "Ele é assinado digitalmente (ECDSA) pelo mantenedor e a assinatura é conferida no aplicativo; feed sem assinatura válida é recusado. " +
                    "Sem assinatura correspondente não é garantia de arquivo limpo; o Defender continua sendo a proteção principal.",
                    "Atualizar feed de assinaturas",
                    MessageBoxButton.OKCancel, MessageBoxImage.Question) != MessageBoxResult.OK) return;
            feedUpdate.IsEnabled = false;
            try
            {
                result.Text = "Baixando e conferindo o feed de assinaturas…";
                var updated = await SignatureFeed.UpdateProductionAsync(lifetime);
                result.Text = updated.Detail;
                feedStatus.Text = SignatureFeed.DescribeStatus(
                    SignatureFeed.LoadStatus(SignatureFeed.ProductionFeedPath()));
            }
            catch (OperationCanceledException) { result.Text = "Atualização do feed cancelada; o feed local anterior foi mantido."; }
            finally { feedUpdate.IsEnabled = true; }
        };
        reputation.Click += async (_, _) =>
        {
            var dialog = new OpenFileDialog { Title = "Escolher arquivo para reputação de rede" };
            if (dialog.ShowDialog(this) != true) return;
            reputation.IsEnabled = false;
            try
            {
                var scan = await Task.Run(() => AntivirusScan.ScanProduction(dialog.FileName, lifetime));
                if (!scan.Accepted || !NetworkReputation.IsValidSha256(scan.Sha256))
                { result.Text = $"Reputação não consultada: vistoria local indisponível ({scan.State}); nada foi enviado."; return; }
                if (SentinelDialog.Show(this,
                        $"Consultar a reputação de rede de {scan.Name}?\n\n" +
                        $"Vistoria local: {scan.Verdict} · {scan.Bytes} bytes.\n" +
                        $"SHA-256: {scan.Sha256}\n\n" +
                        $"Destino fixo: {NetworkReputation.ServiceHost} (CIRCL hashlookup, base pública de arquivos conhecidos). " +
                        "Somente o SHA-256 acima será enviado, no caminho da consulta — o arquivo não é enviado (sem conteúdo, nome ou caminho). " +
                        "O serviço pode registrar/contar consultas e o hash pode identificar um arquivo conhecido; não consulte arquivos confidenciais. " +
                        "Nada é consultado ao abrir, em segundo plano ou por agendamento. " +
                        "Arquivo conhecido não é garantia de seguro e hash desconhecido não é malicioso nem limpo; o Defender continua sendo a proteção principal.",
                        "Confirmar reputação de rede (só o hash)",
                        MessageBoxButton.OKCancel, MessageBoxImage.Question) != MessageBoxResult.OK)
                { result.Text = "Consulta de reputação cancelada; nada foi enviado."; return; }
                result.Text = "Consultando reputação de rede (somente o SHA-256)…";
                var rep = await NetworkReputation.LookupProductionAsync(scan.Sha256, lifetime);
                var lines = new List<string>
                {
                    $"• {scan.Name} — vistoria local {scan.Verdict} · {scan.Bytes} bytes",
                    NetworkReputation.Describe(rep)
                };
                foreach (var f in scan.Findings)
                    lines.Add($"    [{f.Severity}] {f.Rule}: {f.Detail}");
                result.Text = string.Join("\n", lines);
                flagged.Clear();
                if (scan.Verdict != "sem-sinais" || rep.Verdict == "alto-risco")
                    flagged.Add((dialog.FileName, scan));
                quarantine.IsEnabled = flagged.Count > 0;
            }
            catch (OperationCanceledException) { result.Text = "Consulta de reputação cancelada."; }
            finally { reputation.IsEnabled = true; }
        };
        Closed += (_, _) => watcher?.Dispose();
        close.Click += (_, _) => Close();
    }
}
