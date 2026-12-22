using System.ComponentModel;
using System.Runtime.InteropServices;
using System.Windows;
using System.Windows.Interop;
using System.Windows.Media;

namespace SentinelCore.Desktop;

public partial class MainWindow
{
    // Fixed read of the panel preference, used only for the modal palette.
    private static async Task<bool> ReadModalPaletteAsync(Microsoft.Web.WebView2.Core.CoreWebView2 core) =>
        await core.ExecuteScriptAsync("document.documentElement.dataset.theme === 'dark'") == "true";

    // Documented Win11 DWM attributes; native caption buttons and resizing stay intact.
    private const int CaptionColor = 36, CaptionTextColor = 37;
    private const uint SystemDefaultColor = 0xFFFFFFFF;
    private const uint BrandCaptionColor = 0x003F2C10; // COLORREF: RGB #102C3F
    private const uint BrandCaptionText = 0x00FFFAF0; // COLORREF: RGB #F0FAFF

    [DllImport("dwmapi.dll", ExactSpelling = true)]
    private static extern int DwmSetWindowAttribute(IntPtr hwnd, int attribute, ref uint value, int size);

    protected override void OnSourceInitialized(EventArgs e)
    {
        base.OnSourceInitialized(e);
        SystemParameters.StaticPropertyChanged += OnAppearanceChanged;
        ApplyChromePalette();
    }

    private void OnAppearanceChanged(object? sender, PropertyChangedEventArgs e)
    {
        if (e.PropertyName != nameof(SystemParameters.HighContrast) &&
            e.PropertyName != nameof(SystemParameters.ClientAreaAnimation)) return;
        if (Dispatcher.CheckAccess()) ApplyChromePalette();
        else Dispatcher.BeginInvoke(new Action(ApplyChromePalette));
    }

    private void ApplyChromePalette()
    {
        if (closed) return;
        bool highContrast = SystemParameters.HighContrast;
        ApplyStartupAppearance();
        if (highContrast)
        {
            Toolbar.SetResourceReference(System.Windows.Controls.Border.BackgroundProperty, SystemColors.ControlBrushKey);
            Toolbar.SetResourceReference(System.Windows.Controls.Border.BorderBrushProperty, SystemColors.ControlTextBrushKey);
            ToolbarStatus.SetResourceReference(System.Windows.Controls.TextBlock.ForegroundProperty, SystemColors.ControlTextBrushKey);
        }
        else
        {
            Toolbar.Background = new SolidColorBrush(Color.FromRgb(0x10, 0x2C, 0x3F));
            Toolbar.BorderBrush = new SolidColorBrush(Color.FromRgb(0x28, 0x4C, 0x61));
            ToolbarStatus.Foreground = new SolidColorBrush(Color.FromRgb(0xF0, 0xFA, 0xFF));
        }
        foreach (var button in new[] { NetworkToolsButton, ExportReportButton, OperationLabButton, RefreshButton, MonitorButton, HistoryButton })
        {
            if (highContrast) button.ClearValue(StyleProperty);
            else button.Style = (Style)FindResource("ToolbarButtonStyle");
        }

        // Windows 10 and earlier retain the OS caption, even if the toolbar is branded.
        if (!OperatingSystem.IsWindowsVersionAtLeast(10, 0, 22000)) return;
        var hwnd = new WindowInteropHelper(this).Handle;
        if (hwnd == IntPtr.Zero) return;
        try
        {
            uint background = highContrast ? SystemDefaultColor : BrandCaptionColor;
            uint text = highContrast ? SystemDefaultColor : BrandCaptionText;
            int bgResult = DwmSetWindowAttribute(hwnd, CaptionColor, ref background, sizeof(uint));
            int textResult = DwmSetWindowAttribute(hwnd, CaptionTextColor, ref text, sizeof(uint));
            if (bgResult < 0 || textResult < 0)
            {
                uint reset = SystemDefaultColor;
                _ = DwmSetWindowAttribute(hwnd, CaptionColor, ref reset, sizeof(uint));
                _ = DwmSetWindowAttribute(hwnd, CaptionTextColor, ref reset, sizeof(uint));
            }
        }
        catch (DllNotFoundException) { /* Use the native system caption. */ }
        catch (EntryPointNotFoundException) { /* Use the native system caption. */ }
    }
}
