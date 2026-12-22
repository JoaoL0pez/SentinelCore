using System;
using System.IO;
using System.Linq;
using System.Text.Json;
using SentinelCore.Desktop;

namespace SentinelCore.ReadTests;

internal static class PortableAutoHistoryTests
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
            catch (Exception ex) when (ex is InvalidDataException or IOException or JsonException) { return true; }
        }
        var now = new DateTimeOffset(2026, 12, 4, 12, 0, 0, TimeSpan.Zero);
        PortableCycle Row(int minute) => new(2, now.AddMinutes(minute), now.AddMinutes(minute), 0, null, 80, 4200, "manual", false, 13, 12, 1, 0);
        var bytes = PortableHistory.Encode([Row(1), Row(0)]);
        var next = PortableAutoHistory.Extend(bytes, Row(2));
        Check(PortableAutoHistory.ReadOrdered(bytes).SequenceEqual(new[] { Row(1), Row(0) }), "ordered archive roundtrip");
        Check(PortableAutoHistory.ReadOrdered(next).SequenceEqual(new[] { Row(2), Row(1), Row(0) }) && PortableAutoHistory.ReadOrdered(bytes).Length == 2, "new cycle prepended without changing previous bytes");
        var full = PortableHistory.Encode(Enumerable.Range(0,20).Reverse().Select(Row).ToArray());
        var retained = PortableAutoHistory.ReadOrdered(PortableAutoHistory.Extend(full, Row(20)));
        Check(retained.Length == 20 && retained[0] == Row(20) && retained[^1] == Row(1), "retention keeps newest twenty");
        Check(Reject(() => PortableAutoHistory.Extend(bytes, Row(1))), "duplicate cycle rejected");
        Check(Reject(() => PortableAutoHistory.Extend(bytes, Row(-1))), "clock reversal rejected");
        Check(Reject(() => PortableAutoHistory.ReadOrdered(PortableHistory.Encode([Row(0),Row(1)]))) && Reject(() => PortableAutoHistory.ReadOrdered(PortableHistory.Encode([Row(1),Row(1)]))), "unordered or duplicate archive rejected");
        Check(Reject(() => PortableAutoHistory.Extend([123], Row(2))) && Reject(() => PortableAutoHistory.Extend(bytes, Row(2) with { CpuPct = 101 })), "malformed and invalid data rejected");
        PortableAutoHistory.RequireUnchanged(bytes, bytes.ToArray());
        Check(Reject(() => PortableAutoHistory.RequireUnchanged(bytes, next)), "changed archive bytes rejected");
        Console.WriteLine("DESK-10A portable auto history: 8 tests passed.");
    }
}
