using System.ComponentModel;
using System.IO;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Data;
using System.Windows.Media;

namespace SentinelCore.Desktop;

// Owned modal: shares the parent's monitor/modal gate and never runs beside individual inspection.
internal sealed class ApplicationBatchWindow : Window
{
    private readonly CancellationToken closing;
    private readonly CatalogVisualEntry[] visuals;
    private readonly ApplicationCatalogEntry[] entries;
    private readonly Dictionary<CatalogVisualEntry, int> indexes = new(ReferenceEqualityComparer.Instance);
    private CancellationTokenSource? active;
    private BatchPlan? plan;
    private readonly ListBox catalog = new() { Height = 260, SelectionMode = SelectionMode.Multiple };
    private readonly TextBox search = new() { MaxLength = 256, Margin = new Thickness(0, 4, 0, 6) };
    private readonly TextBox output = new() { IsReadOnly = true, TextWrapping = TextWrapping.Wrap, VerticalScrollBarVisibility = ScrollBarVisibility.Auto, Height = 210 };
    private readonly TextBlock summary = new() { TextWrapping = TextWrapping.Wrap, Margin = new Thickness(0, 6, 0, 6) };
    private readonly TextBlock status = new() { TextWrapping = TextWrapping.Wrap };
    private readonly ProgressBar overall = new() { Minimum = 0, Maximum = 100, Height = 8, Margin = new Thickness(0, 4, 0, 4) };
    private readonly ProgressBar individual = new() { Minimum = 0, Maximum = 100, Height = 8, Margin = new Thickness(0, 4, 0, 4) };
    private readonly Button select = new() { Content = "Selecionar sugestões visíveis", Padding = new Thickness(10, 6, 10, 6), Margin = new Thickness(0,0,8,4) };
    private readonly Button clear = new() { Content = "Limpar seleção", Padding = new Thickness(10, 6, 10, 6), Margin = new Thickness(0,0,8,4) };
    private readonly Button run = new() { Content = "Confirmar e analisar lote", IsEnabled = false, Padding = new Thickness(10, 6, 10, 6), Margin = new Thickness(0,0,8,4) };
    private readonly Button cancel = new() { Content = "Cancelar", IsEnabled = false, Padding = new Thickness(10, 6, 10, 6), Margin = new Thickness(0,0,8,4) };
    private bool updating;

    internal ApplicationBatchWindow(Window owner, CatalogVisualEntry[] source, DataTemplate visualTemplate, CancellationToken closing, Style? darkStyle)
    {
        this.closing = closing; visuals = source.ToArray(); entries = visuals.Select(x => x.Entry).ToArray();
        for (int i = 0; i < visuals.Length; i++) indexes.Add(visuals[i], i);
        Owner = owner; Title = "SentinelCore · Inspeção em lote"; Width = 800; Height = 820; MinWidth = 460; MinHeight = 420;
        ShowInTaskbar = false; WindowStartupLocation = WindowStartupLocation.CenterOwner;
        var panel = new StackPanel { Margin = new Thickness(20) };
        void Label(string text) => panel.Children.Add(new TextBlock { Text = text, TextWrapping = TextWrapping.Wrap, Margin = new Thickness(0,4,0,4) });
        Label("Selecione aplicativos conhecidos. Até quatro caminhos distintos por lote, 64 MiB por arquivo e 256 MiB reservados. Apenas SHA-256; não é análise de malware.");
        Label("Pesquisar (alterar a pesquisa limpa a seleção):"); panel.Children.Add(search);
        var template = new DataTemplate(typeof(CatalogVisualEntry));
        var row = new FrameworkElementFactory(typeof(StackPanel)); row.SetValue(StackPanel.OrientationProperty, Orientation.Horizontal);
        var check = new FrameworkElementFactory(typeof(CheckBox)); check.SetValue(UIElement.IsHitTestVisibleProperty, false); check.SetValue(UIElement.FocusableProperty, false);
        check.SetValue(FrameworkElement.VerticalAlignmentProperty, VerticalAlignment.Center); check.SetValue(FrameworkElement.MarginProperty, new Thickness(4));
        check.SetBinding(CheckBox.IsCheckedProperty, new Binding("IsSelected") { Mode = BindingMode.OneWay, RelativeSource = new RelativeSource(RelativeSourceMode.FindAncestor, typeof(ListBoxItem), 1) }); row.AppendChild(check);
        var visual = new FrameworkElementFactory(typeof(ContentPresenter)); visual.SetBinding(ContentPresenter.ContentProperty, new Binding()); visual.SetValue(ContentPresenter.ContentTemplateProperty, visualTemplate); row.AppendChild(visual);
        template.VisualTree = row; catalog.ItemTemplate = template; panel.Children.Add(catalog);
        var selectionButtons = new WrapPanel(); selectionButtons.Children.Add(select); selectionButtons.Children.Add(clear); panel.Children.Add(selectionButtons);
        panel.Children.Add(summary); Label("Revisão dos alvos e resultados (somente nesta janela):"); panel.Children.Add(output);
        var actions = new WrapPanel(); actions.Children.Add(run); actions.Children.Add(cancel); panel.Children.Add(actions);
        Label("Progresso geral — arquivos finalizados"); panel.Children.Add(overall); Label("Leitura do arquivo atual"); panel.Children.Add(individual); panel.Children.Add(status);
        Content = new ScrollViewer { Content = panel, VerticalScrollBarVisibility = ScrollBarVisibility.Auto };
        SentinelTheme.Apply(this, darkStyle is not null);
        System.Windows.Automation.AutomationProperties.SetName(search, "Pesquisar aplicativos do lote");
        System.Windows.Automation.AutomationProperties.SetName(catalog, "Selecionar aplicativos para lote");
        System.Windows.Automation.AutomationProperties.SetName(output, "Revisão e resultados do lote");
        System.Windows.Automation.AutomationProperties.SetName(overall, "Progresso geral do lote");
        System.Windows.Automation.AutomationProperties.SetName(individual, "Progresso individual");
        if (darkStyle is not null && !SystemParameters.HighContrast)
        {
            Background = new SolidColorBrush(Color.FromRgb(16,28,41)); Foreground = new SolidColorBrush(Color.FromRgb(235,245,255));
            foreach (Control control in new Control[] { search, catalog, output, overall, individual })
            { control.Background = new SolidColorBrush(Color.FromRgb(29,47,65)); control.Foreground = Foreground; }
            overall.Foreground = individual.Foreground = new SolidColorBrush(Color.FromRgb(66,232,210));
            foreach (Button button in new[] { select, clear, run, cancel }) button.Style = darkStyle;
        }
        search.TextChanged += (_, _) => Filter();
        catalog.SelectionChanged += (_, _) => { if (!updating && active is null) Review(); };
        select.Click += (_, _) => { if (active is not null) return; updating = true; try { catalog.UnselectAll(); foreach (CatalogVisualEntry item in catalog.Items) if (item.Entry.Candidate is not null) catalog.SelectedItems.Add(item); } finally { updating = false; } Review(); };
        clear.Click += (_, _) => { if (active is null) { catalog.UnselectAll(); Review(); } };
        run.Click += async (_, _) => await RunAsync();
        cancel.Click += (_, _) => RequestCancel();
        Filter();
    }

    private static string Describe(string state) => state switch
    {
        "a_confirmar" => "A confirmar", "sem_alvo" => "Sem alvo identificado", "duplicado" => "Caminho duplicado",
        "limite_lote" => "Fora do limite deste lote", "hash_calculado" => "SHA-256 calculado", "indisponivel" => "Leitura recusada ou incompleta",
        "interrompido" => "Interrompido; sem hash", "nao_iniciado" => "Não iniciado", _ => "Desconhecido"
    };
    private void Filter()
    {
        if (active is not null) return;
        updating = true;
        try { catalog.UnselectAll(); var matched = ApplicationCatalog.Filter(entries, search.Text).ToHashSet(); catalog.ItemsSource = visuals.Where(x => matched.Contains(x.Entry)).ToArray(); }
        finally { updating = false; }
        Review();
    }
    private void Review()
    {
        plan = null; run.IsEnabled = false; overall.Value = individual.Value = 0; status.Text = "Nenhuma leitura em andamento.";
        try
        {
            plan = ApplicationBatchPlan.Create(entries, catalog.SelectedItems.Cast<CatalogVisualEntry>().Select(x => indexes[x]).ToArray(), closing);
            summary.Text = $"{plan.Rows.Count} selecionados · {plan.EligibleCount} alvos sugeridos · {plan.Rows.Count - plan.EligibleCount} excluídos · {plan.ReservedBytes / 1048576} MiB reservados.";
            output.Text = string.Join("\n", plan.Rows.Select(x => $"{x.Name}: {Describe(x.State)}" + (x.Path is null ? "" : $"\n  {x.Path}")));
            run.IsEnabled = plan.EligibleCount > 0;
        }
        catch (Exception ex) when (ex is InvalidDataException or OperationCanceledException) { summary.Text = "Seleção indisponível."; output.Clear(); }
    }
    private void SetBusy(bool busy)
    {
        search.IsEnabled = catalog.IsEnabled = select.IsEnabled = clear.IsEnabled = !busy;
        run.IsEnabled = !busy && plan is { EligibleCount: > 0 }; cancel.IsEnabled = busy;
    }
    private async Task RunAsync()
    {
        if (active is not null || closing.IsCancellationRequested || plan is not { EligibleCount: > 0 } frozen) return;
        var targets = frozen.Rows.Where(x => x.Path is not null).Select(x => $"{x.Name} ({entries[x.Index].CandidateSource})\n{x.Path}");
        if (SentinelDialog.Show(this, $"Confirmar {frozen.EligibleCount} arquivo(s) conhecido(s)? As sugestões podem apontar para auxiliares. Sem assinatura ou veredito de segurança.\n\n" + string.Join("\n\n", targets), "Confirmar alvos do lote", MessageBoxButton.YesNo, MessageBoxImage.Question, MessageBoxResult.No) != MessageBoxResult.Yes) return;
        using var request = CancellationTokenSource.CreateLinkedTokenSource(closing);
        active = request; SetBusy(true); overall.Value = individual.Value = 0; output.Clear(); status.Text = "Iniciando lote…";
        IProgress<BatchReadProgress> progress = new Progress<BatchReadProgress>(p =>
        {
            if (active != request || request.IsCancellationRequested) return;
            overall.Value = p.Completed * 100 / p.Total; individual.Value = p.Percent;
            status.Text = $"{p.Completed}/{p.Total} finalizados · {p.Name} · leitura {p.Percent}%";
        });
        try
        {
            var results = await Task.Run(() => ApplicationBatchRunner.Run(frozen, true, request.Token, progress.Report));
            int done = results.Count(x => x.State is "hash_calculado" or "indisponivel");
            int hashes = results.Count(x => x.State == "hash_calculado");
            overall.Value = done * 100 / frozen.EligibleCount; individual.Value = 0;
            summary.Text = $"{hashes} hashes calculados · {done}/{frozen.EligibleCount} finalizados · {results.Count - hashes} sem hash (inclui exclusões).";
            status.Text = results.Any(x => x.State is "interrompido" or "nao_iniciado") ? "Lote interrompido. Resultados completos anteriores preservados." : "Lote encerrado. Nenhum veredito de segurança.";
            output.Text = string.Join("\n\n", results.Select(x => $"{x.Target.Name}: {Describe(x.State)}" + (x.Result is null ? "" : $"\n{x.Target.Path}\nBytes: {x.Result.Bytes}\nSHA-256: {x.Result.Sha256}")));
        }
        catch (Exception ex) when (ex is InvalidDataException or OperationCanceledException) { summary.Text = "Lote indisponível."; output.Clear(); status.Text = "Nenhum resultado publicado."; }
        finally { active = null; plan = null; SetBusy(false); }
    }
    private void RequestCancel() { if (active is not null) { active.Cancel(); cancel.IsEnabled = false; status.Text = "Cancelamento solicitado; aguardando retorno da leitura."; } }
    protected override void OnClosing(CancelEventArgs e)
    {
        if (active is not null) { RequestCancel(); e.Cancel = true; }
        base.OnClosing(e);
    }
}
