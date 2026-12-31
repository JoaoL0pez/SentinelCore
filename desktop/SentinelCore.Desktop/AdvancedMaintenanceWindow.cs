using System.Globalization;
using System.IO;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Media;
using Microsoft.Win32;

namespace SentinelCore.Desktop;

// DESK-54: action-first advanced center. Plain language, one clear
// action per section, estimates before consent, progress/cancel on long
// work, and honest limits (quarantine on same volume frees space only
// after permanent deletion; unknown is never healthy).
internal sealed class AdvancedMaintenanceWindow : Window
{
    private static string Bytes(long bytes)
    {
        var c = CultureInfo.GetCultureInfo("pt-BR");
        if (bytes >= 1L << 30) return (bytes / (double)(1L << 30)).ToString("N2", c) + " GiB";
        if (bytes >= 1L << 20) return (bytes / (double)(1L << 20)).ToString("N2", c) + " MiB";
        if (bytes >= 1024) return (bytes / 1024d).ToString("N2", c) + " KiB";
        return bytes.ToString("N0", c) + " bytes";
    }

    internal AdvancedMaintenanceWindow(Window? owner, CancellationToken lifetime,
        bool dark, string section = "limpeza")
    {
        if (owner is not null) Owner = owner;
        Title = "SentinelCore · Central avançada";
        Width = 820; Height = 760; MinWidth = 520; MinHeight = 460;
        ShowInTaskbar = owner is null;
        WindowStartupLocation = owner is null
            ? WindowStartupLocation.CenterScreen : WindowStartupLocation.CenterOwner;
        var panel = new StackPanel { Margin = new Thickness(22) };
        var buttons = new List<Button>();
        Button Btn(string text)
        {
            var b = new Button
            {
                Content = text, Padding = new Thickness(12, 8, 12, 8),
                Margin = new Thickness(0, 4, 0, 4),
                HorizontalAlignment = HorizontalAlignment.Stretch,
                HorizontalContentAlignment = HorizontalAlignment.Left
            };
            buttons.Add(b);
            panel.Children.Add(b);
            return b;
        }
        void Label(string text, bool heading = false) => panel.Children.Add(new TextBlock
        {
            Text = text, TextWrapping = TextWrapping.Wrap,
            FontSize = heading ? 17 : 14,
            FontWeight = heading ? FontWeights.SemiBold : FontWeights.Normal,
            Margin = new Thickness(0, heading ? 18 : 4, 0, 8)
        });
        TextBlock Output(string initial = "")
        {
            var t = new TextBlock
            {
                Text = initial, TextWrapping = TextWrapping.Wrap,
                Margin = new Thickness(0, 6, 0, 10)
            };
            panel.Children.Add(t);
            return t;
        }
        var progress = new ProgressBar
        {
            Minimum = 0, Maximum = 100, Height = 14,
            Visibility = Visibility.Collapsed, Margin = new Thickness(0, 6, 0, 6)
        };
        CancellationTokenSource? active = null;
        var cancel = Btn("Cancelar operação atual");
        cancel.IsEnabled = false;
        cancel.Click += (_, _) => active?.Cancel();
        panel.Children.Add(progress);
        async Task RunAsync(string busy, Func<CancellationToken, Task> work,
            TextBlock output)
        {
            if (active is not null) return;
            using var source = CancellationTokenSource.CreateLinkedTokenSource(lifetime);
            active = source;
            cancel.IsEnabled = true;
            progress.Visibility = Visibility.Visible;
            progress.IsIndeterminate = true;
            output.Text = busy;
            try { await work(source.Token); }
            catch (OperationCanceledException)
            { output.Text = "Cancelado. Itens já movidos continuam na quarentena reversível."; }
            catch (Exception ex) { output.Text = "Indisponível: " + FriendlyError.Describe(ex); }
            finally
            {
                active = null; cancel.IsEnabled = false;
                progress.Visibility = Visibility.Collapsed;
                progress.IsIndeterminate = false;
            }
        }
        void SetProgress(int done, int total) => Dispatcher.InvokeAsync(() =>
        {
            progress.IsIndeterminate = total <= 0;
            progress.Value = total <= 0 ? 0 : 100d * done / total;
        });

        Label("Central avançada · ação primeiro, sem apagar sem você confirmar", true);
        Label("Comece pela limpeza profunda ou pela auditoria. Nada roda sozinho; " +
              "cada ação mostra estimativa, pede confirmação e explica o limite.");

        // ---- Deep user cleanup ----
        Label("1 · Limpeza profunda do usuário", true);
        Label("Caches conhecidos de navegadores (só com navegador fechado), apps e " +
              "desenvolvimento, recursivo e por categoria. Vai para quarentena reversível. " +
              "Importante: quarentena no mesmo disco não libera espaço até você excluir " +
              "permanentemente na retenção/quarentena gerenciável.");
        var deepScan = Btn("Analisar limpeza profunda e mostrar estimativas");
        var deepChecks = new StackPanel();
        panel.Children.Add(deepChecks);
        var deepClean = Btn("Mover categorias marcadas para quarentena (reversível)");
        deepClean.IsEnabled = false;
        var deepUndo = Btn("Desfazer última limpeza profunda");
        deepUndo.IsEnabled = false;
        var deepOut = Output("Nenhuma análise profunda feita ainda.");
        DeepScanResult? deepResult = null;
        string? deepSession = null;
        var checkByCategory = new Dictionary<string, CheckBox>();
        deepScan.Click += async (_, _) => await RunAsync("Analisando caches conhecidos…",
            async token =>
            {
                var result = await Task.Run(() => DeepCleanup.ScanProduction(token,
                    (done, total) => SetProgress(done, total)), token);
                deepResult = result;
                deepChecks.Children.Clear();
                checkByCategory.Clear();
                foreach (var estimate in result.Estimates.Where(e => e.Files > 0))
                {
                    var check = new CheckBox
                    {
                        Content = $"{estimate.Label} · {estimate.Files} arquivo(s) · " +
                                  $"{Bytes(estimate.Bytes)} · {estimate.State}",
                        IsChecked = true, Margin = new Thickness(0, 3, 0, 3)
                    };
                    checkByCategory[estimate.CategoryId] = check;
                    deepChecks.Children.Add(check);
                }
                var blocked = result.Estimates.Where(e => e.State == "app-aberto")
                    .Select(e => e.Label).ToArray();
                deepOut.Text =
                    $"{result.Candidates.Length} candidato(s), {Bytes(result.Candidates.Sum(c => c.Bytes))} estimados" +
                    (result.Truncated ? " (parcial: limite atingido)" : "") + "." +
                    (blocked.Length > 0
                        ? "\nFeche para incluir: " + string.Join(", ", blocked) + "."
                        : "") +
                    "\nDesmarque o que não quer. Nada foi movido ainda.";
                deepClean.IsEnabled = result.Candidates.Length > 0;
            }, deepOut);
        deepClean.Click += async (_, _) =>
        {
            if (deepResult is null) return;
            var selected = deepResult.Candidates.Where(c =>
                checkByCategory.TryGetValue(c.CategoryId, out var check) &&
                check.IsChecked == true).Take(DeepCleanup.MaxFiles).ToArray();
            if (selected.Length == 0) { deepOut.Text = "Marque ao menos uma categoria."; return; }
            if (SentinelDialog.Show(this,
                    $"Mover {selected.Length} arquivo(s) ({Bytes(selected.Sum(c => c.Bytes))}) " +
                    "para quarentena reversível?\n\nNada é excluído permanentemente e há Desfazer. " +
                    "O espaço só é liberado após exclusão permanente da quarentena.",
                    "Confirmar limpeza profunda", MessageBoxButton.OKCancel,
                    MessageBoxImage.Question) != MessageBoxResult.OK) return;
            await RunAsync("Movendo para quarentena…", async token =>
            {
                var result = await Task.Run(() => DeepCleanup.ExecuteProduction(
                    selected, token, (done, total) => SetProgress(done, total)), token);
                deepSession = result.SessionId;
                ActionHistory.RecordProduction("limpeza", "limpeza-profunda",
                    result.State, result.SessionId ?? "", result.MovedBytes,
                    result.Moved);
                deepUndo.IsEnabled = result.Moved > 0 && deepSession is not null;
                deepOut.Text = CleanupJournal.DescribeOutcome(result.State,
                    result.Moved, result.Skipped, result.MovedBytes,
                    result.Detalhes, result.SessionId) +
                    (result.QuarentenaBytesApos >= 0
                        ? $" Quarentena agora: {Bytes(result.QuarentenaBytesApos)} " +
                          $"de {Bytes(CleanupJournal.MaxQuarantineBytes)} (teto)."
                        : "");
            }, deepOut);
        };
        deepUndo.Click += async (_, _) =>
        {
            if (deepSession is null) return;
            await RunAsync("Restaurando limpeza profunda…", async token =>
            {
                var session = deepSession;
                var result = await Task.Run(() =>
                    DeepCleanup.UndoProduction(session, token), token);
                ActionHistory.RecordProduction("limpeza",
                    "desfazer-limpeza-profunda", result.State, session,
                    null, result.Restored);
                deepOut.Text = result.Accepted
                    ? $"Desfazer {result.State}: {result.Restored} restaurado(s), {result.Skipped} ignorado(s)."
                    : "Desfazer indisponível.";
                if (result.Accepted && result.Skipped == 0)
                { deepSession = null; deepUndo.IsEnabled = false; }
            }, deepOut);
        };

        // ---- System cleanup ----
        Label("2 · Limpeza do sistema (separada, pede administrador)", true);
        Label("Temp do Windows, Windows Update, Delivery Optimization, logs e dumps antigos. " +
              "Lixeira e Windows.old são só relatório aqui — nunca apagados automaticamente.");
        var systemScan = Btn("Analisar limpeza do sistema");
        var systemChecks = new StackPanel();
        panel.Children.Add(systemChecks);
        var systemClean = Btn("Limpar sistema nas categorias marcadas (UAC)…");
        systemClean.IsEnabled = false;
        var systemUndo = Btn("Desfazer última limpeza do sistema (UAC)…");
        var systemPurge = Btn("Expurgar última sessão do sistema permanentemente (UAC)…");
        var systemOut = Output();
        var systemCheckById = new Dictionary<string, CheckBox>();
        systemScan.Click += async (_, _) => await RunAsync("Analisando áreas do sistema…",
            async token =>
            {
                var estimates = await Task.Run(() => DeepCleanup.ScanSystem(
                    DeepCleanup.ProductionRoots(), DateTimeOffset.UtcNow, token), token);
                systemChecks.Children.Clear();
                systemCheckById.Clear();
                foreach (var estimate in estimates)
                {
                    var reportOnly = estimate.CategoryId is "windows-old" or "recycle";
                    var check = new CheckBox
                    {
                        Content = $"{estimate.Label} · {estimate.Files} arquivo(s) · " +
                                  $"{Bytes(estimate.Bytes)} · {estimate.State}",
                        IsChecked = !reportOnly && estimate.Files > 0,
                        IsEnabled = !reportOnly && estimate.Files > 0,
                        Margin = new Thickness(0, 3, 0, 3)
                    };
                    systemCheckById[estimate.CategoryId] = check;
                    systemChecks.Children.Add(check);
                }
                systemClean.IsEnabled = estimates.Any(e =>
                    e.Files > 0 && e.CategoryId is not ("windows-old" or "recycle"));
                systemOut.Text = "Estimativa pronta. A limpeza do sistema move para " +
                    "quarentena em ProgramData e pede UAC só nessa ação.";
            }, systemOut);
        systemClean.Click += async (_, _) =>
        {
            var ids = systemCheckById.Where(kv => kv.Value.IsChecked == true)
                .Select(kv => kv.Key).ToArray();
            if (ids.Length == 0) { systemOut.Text = "Marque ao menos uma categoria."; return; }
            if (SentinelDialog.Show(this,
                    "Mover as categorias marcadas do sistema para quarentena reversível?\n\n" +
                    "O Windows pedirá confirmação de administrador (UAC). Arquivos em uso são ignorados.",
                    "Confirmar limpeza do sistema", MessageBoxButton.OKCancel,
                    MessageBoxImage.Warning) != MessageBoxResult.OK) return;
            await RunAsync("Aguardando UAC e limpando sistema…", async token =>
            {
                var ok = await Task.Run(() => DeepCleanup.LaunchSystemElevated(ids), token);
                ActionHistory.RecordProduction("limpeza", "limpeza-sistema",
                    ok ? "concluido" : "nao-concluido",
                    string.Join(",", ids));
                systemOut.Text = ok
                    ? "Limpeza do sistema concluída para a quarentena. Use Desfazer se precisar."
                    : "Limpeza do sistema não concluída ou UAC recusado; nada foi presumido.";
            }, systemOut);
        };
        systemUndo.Click += async (_, _) =>
        {
            var session = DeepCleanup.LastSystemSession();
            if (session is null) { systemOut.Text = "Nenhuma sessão de sistema registrada."; return; }
            if (SentinelDialog.Show(this, "Restaurar a última limpeza do sistema (UAC)?",
                    "Confirmar desfazer", MessageBoxButton.OKCancel,
                    MessageBoxImage.Question) != MessageBoxResult.OK) return;
            await RunAsync("Aguardando UAC e restaurando…", async token =>
            {
                var undo = await Task.Run(() =>
                    DeepCleanup.LaunchSystemUndoElevated(session), token);
                ActionHistory.RecordProduction("limpeza",
                    "desfazer-limpeza-sistema",
                    undo.State, session);
                systemOut.Text = undo.State switch
                {
                    "concluido" => "Limpeza do sistema desfeita.",
                    "parcial" => "Desfazer parcial: alguns itens não foram restaurados. Confira a quarentena.",
                    _ => "Desfazer não concluído ou UAC recusado.",
                };
            }, systemOut);
        };

        systemPurge.Click += async (_, _) =>
        {
            var session = DeepCleanup.LastSystemSession();
            if (session is null) { systemOut.Text = "Nenhuma sessão de sistema registrada."; return; }
            if (SentinelDialog.Show(this,
                    "Excluir PERMANENTEMENTE a última sessão de limpeza do " +
                    "sistema da quarentena?\n\nEsta ação é irreversível, " +
                    "pede administrador (UAC) e libera o espaço da sessão. " +
                    "Sessões legadas só podem ser expurgadas, nunca restauradas.",
                    "Confirmar expurgo do sistema", MessageBoxButton.OKCancel,
                    MessageBoxImage.Warning) != MessageBoxResult.OK) return;
            await RunAsync("Aguardando UAC e expurgando…", async token =>
            {
                var purge = await Task.Run(() =>
                    DeepCleanup.LaunchSystemPurgeElevated(session), token);
                ActionHistory.RecordProduction("limpeza",
                    "expurgar-limpeza-sistema", purge.State, session);
                systemOut.Text = purge.Accepted
                    ? "Sessão do sistema expurgada permanentemente; espaço liberado."
                    : $"Expurgo não concluído ({purge.State}); nada foi presumido.";
            }, systemOut);
        };

        // ---- Disk analyzer ----
        Label("3 · Analisador de espaço (só revisão)", true);
        Label("Mostra arquivos/pastas grandes e duplicados exatos por SHA-256. " +
              "Não apaga, não move e não chama arquivo pessoal de lixo.");
        var diskButton = Btn("Escolher pasta e analisar espaço…");
        var diskOut = Output();
        diskButton.Click += async (_, _) =>
        {
            var dialog = new OpenFolderDialog { Title = "Escolher pasta para analisar" };
            if (dialog.ShowDialog(this) != true) return;
            await RunAsync("Analisando espaço…", async token =>
            {
                var result = await Task.Run(() => DiskAnalyzer.Analyze(
                    dialog.FolderName, token, entries => SetProgress(entries, DiskAnalyzer.MaxEntries)), token);
                diskOut.Text = !result.Accepted
                    ? "Análise indisponível para esta pasta."
                    : $"{result.Files} arquivo(s), {Bytes(result.Bytes)}" +
                      (result.Truncated ? " (parcial: limite atingido)" : "") +
                      "\n\nMaiores arquivos:\n" + string.Join("\n",
                          result.LargestFiles.Take(15).Select(f => $"• {Bytes(f.Bytes)} · {f.Path}")) +
                      "\n\nMaiores pastas:\n" + string.Join("\n",
                          result.LargestFolders.Take(10).Select(f => $"• {Bytes(f.Bytes)} · {f.Path}")) +
                      "\n\nDuplicados exatos:\n" + (result.Duplicates.Length == 0
                          ? "Nenhum duplicado exato acima de 1 MiB no escopo analisado."
                          : string.Join("\n", result.Duplicates.Take(15).Select(d =>
                              $"• {Bytes(d.Bytes)} × {d.Paths.Length}: " +
                              string.Join(" | ", d.Paths))));
            }, diskOut);
        };

        // ---- Startup intelligence ----
        Label("4 · Inicialização inteligente", true);
        Label("Inventário amplo com recomendação explicada. Segurança, drivers e " +
              "sincronização/backup são protegidos. Só itens do usuário atual podem ser " +
              "desativados aqui, de forma reversível, na janela de inicialização.");
        var startupButton = Btn("Analisar inicialização e recomendações");
        var startupOut = Output();
        startupButton.Click += async (_, _) => await RunAsync(
            "Verificando inicialização…", async token =>
            {
                var items = await Task.Run(() =>
                    StartupIntelligence.CollectProduction(token), token);
                var recommended = items.Count(i =>
                    i.Recommendation == "considerar-desativar");
                startupOut.Text =
                    $"{items.Length} entrada(s); {recommended} candidata(s) a considerar desativar; " +
                    $"{items.Count(i => i.Protected)} protegida(s).\n\n" +
                    string.Join("\n", items.Take(80).Select(StartupIntelligence.Describe)) +
                    (items.Length > 80 ? "\n… lista truncada nesta tela." : "");
            }, startupOut);
        var delayLabel = Output(
            $"Atraso global de inicialização atual: " +
            $"{StartupIntelligence.ReadDelayMilliseconds()?.ToString() ?? "padrão do Windows"} ms. " +
            "Afeta apps de inicialização do usuário; reversível.");
        foreach (var (text, value) in new (string, int?)[]
        {
            ("Atraso de inicialização: padrão do Windows", null),
            ("Atraso de inicialização: 0 segundos", 0),
            ("Atraso de inicialização: 10 segundos", 10000),
            ("Atraso de inicialização: 30 segundos", 30000),
            ("Atraso de inicialização: 60 segundos", 60000),
        })
        {
            var delayButton = Btn(text);
            delayButton.Click += (_, _) =>
            {
                if (SentinelDialog.Show(this,
                        $"Aplicar {text.ToLowerInvariant()} para o usuário atual?",
                        "Confirmar atraso", MessageBoxButton.OKCancel,
                        MessageBoxImage.Question) != MessageBoxResult.OK) return;
                delayLabel.Text = StartupIntelligence.SetDelayMilliseconds(value)
                    ? "Atraso atualizado e conferido. Vale no próximo logon."
                    : "Não foi possível atualizar o atraso; nada foi presumido.";
            };
        }

        // ---- Audit ----
        Label("5 · Diagnóstico e auditoria de segurança", true);
        Label("SSD/bateria/dispositivos/update e firewall/UAC/SMB/RDP/compartilhamentos/" +
              "administradores, extensões e programas que abrem sozinhos.");
        var auditButton = Btn("Verificar o PC");
        var auditOut = Output();
        auditButton.Click += async (_, _) => await RunAsync("Auditando fontes locais…",
            async token =>
            {
                var result = await Task.Run(() =>
                    SystemAudit.CollectProduction(token), token);
                auditOut.Text = SystemAudit.Describe(result);
            }, auditOut);

        // ---- Guided repairs ----
        Label("6 · Reparos guiados", true);
        Label("Catálogo fechado, confirmação por item e log local. Concluir o comando " +
              "não prova que o problema foi corrigido; teste o sintoma depois.");
        var repairOut = Output();
        foreach (var repair in GuidedRepairs.Catalog)
        {
            var button = Btn($"{repair.Title}{(repair.Elevated ? " (UAC)" : "")} — {repair.Description}");
            button.Click += async (_, _) =>
            {
                if (SentinelDialog.Show(this,
                        $"{repair.Description}\n\nAviso: {repair.Warning}\n\nExecutar agora?",
                        "Confirmar reparo guiado", MessageBoxButton.OKCancel,
                        MessageBoxImage.Warning) != MessageBoxResult.OK) return;
                await RunAsync($"Executando {repair.Title}…", async token =>
                {
                    var result = await Task.Run(() =>
                        GuidedRepairs.Run(repair.Id, token), token);
                    ActionHistory.RecordProduction("reparo", repair.Id,
                        result.State, result.LogPath);
                    var retentionNote = RepairLogRetention.Describe(
                        new RepairLogRetentionResult(result.Retention,
                            result.RetentionRemoved, 0, 0, 0, 0));
                    repairOut.Text = (result.Accepted
                        ? result.State == "verificado"
                            ? $"{repair.Title}: verificado (código {result.ExitCode}). " +
                              $"Log: {result.LogPath}."
                            : $"{repair.Title}: {result.State} (código {result.ExitCode}). " +
                              $"Log: {result.LogPath}. Teste o sintoma; isso não prova correção."
                        : $"{repair.Title}: {result.State}. Nada foi presumido.")
                        + (retentionNote.Length > 0 ? " " + retentionNote : "");
                }, repairOut);
            };
        }

        // ---- Antivirus extras ----
        Label("7 · Antivírus: menu, exclusões, agendamento e retenção", true);
        var avOut = Output(AntivirusExtras.DescribeExclusions());
        var contextButton = Btn(AntivirusExtras.ContextMenuInstalled()
            ? "Remover “Analisar com SentinelCore” do menu do Explorador"
            : "Adicionar “Analisar com SentinelCore” ao menu do Explorador");
        contextButton.Click += (_, _) =>
        {
            var install = !AntivirusExtras.ContextMenuInstalled();
            if (SentinelDialog.Show(this,
                    install ? "Adicionar análise do SentinelCore ao menu de arquivos/pastas do Explorador (só seu usuário)?"
                            : "Remover a análise do SentinelCore do menu do Explorador?",
                    "Menu do Explorador", MessageBoxButton.OKCancel,
                    MessageBoxImage.Question) != MessageBoxResult.OK) return;
            avOut.Text = AntivirusExtras.SetContextMenu(install)
                ? install ? "Menu adicionado. Clique com botão direito em arquivo/pasta para analisar."
                          : "Menu removido."
                : "Não foi possível alterar o menu; nada foi presumido.";
            contextButton.Content = AntivirusExtras.ContextMenuInstalled()
                ? "Remover “Analisar com SentinelCore” do menu do Explorador"
                : "Adicionar “Analisar com SentinelCore” ao menu do Explorador";
        };
        var exclusionFile = Btn("Excluir arquivo por hash por 30 dias (falso positivo)…");
        exclusionFile.Click += async (_, _) =>
        {
            var dialog = new OpenFileDialog { Title = "Escolher arquivo do falso positivo" };
            if (dialog.ShowDialog(this) != true) return;
            await RunAsync("Calculando hash para exclusão…", async token =>
            {
                var scan = await Task.Run(() =>
                    AntivirusScan.ScanProduction(dialog.FileName, token), token);
                if (!scan.Accepted || scan.Sha256.Length != 64)
                { avOut.Text = "Não foi possível calcular o hash; exclusão não criada."; return; }
                if (SentinelDialog.Show(this,
                        $"Excluir somente este hash por 30 dias?\n{scan.Name}\n{scan.Sha256}\n\n" +
                        "Se o arquivo mudar, o hash muda e a exclusão não vale. Isso pode esconder um arquivo perigoso se a decisão estiver errada.",
                        "Confirmar exclusão por hash", MessageBoxButton.OKCancel,
                        MessageBoxImage.Warning) != MessageBoxResult.OK) return;
                avOut.Text = AntivirusExtras.AddExclusion("hash", scan.Sha256,
                        "falso positivo confirmado pelo usuário", 30)
                    ? "Exclusão por hash registrada por 30 dias.\n" +
                      AntivirusExtras.DescribeExclusions()
                    : "Não foi possível registrar a exclusão.";
            }, avOut);
        };
        var exclusionFolder = Btn("Excluir pasta por caminho por 30 dias (avançado)…");
        exclusionFolder.Click += (_, _) =>
        {
            var dialog = new OpenFolderDialog { Title = "Escolher pasta para excluir da vistoria" };
            if (dialog.ShowDialog(this) != true) return;
            if (SentinelDialog.Show(this,
                    $"Excluir esta pasta da vistoria por 30 dias?\n{dialog.FolderName}\n\n" +
                    "Atenção: qualquer arquivo perigoso colocado nela também será ignorado. Prefira exclusão por hash.",
                    "Confirmar exclusão por caminho", MessageBoxButton.OKCancel,
                    MessageBoxImage.Warning) != MessageBoxResult.OK) return;
            avOut.Text = AntivirusExtras.AddExclusion("caminho", dialog.FolderName,
                    "pasta excluída pelo usuário", 30)
                ? "Exclusão por caminho registrada por 30 dias.\n" +
                  AntivirusExtras.DescribeExclusions()
                : "Não foi possível registrar a exclusão.";
        };
        var scheduleOut = Output();
        var scheduleMode = new ComboBox { Margin = new Thickness(0, 4, 0, 4) };
        scheduleMode.Items.Add("Downloads/pasta escolhida");
        scheduleMode.Items.Add("Sistema (unidades locais, com limites)");
        scheduleMode.SelectedIndex = 0;
        panel.Children.Add(new TextBlock { Text = "Agendamento: escopo" });
        panel.Children.Add(scheduleMode);
        var scheduleFrequency = new ComboBox { Margin = new Thickness(0, 4, 0, 4) };
        scheduleFrequency.Items.Add("Semanal");
        scheduleFrequency.Items.Add("Diária");
        scheduleFrequency.SelectedIndex = 0;
        panel.Children.Add(new TextBlock { Text = "Agendamento: frequência" });
        panel.Children.Add(scheduleFrequency);
        var scheduleDay = new ComboBox { Margin = new Thickness(0, 4, 0, 4) };
        foreach (var day in new[] { "Segunda", "Terça", "Quarta", "Quinta", "Sexta", "Sábado", "Domingo" })
            scheduleDay.Items.Add(day);
        scheduleDay.SelectedIndex = 0;
        panel.Children.Add(new TextBlock { Text = "Agendamento: dia (semanal)" });
        panel.Children.Add(scheduleDay);
        var scheduleHour = new ComboBox { Margin = new Thickness(0, 4, 0, 4) };
        for (var h = 0; h < 24; h++) scheduleHour.Items.Add($"{h:D2}:00");
        scheduleHour.SelectedIndex = 9;
        panel.Children.Add(new TextBlock { Text = "Agendamento: hora" });
        panel.Children.Add(scheduleHour);
        var scheduleSave = Btn("Salvar agendamento de varredura (só relatório)");
        scheduleSave.Click += async (_, _) =>
        {
            var system = scheduleMode.SelectedIndex == 1;
            var folder = DownloadsMonitorCore.ProductionDownloadsPath() ?? "";
            if (!system)
            {
                var dialog = new OpenFolderDialog { Title = "Pasta da varredura agendada" };
                if (dialog.ShowDialog(this) != true) return;
                folder = dialog.FolderName;
            }
            var days = new[] { DayOfWeek.Monday, DayOfWeek.Tuesday, DayOfWeek.Wednesday,
                DayOfWeek.Thursday, DayOfWeek.Friday, DayOfWeek.Saturday, DayOfWeek.Sunday };
            var config = new ScheduledScanConfig(true, folder,
                days[Math.Max(0, scheduleDay.SelectedIndex)],
                Math.Max(0, scheduleHour.SelectedIndex), 0)
            {
                Mode = system ? "sistema" : "pasta",
                Frequency = scheduleFrequency.SelectedIndex == 1 ? "diaria" : "semanal"
            };
            if (SentinelDialog.Show(this,
                    "Agendar varredura que só gera relatório local? Nunca quarentena, exclui ou executa arquivos.",
                    "Confirmar agendamento", MessageBoxButton.OKCancel,
                    MessageBoxImage.Question) != MessageBoxResult.OK) return;
            await RunAsync("Salvando agendamento…", async token =>
            {
                var ok = await Task.Run(() =>
                    AntivirusRulesSchedule.SetScheduledProduction(true, config), token);
                ActionHistory.RecordProduction("varredura",
                    "agendar-varredura", ok ? "concluido" : "indisponivel",
                    config.Mode + "/" + config.Frequency);
                scheduleOut.Text = ok
                    ? $"Agendamento salvo ({config.Frequency}, {config.Mode}). " +
                      $"Próxima referência: {AntivirusRulesSchedule.NextRun(config, DateTimeOffset.Now):g}. Somente relatório."
                    : "Não foi possível salvar o agendamento; nada foi presumido.";
            }, scheduleOut);
        };
        var scheduleRemove = Btn("Remover agendamento de varredura");
        scheduleRemove.Click += async (_, _) =>
        {
            var current = AntivirusRulesSchedule.LoadConfig(
                AntivirusRulesSchedule.ProductionSchedulePath());
            if (current is null) { scheduleOut.Text = "Nenhum agendamento registrado."; return; }
            await RunAsync("Removendo agendamento…", async token =>
            {
                var ok = await Task.Run(() => AntivirusRulesSchedule
                    .SetScheduledProduction(false, current), token);
                ActionHistory.RecordProduction("varredura",
                    "remover-agendamento-varredura",
                    ok ? "concluido" : "indisponivel", "");
                scheduleOut.Text = ok ? "Agendamento removido."
                    : "Não foi possível remover; nada foi presumido.";
            }, scheduleOut);
        };
        var retention = Btn("Retenção da quarentena: excluir permanentemente itens com 30+ dias…");
        retention.Click += async (_, _) =>
        {
            var old = QuarantineRetention.OlderThan(30, DateTimeOffset.UtcNow);
            if (old.Length == 0)
            { avOut.Text = "Nenhum item de quarentena com 30+ dias."; return; }
            if (SentinelDialog.Show(this,
                    $"Excluir permanentemente {old.Length} item(ns) antigo(s) da quarentena " +
                    $"({Bytes(old.Sum(e => e.Bytes))})?\n\nIsso libera espaço e não tem desfazer.",
                    "Confirmar retenção", MessageBoxButton.OKCancel,
                    MessageBoxImage.Warning) != MessageBoxResult.OK) return;
            await RunAsync("Aplicando retenção da quarentena…", async token =>
            {
                var result = await Task.Run(() =>
                    QuarantineRetention.DeleteOlderThan(30, true, token), token);
                ActionHistory.RecordProduction("quarentena", "retencao-30-dias",
                    "concluido", "", result.Bytes, result.Deleted);
                avOut.Text = $"Retenção: {result.Deleted} item(ns) excluído(s), " +
                             $"{Bytes(result.Bytes)} liberados.";
            }, avOut);
        };


        // ---- DESK-57 action history + report-only scheduled maintenance ----
        Label("8 · Histórico de ações e manutenção agendada (só relatório)", true);
        Label("Histórico local auditável de limpeza, quarentena, reparos, " +
              "varreduras e manutenção agendada (últimos 1.000 eventos, neste " +
              "computador, nada é enviado). É um registro local não autenticado: " +
              "processos do seu usuário podem editá-lo e a ausência de um item " +
              "não prova que a ação não ocorreu. Exporte em JSON ou CSV para um " +
              "arquivo novo escolhido por você e revise antes de compartilhar, " +
              "pois detalhes podem conter nomes/caminhos.");
        var historyOut = Output();
        void ShowHistory()
        {
            var (events, invalid) = ActionHistory.Load(
                ActionHistory.ProductionPath());
            historyOut.Text = events.Length == 0
                ? "Nenhuma ação registrada ainda neste computador."
                : string.Join("\n\n", events.TakeLast(50).Reverse()
                      .Select(ActionHistory.Describe)) +
                  (invalid > 0
                      ? $"\n\n{invalid} linha(s) inválida(s) ignorada(s)."
                      : "");
        }
        var historyShow = Btn("Ver histórico de ações (últimos 50)");
        historyShow.Click += (_, _) => ShowHistory();
        void ExportHistory(bool json)
        {
            var (events, _) = ActionHistory.Load(
                ActionHistory.ProductionPath());
            if (events.Length == 0)
            { historyOut.Text = "Nada para exportar ainda."; return; }
            var dialog = new SaveFileDialog
            {
                Title = json ? "Exportar histórico de ações (JSON, arquivo novo)"
                             : "Exportar histórico de ações (CSV, arquivo novo)",
                Filter = json ? "JSON (*.json)|*.json" : "CSV (*.csv)|*.csv",
                FileName = "SentinelCore-historico-acoes-" +
                           DateTime.Now.ToString("yyyyMMdd-HHmmss"),
                AddExtension = true, CheckPathExists = true,
                OverwritePrompt = true
            };
            if (dialog.ShowDialog(this) != true) return;
            try
            {
                ActionHistory.SaveExportNew(dialog.FileName, json
                    ? ActionHistory.ExportJson(events, DateTimeOffset.UtcNow)
                    : ActionHistory.ExportCsv(events));
                historyOut.Text = $"Histórico exportado ({events.Length} " +
                    $"evento(s)) para {dialog.FileName}. Revise antes de " +
                    "compartilhar.";
            }
            catch (Exception ex)
            { historyOut.Text = "Exportação não concluída: " + FriendlyError.Describe(ex); }
        }
        var historyJson = Btn("Exportar histórico em JSON…");
        historyJson.Click += (_, _) => ExportHistory(true);
        var historyCsv = Btn("Exportar histórico em CSV…");
        historyCsv.Click += (_, _) => ExportHistory(false);

        Label("Manutenção agendada opcional, desligada por padrão e somente " +
              "relatório: estima limpeza profunda/sistema e resume a " +
              "quarentena em relatório local. Nunca limpa, move, quarentena, " +
              "repara ou exclui automaticamente; agir exige você confirmar " +
              "depois aqui no aplicativo.");
        var maintenanceOut = Output();
        void ShowMaintenance()
        {
            var config = ScheduledMaintenance.LoadConfig(
                ScheduledMaintenance.ProductionConfigPath());
            var last = ScheduledMaintenance.LoadLastReport(
                ScheduledMaintenance.ProductionReportPath());
            maintenanceOut.Text =
                (config.Enabled
                    ? $"Ativa ({config.Frequency}, {config.Day} " +
                      $"{config.Hour:D2}:{config.Minute:D2}); próxima " +
                      $"referência {ScheduledMaintenance.NextRun(config, DateTimeOffset.Now):g}. Somente relatório."
                    : "Desligada (padrão). Nada roda automaticamente.") +
                (last is null ? "\nNenhum relatório gerado ainda."
                    : $"\nÚltimo relatório {last.CompletedUtc.ToLocalTime():g}: " +
                      $"{last.DeepCandidates} candidato(s) de limpeza " +
                      $"profunda ({Bytes(last.DeepBytes)}), " +
                      $"{last.SystemFiles} de sistema ({Bytes(last.SystemBytes)}), " +
                      $"quarentena {last.QuarantineItems} item(ns) " +
                      $"({Bytes(last.QuarantineBytes)}). Nada foi alterado.");
        }
        ShowMaintenance();
        var maintenanceFrequency = new ComboBox { Margin = new Thickness(0, 4, 0, 4) };
        maintenanceFrequency.Items.Add("Semanal");
        maintenanceFrequency.Items.Add("Diária");
        maintenanceFrequency.SelectedIndex = 0;
        panel.Children.Add(new TextBlock { Text = "Manutenção agendada: frequência" });
        panel.Children.Add(maintenanceFrequency);
        var maintenanceDay = new ComboBox { Margin = new Thickness(0, 4, 0, 4) };
        foreach (var day in new[] { "Segunda", "Terça", "Quarta", "Quinta", "Sexta", "Sábado", "Domingo" })
            maintenanceDay.Items.Add(day);
        maintenanceDay.SelectedIndex = 0;
        panel.Children.Add(new TextBlock { Text = "Manutenção agendada: dia (semanal)" });
        panel.Children.Add(maintenanceDay);
        var maintenanceHour = new ComboBox { Margin = new Thickness(0, 4, 0, 4) };
        for (var h = 0; h < 24; h++) maintenanceHour.Items.Add($"{h:D2}:00");
        maintenanceHour.SelectedIndex = 9;
        panel.Children.Add(new TextBlock { Text = "Manutenção agendada: hora" });
        panel.Children.Add(maintenanceHour);
        var maintenanceSave = Btn("Ativar manutenção agendada (só relatório)");
        maintenanceSave.Click += async (_, _) =>
        {
            var days = new[] { DayOfWeek.Monday, DayOfWeek.Tuesday, DayOfWeek.Wednesday,
                DayOfWeek.Thursday, DayOfWeek.Friday, DayOfWeek.Saturday, DayOfWeek.Sunday };
            var config = new MaintenanceScheduleConfig(true,
                maintenanceFrequency.SelectedIndex == 1 ? "diaria" : "semanal",
                days[Math.Max(0, maintenanceDay.SelectedIndex)],
                Math.Max(0, maintenanceHour.SelectedIndex), 0);
            if (SentinelDialog.Show(this,
                    "Agendar manutenção que só gera relatório local de " +
                    "estimativas? Nunca limpa, move, quarentena, repara ou " +
                    "exclui automaticamente.",
                    "Confirmar manutenção agendada", MessageBoxButton.OKCancel,
                    MessageBoxImage.Question) != MessageBoxResult.OK) return;
            await RunAsync("Salvando manutenção agendada…", async token =>
            {
                var ok = await Task.Run(() =>
                    ScheduledMaintenance.SetScheduledProduction(true, config), token);
                ActionHistory.RecordProduction("manutencao-agendada",
                    "ativar", ok ? "concluido" : "indisponivel",
                    config.Frequency);
                if (!ok) maintenanceOut.Text =
                    "Não foi possível ativar; nada foi presumido.";
                else ShowMaintenance();
            }, maintenanceOut);
        };
        var maintenanceRemove = Btn("Desativar manutenção agendada");
        maintenanceRemove.Click += async (_, _) =>
        {
            var current = ScheduledMaintenance.LoadConfig(
                ScheduledMaintenance.ProductionConfigPath());
            await RunAsync("Desativando manutenção agendada…", async token =>
            {
                var ok = await Task.Run(() =>
                    ScheduledMaintenance.SetScheduledProduction(false, current), token);
                ActionHistory.RecordProduction("manutencao-agendada",
                    "desativar", ok ? "concluido" : "indisponivel", "");
                if (!ok) maintenanceOut.Text =
                    "Não foi possível desativar; nada foi presumido.";
                else ShowMaintenance();
            }, maintenanceOut);
        };
        var maintenanceNow = Btn("Gerar relatório de manutenção agora (só relatório)");
        maintenanceNow.Click += async (_, _) => await RunAsync(
            "Gerando relatório…", async token =>
            {
                var report = await Task.Run(() =>
                    ScheduledMaintenance.RunProductionReportOnly(token), token);
                maintenanceOut.Text = report.Accepted
                    ? $"Relatório gerado: {report.DeepCandidates} candidato(s) " +
                      $"de limpeza profunda ({Bytes(report.DeepBytes)}), " +
                      $"{report.SystemFiles} de sistema " +
                      $"({Bytes(report.SystemBytes)}), quarentena " +
                      $"{report.QuarantineItems} item(ns). Nada foi " +
                      "limpo ou alterado; confirme aqui se quiser agir."
                    : $"Relatório não concluído ({report.State}); nada foi alterado.";
            }, maintenanceOut);

        var close = Btn("Fechar");
        close.Click += (_, _) => Close();
        Content = new ScrollViewer
        {
            Content = panel, VerticalScrollBarVisibility = ScrollBarVisibility.Auto
        };
        Closing += (_, e) =>
        {
            if (active is not null)
            {
                e.Cancel = true;
                active.Cancel();
            }
        };
        SentinelTheme.Apply(this, dark);
        if (dark && !SystemParameters.HighContrast)
        {
            Background = new SolidColorBrush(Color.FromRgb(13, 27, 40));
            Foreground = new SolidColorBrush(Color.FromRgb(238, 246, 250));
            if (owner?.TryFindResource("ToolbarButtonStyle") is Style style)
                foreach (var button in buttons) button.Style = style;
        }
        _ = section;
    }
}

