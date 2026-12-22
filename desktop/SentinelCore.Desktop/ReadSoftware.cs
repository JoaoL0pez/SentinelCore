using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading;
using System.Threading.Tasks;
using Microsoft.Win32;
using System.Globalization;
using System.IO;
using System.Security;

namespace SentinelCore.Desktop;

internal sealed record SoftwareEntry(string Nome, string? Versao, string? Fabricante, string? DataInstalacao, string Origem);
internal sealed record SoftwareSource(string Origem, string Estado);
internal sealed record SoftwareSnapshot(int Schema, DateTimeOffset ColetaUtc, SoftwareSource[] Fontes, SoftwareEntry[] Programas);
internal sealed record SoftwareRaw(object? Name, object? Version, object? Publisher, object? Date, object? SystemComponent, object? DisplayIcon = null, object? InstallLocation = null);
internal sealed record SoftwareScan(SoftwareRaw[] Rows, bool Partial);

internal static class ReadSoftware
{
    private const string Uninstall = @"SOFTWARE\Microsoft\Windows\CurrentVersion\Uninstall";
    internal const int Limit = 512;
    private static bool ReadFailure(Exception ex) => ex is IOException or UnauthorizedAccessException or SecurityException;
    private static string? Text(object? value) => value is string s && s.Length <= 512 && !string.IsNullOrWhiteSpace(s)
        && !s.Any(char.IsControl) ? s.Trim() : null;
    private static string? Date(object? value) => value is string s && DateOnly.TryParseExact(s, "yyyyMMdd",
        CultureInfo.InvariantCulture, DateTimeStyles.None, out var date) ? date.ToString("yyyy-MM-dd", CultureInfo.InvariantCulture) : null;

    private static SoftwareScan Scan(string source, CancellationToken token, bool includeHint = false)
    {
        var (hive, view) = source switch
        {
            "machine64" => (RegistryHive.LocalMachine, RegistryView.Registry64),
            "machine32" => (RegistryHive.LocalMachine, RegistryView.Registry32),
            "user" => (RegistryHive.CurrentUser, RegistryView.Default),
            _ => throw new ArgumentException("Fonte desconhecida.", nameof(source))
        };
        using var root = RegistryKey.OpenBaseKey(hive, view);
        using var uninstall = root.OpenSubKey(Uninstall, writable: false);
        if (uninstall is null) return new([], false);
        var names = uninstall.GetSubKeyNames();
        Array.Sort(names, StringComparer.OrdinalIgnoreCase);
        var rows = new List<SoftwareRaw>();
        bool partial = names.Length > Limit;
        foreach (var name in names.Take(Limit))
        {
            token.ThrowIfCancellationRequested();
            try
            {
                using var key = uninstall.OpenSubKey(name, writable: false);
                if (key is null) { partial = true; continue; }
                object? Read(string field) => key.GetValue(field, null, RegistryValueOptions.DoNotExpandEnvironmentNames);
                rows.Add(new(Read("DisplayName"), Read("DisplayVersion"), Read("Publisher"), Read("InstallDate"), Read("SystemComponent"), includeHint ? Read("DisplayIcon") : null, includeHint ? Read("InstallLocation") : null));
            }
            catch (Exception ex) when (ReadFailure(ex)) { partial = true; }
        }
        return new(rows.ToArray(), partial);
    }

    internal static SoftwareSnapshot Collect(Func<string, CancellationToken, SoftwareScan> scan, bool is64Bit, CancellationToken token, Action<SoftwareEntry, SoftwareRaw>? observe = null)
    {
        var sources = new List<SoftwareSource>();
        var entries = new List<SoftwareEntry>();
        string[] ids = is64Bit ? ["machine64", "machine32", "user"] : ["machine32", "user"];
        foreach (var id in ids)
        {
            token.ThrowIfCancellationRequested();
            SoftwareScan result;
            try { result = scan(id, token); }
            catch (Exception ex) when (ReadFailure(ex)) { sources.Add(new(id, "indisponivel")); continue; }
            token.ThrowIfCancellationRequested();
            bool partial = result.Partial || result.Rows.Length > Limit;
            foreach (var row in result.Rows.Take(Limit))
            {
                token.ThrowIfCancellationRequested();
                if (row.SystemComponent is int flag && flag == 1) continue;
                if (Text(row.Name) is not string name)
                {
                    if (row.Name is not null && row.Name is not string { Length: 0 }) partial = true;
                    continue;
                }
                var entry = new SoftwareEntry(name, Text(row.Version), Text(row.Publisher), Date(row.Date), id);
                entries.Add(entry);
                observe?.Invoke(entry, row);
            }
            sources.Add(new(id, partial ? "parcial" : "consultada"));
        }
        token.ThrowIfCancellationRequested();
        // Entries, not unique installations: preserve separate registry records and scope.
        return new(1, DateTimeOffset.UtcNow, sources.ToArray(), entries.OrderBy(x => x.Nome, StringComparer.OrdinalIgnoreCase)
            .ThenBy(x => x.Versao, StringComparer.OrdinalIgnoreCase).ThenBy(x => x.Origem, StringComparer.Ordinal).ToArray());
    }

    // Local modal only. Never put DisplayIcon hints in the shared inventory or report.
    internal static ApplicationCatalogSnapshot CollectCatalog(CancellationToken token) =>
        ApplicationCatalog.Collect((id, ct) => Scan(id, ct, includeHint: true), Environment.Is64BitOperatingSystem, token, ApplicationCatalog.ProbeLocalCandidate, ApplicationCatalog.LocalRoots());

    internal static async Task<SoftwareSnapshot> CollectAsync(CancellationToken closing)
    {
        using var deadline = CancellationTokenSource.CreateLinkedTokenSource(closing);
        deadline.CancelAfter(TimeSpan.FromSeconds(20));
        var token = deadline.Token;
        var work = Task.Run(() => Collect((id, ct) => Scan(id, ct), Environment.Is64BitOperatingSystem, token), token);
        _ = work.ContinueWith(t => { _ = t.Exception; }, CancellationToken.None,
            TaskContinuationOptions.OnlyOnFaulted | TaskContinuationOptions.ExecuteSynchronously, TaskScheduler.Default);
        try { return await work.WaitAsync(token); }
        catch (OperationCanceledException) when (!closing.IsCancellationRequested)
        { throw new TimeoutException("Tempo limite do inventário de software."); }
    }
}
