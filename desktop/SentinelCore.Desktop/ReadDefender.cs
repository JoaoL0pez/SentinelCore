using System;
using System.Collections.Generic;
using System.Globalization;
using System.Management;
using System.Runtime.InteropServices;
using System.Security;
using System.Threading;
using System.Threading.Tasks;

namespace SentinelCore.Desktop;

internal sealed record DefenderSnapshot(int Schema, DateTimeOffset ColetaUtc, string? Modo,
    bool? Servico, bool? Antivirus, bool? TempoReal, bool? Adulteracao,
    string? Assinatura, uint? IdadeAssinaturaDias, DateTimeOffset? AtualizacaoUtc,
    string? Motor, string? Plataforma, uint? IdadeVerificacaoRapidaDias, uint? IdadeVerificacaoCompletaDias);

internal static class ReadDefender
{
    internal const string Namespace = @"\\.\root\Microsoft\Windows\Defender";
    // Optional properties vary with platform. Read a fixed class, project only these fields.
    internal const string Query = "SELECT * FROM MSFT_MpComputerStatus";
    private static readonly string[] Fields = ["AMRunningMode", "AMServiceEnabled", "AntivirusEnabled",
        "RealTimeProtectionEnabled", "IsTamperProtected", "AntivirusSignatureVersion", "AntivirusSignatureAge",
        "AntivirusSignatureLastUpdated", "AMEngineVersion", "AMProductVersion", "QuickScanAge", "FullScanAge"];

    private static bool IsReadFailure(Exception ex) => ex is ManagementException or COMException or
        UnauthorizedAccessException or SecurityException or TimeoutException or InvalidOperationException;

    internal static DefenderSnapshot? Collect(Func<Dictionary<string, object?>[]?> query, DateTimeOffset now, CancellationToken token)
    {
        token.ThrowIfCancellationRequested();
        Dictionary<string, object?>[]? rows;
        try { rows = query(); }
        catch (Exception ex) when (IsReadFailure(ex)) { rows = null; }
        token.ThrowIfCancellationRequested();
        if (rows is not { Length: 1 } || rows[0] is null) return null;
        var row = rows[0];
        object? Value(string key) => row.TryGetValue(key, out var value) ? value : null;
        bool? Flag(string key) => Value(key) is bool value ? value : null;
        // Documented never-updated and uninitialized sentinel values must not be ages.
        uint? Age(string key) => Value(key) is uint n && n < 65535 ? n : null;
        string? Version(string key) => Value(key) is string s && s.Length <= 48 &&
            System.Version.TryParse(s, out var version) && version.Major > 0 && version.Revision >= 0 ? version.ToString() : null;
        string? mode = Value("AMRunningMode") switch
        {
            "Normal" => "Normal", "Passive" or "Passive Mode" => "Passive Mode",
            "EDR Block Mode" => "EDR Block Mode", "SxS Passive Mode" => "SxS Passive Mode", _ => null
        };
        return new(1, now, mode, Flag("AMServiceEnabled"), Flag("AntivirusEnabled"), Flag("RealTimeProtectionEnabled"),
            Flag("IsTamperProtected"), Version("AntivirusSignatureVersion"), Age("AntivirusSignatureAge"),
            UpdateDate(Value("AntivirusSignatureLastUpdated"), now), Version("AMEngineVersion"), Version("AMProductVersion"),
            Age("QuickScanAge"), Age("FullScanAge"));
    }

    // CIM_DATETIME: require a complete timestamp with explicit UTC offset; do not infer timezone.
    internal static DateTimeOffset? UpdateDate(object? value, DateTimeOffset now)
    {
        if (value is not string s || s.Length != 25 || s[21] is not ('+' or '-') ||
            !DateTime.TryParseExact(s[..21], "yyyyMMddHHmmss.ffffff", CultureInfo.InvariantCulture,
                DateTimeStyles.None, out var date) ||
            !int.TryParse(s[22..], NumberStyles.None, CultureInfo.InvariantCulture, out int minutes) || minutes > 840) return null;
        try
        {
            var utc = new DateTimeOffset(date, TimeSpan.FromMinutes(s[21] == '-' ? -minutes : minutes)).ToUniversalTime();
            return utc.Year >= 2000 && utc <= now ? utc : null;
        }
        catch (ArgumentException) { return null; }
    }

    private static Dictionary<string, object?>[]? ReadLocal(CancellationToken token)
    {
        using var search = new ManagementObjectSearcher(new ManagementScope(Namespace), new ObjectQuery(Query),
            new System.Management.EnumerationOptions { ReturnImmediately = true, Rewindable = false, Timeout = TimeSpan.FromSeconds(8) });
        using var rows = search.Get();
        Dictionary<string, object?>? result = null;
        foreach (ManagementObject row in rows)
        {
            using (row)
            {
                token.ThrowIfCancellationRequested();
                if (result is not null) return null;
                result = new(StringComparer.Ordinal);
                foreach (var field in Fields)
                {
                    try { result[field] = row[field]; }
                    catch (ManagementException) { /* optional property unavailable */ }
                }
            }
        }
        return result is null ? [] : [result];
    }

    internal static async Task<DefenderSnapshot?> CollectAsync(CancellationToken closing)
    {
        using var deadline = CancellationTokenSource.CreateLinkedTokenSource(closing);
        deadline.CancelAfter(TimeSpan.FromSeconds(12));
        var token = deadline.Token;
        var work = Task.Run(() => Collect(() => ReadLocal(token), DateTimeOffset.UtcNow, token), token);
        _ = work.ContinueWith(t => { _ = t.Exception; }, CancellationToken.None,
            TaskContinuationOptions.OnlyOnFaulted | TaskContinuationOptions.ExecuteSynchronously, TaskScheduler.Default);
        try { return await work.WaitAsync(token); }
        catch (OperationCanceledException) when (!closing.IsCancellationRequested)
        { throw new TimeoutException("Tempo limite da coleta do Defender."); }
    }
}
