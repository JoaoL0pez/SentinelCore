using System.Diagnostics;
using System.IO;
using System.Text.Json;
using SentinelCore.Desktop;

namespace SentinelCore.ReadTests;

// Explicit opt-in, separate process, fixed benign fixtures. No arbitrary input paths or native signature evaluation.
internal static class HashBudgetLab
{
    internal static int Run()
    {
        if (!OperatingSystem.IsWindows()) return 1;
        var samples = new List<object>();
        DirectoryInfo? folder = null;
        var created = new List<string>();
        string? error = null;
        bool cleanupOk = true;
        try
        {
            string temp = Path.GetFullPath(Path.GetTempPath()).TrimEnd('\\');
            if (!FileIntegrity.IsLocalPath(temp) || new DriveInfo(temp[..3]).DriveType != DriveType.Fixed) throw new InvalidDataException();
            string current = temp[..3];
            if (!FileIntegrity.IsEligibleAttributes(File.GetAttributes(current), true)) throw new InvalidDataException();
            foreach (string part in temp[3..].Split('\\'))
            {
                current = Path.Combine(current, part);
                if (!FileIntegrity.IsEligibleAttributes(File.GetAttributes(current), true)) throw new InvalidDataException();
            }
            folder = Directory.CreateTempSubdirectory("SentinelCore-HashLab-");
            using var process = Process.GetCurrentProcess();
            foreach (int mib in new[] {32,64})
            {
                string path = Path.Combine(folder.FullName, $"fixture-{mib}.bin");
                using (var writer = new FileStream(path, FileMode.CreateNew, FileAccess.Write, FileShare.None))
                {
                    created.Add(path);
                    // Write actual bytes in fixed chunks instead of using SetLength alone.
                    byte[] zeros = new byte[65536];
                    for (int i = 0; i < mib * 16; i++) writer.Write(zeros);
                }
                for (int repetition = 1; repetition <= 3; repetition++)
                {
                    using var deadline = new CancellationTokenSource(TimeSpan.FromSeconds(20));
                    process.Refresh();
                    long baselineWs = process.WorkingSet64, baselinePrivate = process.PrivateMemorySize64;
                    long maxWs = baselineWs, maxPrivate = baselinePrivate;
                    var cpu = process.TotalProcessorTime;
                    long allocated = GC.GetAllocatedBytesForCurrentThread();
                    var timer = Stopwatch.StartNew();
                    int last = -10;
                    void Observe(int percent)
                    {
                        if (percent < last + 10 && percent != 100) return;
                        last = percent; process.Refresh();
                        maxWs = Math.Max(maxWs, process.WorkingSet64);
                        maxPrivate = Math.Max(maxPrivate, process.PrivateMemorySize64);
                    }
                    var result = FileIntegrity.ReadLocal(path, null, deadline.Token, false, Observe);
                    timer.Stop();
                    long managed = GC.GetAllocatedBytesForCurrentThread() - allocated;
                    Observe(100);
                    // Digest of all-zero fixture is independently fixed below.
                    string expected = mib == 32 ? "83ee47245398adee79bd9c0a8bc57b821e92aba10f5f9ade8a5d1fae4d8c4302" : "3b6a07d0d404fab4e23b6d34bc6696a6a312dd92821332385e5af7c01c421351";
                    samples.Add(new { mib, repetition, bytes = result.Bytes, hash_ok = result.Bytes == mib * 1048576L && result.Sha256 == expected,
                        elapsed_ms = timer.Elapsed.TotalMilliseconds, cpu_ms = (process.TotalProcessorTime - cpu).TotalMilliseconds,
                        managed_thread_allocated_bytes = managed, working_set_before = baselineWs, working_set_sampled_max = maxWs,
                        private_before = baselinePrivate, private_sampled_max = maxPrivate });
                    if (result.Bytes != mib * 1048576L || result.Sha256 != expected) throw new InvalidDataException();
                }
            }
        }
        catch (Exception ex) when (ex is IOException or InvalidDataException or UnauthorizedAccessException or ArgumentException or OperationCanceledException or System.Security.SecurityException or InvalidOperationException)
        {
            error = ex.GetType().Name;
        }
        finally
        {
            // Only this invocation's exact fixture names; never recursive cleanup.
            foreach (string path in created)
            {
                try { FileIntegrity.CheckPath(path, default); File.Delete(path); }
                catch (Exception ex) when (ex is IOException or InvalidDataException or UnauthorizedAccessException or ArgumentException or System.Security.SecurityException) { cleanupOk = false; }
            }
            if (folder is not null)
            {
                try
                {
                    if (!FileIntegrity.IsEligibleAttributes(File.GetAttributes(folder.FullName), true)) cleanupOk = false;
                    else if (cleanupOk) folder.Delete(false);
                }
                catch (Exception ex) when (ex is IOException or UnauthorizedAccessException or ArgumentException or System.Security.SecurityException) { cleanupOk = false; }
            }
        }
        bool completed = error is null && cleanupOk && samples.Count == 6;
        Console.WriteLine(JsonSerializer.Serialize(new { schema = 1, mode = "hash_budget_lab", status = completed ? "completed" : "incomplete", error, cleanup_ok = cleanupOk, samples }));
        return completed ? 0 : 1;
    }
}
