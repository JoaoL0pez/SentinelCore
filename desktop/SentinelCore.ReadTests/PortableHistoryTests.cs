using System.IO;
using System.Text;
using System.Text.Json;
using SentinelCore.Desktop;

namespace SentinelCore.ReadTests;

internal static class PortableHistoryTests
{
    internal static void Run()
    {
        int count = 0;
        void Check(bool ok, string label)
        {
            if (!ok) throw new Exception("FAIL: " + label);
            Console.WriteLine($"PASS: {++count:00}/08 {label}");
        }
        bool Reject(Action action)
        {
            try { action(); return false; }
            catch (Exception ex) when (ex is InvalidDataException || ex is JsonException || ex is IOException) { return true; }
        }
        var now = new DateTimeOffset(2026, 12, 4, 12, 0, 0, TimeSpan.Zero);
        var row = new PortableCycle(2, now, now, 0, null, 80, 4200, "manual", false, 13, 12, 1, 0);
        var bytes = PortableHistory.Encode([row]);
        string json = Encoding.UTF8.GetString(bytes);
        PortableArchive Parse(string value) => PortableHistory.Decode(Encoding.UTF8.GetBytes(value));
        Check(PortableHistory.Decode(bytes).Registros.Single() == row && !json.Contains("Estacao"), "minimized roundtrip preserves zero and null");
        Check(Reject(() => PortableHistory.Encode([])) && Reject(() => PortableHistory.Encode(Enumerable.Repeat(row, 21).ToArray())) && Reject(() => PortableHistory.Decode(new byte[32769])), "bounded records and bytes");
        Check(Reject(() => Parse(json.Replace("\"Schema\":1", "\"Schema\":3"))) && Reject(() => Parse(json.Replace("\"Schema\":2", "\"Schema\":1"))), "reject unknown schemas");
        Check(Reject(() => Parse(json.Replace("\"CpuPct\":0", "\"CpuPct\":0,\"CpuPct\":1"))) && Reject(() => Parse(json.Replace("\"CpuPct\":0", "\"CpuPct\":0,\"Estacao\":\"fixture\""))) && Reject(() => Parse(json.Replace("\"CpuPct\":0,", ""))), "reject duplicate unknown and missing fields");
        Check(Reject(() => PortableHistory.Encode([row with { CpuPct = 101 }])) && Reject(() => PortableHistory.Encode([row with { MedidaUtc = null }])) && Reject(() => PortableHistory.Encode([row with { DuracaoMs = -1 }])), "reject inconsistent sample and duration");
        Check(Reject(() => PortableHistory.Encode([row with { Conhecidas = 14 }])) && Reject(() => PortableHistory.Encode([row with { Origem = "service" }])), "reject inconsistent counts and origin");
        Check(Reject(() => Parse("{")) && Reject(() => Parse(json + " {}")) && Reject(() => Parse(json.Replace("\"CpuPct\":0", "\"CpuPct\":\"0\""))), "reject malformed and wrong typed JSON");
        // Detached values, no physical writes in the default test suite.
        var first = PortableHistory.Decode(bytes); first.Registros[0] = row with { CpuPct = 99 };
        Check(PortableHistory.Decode(bytes).Registros[0].CpuPct == 0 && PortableHistory.Decode(PortableHistory.Encode(Enumerable.Repeat(row, 20).ToArray())).Registros.Length == 20, "detached archive and retention boundary");
        Console.WriteLine("DESK-08E portable archive: 8 tests passed.");
    }
}
