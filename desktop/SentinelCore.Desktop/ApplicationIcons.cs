using System.Diagnostics;
using System.IO;
using System.Runtime.InteropServices;
using System.Windows;
using System.Windows.Interop;
using System.Windows.Media;
using System.Windows.Media.Imaging;

namespace SentinelCore.Desktop;

internal sealed record CatalogVisualEntry(ApplicationCatalogEntry Entry, ImageSource? Icon)
{
    public string Caption => Entry.Caption;
    public string Glyph => Icon is null ? "▣" : "";
}

// Explicit resource extraction, never shell association, shortcut resolution or execution.
// The OS resource parser is not a sandbox; only known benign local installations are in scope.
internal static class ApplicationIcons
{
    internal const int MaxAttempts = 128;
    internal const long MaxResourceBytes = 64L * 1024 * 1024;
    internal const long TotalResourceBytes = 512L * 1024 * 1024;
    [DllImport("shell32.dll", EntryPoint = "ExtractIconExW", CharSet = CharSet.Unicode, ExactSpelling = true)]
    private static extern uint ExtractIconEx(string path, int index, out IntPtr large, IntPtr small, uint count);
    [DllImport("user32.dll", ExactSpelling = true)]
    [return: MarshalAs(UnmanagedType.Bool)]
    private static extern bool DestroyIcon(IntPtr icon);

    internal static CatalogVisualEntry[] Collect(ApplicationCatalogEntry[] entries, CancellationToken token)
    {
        string local = Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData);
        string[] roots = [Environment.GetFolderPath(Environment.SpecialFolder.ProgramFiles), Environment.GetFolderPath(Environment.SpecialFolder.ProgramFilesX86),
            string.IsNullOrEmpty(local) ? "" : Path.Combine(local, "Programs")];
        var cached = new Dictionary<CatalogIconHint, ImageSource?>();
        var result = new List<CatalogVisualEntry>(entries.Length);
        var elapsed = Stopwatch.StartNew();
        long remaining = TotalResourceBytes;
        foreach (var entry in entries)
        {
            token.ThrowIfCancellationRequested();
            ImageSource? icon = null;
            if (entry.IconHint is CatalogIconHint hint && ApplicationCatalog.IsWithinIconRoot(hint.Path, roots))
            {
                if (!cached.TryGetValue(hint, out icon) && cached.Count < MaxAttempts && elapsed.Elapsed < TimeSpan.FromSeconds(5) && remaining > 0)
                {
                    icon = TryRead(hint, ref remaining, token);
                    cached.Add(hint, icon);
                }
            }
            result.Add(new(entry, icon));
        }
        return result.ToArray();
    }

    private static ImageSource? TryRead(CatalogIconHint hint, ref long remaining, CancellationToken token)
    {
        IntPtr handle = IntPtr.Zero;
        try
        {
            FileIntegrity.CheckPath(hint.Path, token);
            using var stream = new FileStream(hint.Path, FileMode.Open, FileAccess.Read, FileShare.Read);
            if (stream.Length <= 0 || stream.Length > MaxResourceBytes || stream.Length > remaining) return null;
            remaining -= stream.Length;
            FileIntegrity.CheckPath(hint.Path, token);
            token.ThrowIfCancellationRequested();
            uint count = ExtractIconEx(hint.Path, hint.Index, out handle, IntPtr.Zero, 1);
            token.ThrowIfCancellationRequested();
            FileIntegrity.CheckPath(hint.Path, token);
            if (count != 1 || handle == IntPtr.Zero) return null;
            var bitmap = Imaging.CreateBitmapSourceFromHIcon(handle, Int32Rect.Empty, BitmapSizeOptions.FromWidthAndHeight(32, 32));
            bitmap.Freeze();
            return bitmap;
        }
        catch (Exception ex) when (ex is InvalidDataException or IOException or UnauthorizedAccessException or ArgumentException or NotSupportedException or System.Security.SecurityException or System.ComponentModel.Win32Exception or COMException or DllNotFoundException or EntryPointNotFoundException or BadImageFormatException or InvalidOperationException)
        { return null; }
        finally { if (handle != IntPtr.Zero) DestroyIcon(handle); }
    }
}
