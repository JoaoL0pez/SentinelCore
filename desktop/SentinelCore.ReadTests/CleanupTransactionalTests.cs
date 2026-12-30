using System.Runtime.InteropServices;
using System.Security.Cryptography;
using SentinelCore.Desktop;

namespace SentinelCore.ReadTests;

// Transactional cleanup/quarantine fixtures only: disposable roots, no
// real system/personal files, no elevation. The elevated helper paths
// are exercised through their verifyAcl:false fixture seams exactly
// like DESK-62; real UAC/ACL homologation stays declared pending.
internal static class CleanupTransactionalTests
{
    private static int index;
    private static void Check(bool ok, string label)
    {
        index++;
        if (!ok) throw new InvalidOperationException(
            "cleanup-transactional failed: " + label);
        Console.WriteLine($"PASS: {index:D2}/17 {label}");
    }

    [DllImport("kernel32.dll", CharSet = CharSet.Unicode, SetLastError = true)]
    [return: MarshalAs(UnmanagedType.Bool)]
    private static extern bool CreateHardLinkW(string newName,
        string existingName, IntPtr security);

    internal static void Run()
    {
        var now = DateTimeOffset.UtcNow;
        var baseDir = Path.Combine(Path.GetTempPath(),
            "sc-limpeza-tx-" + Guid.NewGuid().ToString("N"));
        var local = Path.Combine(baseDir, "Local");
        var quarantine = Path.Combine(baseDir, "QuarentenaLimpeza");
        var roots = new Dictionary<string, string>
        {
            ["local"] = local,
            ["roaming"] = Path.Combine(baseDir, "Roaming"),
            ["home"] = Path.Combine(baseDir, "Home"),
            ["windows"] = Path.Combine(baseDir, "Windows"),
            ["programdata"] = Path.Combine(baseDir, "ProgramData")
        };
        string Make(string root, string relative, byte[] content, int ageDays)
        {
            var path = Path.Combine(root, relative);
            Directory.CreateDirectory(Path.GetDirectoryName(path)!);
            File.WriteAllBytes(path, content);
            var when = now.UtcDateTime.AddDays(-ageDays);
            File.SetCreationTimeUtc(path, when);
            File.SetLastWriteTimeUtc(path, when);
            return path;
        }
        string Sha(byte[] content) => Convert.ToHexString(
            SHA256.HashData(content)).ToLowerInvariant();
        try
        {
            // 1-2: journal binds the plan, outcome is structured/honest.
            var a = Make(local, Path.Combine("npm-cache", "a.bin"),
                [1, 2, 3, 4], 10);
            var b = Make(local, Path.Combine("npm-cache", "b.bin"),
                [5, 6, 7], 10);
            var result = DeepCleanup.Execute(roots, quarantine,
                [new("npm", "local", Path.Combine("npm-cache", "a.bin"), 4),
                 new("npm", "local", Path.Combine("npm-cache", "b.bin"), 3)],
                now, CancellationToken.None);
            var sessionDir = Path.Combine(quarantine, result.SessionId!);
            var journal = CleanupJournal.TryRead(sessionDir, result.SessionId!);
            Check(result.Accepted && result.Moved == 2 && journal is not null &&
                  journal.Planned.Length == 2 &&
                  journal.Planned.Any(p => p.Sha256 == Sha([1, 2, 3, 4])) &&
                  File.Exists(Path.Combine(sessionDir, "manifesto.json")) &&
                  !File.Exists(a) && !File.Exists(b),
                "journal written binding plan hash before manifest");
            Check(result.BytesLiberados == 0 && result.BytesPlanejados == 7 &&
                  result.Detalhes is { Length: 2 } &&
                  result.Detalhes.All(d => d.State == "movido") &&
                  CleanupJournal.DescribeOutcome(result.State, result.Moved,
                      result.Skipped, result.MovedBytes, result.Detalhes,
                      result.SessionId).Contains("Espaço liberado agora: 0"),
                "structured outcome declares zero freed bytes in quarantine");

            // 3: crash after moves, before manifest -> journal recovery.
            File.Delete(Path.Combine(sessionDir, "manifesto.json"));
            File.Delete(Path.Combine(sessionDir, "npm",
                Path.Combine("npm-cache", "b.bin")));
            var recovered = DeepCleanup.Undo(roots, quarantine,
                result.SessionId!, CancellationToken.None);
            Check(recovered.Accepted && recovered.State == "parcial" &&
                  recovered.Restored == 1 && recovered.Skipped == 1 &&
                  File.Exists(a),
                "journal only session recovers present items absent declared");

            // 4: journal/manifest divergence refuses, restores nothing.
            var c = Make(local, Path.Combine("npm-cache", "c.bin"), [9], 10);
            var second = DeepCleanup.Execute(roots, quarantine,
                [new("npm", "local", Path.Combine("npm-cache", "c.bin"), 1)],
                now, CancellationToken.None);
            var secondDir = Path.Combine(quarantine, second.SessionId!);
            var journalPath = Path.Combine(secondDir, "journal.json");
            File.WriteAllText(journalPath, File.ReadAllText(journalPath)
                .Replace(Sha([9]), Sha([8])));
            var diverged = DeepCleanup.Undo(roots, quarantine,
                second.SessionId!, CancellationToken.None);
            Check(!diverged.Accepted && diverged.State == "journal-divergiu" &&
                  !File.Exists(c),
                "journal manifest divergence refused nothing restored");

            // 5: hardlinked candidate is never moved.
            var linked = Make(local, Path.Combine("npm-cache", "link.bin"),
                [1, 1], 10);
            var alias = Path.Combine(local, "npm-cache", "alias.bin");
            if (!CreateHardLinkW(alias, linked, IntPtr.Zero))
                throw new InvalidOperationException("hardlink fixture failed");
            var hard = DeepCleanup.Execute(roots, quarantine,
                [new("npm", "local", Path.Combine("npm-cache", "link.bin"), 2)],
                now, CancellationToken.None);
            Check(!hard.Accepted && hard.Moved == 0 && File.Exists(linked) &&
                  File.Exists(alias) &&
                  hard.Detalhes!.Any(d => d.Reason == "hardlink-ou-em-uso"),
                "hardlinked candidate refused shared object untouched");

            // 6: total quarantine ceiling refuses the whole operation.
            var fullRoot = Path.Combine(baseDir, "QuarentenaCheia");
            Directory.CreateDirectory(fullRoot);
            using (var sparse = new FileStream(
                       Path.Combine(fullRoot, "grande.bin"), FileMode.CreateNew))
                sparse.SetLength(CleanupJournal.MaxQuarantineBytes);
            var d = Make(local, Path.Combine("npm-cache", "d.bin"), [2], 10);
            var quota = DeepCleanup.Execute(roots, fullRoot,
                [new("npm", "local", Path.Combine("npm-cache", "d.bin"), 1)],
                now, CancellationToken.None);
            Check(!quota.Accepted && quota.State == "quarentena-cheia" &&
                  quota.Moved == 0 && File.Exists(d),
                "quarantine ceiling refuses whole operation nothing moved");

            // 7: visibility beyond 512 sessions with declared truncation.
            var manyRoot = Path.Combine(baseDir, "MuitasSessoes");
            for (var i = 0; i < 520; i++)
            {
                var dir = Path.Combine(manyRoot, $"deep-fixture-{i:D4}");
                Directory.CreateDirectory(dir);
                File.WriteAllText(Path.Combine(dir, "manifesto.json"),
                    "{\"schema\":2,\"scope\":\"deep-user-known-caches\"," +
                    "\"createdUtc\":\"2026-12-01T00:00:00Z\",\"moved\":[]}");
            }
            var listing = QuarantineManager.ListCleanupDetailed(manyRoot);
            Check(listing.TotalSessions == 520 && listing.Truncated &&
                  listing.Entries.Length == QuarantineManager.MaxEntries,
                "listing beyond 512 sessions counted truncation declared");

            // 8-9: orphan visible/not restorable; interrupted restorable.
            var mixedRoot = Path.Combine(baseDir, "Mista");
            var orphanDir = Path.Combine(mixedRoot, "deep-orfa-fixture");
            Directory.CreateDirectory(orphanDir);
            File.WriteAllBytes(Path.Combine(orphanDir, "solto.bin"),
                new byte[10]);
            var interruptedDir = Path.Combine(mixedRoot, "deep-interrompida");
            Directory.CreateDirectory(Path.Combine(interruptedDir, "npm",
                "npm-cache"));
            File.WriteAllBytes(Path.Combine(interruptedDir, "npm",
                "npm-cache", "x.bin"), [3, 3]);
            CleanupJournal.WritePrepared(interruptedDir, "deep-interrompida",
                "deep-user-known-caches",
                [new JournalItem("npm", Path.Combine("npm-cache", "x.bin"),
                    2, "local", Sha([3, 3]), "")]);
            var mixed = QuarantineManager.ListCleanupDetailed(mixedRoot);
            Check(mixed.OrphanSessions == 1 && mixed.Entries.Any(e =>
                      e.State == "orfa" && !e.Restorable && e.Bytes == 10),
                "orphan session visible measured never restorable");
            Check(mixed.InterruptedSessions == 1 && mixed.Entries.Any(e =>
                      e.State == "interrompida" && e.Restorable),
                "interrupted journal session listed restorable");

            // 10: legacy system session listed purge-only, restore refused
            // without any elevation attempt.
            var systemRoot = Path.Combine(baseDir, "QuarentenaSistema");
            var legacyId = "system-20261228120000-abcd1234";
            var legacyDir = Path.Combine(systemRoot, legacyId, "temp-windows",
                "Temp");
            Directory.CreateDirectory(legacyDir);
            File.WriteAllBytes(Path.Combine(legacyDir, "velho.tmp"), [7, 7]);
            File.WriteAllText(Path.Combine(systemRoot, legacyId,
                    "manifesto.json"),
                "{\"scope\":\"deep-system-known-caches\",\"moved\":[{" +
                "\"category\":\"temp-windows\",\"name\":\"Temp\\\\velho.tmp\"," +
                "\"bytes\":2,\"baseKind\":\"windows\"}]}");
            var systemListing = QuarantineManager.ListCleanupDetailed(systemRoot);
            var legacyEntry = systemListing.Entries.Single();
            var legacyRestore = QuarantineManager.RestoreProduction(
                legacyEntry, CancellationToken.None);
            Check(legacyEntry.State == "legada" && !legacyEntry.Restorable &&
                  !legacyRestore.Accepted &&
                  legacyRestore.State == "legada-so-expurgo",
                "legacy system session purge only restore refused");

            // 11: elevated purge seam deletes schema2 session, frees bytes.
            var purgeId = "system-20261228120000-" +
                "0123456789abcdef0123456789abcdef";
            var purgeDir = Path.Combine(systemRoot, purgeId, "temp-windows",
                "Temp");
            Directory.CreateDirectory(purgeDir);
            File.WriteAllBytes(Path.Combine(purgeDir, "novo.tmp"), [4, 4, 4]);
            File.WriteAllText(Path.Combine(systemRoot, purgeId,
                    "manifesto.json"),
                "{\"schema\":2,\"sessionId\":\"" + purgeId + "\"," +
                "\"scope\":\"deep-system-known-caches\",\"moved\":[{" +
                "\"category\":\"temp-windows\",\"name\":\"Temp\\\\novo.tmp\"," +
                "\"bytes\":3,\"baseKind\":\"windows\",\"sha256\":\"" +
                Sha([4, 4, 4]) + "\"}]}");
            var purge = DeepCleanup.PurgeSystemSession(systemRoot, purgeId,
                verifyAcl: false);
            Check(purge.Accepted && purge.Deleted == 1 &&
                  purge.FreedBytes == 3 &&
                  !Directory.Exists(Path.Combine(systemRoot, purgeId)),
                "system purge deletes verified session frees bytes");

            // 12: legacy purge deletes; elevated undo still refuses legacy.
            var legacyUndo = DeepCleanup.UndoSystem(roots, systemRoot,
                legacyId, CancellationToken.None, verifyAcl: false);
            var legacyPurge = DeepCleanup.PurgeSystemSession(systemRoot,
                legacyId, verifyAcl: false);
            Check(!legacyUndo.Accepted && legacyPurge.Accepted &&
                  legacyPurge.FreedBytes == 2 &&
                  !Directory.Exists(Path.Combine(systemRoot, legacyId)),
                "legacy session never restored elevated purge deletes");

            // 13: extra stored file refuses purge, deletes nothing.
            var extraId = "system-20261228120000-" +
                "fedcba9876543210fedcba9876543210";
            var extraDir = Path.Combine(systemRoot, extraId, "temp-windows",
                "Temp");
            Directory.CreateDirectory(extraDir);
            File.WriteAllBytes(Path.Combine(extraDir, "ok.tmp"), [1]);
            File.WriteAllBytes(Path.Combine(extraDir, "plantado.tmp"), [2]);
            File.WriteAllText(Path.Combine(systemRoot, extraId,
                    "manifesto.json"),
                "{\"schema\":2,\"sessionId\":\"" + extraId + "\"," +
                "\"scope\":\"deep-system-known-caches\",\"moved\":[{" +
                "\"category\":\"temp-windows\",\"name\":\"Temp\\\\ok.tmp\"," +
                "\"bytes\":1,\"baseKind\":\"windows\",\"sha256\":\"" +
                Sha([1]) + "\"}]}");
            var extraPurge = DeepCleanup.PurgeSystemSession(systemRoot,
                extraId, verifyAcl: false);
            Check(!extraPurge.Accepted &&
                  extraPurge.State == "inventario-divergiu" &&
                  File.Exists(Path.Combine(extraDir, "ok.tmp")),
                "purge extra stored file inventory refused nothing deleted");

            // 14: user purge partial preserves manifest and extras.
            var userRoot = Path.Combine(baseDir, "ExpurgoUsuario");
            var userDir = Path.Combine(userRoot, "deep-fixture");
            Directory.CreateDirectory(userDir);
            File.WriteAllBytes(Path.Combine(userDir, "listado.tmp"), [5]);
            File.WriteAllBytes(Path.Combine(userDir, "extra.tmp"), [6]);
            File.WriteAllText(Path.Combine(userDir, "manifesto.json"),
                "{\"schema\":2,\"scope\":\"deep-user-known-caches\"," +
                "\"moved\":[{\"category\":\"\",\"name\":\"listado.tmp\"," +
                "\"bytes\":1,\"sha256\":\"" + Sha([5]) + "\"}]}");
            var partial = QuarantineManager.DeleteCleanupSession(userRoot,
                "deep-fixture", true, CancellationToken.None);
            Check(!partial.Accepted && partial.State == "parcial" &&
                  partial.Deleted == 1 && partial.FreedBytes == 1 &&
                  File.Exists(Path.Combine(userDir, "extra.tmp")) &&
                  File.Exists(Path.Combine(userDir, "manifesto.json")),
                "partial purge preserves manifest and unlisted extras");

            // 15: cache flow journal + schema2 hash; tampered undo refused.
            var dump = Make(local, Path.Combine("CrashDumps", "falha.dmp"),
                [8, 8, 8], 40);
            var cache = CacheCleanup.Execute(local, quarantine,
                [new CacheCandidate("crash-dumps", "falha.dmp", 3)], now,
                CancellationToken.None);
            var cacheDir = Path.Combine(quarantine, cache.QuarantineId!);
            var stored = Path.Combine(cacheDir, "crash-dumps", "falha.dmp");
            File.WriteAllBytes(stored, [1, 1, 1]);
            var cacheUndo = CacheCleanup.Undo(local, quarantine,
                cache.QuarantineId!, CancellationToken.None);
            Check(cache.Accepted && cache.BytesLiberados == 0 &&
                  File.Exists(Path.Combine(cacheDir, "journal.json")) &&
                  cacheUndo.Skipped.Length == 1 &&
                  cacheUndo.Restored.Length == 0,
                "cache journal schema2 tampered stored undo refused");
            Check(!File.Exists(dump) && File.Exists(stored),
                "tampered cache file stays quarantined never restored");

            // 17: closed session-id formats for restore vs legacy purge.
            Check(DeepCleanup.ValidSystemSessionId(purgeId) &&
                  !DeepCleanup.ValidSystemSessionId(legacyId) &&
                  DeepCleanup.ValidLegacySystemSessionId(legacyId) &&
                  DeepCleanup.LaunchSystemPurgeElevated("system-x").State ==
                      "sessao-invalida",
                "system session id restore and legacy purge formats closed");
            Console.WriteLine(
                "DESK-64 cleanup transactional quarantine: 17 tests passed.");
        }
        finally
        {
            try { Directory.Delete(baseDir, true); } catch { }
        }
    }
}
