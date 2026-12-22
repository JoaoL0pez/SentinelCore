using System;
using System.Collections.Generic;
using System.Linq;
using System.Management;
using System.Runtime.InteropServices;
using System.Security;
using System.Threading;
using System.Threading.Tasks;

namespace SentinelCore.Desktop;

internal sealed record HardwareCpu(string? Nome, uint? Nucleos, uint? Logicos);
internal sealed record HardwareVolume(string Unidade, ulong? TotalBytes, ulong? LivreBytes);
internal sealed record HardwareSnapshot(int Schema, DateTimeOffset ColetaUtc,
    string? Fabricante, string? Modelo, string? SerialBios, string? FabricanteBios, string? VersaoBios,
    string? Windows, string? VersaoWindows, string? Build, string? Arquitetura,
    string? Dominio, bool? MembroDominio, ulong? RamInstaladaBytes,
    HardwareCpu[]? Processadores, HardwareVolume[]? Volumes);

internal static class ReadHardware
{
    private static Dictionary<string, object?>[]? QueryLocal(string query, string[] fields, int limit, CancellationToken token)
    {
        using var search = new ManagementObjectSearcher(new ManagementScope(@"\\.\root\cimv2"),
            new ObjectQuery(query), new System.Management.EnumerationOptions
            { ReturnImmediately = true, Rewindable = false, Timeout = TimeSpan.FromSeconds(8) });
        using var rows = search.Get();
        var result = new List<Dictionary<string, object?>>();
        foreach (ManagementObject row in rows)
        {
            using (row)
            {
                token.ThrowIfCancellationRequested();
                if (result.Count == limit) return null; // Never silently truncate inventory.
                result.Add(fields.ToDictionary(field => field, field => (object?)row[field]));
            }
        }
        return result.ToArray();
    }

    private static object? Value(Dictionary<string, object?>? row, string field) =>
        row is not null && row.TryGetValue(field, out var value) ? value : null;
    private static string? Text(Dictionary<string, object?>? row, string field) =>
        Value(row, field) is string s && s.Length <= 512 && !string.IsNullOrWhiteSpace(s) ? s.Trim() : null;
    private static uint? Count(Dictionary<string, object?> row, string field) =>
        Value(row, field) is uint n && n is > 0 and <= 65536 ? n : null;
    private static ulong? Bytes(Dictionary<string, object?>? row, string field, bool allowZero = false) =>
        Value(row, field) is ulong n && (allowZero || n > 0) && n <= 9007199254740991UL ? n : null;

    internal static HardwareSnapshot Collect(
        Func<string, string[], int, CancellationToken, Dictionary<string, object?>[]?> query, CancellationToken token)
    {
        Dictionary<string, object?>[]? Read(string table, string[] fields, int limit, string filter = "")
        {
            token.ThrowIfCancellationRequested();
            Dictionary<string, object?>[]? rows;
            try { rows = query("SELECT " + string.Join(",", fields) + " FROM " + table + filter, fields, limit, token); }
            catch (Exception ex) when (ex is ManagementException or COMException or UnauthorizedAccessException
                or SecurityException or TimeoutException or InvalidOperationException) { rows = null; }
            token.ThrowIfCancellationRequested();
            return rows is not null && rows.Length <= limit ? rows : null;
        }
        static Dictionary<string, object?>? One(Dictionary<string, object?>[]? rows) => rows is { Length: 1 } ? rows[0] : null;
        var system = One(Read("Win32_ComputerSystem", ["Manufacturer", "Model", "Domain", "PartOfDomain"], 1));
        var bios = One(Read("Win32_BIOS", ["Manufacturer", "SMBIOSBIOSVersion", "SerialNumber"], 1));
        var os = One(Read("Win32_OperatingSystem", ["Caption", "Version", "BuildNumber", "OSArchitecture"], 1));
        var processors = Read("Win32_Processor", ["Name", "NumberOfCores", "NumberOfLogicalProcessors"], 32);
        var memory = Read("Win32_PhysicalMemory", ["Capacity"], 64);
        var volumes = Read("Win32_LogicalDisk", ["DeviceID", "Size", "FreeSpace"], 26, " WHERE DriveType=3");

        var cpus = processors is { Length: > 0 } ? processors.Select(row =>
        {
            var cores = Count(row, "NumberOfCores");
            var logical = Count(row, "NumberOfLogicalProcessors");
            if (cores > logical) { cores = null; logical = null; }
            return new HardwareCpu(Text(row, "Name"), cores, logical);
        }).ToArray() : null;
        ulong? ram = null;
        if (memory is { Length: > 0 })
        {
            var capacities = memory.Select(row => Bytes(row, "Capacity")).ToArray();
            if (capacities.All(n => n.HasValue))
            {
                // Each term is bounded; 64 terms cannot overflow ulong.
                var total = capacities.Aggregate(0UL, (sum, n) => sum + n.GetValueOrDefault());
                if (total <= 9007199254740991UL) ram = total;
            }
        }
        HardwareVolume[]? disks = null;
        if (volumes is not null)
        {
            var items = new List<HardwareVolume>();
            var seen = new HashSet<string>(StringComparer.OrdinalIgnoreCase);
            foreach (var row in volumes)
            {
                var drive = Text(row, "DeviceID");
                if (drive is null || drive.Length != 2 || !char.IsAsciiLetter(drive[0]) || drive[1] != ':' || !seen.Add(drive))
                { items.Clear(); break; }
                var total = Bytes(row, "Size");
                var free = Bytes(row, "FreeSpace", true);
                if (total is null || free > total) free = null;
                items.Add(new(drive.ToUpperInvariant(), total, free));
            }
            if (items.Count == volumes.Length) disks = items.OrderBy(v => v.Unidade, StringComparer.Ordinal).ToArray();
        }
        token.ThrowIfCancellationRequested();
        return new(1, DateTimeOffset.UtcNow, Text(system, "Manufacturer"), Text(system, "Model"),
            Text(bios, "SerialNumber"), Text(bios, "Manufacturer"), Text(bios, "SMBIOSBIOSVersion"),
            Text(os, "Caption"), Text(os, "Version"), Text(os, "BuildNumber"), Text(os, "OSArchitecture"),
            Text(system, "Domain"), Value(system, "PartOfDomain") is bool member ? member : null, ram, cpus, disks);
    }

    internal static async Task<HardwareSnapshot> CollectAsync(CancellationToken closing)
    {
        using var deadline = CancellationTokenSource.CreateLinkedTokenSource(closing);
        deadline.CancelAfter(TimeSpan.FromSeconds(45));
        var token = deadline.Token;
        var work = Task.Run(() => Collect(QueryLocal, token), token);
        _ = work.ContinueWith(t => { _ = t.Exception; }, CancellationToken.None,
            TaskContinuationOptions.OnlyOnFaulted | TaskContinuationOptions.ExecuteSynchronously, TaskScheduler.Default);
        try { return await work.WaitAsync(token); }
        catch (OperationCanceledException) when (!closing.IsCancellationRequested)
        { throw new TimeoutException("Tempo limite do inventário local."); }
    }
}
