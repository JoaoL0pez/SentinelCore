using System.ComponentModel;
using System.IO;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Media;
using Microsoft.Win32;

namespace SentinelCore.Desktop;

// Only the native window accepts a path or reference; no renderer arguments.
internal sealed class FileIntegrityWindow : Window
{
    private readonly CancellationToken closing;
    private CancellationTokenSource? active;
    private ApplicationCatalogEntry[] entries = [];
    private CatalogVisualEntry[] visuals = [];
    private bool initialLoadStarted;
    private string? suggestedPath;
    private string candidateSource = "seleção manual";
    private readonly ProgressBar progressBar = new() { Minimum = 0, Maximum = 100, Height = 8, Visibility = Visibility.Collapsed };
    private readonly TextBlock progressLabel = new() { Visibility = Visibility.Collapsed, TextWrapping = TextWrapping.Wrap };
    private readonly TextBox search = new() { MaxLength = 256, Margin = new Thickness(0, 4, 0, 6) };
    private readonly ListBox catalog = new() { Height = 300, Margin = new Thickness(0, 4, 0, 6) };
    private readonly TextBlock coverage = new() { Text = "Preparando catálogo…", TextWrapping = TextWrapping.Wrap };
    private readonly Button load = new() { Content = "Atualizar aplicativos", Padding = new Thickness(12, 6, 12, 6) };
    private readonly Button browse = new() { Content = "Selecionar outro arquivo…", Padding = new Thickness(12, 6, 12, 6) };
    private readonly TextBox path = new() { IsReadOnly = true, TextWrapping = TextWrapping.Wrap, Margin = new Thickness(0, 6, 0, 12) };
    private readonly TextBox reference = new() { Margin = new Thickness(0, 6, 0, 12) };
    private readonly CheckBox signature = new() { Content = "Verificar assinatura digital (opcional, .exe/.dll)", Margin = new Thickness(0, 0, 0, 12) };
    private readonly Button inspect = new() { Content = "Analisar aplicativo selecionado", IsEnabled = false, Padding = new Thickness(12, 6, 12, 6) };
    private readonly Button batch = new() { Content = "Inspecionar aplicativos em lote…", IsEnabled = false, Padding = new Thickness(12, 6, 12, 6), Margin = new Thickness(0, 4, 0, 6) };
    private Style? batchDarkStyle;
    private readonly Button cancel = new() { Content = "Cancelar", IsEnabled = false, Padding = new Thickness(12, 6, 12, 6) };
    private readonly TextBlock summary = new() { TextWrapping = TextWrapping.Wrap, FontSize = 14, Margin = new Thickness(0, 12, 0, 6), Text = "Nenhuma leitura realizada." };
    private readonly TextBox output = new() { IsReadOnly = true, TextWrapping = TextWrapping.Wrap, BorderThickness = new Thickness(0), Text = "Nenhuma leitura realizada.", Margin = new Thickness(0, 12, 0, 0) };
    private readonly Expander details = new() { Header = "Detalhes técnicos e comparação SHA-256", IsExpanded = false, Margin = new Thickness(0, 12, 0, 0) };

    internal FileIntegrityWindow(Window owner, CancellationToken closing, bool dark = false)
    {
        this.closing = closing;
        Owner = owner; Title = "SentinelCore · Inspeção de aplicativos e arquivos"; Width = 800; Height = 800; MinWidth = 460; MinHeight = 420;
        WindowStartupLocation = WindowStartupLocation.CenterOwner; ShowInTaskbar = false;
        var panel = new StackPanel { Margin = new Thickness(20) };
        void Label(Panel target, string value) => target.Children.Add(new TextBlock { Text = value, TextWrapping = TextWrapping.Wrap, Margin = new Thickness(0, 4, 0, 4) });
        Label(panel, "Escolha um aplicativo conhecido e clique em Analisar. A inspeção verifica um arquivo associado, não executa aplicativos, não procura malware e não substitui o antivírus.");
        Label(panel, "Aplicativos registrados no Windows (a lista não inclui necessariamente todos os aplicativos instalados).");
        panel.Children.Add(load); panel.Children.Add(coverage);
        Label(panel, "Pesquisar por nome, fabricante ou versão:"); panel.Children.Add(search);
        System.Windows.Automation.AutomationProperties.SetName(search, "Pesquisar aplicativos");
        System.Windows.Automation.AutomationProperties.SetName(catalog, "Aplicativos registrados");
        // Virtualized native list; frozen local bitmap or generic fallback.
        var template = new DataTemplate(typeof(CatalogVisualEntry));
        var row = new FrameworkElementFactory(typeof(StackPanel)); row.SetValue(StackPanel.OrientationProperty, Orientation.Horizontal);
        var imageBox = new FrameworkElementFactory(typeof(Grid)); imageBox.SetValue(FrameworkElement.WidthProperty, 40d); imageBox.SetValue(FrameworkElement.HeightProperty, 40d); imageBox.SetValue(FrameworkElement.MarginProperty, new Thickness(4, 4, 12, 4));
        var image = new FrameworkElementFactory(typeof(Image)); image.SetBinding(Image.SourceProperty, new System.Windows.Data.Binding("Icon")); image.SetValue(FrameworkElement.WidthProperty, 32d); image.SetValue(FrameworkElement.HeightProperty, 32d); imageBox.AppendChild(image);
        var glyph = new FrameworkElementFactory(typeof(TextBlock)); glyph.SetBinding(TextBlock.TextProperty, new System.Windows.Data.Binding("Glyph")); glyph.SetValue(TextBlock.FontSizeProperty, 24d); glyph.SetValue(FrameworkElement.HorizontalAlignmentProperty, HorizontalAlignment.Center); glyph.SetValue(FrameworkElement.VerticalAlignmentProperty, VerticalAlignment.Center); imageBox.AppendChild(glyph); row.AppendChild(imageBox);
        var label = new FrameworkElementFactory(typeof(TextBlock)); label.SetBinding(TextBlock.TextProperty, new System.Windows.Data.Binding("Caption")); label.SetValue(TextBlock.TextWrappingProperty, TextWrapping.Wrap); label.SetValue(FrameworkElement.VerticalAlignmentProperty, VerticalAlignment.Center); row.AppendChild(label);
        template.VisualTree = row; catalog.ItemTemplate = template;
        panel.Children.Add(catalog); panel.Children.Add(batch);
        Label(panel, "Selecione um aplicativo conhecido. SHA-256 até 64 MiB; assinatura opcional até 16 MiB.");
        panel.Children.Add(signature);
        inspect.Margin = new Thickness(0, 0, 8, 4); cancel.Margin = new Thickness(0, 0, 0, 4);
        var buttons = new WrapPanel(); buttons.Children.Add(inspect); buttons.Children.Add(cancel); panel.Children.Add(buttons);
        panel.Children.Add(progressLabel); panel.Children.Add(progressBar);
        System.Windows.Automation.AutomationProperties.SetName(progressBar, "Progresso da leitura SHA-256");
        panel.Children.Add(summary);
        panel.Children.Add(browse);
        var technical = new StackPanel();
        Label(technical, "Arquivo associado à inspeção (sugestões não comprovam o executável principal):"); technical.Children.Add(path);
        System.Windows.Automation.AutomationProperties.SetName(path, "Caminho do arquivo selecionado");
        Label(technical, "SHA-256 de referência opcional (64 caracteres hexadecimais, obtidos de fonte confiável):"); technical.Children.Add(reference);
        System.Windows.Automation.AutomationProperties.SetName(reference, "SHA-256 de referência");
        technical.Children.Add(output);
        Label(technical, "A igualdade compara somente os bytes lidos. Sem verificação independente da cadeia, revogação atual, carimbo de tempo ou reputação. Não é isolamento contra alteração concorrente de caminhos.");
        details.Content = technical; panel.Children.Add(details);
        Content = new ScrollViewer { Content = panel, VerticalScrollBarVisibility = ScrollBarVisibility.Auto };
        SentinelTheme.Apply(this, dark);
        // Reuse the owner's branded template; otherwise keep the complete native palette.
        if (dark && !SystemParameters.HighContrast && owner.TryFindResource("ToolbarButtonStyle") is Style buttonStyle)
            ApplyDarkPalette(buttonStyle);
        Loaded += async (_, _) => { if (!initialLoadStarted) { initialLoadStarted = true; await LoadCatalogAsync(); } };
        load.Click += async (_, _) => await LoadCatalogAsync();
        search.TextChanged += (_, _) => RefreshCatalog();
        catalog.SelectionChanged += (_, _) => SelectCatalogEntry();
        batch.Click += (_, _) =>
        {
            if (active is not null || closing.IsCancellationRequested || visuals.Length == 0) return;
            new ApplicationBatchWindow(this, visuals, catalog.ItemTemplate, closing, batchDarkStyle).ShowDialog();
        };
        browse.Click += (_, _) => Browse();
        inspect.Click += async (_, _) => await InspectAsync();
        cancel.Click += (_, _) => { active?.Cancel(); cancel.IsEnabled = false; summary.Text = output.Text = "Cancelamento solicitado; aguardando retorno da leitura."; };
        path.TextChanged += (_, _) => { if (active is null) { reference.Clear(); ResetResult(); UpdateInspectButton(); } };
        reference.TextChanged += (_, _) => { if (active is null) ResetResult(); };
        signature.Checked += (_, _) => { if (active is null) ResetResult(); };
        signature.Unchecked += (_, _) => { if (active is null) ResetResult(); };
    }

    private void ApplyDarkPalette(Style buttonStyle)
    {
        var bg = new SolidColorBrush(Color.FromRgb(16, 28, 41));
        var field = new SolidColorBrush(Color.FromRgb(29, 47, 65));
        var fg = new SolidColorBrush(Color.FromRgb(235, 245, 255));
        Background = bg; Foreground = fg;
        foreach (Control control in new Control[] { search, catalog, path, reference, output })
        { control.Background = field; control.Foreground = fg; }
        // Do not set local button colors: they would override the template's disabled foreground.
        foreach (Button button in new[] { load, browse, inspect, cancel })
            button.Style = buttonStyle;
        batch.Style = buttonStyle; batchDarkStyle = buttonStyle;
        signature.Foreground = fg; details.Foreground = fg;
        progressBar.Background = field; progressBar.Foreground = new SolidColorBrush(Color.FromRgb(66, 232, 210));
    }

    private void ResetResult() => summary.Text = output.Text = "Nenhuma leitura para a entrada atual.";
    private void UpdateInspectButton()
    {
        inspect.Content = catalog.SelectedItem is CatalogVisualEntry || string.IsNullOrEmpty(path.Text) ? "Analisar aplicativo selecionado" : "Verificar arquivo selecionado";
        inspect.IsEnabled = active is null && FileIntegrity.IsLocalPath(path.Text);
    }
    private void SetBusy(bool busy)
    {
        load.IsEnabled = browse.IsEnabled = search.IsEnabled = catalog.IsEnabled = !busy;
        if (busy) inspect.IsEnabled = path.IsEnabled = reference.IsEnabled = signature.IsEnabled = false;
        else { path.IsEnabled = reference.IsEnabled = signature.IsEnabled = true; UpdateInspectButton(); }
        cancel.IsEnabled = busy; batch.IsEnabled = !busy && visuals.Length > 0;
    }

    private void RefreshCatalog()
    {
        var matched = ApplicationCatalog.Filter(entries, search.Text).ToHashSet();
        catalog.ItemsSource = visuals.Where(x => matched.Contains(x.Entry)).ToArray();
    }

    private void SelectCatalogEntry()
    {
        if (active is not null) return;
        suggestedPath = null; candidateSource = "seleção manual"; path.Clear(); ResetResult();
        if (catalog.SelectedItem is not CatalogVisualEntry visual) { UpdateInspectButton(); return; }
        var entry = visual.Entry;
        suggestedPath = entry.Candidate; candidateSource = entry.CandidateSource; path.Text = suggestedPath ?? "";
        summary.Text = suggestedPath is null ? $"{entry.Name}: arquivo associado não identificado ({candidateSource}). Use Selecionar outro arquivo." :
            $"{entry.Name} selecionado. Clique em Analisar para confirmar o arquivo associado.";
        UpdateInspectButton();
    }

    private void Browse()
    {
        if (active is not null || closing.IsCancellationRequested) return;
        var dialog = new OpenFileDialog { Title = "Selecione um arquivo conhecido em unidade local", Multiselect = false,
            CheckFileExists = true, Filter = "Aplicativos (*.exe;*.dll)|*.exe;*.dll|Todos os arquivos (*.*)|*.*", DereferenceLinks = false };
        if (dialog.ShowDialog(this) != true) return;
        catalog.SelectedItem = null; suggestedPath = null; candidateSource = "seleção manual"; path.Clear(); ResetResult();
        if (!FileIntegrity.IsLocalPath(dialog.FileName)) { summary.Text = "Caminho recusado. Selecione um arquivo local."; return; }
        path.Text = dialog.FileName;
        summary.Text = $"Arquivo selecionado: {Path.GetFileName(dialog.FileName)}"; UpdateInspectButton();
    }

    private async Task LoadCatalogAsync()
    {
        if (active is not null || closing.IsCancellationRequested) return;
        catalog.SelectedItem = null; suggestedPath = null; candidateSource = "seleção manual"; path.Clear(); ResetResult();
        entries = []; visuals = []; RefreshCatalog(); coverage.Text = "Consultando registros locais…";
        using var request = CancellationTokenSource.CreateLinkedTokenSource(closing);
        active = request; request.CancelAfter(TimeSpan.FromSeconds(20)); SetBusy(true);
        try
        {
            var result = await Task.Run(() =>
            {
                var snapshot = ReadSoftware.CollectCatalog(request.Token);
                return (Snapshot: snapshot, Visuals: ApplicationIcons.Collect(snapshot.Entries, request.Token));
            }, request.Token);
            request.Token.ThrowIfCancellationRequested();
            entries = result.Snapshot.Entries; visuals = result.Visuals; RefreshCatalog();
            coverage.Text = $"{entries.Length} registros · {visuals.Count(x => x.Icon is not null)} com ícone local (demais usam ícone genérico) · {entries.Count(x => x.Candidate is not null)} com sugestão de arquivo · {result.Snapshot.SkippedProbes} verificações adicionais não realizadas pelo orçamento. Fontes: {string.Join(" · ", result.Snapshot.Sources.Select(x => $"{x.Origem}: {x.Estado}"))}.";
        }
        catch (OperationCanceledException) { coverage.Text = "Consulta cancelada ou prazo atingido. Nenhum catálogo publicado."; }
        catch (Exception ex) when (ex is IOException or UnauthorizedAccessException or ArgumentException or System.Security.SecurityException)
        { coverage.Text = "Catálogo indisponível. Selecione um arquivo manualmente."; }
        finally { active = null; SetBusy(false); }
    }

    private async Task InspectAsync()
    {
        if (active is not null || closing.IsCancellationRequested) return;
        output.Text = "Resultado indisponível."; summary.Text = output.Text;
        string selected = path.Text, expected = reference.Text;
        string selectedName = (catalog.SelectedItem as CatalogVisualEntry)?.Entry.Name ?? Path.GetFileName(selected);
        bool verifySignature = signature.IsChecked == true;
        if (!FileIntegrity.IsLocalPath(selected) || (expected.Length != 0 && !FileIntegrity.IsReference(expected)))
        { summary.Text = "Selecione um arquivo local e, se desejar, informe uma referência SHA-256 válida."; return; }
        if (suggestedPath is not null && string.Equals(selected, suggestedPath, StringComparison.OrdinalIgnoreCase) &&
            SentinelDialog.Show(this, "Analisar " + (catalog.SelectedItem as CatalogVisualEntry)?.Entry.Name + "? O arquivo associado abaixo pode ser auxiliar. Confirme somente se for conhecido e autorizado.\nOrigem: " + candidateSource + "\n\n" + selected,
                "Confirmar análise", MessageBoxButton.YesNo, MessageBoxImage.Question, MessageBoxResult.No) != MessageBoxResult.Yes) return;
        using var request = CancellationTokenSource.CreateLinkedTokenSource(closing);
        active = request; request.CancelAfter(TimeSpan.FromSeconds(20)); SetBusy(true);
        summary.Text = output.Text = "Lendo arquivo solicitado…";
        progressBar.Value = 0; progressBar.Visibility = progressLabel.Visibility = Visibility.Visible;
        progressLabel.Text = "Preparando leitura…";
        IProgress<int> progress = new Progress<int>(percent =>
        {
            if (active != request || request.IsCancellationRequested) return;
            progressBar.Value = percent;
            progressLabel.Text = percent == 100 ? "Bytes lidos; finalizando verificações…" : $"Leitura SHA-256: {percent}%";
        });
        try
        {
            var result = await Task.Run(() => FileIntegrity.ReadLocal(selected, expected.Length == 0 ? null : expected, request.Token, verifySignature, progress.Report), request.Token);
            request.Token.ThrowIfCancellationRequested();
            string comparison = result.Matches switch { true => "Coincide com a referência informada", false => "Difere da referência informada", _ => "Sem referência" };
            output.Text = $"Origem da seleção: {candidateSource}\nBytes lidos: {result.Bytes}\nSHA-256: {result.Sha256}\n{comparison}. Não é veredito de segurança.\n{FileSignature.Describe(result.Signature)}";
            summary.Text = $"{selectedName} · arquivo associado: {Path.GetFileName(selected)}.\nLeitura concluída. {comparison}.\n{ApplicationCatalog.SignatureSummary(result.Signature)}\nVeja os detalhes técnicos. A inspeção não garante ausência de ameaças.";
        }
        catch (OperationCanceledException) { summary.Text = output.Text = "Leitura cancelada ou prazo cooperativo atingido; nenhum hash publicado."; }
        catch (Exception ex) when (ex is InvalidDataException or IOException or UnauthorizedAccessException or ArgumentException or NotSupportedException or System.Security.SecurityException or DllNotFoundException or EntryPointNotFoundException or BadImageFormatException)
        { summary.Text = output.Text = "Leitura recusada ou incompleta; confira caminho, tamanho, atributos e acesso. Nenhum hash publicado."; }
        finally { progressBar.Visibility = progressLabel.Visibility = Visibility.Collapsed; active = null; SetBusy(false); }
    }
    protected override void OnClosing(CancelEventArgs e)
    {
        // Keep the modal guard until the worker actually returns.
        if (active is not null) { active.Cancel(); e.Cancel = true; cancel.IsEnabled = false; summary.Text = output.Text = "Aguardando retorno da leitura; feche novamente após terminar."; }
        base.OnClosing(e);
    }
}
