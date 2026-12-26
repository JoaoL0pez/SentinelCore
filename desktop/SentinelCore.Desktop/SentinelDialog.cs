using System.Windows;
using System.Windows.Controls;
using System.Windows.Input;
using System.Windows.Media;

namespace SentinelCore.Desktop;

// DESK-58: simple native dialogs in the SentinelCore theme (LED
// background, dark/light palette) instead of the plain white system
// MessageBox. Same buttons, same default result and same return type
// as MessageBox.Show, so consent semantics do not change: Esc/close
// maps to Cancel (or No/OK when there is no Cancel), Enter activates
// the declared default button only.
internal static class SentinelDialog
{
    internal static MessageBoxResult Show(Window? owner, string message,
        string title, MessageBoxButton buttons, MessageBoxImage image,
        MessageBoxResult defaultResult = MessageBoxResult.None,
        bool? dark = null)
    {
        var result = buttons switch
        {
            MessageBoxButton.OKCancel => MessageBoxResult.Cancel,
            MessageBoxButton.YesNoCancel => MessageBoxResult.Cancel,
            MessageBoxButton.YesNo => MessageBoxResult.No,
            _ => MessageBoxResult.OK
        };
        var window = new Window
        {
            Title = title,
            Width = 520, MinWidth = 380, MaxWidth = 640,
            SizeToContent = SizeToContent.Height,
            ResizeMode = ResizeMode.NoResize,
            ShowInTaskbar = owner is null,
            WindowStartupLocation = owner is null
                ? WindowStartupLocation.CenterScreen
                : WindowStartupLocation.CenterOwner,
        };
        if (owner is not null) window.Owner = owner;
        var glyph = image switch
        {
            MessageBoxImage.Warning => "!",
            MessageBoxImage.Error => "×",
            MessageBoxImage.Question => "?",
            _ => "i"
        };
        var (_, foreground, surface, border, accent) =
            SentinelTheme.Palette(dark ?? SentinelTheme.CurrentDark);
        var panel = new StackPanel { Margin = new Thickness(22) };
        var header = new StackPanel
        {
            Orientation = Orientation.Horizontal,
            Margin = new Thickness(0, 0, 0, 12)
        };
        header.Children.Add(new Border
        {
            Width = 38, Height = 38, CornerRadius = new CornerRadius(19),
            Background = surface, BorderBrush = accent,
            BorderThickness = new Thickness(2),
            Child = new TextBlock
            {
                Text = glyph, FontSize = 20, FontWeight = FontWeights.Bold,
                Foreground = accent, HorizontalAlignment = HorizontalAlignment.Center,
                VerticalAlignment = VerticalAlignment.Center
            }
        });
        header.Children.Add(new TextBlock
        {
            Text = title, FontSize = 16, FontWeight = FontWeights.SemiBold,
            Foreground = foreground, TextWrapping = TextWrapping.Wrap,
            VerticalAlignment = VerticalAlignment.Center,
            Margin = new Thickness(12, 0, 0, 0), MaxWidth = 400
        });
        panel.Children.Add(header);
        panel.Children.Add(new TextBlock
        {
            Text = message, TextWrapping = TextWrapping.Wrap,
            Foreground = foreground, FontSize = 14,
            Margin = new Thickness(0, 0, 0, 18)
        });
        var row = new StackPanel
        {
            Orientation = Orientation.Horizontal,
            HorizontalAlignment = HorizontalAlignment.Right
        };
        void AddButton(string label, MessageBoxResult value)
        {
            var button = new Button
            {
                Content = label, MinWidth = 96,
                Margin = new Thickness(8, 0, 0, 0),
                IsDefault = value == defaultResult ||
                    (defaultResult == MessageBoxResult.None &&
                     value == MessageBoxResult.OK),
                IsCancel = value == result
            };
            if (button.IsDefault)
            {
                button.BorderBrush = accent;
                button.BorderThickness = new Thickness(2);
                button.FontWeight = FontWeights.SemiBold;
            }
            button.Click += (_, _) => { result = value; window.Close(); };
            row.Children.Add(button);
        }
        switch (buttons)
        {
            case MessageBoxButton.OKCancel:
                AddButton("OK", MessageBoxResult.OK);
                AddButton("Cancelar", MessageBoxResult.Cancel);
                break;
            case MessageBoxButton.YesNoCancel:
                AddButton("Sim", MessageBoxResult.Yes);
                AddButton("Não", MessageBoxResult.No);
                AddButton("Cancelar", MessageBoxResult.Cancel);
                break;
            case MessageBoxButton.YesNo:
                AddButton("Sim", MessageBoxResult.Yes);
                AddButton("Não", MessageBoxResult.No);
                break;
            default:
                AddButton("OK", MessageBoxResult.OK);
                break;
        }
        panel.Children.Add(row);
        window.Content = panel;
        SentinelTheme.Apply(window, dark ?? SentinelTheme.CurrentDark);
        window.PreviewKeyDown += (_, e) =>
        {
            if (e.Key == Key.Escape) window.Close();
        };
        window.ShowDialog();
        _ = border;
        return result;
    }
}
