using SentinelCore.Desktop;

namespace SentinelCore.ReadTests;

// DESK-68/AUD-15: janela principal unica por sessao (segunda abertura
// sinaliza a existente e nao cria janela) e escrita atomica sem
// temporario de nome fixo plantavel/colidivel.
internal static class SingleInstanceTests
{
    internal static void Run()
    {
        int n = 0;
        void Check(bool ok, string label)
        {
            if (!ok) throw new Exception("FAIL: " + label);
            Console.WriteLine($"PASS: {++n:00}/10 {label}");
        }

        var suffix = Guid.NewGuid().ToString("N");
        var mutexName = @"Local\SentinelCore-Teste-" + suffix;
        var eventName = @"Local\SentinelCore-Teste-" + suffix + "-ativar";
        using var activated = new ManualResetEventSlim(false);

        using var first = SingleInstanceGuard.TryAcquire(
            () => activated.Set(), mutexName, eventName);
        Check(first is { IsActive: true }, "first instance acquires the guard");

        // A segunda abertura real e outro processo. Simular na mesma
        // thread nao prova recusa: mutex do Windows e reentrante para
        // a thread dona e o WaitOne recursivo sucederia. Outra thread
        // nao e dona, como o segundo processo.
        SingleInstanceGuard? second = null;
        Exception? secondError = null;
        var secondThread = new Thread(() =>
        {
            try
            {
                second = SingleInstanceGuard.TryAcquire(
                    () => { }, mutexName, eventName);
            }
            catch (Exception ex) { secondError = ex; }
        });
        secondThread.Start();
        Check(secondThread.Join(TimeSpan.FromSeconds(10))
            && secondError is null && second is null,
            "second instance is refused while first lives");
        Check(activated.Wait(TimeSpan.FromSeconds(5)),
            "second instance signals the existing window to come forward");

        first!.Dispose();
        using var third = SingleInstanceGuard.TryAcquire(
            () => { }, mutexName, eventName);
        Check(third is { IsActive: true },
            "guard is reacquirable after the first instance exits");
        third!.Dispose();

        var dir = Path.Combine(Path.GetTempPath(),
            "sc-desk68-" + Guid.NewGuid().ToString("N"));
        Directory.CreateDirectory(dir);
        try
        {
            var target = Path.Combine(dir, "prefs.json");
            var planted = target + ".tmp";
            File.WriteAllText(planted, "plantado");
            AtomicTextFile.WriteAllText(target, "{\"a\":1}");
            Check(File.ReadAllText(target) == "{\"a\":1}",
                "atomic write creates the target with exact content");
            Check(File.ReadAllText(planted) == "plantado",
                "planted fixed-name temp is never used or overwritten");
            AtomicTextFile.WriteAllText(target, "{\"a\":2}");
            Check(File.ReadAllText(target) == "{\"a\":2}",
                "atomic write overwrites with exact new content");
            var leftovers = Directory.GetFiles(dir)
                .Select(Path.GetFileName)
                .Where(name => name != "prefs.json" && name != "prefs.json.tmp")
                .ToArray();
            Check(leftovers.Length == 0,
                "no unpredictable temp is left behind after success");

            // Escritas concorrentes: temporarios distintos, destino
            // final sempre um conteudo inteiro de um dos escritores.
            var payloads = Enumerable.Range(0, 8)
                .Select(i => new string((char)('a' + i), 4096)).ToArray();
            Parallel.ForEach(payloads,
                payload => AtomicTextFile.WriteAllText(target, payload));
            Check(payloads.Contains(File.ReadAllText(target)),
                "concurrent atomic writes never mix contents");
            Check(Directory.GetFiles(dir).Length == 2,
                "concurrent atomic writes leave no temp behind");
        }
        finally
        {
            try { Directory.Delete(dir, recursive: true); } catch { }
        }
        Console.WriteLine("DESK-68 single instance atomic temp: 10 tests passed.");
    }
}
