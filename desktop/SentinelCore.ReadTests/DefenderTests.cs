using System.Text.Json;
using SentinelCore.Desktop;

namespace SentinelCore.ReadTests;

internal static class DefenderTests
{
    internal static void Run()
    {
        int count = 0;
        void Check(bool pass, string label)
        {
            if (!pass) throw new Exception("FAIL: " + label);
            Console.WriteLine($"PASS: {++count:00}/10 {label}");
        }
        var now = new DateTimeOffset(2026, 12, 3, 12, 0, 0, TimeSpan.Zero);
        var row = new Dictionary<string, object?> { ["AMRunningMode"] = "Normal", ["AMServiceEnabled"] = true,
            ["AntivirusEnabled"] = true, ["RealTimeProtectionEnabled"] = true, ["IsTamperProtected"] = false,
            ["AntivirusSignatureVersion"] = "1.2.3.4", ["AntivirusSignatureAge"] = 0u,
            ["AntivirusSignatureLastUpdated"] = "20261203083000.000000-180", ["AMEngineVersion"] = "1.2.3.4",
            ["AMProductVersion"] = "4.2.3.4", ["QuickScanAge"] = 1u, ["FullScanAge"] = 3u, ["ComputerID"] = "private-fixture" };
        DefenderSnapshot? Collect() => ReadDefender.Collect(() => [row], now, CancellationToken.None);
        var good = Collect()!;
        Check(ReadDefender.Namespace == @"\\.\root\Microsoft\Windows\Defender" && ReadDefender.Query == "SELECT * FROM MSFT_MpComputerStatus" && good.Schema == 1 && good.ColetaUtc == now, "fixed local provider and sample");
        Check(good.Modo == "Normal" && good.Servico == true && good.Antivirus == true && good.TempoReal == true && good.Adulteracao == false, "typed flags preserve false");
        Check(good.Assinatura == "1.2.3.4" && good.Motor == "1.2.3.4" && good.Plataforma == "4.2.3.4" && good.IdadeAssinaturaDias == 0 && good.IdadeVerificacaoRapidaDias == 1 && good.IdadeVerificacaoCompletaDias == 3, "local versions and zero age");
        Check(good.AtualizacaoUtc == now.AddMinutes(-30) && ReadDefender.UpdateDate("20261203130000.000000+000", now) is null && ReadDefender.UpdateDate("20261203083000.000000***", now) is null, "explicit offset and invalid dates");
        row["AMRunningMode"] = "Passive Mode"; row["RealTimeProtectionEnabled"] = false;
        Check(Collect() is { Modo: "Passive Mode", TempoReal: false }, "passive mode not inferred as failure");
        row["AMRunningMode"] = "EDR Block Mode"; var edr = Collect(); row["AMRunningMode"] = "SxS Passive Mode";
        Check(edr?.Modo == "EDR Block Mode" && Collect()?.Modo == "SxS Passive Mode", "distinct supported modes");
        row["AMRunningMode"] = "new-mode"; row["AntivirusSignatureAge"] = 65535u; row["QuickScanAge"] = uint.MaxValue; row["FullScanAge"] = "1"; row["AntivirusEnabled"] = "True"; row["AMEngineVersion"] = "0.0.0.0"; row.Remove("IsTamperProtected");
        var bad = Collect()!;
        Check(bad.Modo is null && bad.IdadeAssinaturaDias is null && bad.IdadeVerificacaoRapidaDias is null && bad.IdadeVerificacaoCompletaDias is null && bad.Antivirus is null && bad.Motor is null && bad.Adulteracao is null && bad.Servico == true, "invalid and missing fields independently unknown");
        Check(ReadDefender.Collect(() => [], now, CancellationToken.None) is null && ReadDefender.Collect(() => [row,row], now, CancellationToken.None) is null && ReadDefender.Collect(() => throw new UnauthorizedAccessException(), now, CancellationToken.None) is null, "missing ambiguous and denied source unknown");
        var json = JsonSerializer.Serialize(good);
        Check(!json.Contains("private-fixture") && !json.Contains("ComputerID") && JsonSerializer.Deserialize<DefenderSnapshot>(json) == good, "minimized typed JSON");
        using var cancelled = new CancellationTokenSource(); cancelled.Cancel(); bool called = false, stopped = false;
        try { ReadDefender.Collect(() => { called = true; return [row]; }, now, cancelled.Token); } catch (OperationCanceledException) { stopped = true; }
        Check(stopped && !called, "cancellation before provider read");
        Console.WriteLine("FND-07A Defender: 10 tests passed.");
    }
}
