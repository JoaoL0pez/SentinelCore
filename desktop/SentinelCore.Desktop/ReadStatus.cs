using System;
using System.Collections.Generic;
using System.Globalization;
using System.IO;
using System.Linq;
using System.Management;
using System.Runtime.InteropServices;
using System.Security;
using System.Text.Json;
using System.Text.Json.Serialization;
using System.Threading;
using System.Threading.Tasks;

namespace SentinelCore.Desktop;

internal sealed record StatusSnapshot(int Schema, string Estacao, string Usuario, string Dominio,
    string Modelo, string Windows, string Build, DateTimeOffset? BootUtc, DateTimeOffset ColetaUtc,
    int? CpuPct, int? RamPct, double? RamTotal, int? DiscoPctLivre, double? DiscoTotal)
{
    // Optional additive metadata; old schema-1 snapshots remain readable.
    public string? DiscoUnidade { get; init; }
    public double? DiscoLivreBytes { get; init; }
}

internal static class ReadStatus
{
    private static readonly JsonSerializerOptions Options = new()
    {
        RespectRequiredConstructorParameters = true,
        UnmappedMemberHandling = JsonUnmappedMemberHandling.Disallow
    };

    internal static StatusSnapshot Parse(string json) => Validate(
        JsonSerializer.Deserialize<StatusSnapshot>(json, Options) ?? throw new InvalidDataException());

    private static bool Drive(string? value) => value is { Length: 2 } && char.IsAsciiLetter(value[0]) && value[1] == ':';

    private static StatusSnapshot Validate(StatusSnapshot s)
    {
        static bool Percent(int? value) => value is null or (>= 0 and <= 100);
        static bool Total(double? value) => value is null || (double.IsFinite(value.Value) && value.Value > 0);
        if (s.Schema != 1 || string.IsNullOrWhiteSpace(s.Estacao) ||
            new[] {s.Estacao,s.Usuario,s.Dominio,s.Modelo,s.Windows,s.Build}.Any(v => v is null || v.Length > 1024) ||
            !Percent(s.CpuPct) || !Percent(s.RamPct) || !Percent(s.DiscoPctLivre) ||
            !Total(s.RamTotal) || !Total(s.DiscoTotal) ||
            (s.RamPct is null) != (s.RamTotal is null) || (s.DiscoPctLivre is null) != (s.DiscoTotal is null) ||
            (s.DiscoUnidade is not null && (!Drive(s.DiscoUnidade) || s.DiscoPctLivre is null)) ||
            (s.DiscoLivreBytes is double free && (!double.IsFinite(free) || s.DiscoPctLivre is null ||
                ReadStatus.Percent(free, s.DiscoTotal) != s.DiscoPctLivre)) ||
            s.ColetaUtc == default || (s.BootUtc.HasValue && s.BootUtc.Value > s.ColetaUtc))
            throw new InvalidDataException("Contrato de leitura invalido.");
        return s;
    }

    // Only this shared adapter accesses local WMI. No query text originates in the UI.
    internal static Dictionary<string, object?>? QueryLocal(string query, string[] fields)
    {
        using var search = new ManagementObjectSearcher(new ManagementScope(@"\\.\root\cimv2"),
            new ObjectQuery(query), new System.Management.EnumerationOptions
            { ReturnImmediately = true, Rewindable = false, Timeout = TimeSpan.FromSeconds(8) });
        using var rows = search.Get();
        Dictionary<string, object?>? result = null;
        foreach (ManagementObject row in rows)
        {
            using (row)
            {
                if (result is not null) return null; // ambiguous result, not the first arbitrary row
                result = fields.ToDictionary(field => field, field => (object?)row[field]);
            }
        }
        return result;
    }

    private static object? Value(Dictionary<string, object?>? row, string key) =>
        row is not null && row.TryGetValue(key, out var value) ? value : null;
    private static string Text(Dictionary<string, object?>? row, string key) =>
        Value(row, key) is string text && text.Length <= 1024 ? text.Trim() : "";
    private static double? Number(Dictionary<string, object?>? row, string key) => Value(row, key) switch
    {
        byte v => v, ushort v => v, uint v => v, ulong v => v,
        sbyte v => v, short v => v, int v => v, long v => v,
        float v when float.IsFinite(v) => v, double v when double.IsFinite(v) => v,
        _ => null
    };
    private static int? Percent(double? amount, double? total) =>
        amount is double a && total is double t && t > 0 && a >= 0 && a <= t
            ? (int)Math.Round(100 * (a / t)) : null;

    // WMI datetime is DMTF with a signed UTC offset in minutes. Reject wildcards/invalid dates.
    internal static DateTimeOffset? BootTime(string value, DateTimeOffset now)
    {
        if (value.Length != 25 || value[21] is not ('+' or '-') ||
            !DateTime.TryParseExact(value[..21], "yyyyMMddHHmmss.ffffff", CultureInfo.InvariantCulture,
                DateTimeStyles.None, out var date) ||
            !int.TryParse(value[22..], NumberStyles.None, CultureInfo.InvariantCulture, out var minutes) || minutes > 840)
            return null;
        try
        {
            var boot = new DateTimeOffset(date, TimeSpan.FromMinutes(value[21] == '-' ? -minutes : minutes)).ToUniversalTime();
            return boot <= now ? boot : null;
        }
        catch (ArgumentException) { return null; }
    }

    // Test seam: production supplies only QueryLocal; fixtures never access WMI.
    internal static StatusSnapshot Collect(Func<string, string[], Dictionary<string, object?>?> query,
        string station, string drive, CancellationToken token)
    {
        Dictionary<string, object?>? Read(string table, string[] fields, string filter = "")
        {
            token.ThrowIfCancellationRequested();
            Dictionary<string, object?>? row;
            try { row = query("SELECT " + string.Join(",", fields) + " FROM " + table + filter, fields); }
            catch (Exception ex) when (ex is ManagementException or COMException or UnauthorizedAccessException
                or SecurityException or TimeoutException or InvalidOperationException) { row = null; }
            token.ThrowIfCancellationRequested();
            return row;
        }
        var os = Read("Win32_OperatingSystem", ["Caption", "BuildNumber", "LastBootUpTime", "TotalVisibleMemorySize", "FreePhysicalMemory"]);
        var cs = Read("Win32_ComputerSystem", ["UserName", "Domain", "Manufacturer", "Model"]);
        var cpu = Read("Win32_PerfFormattedData_PerfOS_Processor", ["PercentProcessorTime"], " WHERE Name='_Total'");
        var disk = Drive(drive)
            ? Read("Win32_LogicalDisk", ["Size", "FreeSpace"], " WHERE DeviceID='" + drive + "'") : null;
        var total = Number(os, "TotalVisibleMemorySize");
        var ram = Percent(total - Number(os, "FreePhysicalMemory"), total);
        // Reject impossible negative free RAM before calculating utilization.
        if (Number(os, "FreePhysicalMemory") is double free && free < 0) ram = null;
        var diskTotal = Number(disk, "Size");
        var diskFree = Percent(Number(disk, "FreeSpace"), diskTotal);
        var cpuPct = Percent(Number(cpu, "PercentProcessorTime"), 100);
        var now = DateTimeOffset.UtcNow;
        var model = (Text(cs, "Manufacturer") + " " + Text(cs, "Model")).Trim();
        if (model.Length > 1024) model = "";
        var snapshot = new StatusSnapshot(1, station, Text(cs, "UserName"), Text(cs, "Domain"), model,
            Text(os, "Caption"), Text(os, "BuildNumber"), BootTime(Text(os, "LastBootUpTime"), now), now,
            cpuPct, ram, ram is null ? null : total * 1024, diskFree, diskFree is null ? null : diskTotal)
        {
            DiscoUnidade = diskFree is null ? null : drive.ToUpperInvariant(),
            DiscoLivreBytes = diskFree is null ? null : Number(disk, "FreeSpace")
        };
        token.ThrowIfCancellationRequested();
        return Validate(snapshot);
    }

    internal static async Task<StatusSnapshot> CollectAsync(CancellationToken closing)
    {
        using var deadline = CancellationTokenSource.CreateLinkedTokenSource(closing);
        deadline.CancelAfter(TimeSpan.FromSeconds(45));
        var token = deadline.Token;
        var work = Task.Run(() => Collect(QueryLocal, Environment.MachineName,
            (Path.GetPathRoot(Environment.SystemDirectory) ?? "").TrimEnd('\\'), token), token);
        // WMI connect can outlive the enumeration timeout. Never block the UI or start a second sample.
        // Observe a late fault; the background worker has no UI reference and stops between queries.
        _ = work.ContinueWith(t => { _ = t.Exception; }, CancellationToken.None,
            TaskContinuationOptions.OnlyOnFaulted | TaskContinuationOptions.ExecuteSynchronously, TaskScheduler.Default);
        try { return await work.WaitAsync(token); }
        catch (OperationCanceledException) when (!closing.IsCancellationRequested)
        { throw new TimeoutException("Tempo limite da coleta local."); }
    }
}
