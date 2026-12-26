using System.Windows;
using System.Windows.Controls;

namespace SentinelCore.Desktop;

// DESK-53: manageable quarantine window. Lists antivirus and cleanup
// quarantine items; restore goes through the existing consented undo
// paths and permanent deletion requires an explicit irreversible
// confirmation. Nothing is deleted by age or automatically.
internal sealed class QuarantineWindow : Window
{
    internal QuarantineWindow(Window owner, CancellationToken lifetime, bool dark = true)
    {
        Owner = owner; Title = "SentinelCore · Quarentena gerenciável";
        Width = 720; Height = 560; MinWidth = 460; MinHeight = 380;
        ShowInTaskbar = false; WindowStartupLocation = WindowStartupLocation.CenterOwner;
        var panel = new StackPanel { Margin = new Thickness(20) };
        panel.Children.Add(new TextBlock
        {
            Text = "Quarentena gerenciável", FontWeight = FontWeights.SemiBold,
            TextWrapping = TextWrapping.Wrap, Margin = new Thickness(0, 4, 0, 8)
        });
        panel.Children.Add(new TextBlock
        {
            Text = "Itens em quarentena do antivírus e da limpeza. Restaurar devolve o item ao local de origem (se estiver livre). Excluir permanentemente é irreversível, só acontece com a sua confirmação explícita e nunca automaticamente. Restaurar item sinalizado pode trazer de volta um arquivo perigoso: só restaure se tiver certeza de que é falso positivo.",
            TextWrapping = TextWrapping.Wrap, Margin = new Thickness(0, 4, 0, 8)
        });
        var list = new ListBox { Height = 260, Margin = new Thickness(0, 3, 0, 3) };
        var status = new TextBlock { TextWrapping = TextWrapping.Wrap, Margin = new Thickness(0, 4, 0, 8) };
        var refresh = new Button { Content = "Atualizar lista", Padding = new Thickness(10, 6, 10, 6), Margin = new Thickness(0, 3, 0, 3) };
        var restore = new Button { Content = "Restaurar item selecionado…", IsEnabled = false, Padding = new Thickness(10, 6, 10, 6), Margin = new Thickness(0, 3, 0, 3) };
        var delete = new Button { Content = "Excluir permanentemente o item selecionado…", IsEnabled = false, Padding = new Thickness(10, 6, 10, 6), Margin = new Thickness(0, 3, 0, 3) };
        var close = new Button { Content = "Fechar", Padding = new Thickness(10, 6, 10, 6), Margin = new Thickness(0, 3, 0, 3) };
        panel.Children.Add(list); panel.Children.Add(status);
        panel.Children.Add(refresh); panel.Children.Add(restore);
        panel.Children.Add(delete); panel.Children.Add(close);
        Content = new ScrollViewer { Content = panel, VerticalScrollBarVisibility = ScrollBarVisibility.Auto };
        SentinelTheme.Apply(this, dark);

        var entries = Array.Empty<QuarantineEntry>();
        void Reload()
        {
            entries = QuarantineManager.ListProduction();
            list.Items.Clear();
            foreach (var entry in entries) list.Items.Add(QuarantineManager.Describe(entry));
            var total = entries.Sum(e => e.Bytes);
            status.Text = entries.Length == 0
                ? "Nenhum item em quarentena."
                : $"{entries.Length} item(ns) em quarentena, {total} bytes no total. Selecione um item para restaurar ou excluir.";
            restore.IsEnabled = delete.IsEnabled = false;
        }
        list.SelectionChanged += (_, _) =>
            restore.IsEnabled = delete.IsEnabled = list.SelectedIndex >= 0;
        refresh.Click += (_, _) => Reload();
        restore.Click += async (_, _) =>
        {
            if (list.SelectedIndex < 0) return;
            var entry = entries[list.SelectedIndex];
            if (SentinelDialog.Show(this,
                    $"Restaurar \"{entry.Name}\" ao local de origem?\n\n" +
                    (entry.Kind == "antivirus"
                        ? "Este item foi sinalizado pelo antivírus. Só restaure se tiver certeza de que é falso positivo."
                        : "Os arquivos de limpeza voltarão às pastas de origem, se estiverem livres."),
                    "Confirmar restauração", MessageBoxButton.OKCancel,
                    MessageBoxImage.Warning) != MessageBoxResult.OK) return;
            restore.IsEnabled = delete.IsEnabled = false;
            try
            {
                var result = await Task.Run(() =>
                    QuarantineManager.RestoreProduction(entry, lifetime));
                ActionHistory.RecordProduction("quarentena", "restaurar",
                    result.State, entry.Name, entry.Bytes, 1);
                Reload();
                status.Text = result.Accepted
                    ? $"Restaurado: {entry.Name}."
                    : $"Não restaurado ({result.State}); o item continua em quarentena.";
            }
            catch (OperationCanceledException) { status.Text = "Restauração cancelada."; }
        };
        delete.Click += async (_, _) =>
        {
            if (list.SelectedIndex < 0) return;
            var entry = entries[list.SelectedIndex];
            if (SentinelDialog.Show(this,
                    $"Excluir PERMANENTEMENTE \"{entry.Name}\" da quarentena?\n\n" +
                    "Esta ação é irreversível: o item não poderá ser restaurado depois. " +
                    "Nada fora da quarentena será tocado.",
                    "Confirmar exclusão permanente", MessageBoxButton.OKCancel,
                    MessageBoxImage.Warning) != MessageBoxResult.OK) return;
            restore.IsEnabled = delete.IsEnabled = false;
            try
            {
                var result = await Task.Run(() =>
                    QuarantineManager.DeleteProduction(entry, true, lifetime));
                ActionHistory.RecordProduction("quarentena",
                    "excluir-permanente", result.State, entry.Name,
                    entry.Bytes, 1);
                Reload();
                status.Text = result.Accepted
                    ? $"Excluído permanentemente: {entry.Name}."
                    : $"Não excluído ({result.State}); nada foi presumido.";
            }
            catch (OperationCanceledException) { status.Text = "Exclusão cancelada."; }
        };
        close.Click += (_, _) => Close();
        Reload();
    }
}

