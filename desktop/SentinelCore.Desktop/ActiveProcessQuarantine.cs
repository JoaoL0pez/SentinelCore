using System.IO;
using System.Diagnostics;

namespace SentinelCore.Desktop;

// DESK-31: active-process removal only as consented quarantine of a
// user-chosen process. Identity is PID + start time + executable path +
// SHA-256, rechecked before termination to avoid PID reuse. System,
// protected, other-session and own processes are never eligible. The
// executable is moved to reversible quarantine; nothing is deleted.
internal sealed record ActiveProcessInfo(int Pid, string Name, string Path,
    DateTime StartUtc, int SessionId, AntivirusScanResult Scan);
internal sealed record ActiveProcessResult(bool Accepted, string State,
    string? SessionId, string Name);

internal static class ActiveProcessQuarantine
{
    private static readonly string[] Protected =
        ["system","registry","smss","csrss","wininit","winlogon","services",
         "lsass","svchost","dwm","fontdrvhost","sihost","ctfmon","explorer",
         "sentinelcore","msmpeng","nissrv","securityhealthservice"];

    internal static bool IsProtectedName(string name) =>
        Protected.Contains(Path.GetFileNameWithoutExtension(name).ToLowerInvariant());

    internal static bool IsEligibleIdentity(int pid, string name, string path,
        int sessionId, int currentSessionId, int ownPid)
    {
        if (pid <= 4 || pid == ownPid || sessionId != currentSessionId) return false;
        if (IsProtectedName(name) || string.IsNullOrWhiteSpace(path)) return false;
        var windows = Environment.GetFolderPath(Environment.SpecialFolder.Windows);
        if (!string.IsNullOrEmpty(windows) &&
            Path.GetFullPath(path).StartsWith(Path.GetFullPath(windows) + "\\",
                StringComparison.OrdinalIgnoreCase)) return false;
        return true;
    }

    internal static ActiveProcessInfo[] ListFlaggedProduction(CancellationToken token)
    {
        var result = new List<ActiveProcessInfo>();
        int session = Process.GetCurrentProcess().SessionId;
        int own = Environment.ProcessId;
        foreach (var process in Process.GetProcesses())
        {
            token.ThrowIfCancellationRequested();
            try
            {
                string path = process.MainModule?.FileName ?? "";
                if (!IsEligibleIdentity(process.Id, process.ProcessName, path,
                        process.SessionId, session, own)) continue;
                var scan = AntivirusScan.ScanProduction(path, token);
                if (scan.Accepted && scan.Verdict != "sem-sinais")
                    result.Add(new(process.Id, process.ProcessName, path,
                        process.StartTime.ToUniversalTime(), process.SessionId, scan));
            }
            catch (OperationCanceledException) { throw; }
            catch { }
            finally { process.Dispose(); }
        }
        return result.OrderBy(p => p.Name).Take(64).ToArray();
    }

    // consent must be explicit true from the UI confirmation for this exact
    // identity; without it nothing is terminated or moved.
    internal static ActiveProcessResult QuarantineChosenProduction(
        ActiveProcessInfo chosen, bool consent, CancellationToken token)
    {
        if (!consent) return new(false, "sem-consentimento", null, chosen.Name);
        token.ThrowIfCancellationRequested();
        try
        {
            using var process = Process.GetProcessById(chosen.Pid);
            string path = process.MainModule?.FileName ?? "";
            if (process.HasExited ||
                process.StartTime.ToUniversalTime() != chosen.StartUtc ||
                !string.Equals(path, chosen.Path, StringComparison.OrdinalIgnoreCase) ||
                !IsEligibleIdentity(process.Id, process.ProcessName, path,
                    process.SessionId, Process.GetCurrentProcess().SessionId,
                    Environment.ProcessId))
                return new(false, "identidade-divergiu", null, chosen.Name);
            var scan = AntivirusScan.ScanProduction(path, token);
            if (!scan.Accepted || scan.Verdict == "sem-sinais" ||
                scan.Sha256 != chosen.Scan.Sha256)
                return new(false, "divergiu", null, chosen.Name);
            process.Kill(entireProcessTree: false);
            if (!process.WaitForExit(10000))
                return new(false, "processo-nao-encerrou", null, chosen.Name);
            var moved = AntivirusScan.QuarantineProduction(path, scan.Sha256, token);
            return new(moved.Accepted, moved.State, moved.SessionId, chosen.Name);
        }
        catch (OperationCanceledException) { throw; }
        catch { return new(false, "indisponivel", null, chosen.Name); }
    }
}
