using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Security;
using System.Threading;
using System.Threading.Tasks;
using Microsoft.Win32;

namespace SentinelCore.Desktop;

internal sealed record StartupEntry(string Nome, string Origem, string Estado);
internal sealed record StartupSource(string Origem, string Estado);
internal sealed record StartupSnapshot(int Schema, DateTimeOffset ColetaUtc, StartupSource[] Fontes, StartupEntry[] Entradas);
internal sealed record StartupRaw(string Nome, object? Approval);
internal sealed record StartupScan(StartupRaw[] Rows, bool Partial);

internal static class ReadStartup
{
    private const string Run = @"SOFTWARE\Microsoft\Windows\CurrentVersion\Run";
    private const string ApprovalRoot = @"SOFTWARE\Microsoft\Windows\CurrentVersion\Explorer\StartupApproved\";
    internal const int Limit = 512;
    private static bool ReadFailure(Exception ex) => ex is IOException or UnauthorizedAccessException or SecurityException;
    private static bool ValidName(string name) => name.Length is > 0 and <= 512 && !string.IsNullOrWhiteSpace(name) && !name.Any(char.IsControl);

    // Only recognize the two legacy formats already documented in this project.
    // Missing, newer or ambiguous values are not evidence of an enabled entry.
    internal static string ApprovalState(object? value)
    {
        if (value is not byte[] b || b.Length != 12 || b[1] != 0 || b[2] != 0 || b[3] != 0) return "desconhecido";
        if (b[0] == 2 && b.Skip(4).All(x => x == 0)) return "habilitado";
        return b[0] == 3 ? "desabilitado" : "desconhecido";
    }

    internal static (RegistryHive Hive, RegistryView RunView, RegistryView ApprovalView, string ApprovalPath) Source(string id, bool is64Bit) => id switch
    {
        "machine64" when is64Bit => (RegistryHive.LocalMachine, RegistryView.Registry64, RegistryView.Registry64, ApprovalRoot + "Run"),
        "machine32" => (RegistryHive.LocalMachine, RegistryView.Registry32, is64Bit ? RegistryView.Registry64 : RegistryView.Registry32, ApprovalRoot + (is64Bit ? "Run32" : "Run")),
        "user" => (RegistryHive.CurrentUser, RegistryView.Default, RegistryView.Default, ApprovalRoot + "Run"),
        _ => throw new ArgumentException("Fonte desconhecida.", nameof(id))
    };

    private static StartupScan Scan(string id, bool is64Bit, CancellationToken token)
    {
        var spec = Source(id, is64Bit);
        using var root = RegistryKey.OpenBaseKey(spec.Hive, spec.RunView);
        using var run = root.OpenSubKey(Run, writable: false);
        if (run is null) return new([], false);
        var names = run.GetValueNames();
        Array.Sort(names, StringComparer.OrdinalIgnoreCase);
        var rows = new List<StartupRaw>();
        bool partial = names.Length > Limit;
        RegistryKey? approvalBase = null, approval = null;
        try
        {
            try
            {
                approvalBase = RegistryKey.OpenBaseKey(spec.Hive, spec.ApprovalView);
                approval = approvalBase.OpenSubKey(spec.ApprovalPath, writable: false);
            }
            catch (Exception ex) when (ReadFailure(ex)) { partial = true; }
            foreach (string name in names.Take(Limit))
            {
                token.ThrowIfCancellationRequested();
                if (!ValidName(name)) { partial = true; continue; }
                object? state = null;
                try { state = approval?.GetValue(name, null, RegistryValueOptions.DoNotExpandEnvironmentNames); }
                catch (Exception ex) when (ReadFailure(ex)) { partial = true; }
                // Deliberately never read the Run value (command or arguments).
                rows.Add(new(name, state));
            }
        }
        finally { approval?.Dispose(); approvalBase?.Dispose(); }
        return new(rows.ToArray(), partial);
    }

    internal static StartupSnapshot Collect(Func<string, CancellationToken, StartupScan> scan, bool is64Bit, CancellationToken token)
    {
        var sources = new List<StartupSource>();
        var entries = new List<StartupEntry>();
        string[] ids = is64Bit ? ["machine64", "machine32", "user"] : ["machine32", "user"];
        foreach (string id in ids)
        {
            token.ThrowIfCancellationRequested();
            StartupScan result;
            try { result = scan(id, token); }
            catch (Exception ex) when (ReadFailure(ex)) { sources.Add(new(id, "indisponivel")); continue; }
            bool partial = result.Partial || result.Rows.Length > Limit;
            var seen = new HashSet<string>(StringComparer.OrdinalIgnoreCase);
            foreach (var row in result.Rows.Take(Limit))
            {
                token.ThrowIfCancellationRequested();
                if (!ValidName(row.Nome) || !seen.Add(row.Nome)) { partial = true; continue; }
                entries.Add(new(row.Nome, id, ApprovalState(row.Approval)));
            }
            sources.Add(new(id, partial ? "parcial" : "consultada"));
        }
        token.ThrowIfCancellationRequested();
        return new(1, DateTimeOffset.UtcNow, sources.ToArray(), entries.OrderBy(x => x.Nome, StringComparer.OrdinalIgnoreCase)
            .ThenBy(x => x.Origem, StringComparer.Ordinal).ToArray());
    }

    internal static async Task<StartupSnapshot> CollectAsync(CancellationToken closing)
    {
        using var deadline = CancellationTokenSource.CreateLinkedTokenSource(closing);
        deadline.CancelAfter(TimeSpan.FromSeconds(20));
        var token = deadline.Token;
        bool is64Bit = Environment.Is64BitOperatingSystem;
        var work = Task.Run(() => Collect((id, ct) => Scan(id, is64Bit, ct), is64Bit, token), token);
        _ = work.ContinueWith(t => { _ = t.Exception; }, CancellationToken.None,
            TaskContinuationOptions.OnlyOnFaulted | TaskContinuationOptions.ExecuteSynchronously, TaskScheduler.Default);
        try { return await work.WaitAsync(token); }
        catch (OperationCanceledException) when (!closing.IsCancellationRequested)
        { throw new TimeoutException("Tempo limite do inventário de inicialização."); }
    }
}
