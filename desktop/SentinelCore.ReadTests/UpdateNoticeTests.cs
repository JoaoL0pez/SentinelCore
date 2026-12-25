using SentinelCore.Desktop;

namespace SentinelCore.ReadTests;

// DESK-50: optional update notice boundaries. No network here: only
// the pure decision/persistence rules are evaluated with fixtures.
internal static class UpdateNoticeTests
{
    private static int index;
    private static void Check(bool ok, string label)
    {
        index++;
        if (!ok) throw new InvalidOperationException("DESK-50 failed: " + label);
        Console.WriteLine($"PASS: {index:D2}/08 {label}");
    }

    internal static void Run()
    {
        var now = new DateTimeOffset(2026, 12, 25, 12, 0, 0, TimeSpan.Zero);
        var off = UpdateNoticePrefs.Default;
        var on = new UpdateNoticePrefs(true, null, null);
        Check(!off.Enabled && !UpdateNotice.ShouldCheck(off, "v0.1.0-rc.1", now)
            && UpdateNotice.Parse(null) == off && UpdateNotice.Parse("nao-json") == off,
            "notice off by default never checks on open");
        Check(UpdateNotice.ShouldCheck(on, "v0.1.0-rc.1", now)
            && !UpdateNotice.ShouldCheck(on, null, now)
            && !UpdateNotice.ShouldCheck(on, "desconhecida", now),
            "enabled checks only with known installed version");
        Check(!UpdateNotice.ShouldCheck(on with { LastCheckUtc = now.AddHours(-23) },
                "v0.1.0-rc.1", now)
            && UpdateNotice.ShouldCheck(on with { LastCheckUtc = now.AddHours(-24) },
                "v0.1.0-rc.1", now)
            && !UpdateNotice.ShouldCheck(on with { LastCheckUtc = now.AddHours(1) },
                "v0.1.0-rc.1", now),
            "at most one check per day clock back never checks");
        Check(UpdateNotice.ShouldShow(on, "v0.1.0-rc.2", "v0.1.0-rc.1")
            && UpdateNotice.ShouldShow(on, "v0.1.0", "v0.1.0-rc.1"),
            "newer candidate shows notice once");
        Check(!UpdateNotice.ShouldShow(on, "v0.1.0-rc.1", "v0.1.0-rc.1")
            && !UpdateNotice.ShouldShow(on, "v0.1.0-beta.18", "v0.1.0-rc.1")
            && !UpdateNotice.ShouldShow(on, null, "v0.1.0-rc.1")
            && !UpdateNotice.ShouldShow(on, "lixo", "v0.1.0-rc.1"),
            "equal older missing malformed never shows");
        Check(!UpdateNotice.ShouldShow(on with { DismissedVersion = "v0.1.0-rc.2" },
                "v0.1.0-rc.2", "v0.1.0-rc.1")
            && UpdateNotice.ShouldShow(on with { DismissedVersion = "v0.1.0-rc.2" },
                "v0.1.0-rc.3", "v0.1.0-rc.1"),
            "dismissed version never repeats newer still shows");
        var prefs = new UpdateNoticePrefs(true, now, "v0.1.0-rc.2");
        Check(UpdateNotice.Parse(UpdateNotice.Serialize(prefs)) == prefs
            && UpdateNotice.Parse("{\"enabled\":\"sim\"}") == off
            && UpdateNotice.Parse(new string('x', 5000)) == off,
            "prefs round trip invalid or oversized falls back off");
        var dir = Path.Combine(Path.GetTempPath(),
            "sentinelcore-desk50-" + Guid.NewGuid().ToString("N"));
        try
        {
            var path = Path.Combine(dir, "aviso-atualizacao.json");
            Check(UpdateNotice.Load(path) == off
                && UpdateNotice.Save(path, prefs)
                && UpdateNotice.Load(path) == prefs
                && !File.Exists(path + ".tmp"),
                "prefs saved atomically local absent means off");
        }
        finally
        {
            try { Directory.Delete(dir, recursive: true); } catch (IOException) { }
        }
        Console.WriteLine("DESK-50 optional update notice popup: 8 tests passed.");
    }
}
