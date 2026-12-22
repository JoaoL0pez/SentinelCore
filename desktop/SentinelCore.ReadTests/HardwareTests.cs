using System.Text.Json;
using SentinelCore.Desktop;

namespace SentinelCore.ReadTests;

internal static class HardwareTests
{
    internal static void Run()
    {
        var queries = new List<string>();
        string mode = "good";
        Dictionary<string, object?>[]? Fake(string query, string[] fields, int limit, CancellationToken token)
        {
            queries.Add(query);
            if (mode == "missing") return null;
            if (query.Contains(" FROM Win32_ComputerSystem"))
            {
                if (mode == "denied") throw new UnauthorizedAccessException();
                var row = new Dictionary<string, object?> { ["Manufacturer"] = "Lab", ["Model"] = "Fixture", ["Domain"] = "WORKGROUP", ["PartOfDomain"] = false };
                return mode == "multiple" ? [row, row] : [row];
            }
            if (query.Contains(" FROM Win32_BIOS")) return [new() { ["SerialNumber"] = mode == "invalid" ? new string('x', 513) : "FAKE-001", ["Manufacturer"] = "Lab", ["SMBIOSBIOSVersion"] = "1.0" }];
            if (query.Contains(" FROM Win32_OperatingSystem")) return [new() { ["Caption"] = "Test Windows", ["Version"] = "10.0", ["BuildNumber"] = "123", ["OSArchitecture"] = "64-bit" }];
            if (query.Contains(" FROM Win32_Processor"))
            {
                var row = new Dictionary<string, object?> { ["Name"] = "Fixture CPU", ["NumberOfCores"] = mode == "invalid" ? 9u : 4u, ["NumberOfLogicalProcessors"] = 8u };
                return mode == "limit" ? Enumerable.Repeat(row, 33).ToArray() : [row, row];
            }
            if (query.Contains(" FROM Win32_PhysicalMemory")) return [new() { ["Capacity"] = 8589934592UL }, new() { ["Capacity"] = mode == "invalid" ? 0UL : 8589934592UL }];
            if (query.Contains(" FROM Win32_LogicalDisk"))
            {
                if (mode == "empty") return [];
                var row = new Dictionary<string, object?> { ["DeviceID"] = "C:", ["Size"] = 1000UL, ["FreeSpace"] = mode == "invalid" ? 1001UL : 0UL };
                return mode == "duplicate" ? [row, row] : [new() { ["DeviceID"] = "D:", ["Size"] = 2000UL, ["FreeSpace"] = 500UL }, row];
            }
            throw new Exception("Unexpected query");
        }
        HardwareSnapshot Collect() => ReadHardware.Collect(Fake, CancellationToken.None);
        int count = 0;
        void Check(bool condition, string name)
        {
            if (!condition) throw new Exception("FAIL: " + name);
            Console.WriteLine($"PASS: {++count:00}/10 {name}");
        }
        var good = Collect();
        Check(good.Schema == 1 && good.Fabricante == "Lab" && good.Modelo == "Fixture" && good.SerialBios == "FAKE-001" && good.Windows == "Test Windows" && good.MembroDominio == false, "typed identity and known workgroup");
        Check(good.Processadores is { Length: 2 } && good.Processadores.All(c => c.Nucleos == 4 && c.Logicos == 8) && good.RamInstaladaBytes == 17179869184UL, "multiple processors and physical modules");
        Check(good.Volumes is { Length: 2 } && good.Volumes[0].Unidade == "C:" && good.Volumes[0].LivreBytes == 0 && good.Volumes[1].Unidade == "D:", "fixed volumes sorted and zero free valid");
        Check(queries.SequenceEqual(new[] {
            "SELECT Manufacturer,Model,Domain,PartOfDomain FROM Win32_ComputerSystem",
            "SELECT Manufacturer,SMBIOSBIOSVersion,SerialNumber FROM Win32_BIOS",
            "SELECT Caption,Version,BuildNumber,OSArchitecture FROM Win32_OperatingSystem",
            "SELECT Name,NumberOfCores,NumberOfLogicalProcessors FROM Win32_Processor",
            "SELECT Capacity FROM Win32_PhysicalMemory",
            "SELECT DeviceID,Size,FreeSpace FROM Win32_LogicalDisk WHERE DriveType=3" }), "six fixed local projections");
        mode = "denied"; var denied = Collect();
        Check(denied.Fabricante is null && denied.MembroDominio is null && denied.SerialBios == "FAKE-001" && denied.RamInstaladaBytes.HasValue, "isolated permission failure");
        mode = "missing"; var missing = Collect();
        Check(missing.Windows is null && missing.RamInstaladaBytes is null && missing.Processadores is null && missing.Volumes is null, "missing sources unknown");
        mode = "invalid"; var invalid = Collect();
        Check(invalid.SerialBios is null && invalid.RamInstaladaBytes is null && invalid.Processadores is { Length: 2 } && invalid.Processadores.All(c => c.Nucleos is null && c.Logicos is null) && invalid.Volumes?[0].LivreBytes is null, "invalid values rejected independently");
        mode = "multiple"; var ambiguous = Collect(); mode = "limit"; var overflow = Collect();
        Check(ambiguous.Fabricante is null && overflow.Processadores is null && overflow.RamInstaladaBytes.HasValue, "ambiguous singleton and row limits");
        mode = "duplicate"; var duplicate = Collect(); mode = "empty"; var empty = Collect();
        Check(duplicate.Volumes is null && empty.Volumes is { Length: 0 } && JsonSerializer.Serialize(good).Contains("SerialBios"), "duplicate volumes unknown and empty distinct");
        queries.Clear(); using var cancelled = new CancellationTokenSource(); cancelled.Cancel(); bool stopped = false;
        try { ReadHardware.Collect(Fake, cancelled.Token); } catch (OperationCanceledException) { stopped = true; }
        Check(stopped && queries.Count == 0, "cancellation before collection");
        Console.WriteLine("DESK-05B1 hardware: 10 tests passed.");
    }
}
