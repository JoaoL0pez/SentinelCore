using System.Windows;
using System.Windows.Controls;

namespace SentinelCore.Desktop;

// DESK-65: native chooser for a backup version to restore. Lists
// host-collected versions newest first; partial versions are
// declared partial, never shown as complete. Selecting here is not
// consent: the caller still asks native confirmation with the
// quantified summary before restoring.
internal sealed class BackupVersionWindow : Window
{
    internal BackupVersionInfo? Selected { get; private set; }

    internal BackupVersionWindow(Window owner,
        IReadOnlyList<BackupVersionInfo> versions, bool dark)
    {
        Owner = owner; Title = "SentinelCore · Escolher versão do backup";
        Width = 640; Height = 480; MinWidth = 440; MinHeight = 340;
        ShowInTaskbar = false;
        WindowStartupLocation = WindowStartupLocation.CenterOwner;
        var panel = new StackPanel { Margin = new Thickness(20) };
        panel.Children.Add(new TextBlock
        {
            Text = "Escolher versão para restaurar",
            FontWeight = FontWeights.SemiBold, TextWrapping = TextWrapping.Wrap,
            Margin = new Thickness(0, 4, 0, 8)
        });
        panel.Children.Add(new TextBlock
        {
            Text = "Versões mais recentes primeiro. Versão parcial não " +
                "contém todos os arquivos (limite atingido na criação). " +
                "Arquivos atuais diferentes serão preservados antes de " +
                "serem substituídos; nada é excluído.",
            TextWrapping = TextWrapping.Wrap, Margin = new Thickness(0, 4, 0, 8)
        });
        var list = new ListBox { Height = 220, Margin = new Thickness(0, 3, 0, 3) };
        foreach (var version in versions)
            list.Items.Add(Describe(version));
        if (versions.Count > 0) list.SelectedIndex = 0;
        var restore = new Button
        {
            Content = "Restaurar versão selecionada…",
            IsEnabled = versions.Count > 0,
            Padding = new Thickness(10, 6, 10, 6),
            Margin = new Thickness(0, 3, 0, 3)
        };
        var cancel = new Button
        {
            Content = "Cancelar", IsCancel = true,
            Padding = new Thickness(10, 6, 10, 6),
            Margin = new Thickness(0, 3, 0, 3)
        };
        list.SelectionChanged += (_, _) =>
            restore.IsEnabled = list.SelectedIndex >= 0;
        restore.Click += (_, _) =>
        {
            if (list.SelectedIndex < 0) return;
            Selected = versions[list.SelectedIndex];
            DialogResult = true;
        };
        panel.Children.Add(list); panel.Children.Add(restore);
        panel.Children.Add(cancel);
        Content = new ScrollViewer
        {
            Content = panel,
            VerticalScrollBarVisibility = ScrollBarVisibility.Auto
        };
        SentinelTheme.Apply(this, dark);
    }

    internal static string Describe(BackupVersionInfo version) =>
        $"{(version.CreatedUtc is { } created ? created.ToLocalTime().ToString("g") : "data desconhecida")}" +
        $" · {(version.Complete ? "completa" : "PARCIAL")}" +
        $" · {version.Files} arquivo(s) · {version.Bytes} bytes";
}
