using System.Runtime.InteropServices;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Interop;
using System.Windows.Media;
using System.Windows.Media.Effects;
using System.Windows.Shapes;

namespace SentinelCore.Desktop;

// DESK-58: shared SentinelCore identity for native windows and simple
// dialogs. Restores the light/LED background shapes (faceted glow,
// LED dots and beams) over the matte surfaces, in dark and light
// themes, instead of plain white native windows. High contrast keeps
// the system palette untouched. Purely visual: no behavior, consent
// or default changes.
internal static class SentinelTheme
{
    internal static bool CurrentDark = true;
    private static SolidColorBrush Brush(byte r, byte g, byte b) =>
        new(Color.FromRgb(r, g, b));

    internal static (Brush Background, Brush Foreground, Brush Surface,
        Brush Border, Brush Accent) Palette(bool dark) => dark
        ? (Brush(13, 27, 40), Brush(238, 246, 250), Brush(29, 47, 65),
           Brush(53, 97, 116), Brush(66, 232, 210))
        : (Brush(243, 241, 236), Brush(32, 36, 42), Brush(251, 250, 247),
           Brush(201, 196, 184), Brush(8, 119, 109));

    // LED/light shapes layer: faceted translucent polygons, glowing
    // beams and LED dots in the lower-right, behind the content.
    internal static Canvas LedLayer(bool dark)
    {
        var canvas = new Canvas { IsHitTestVisible = false, ClipToBounds = true };
        var facet = new SolidColorBrush(dark
            ? Color.FromArgb(46, 20, 148, 140) : Color.FromArgb(40, 8, 119, 109));
        var facet2 = new SolidColorBrush(dark
            ? Color.FromArgb(34, 85, 185, 250) : Color.FromArgb(30, 36, 95, 143));
        void Poly(Brush fill, params double[] points)
        {
            var polygon = new Polygon { Fill = fill };
            for (var i = 0; i + 1 < points.Length; i += 2)
                polygon.Points.Add(new Point(points[i], points[i + 1]));
            canvas.Children.Add(polygon);
        }
        // Coordinates are normalized later by the canvas size via a
        // Viewbox-like scale transform set on resize.
        Poly(facet, 420, 360, 600, 180, 600, 360);
        Poly(facet2, 300, 360, 470, 230, 600, 360);
        Poly(facet, 470, 230, 600, 90, 600, 360);
        Poly(facet2, 600, 0, 600, 180, 470, 230);
        var beam = new Polyline
        {
            Stroke = Brush(66, 232, 210), StrokeThickness = 2,
            Opacity = dark ? 0.85 : 0.55,
            Effect = new DropShadowEffect
            {
                Color = Color.FromRgb(66, 232, 210), BlurRadius = 12,
                ShadowDepth = 0, Opacity = 0.9
            }
        };
        beam.Points.Add(new Point(300, 360));
        beam.Points.Add(new Point(470, 230));
        beam.Points.Add(new Point(600, 90));
        canvas.Children.Add(beam);
        foreach (var (x, y, r) in new[]
                 { (470d, 230d, 5d), (535d, 160d, 4d), (405d, 295d, 4d),
                   (565d, 275d, 3d), (500d, 320d, 3d) })
        {
            var led = new Ellipse
            {
                Width = r * 2, Height = r * 2,
                Fill = Brush(183, 255, 241),
                Effect = new DropShadowEffect
                {
                    Color = Color.FromRgb(66, 232, 210), BlurRadius = 14,
                    ShadowDepth = 0, Opacity = 1
                }
            };
            Canvas.SetLeft(led, x - r);
            Canvas.SetTop(led, y - r);
            canvas.Children.Add(led);
        }
        canvas.SizeChanged += (_, e) =>
        {
            if (e.NewSize.Width <= 0 || e.NewSize.Height <= 0) return;
            canvas.RenderTransform = new ScaleTransform(
                e.NewSize.Width / 600, e.NewSize.Height / 360);
        };
        return canvas;
    }

    private const int CaptionColor = 36, CaptionTextColor = 37;
    [DllImport("dwmapi.dll", ExactSpelling = true)]
    private static extern int DwmSetWindowAttribute(IntPtr hwnd,
        int attribute, ref uint value, int size);

    // Applies palette, control styles, LED background and caption color
    // to a native window whose Content is already set.
    internal static void Apply(Window window, bool dark)
    {
        CurrentDark = dark;
        if (SystemParameters.HighContrast) return;
        var (background, foreground, surface, border, accent) = Palette(dark);
        window.Background = background;
        window.Foreground = foreground;
        Style ControlStyle(Type type)
        {
            var style = new Style(type);
            style.Setters.Add(new Setter(Control.BackgroundProperty, surface));
            style.Setters.Add(new Setter(Control.ForegroundProperty, foreground));
            style.Setters.Add(new Setter(Control.BorderBrushProperty, border));
            style.Setters.Add(new Setter(Control.BorderThicknessProperty,
                new Thickness(1)));
            style.Setters.Add(new Setter(Control.PaddingProperty,
                new Thickness(10, 6, 10, 6)));
            return style;
        }
        window.Resources[typeof(Button)] = ControlStyle(typeof(Button));
        window.Resources[typeof(TextBox)] = ControlStyle(typeof(TextBox));
        window.Resources[typeof(ComboBox)] = ControlStyle(typeof(ComboBox));
        window.Resources[typeof(ListBox)] = ControlStyle(typeof(ListBox));
        var check = new Style(typeof(CheckBox));
        check.Setters.Add(new Setter(Control.ForegroundProperty, foreground));
        check.Setters.Add(new Setter(Control.MarginProperty,
            new Thickness(0, 3, 0, 3)));
        window.Resources[typeof(CheckBox)] = check;
        var text = new Style(typeof(TextBlock));
        text.Setters.Add(new Setter(TextBlock.ForegroundProperty, foreground));
        window.Resources[typeof(TextBlock)] = text;

        if (window.Content is UIElement content && content is not Grid)
        {
            window.Content = null;
            var grid = new Grid { Background = background };
            grid.Children.Add(LedLayer(dark));
            grid.Children.Add(content);
            window.Content = grid;
        }
        window.SourceInitialized += (_, _) =>
        {
            if (!OperatingSystem.IsWindowsVersionAtLeast(10, 0, 22000)) return;
            var hwnd = new WindowInteropHelper(window).Handle;
            if (hwnd == IntPtr.Zero) return;
            try
            {
                uint bg = dark ? 0x00281B0Du : 0x00ECF1F3u;
                uint fg = dark ? 0x00FAF6EEu : 0x002A2420u;
                _ = DwmSetWindowAttribute(hwnd, CaptionColor, ref bg, sizeof(uint));
                _ = DwmSetWindowAttribute(hwnd, CaptionTextColor, ref fg, sizeof(uint));
            }
            catch (DllNotFoundException) { }
            catch (EntryPointNotFoundException) { }
        };
        _ = accent;
    }
}
