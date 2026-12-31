using System.Diagnostics;
using SentinelCore.Desktop;

namespace SentinelCore.ReadTests;

// DESK-71: retencao de logs-reparos em fixture descartavel (temp).
// Nome fechado, teto previsivel preservando recentes e o atual,
// reparse/junction recusado, parcial honesta.
internal static class RepairLogRetentionTests
{
    private static int index;
    private static void Check(bool ok, string label)
    {
        index++;
        if (!ok) throw new InvalidOperationException("DESK-71 failed: " + label);
        Console.WriteLine($"PASS: {index:D2}/10 {label}");
    }

    private static string MakeLog(string dir, string id, DateTime stamp,
        long bytes = 10)
    {
        var path = Path.Combine(dir,
            $"{id}-{stamp:yyyyMMddHHmmss}.log");
        using var stream = new FileStream(path, FileMode.CreateNew,
            FileAccess.Write, FileShare.None);
        stream.SetLength(bytes);
        return path;
    }

    private static void Junction(string link, string target)
    {
        var start = new ProcessStartInfo("cmd.exe")
        { UseShellExecute = false, CreateNoWindow = true,
          RedirectStandardOutput = true, RedirectStandardError = true };
        start.ArgumentList.Add("/c");
        start.ArgumentList.Add("mklink");
        start.ArgumentList.Add("/J");
        start.ArgumentList.Add(link);
        start.ArgumentList.Add(target);
        using var p = Process.Start(start)!;
        p.WaitForExit();
        if (p.ExitCode != 0)
            throw new InvalidOperationException("mklink /J falhou");
    }

    internal static void Run()
    {
        var dir = Path.Combine(Path.GetTempPath(),
            "sc-desk71-" + Guid.NewGuid().ToString("N"));
        Directory.CreateDirectory(dir);
        try
        {
            Check(RepairLogRetention.IsLogName(
                    "sfc-20261231120000.log", out _)
                && RepairLogRetention.IsLogName(
                    "windows-update-cache-20261231120000-ab12cd34.log", out _)
                && !RepairLogRetention.IsLogName("sfc-20261301120000.log", out _)
                && !RepairLogRetention.IsLogName("outro-20261231120000.log", out _)
                && !RepairLogRetention.IsLogName("sfc-20261231120000.txt", out _)
                && !RepairLogRetention.IsLogName("../sfc-20261231120000.log", out _)
                && !RepairLogRetention.IsLogName("sfc-2026123112000.log", out _),
                "closed log name catalog id valid stamp only");

            // Teto de quantidade: 25 logs, atual e o mais antigo.
            var logs = Path.Combine(dir, "logs");
            Directory.CreateDirectory(logs);
            var baseStamp = new DateTime(2026, 12, 1, 12, 0, 0);
            var paths = Enumerable.Range(0, 25)
                .Select(i => MakeLog(logs, "sfc", baseStamp.AddHours(i)))
                .ToList();
            var result = RepairLogRetention.Apply(logs, paths[0]);
            Check(result.State == "ok" && result.Removed == 5
                && result.Kept == RepairLogRetention.MaxLogs
                && File.Exists(paths[0]) && File.Exists(paths[^1])
                && File.Exists(paths[6]) && !File.Exists(paths[1])
                && !File.Exists(paths[5]),
                "count cap keeps current oldest plus newest predictable");

            // Teto de bytes: 3 x 4 MiB, cabem os 2 mais recentes (8 MiB).
            var bytesDir = Path.Combine(dir, "bytes");
            Directory.CreateDirectory(bytesDir);
            var big = Enumerable.Range(0, 3).Select(i => MakeLog(bytesDir,
                "dism-restore", baseStamp.AddDays(i), 4L * 1024 * 1024))
                .ToList();
            result = RepairLogRetention.Apply(bytesDir, big[^1]);
            Check(result.State == "ok" && result.Removed == 1
                && result.KeptBytes == RepairLogRetention.MaxBytes
                && File.Exists(big[1]) && File.Exists(big[2])
                && !File.Exists(big[0]),
                "byte cap keeps newest within eight mebibytes");

            // Log atual gigante nunca e apagado, mesmo passando do teto.
            var hugeDir = Path.Combine(dir, "huge");
            Directory.CreateDirectory(hugeDir);
            var huge = MakeLog(hugeDir, "sfc", baseStamp, 9L * 1024 * 1024);
            var small = MakeLog(hugeDir, "sfc", baseStamp.AddHours(1));
            result = RepairLogRetention.Apply(hugeDir, huge);
            Check(File.Exists(huge) && File.Exists(small)
                && result.Removed == 0,
                "current log never deleted even above byte cap");

            // Estranhos nunca sao apagados: nome fora do padrao e pasta
            // com nome de log (conforme, mas nao arquivo regular).
            var foreignDir = Path.Combine(dir, "foreign");
            Directory.CreateDirectory(foreignDir);
            var foreign = Path.Combine(foreignDir, "anotacoes.txt");
            File.WriteAllText(foreign, "meu");
            var folderLog = Path.Combine(foreignDir,
                "sfc-20261201120000.log");
            Directory.CreateDirectory(folderLog);
            var real = MakeLog(foreignDir, "sfc", baseStamp.AddHours(2));
            result = RepairLogRetention.Apply(foreignDir, real);
            Check(File.Exists(foreign) && Directory.Exists(folderLog)
                && File.Exists(real) && result.Removed == 0
                && result.State == "parcial" && result.Skipped == 2,
                "foreign and folder log untouched partial declared");

            // Junction como pasta de logs: recusa, alvo intacto.
            var target = Path.Combine(dir, "target");
            Directory.CreateDirectory(target);
            var targetLog = MakeLog(target, "sfc", baseStamp);
            var link = Path.Combine(dir, "logs-reparos");
            Junction(link, target);
            result = RepairLogRetention.Apply(link, null);
            Check(result.State == "recusada-reparse" && result.Removed == 0
                && File.Exists(targetLog)
                && RepairLogRetention.PrepareDirectory(link)
                    == "recusada-reparse",
                "junction log directory refused target untouched");

            // Junction com nome conforme dentro da pasta: nunca apagada,
            // alvo intacto, parcial honesta.
            var innerDir = Path.Combine(dir, "inner");
            Directory.CreateDirectory(innerDir);
            var innerTarget = Path.Combine(dir, "inner-target");
            Directory.CreateDirectory(innerTarget);
            var innerFile = Path.Combine(innerTarget, "keep.txt");
            File.WriteAllText(innerFile, "keep");
            Junction(Path.Combine(innerDir, "sfc-20261201120000.log"),
                innerTarget);
            var innerReal = MakeLog(innerDir, "sfc", baseStamp.AddHours(3));
            result = RepairLogRetention.Apply(innerDir, innerReal);
            Check(result.State == "parcial" && result.Removed == 0
                && File.Exists(innerFile) && File.Exists(innerReal),
                "junction with log name skipped target untouched");

            // Somente-leitura alem do teto: falha honesta, demais removidos.
            var roDir = Path.Combine(dir, "readonly");
            Directory.CreateDirectory(roDir);
            var roPaths = Enumerable.Range(0, 22)
                .Select(i => MakeLog(roDir, "dns-flush",
                    baseStamp.AddHours(i))).ToList();
            File.SetAttributes(roPaths[0], FileAttributes.ReadOnly);
            result = RepairLogRetention.Apply(roDir, roPaths[^1]);
            Check(result.State == "parcial" && result.Removed == 1
                && result.Failed == 1 && File.Exists(roPaths[0])
                && !File.Exists(roPaths[1]) && File.Exists(roPaths[^1]),
                "readonly overflow partial honest others removed");
            File.SetAttributes(roPaths[0], FileAttributes.Normal);

            // Escrita CREATE_NEW: colisao de segundo nao sobrescreve.
            var writeDir = Path.Combine(dir, "write");
            Directory.CreateDirectory(writeDir);
            var now = new DateTimeOffset(2026, 12, 31, 12, 0, 0,
                TimeSpan.Zero);
            var first = RepairLogRetention.WriteNewLog(writeDir, "sfc",
                "primeiro", now);
            var second = RepairLogRetention.WriteNewLog(writeDir, "sfc",
                "segundo", now);
            Check(first != second
                && File.ReadAllText(first) == "primeiro"
                && File.ReadAllText(second) == "segundo"
                && RepairLogRetention.IsLogName(
                    Path.GetFileName(second), out _),
                "same second write never overwrites closed suffix name");

            Check(RepairLogRetention.Apply(
                    Path.Combine(dir, "nao-existe"), null).State == "ok"
                && RepairLogRetention.Describe(
                    new("parcial", 1, 20, 0, 1, 0))
                    .Contains("O reparo não foi afetado")
                && RepairLogRetention.Describe(
                    new("ok", 0, 1, 0, 0, 0)) == "",
                "missing directory ok describe honest repair unaffected");

            Console.WriteLine(
                "DESK-71 repair log retention: 10 tests passed.");
        }
        finally
        {
            // Remove junctions sem seguir o alvo, depois a fixture.
            foreach (var entry in Directory.EnumerateFileSystemEntries(
                         dir, "*", SearchOption.AllDirectories))
            {
                try
                {
                    if ((File.GetAttributes(entry) &
                         FileAttributes.ReparsePoint) != 0)
                        Directory.Delete(entry);
                }
                catch { }
            }
            try { Directory.Delete(dir, recursive: true); } catch { }
        }
    }
}
