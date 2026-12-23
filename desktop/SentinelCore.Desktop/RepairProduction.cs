using System.ComponentModel;
using System.IO;
using System.Linq;
using System.Threading;
using System.Diagnostics;
using System.Management;
using System.Runtime.InteropServices;
using Microsoft.Win32;

namespace SentinelCore.Desktop;

// DESK-25: real quick repairs, closed catalog only (Spooler, Audiosrv,
// Explorer of the current user/session). State is read live (WMI +
// registry DelayedAutoStart + process identity); unknown state, unknown
// startup type or unknown dependencies stay ineligible through the
// DESK-21C collector rules. Services need administrator rights: the
// confirmed action first tries directly and, on access denied, relaunches
// this same executable elevated (UAC) with fixed catalog arguments only.
// Explorer is restarted in the current session without elevation and has
// no exact Undo. No other service/process can be named by the renderer.
internal static class RepairProduction
{
    internal static readonly string[] ServiceNames = ["Spooler", "Audiosrv"];
    internal const string HelperFlag = "--sentinelcore-repair-service";

    internal static string CurrentUserName() =>
        Environment.UserDomainName + "\\" + Environment.UserName;

    internal static string ExpectedExplorerPath() => Path.Combine(
        Environment.GetFolderPath(Environment.SpecialFolder.Windows), "explorer.exe");

    private static string NormalizeState(string? state) =>
        (state ?? "").Replace(" ", "", StringComparison.Ordinal);

    private static bool? DelayedAutoStart(string name)
    {
        try
        {
            using var key = Registry.LocalMachine.OpenSubKey(
                @"SYSTEM\CurrentControlSet\Services\" + name, writable: false);
            var value = key?.GetValue("DelayedAutoStart");
            return value is int i ? i != 0 : false;
        }
        catch { return null; }
    }

    private static (string[] Dependencies, bool Known) Dependencies(string name)
    {
        try
        {
            var deps = new List<string>();
            using var searcher = new ManagementObjectSearcher(
                "SELECT Antecedent,Dependent FROM Win32_DependentService");
            foreach (ManagementObject row in searcher.Get())
            {
                var antecedent = row["Antecedent"]?.ToString() ?? "";
                var dependent = row["Dependent"]?.ToString() ?? "";
                if (!antecedent.Contains("Name=\"" + name + "\"", StringComparison.OrdinalIgnoreCase))
                    continue;
                var marker = "Name=\"";
                int start = dependent.IndexOf(marker, StringComparison.OrdinalIgnoreCase);
                if (start < 0) continue;
                start += marker.Length;
                int end = dependent.IndexOf('"', start);
                if (end > start) deps.Add(dependent[start..end]);
            }
            deps.Sort(StringComparer.Ordinal);
            return (deps.ToArray(), true);
        }
        catch { return ([], false); }
    }

    internal static RepairRawCollection CollectRaw()
    {
        var now = DateTimeOffset.UtcNow;
        var services = new List<RepairRawService>();
        bool servicesConsulted = true;
        try
        {
            using var searcher = new ManagementObjectSearcher(
                "SELECT Name,State,StartMode FROM Win32_Service " +
                "WHERE Name='Spooler' OR Name='Audiosrv'");
            var found = new Dictionary<string, (string State, string StartMode)>(StringComparer.Ordinal);
            foreach (ManagementObject row in searcher.Get())
            {
                var name = row["Name"]?.ToString();
                if (name is "Spooler" or "Audiosrv")
                    found[name] = (NormalizeState(row["State"]?.ToString()),
                        row["StartMode"]?.ToString() ?? "");
            }
            foreach (var name in ServiceNames)
            {
                if (!found.TryGetValue(name, out var row)) continue;
                var (deps, known) = Dependencies(name);
                services.Add(new RepairRawService(name, row.State, row.StartMode,
                    row.StartMode == "Auto" ? DelayedAutoStart(name) : false, deps, known));
            }
        }
        catch { servicesConsulted = false; }

        var explorers = new List<RepairRawExplorer>();
        bool explorerConsulted = true;
        int session = Process.GetCurrentProcess().SessionId;
        string expected = ExpectedExplorerPath();
        try
        {
            foreach (var process in Process.GetProcessesByName("explorer"))
            {
                using (process)
                {
                    try
                    {
                        if (process.SessionId != session) continue;
                        var path = process.MainModule?.FileName;
                        var started = new DateTimeOffset(process.StartTime.ToUniversalTime());
                        explorers.Add(new RepairRawExplorer(CurrentUserName(), session, path,
                            process.Id, started,
                            process.Id + "-" + started.UtcTicks.ToString()));
                    }
                    catch { /* candidate stays unproven */ }
                }
            }
        }
        catch { explorerConsulted = false; }

        return new RepairRawCollection(now, servicesConsulted, explorerConsulted,
            explorerConsulted, CurrentUserName(), session, expected,
            services.ToArray(), explorers.ToArray());
    }

    // ---- Service control (advapi32), catalog names only ----
    private const uint ScManagerConnect = 0x0001;
    private const uint ServiceQueryStatus = 0x0004;
    private const uint ServiceEnumerateDependents = 0x0008;
    private const uint ServiceStartAccess = 0x0010;
    private const uint ServiceStopAccess = 0x0020;
    private const uint ServiceControlStop = 0x00000001;
    private const uint ServiceActive = 0x00000001;
    private const int StateStopped = 1;
    private const int StateRunning = 4;

    [StructLayout(LayoutKind.Sequential)]
    private struct ServiceStatus
    {
        public uint ServiceType, CurrentState, ControlsAccepted, Win32ExitCode,
            ServiceSpecificExitCode, CheckPoint, WaitHint;
    }

    [StructLayout(LayoutKind.Sequential)]
    private struct ServiceStatusProcess
    {
        public uint ServiceType, CurrentState, ControlsAccepted, Win32ExitCode,
            ServiceSpecificExitCode, CheckPoint, WaitHint, ProcessId, ServiceFlags;
    }

    [StructLayout(LayoutKind.Sequential, CharSet = CharSet.Unicode)]
    private struct EnumServiceStatus
    {
        public string ServiceName;
        public string DisplayName;
        public ServiceStatus Status;
    }

    [DllImport("advapi32.dll", CharSet = CharSet.Unicode, SetLastError = true)]
    private static extern IntPtr OpenSCManager(string? machine, string? database, uint access);
    [DllImport("advapi32.dll", CharSet = CharSet.Unicode, SetLastError = true)]
    private static extern IntPtr OpenService(IntPtr scm, string name, uint access);
    [DllImport("advapi32.dll", SetLastError = true)]
    private static extern bool CloseServiceHandle(IntPtr handle);
    [DllImport("advapi32.dll", SetLastError = true)]
    private static extern bool QueryServiceStatusEx(IntPtr service, int infoLevel,
        IntPtr buffer, uint bufferSize, out uint bytesNeeded);
    [DllImport("advapi32.dll", CharSet = CharSet.Unicode, SetLastError = true)]
    private static extern bool StartService(IntPtr service, uint argc, string[]? argv);
    [DllImport("advapi32.dll", SetLastError = true)]
    private static extern bool ControlService(IntPtr service, uint control, ref ServiceStatus status);
    [DllImport("advapi32.dll", CharSet = CharSet.Unicode, SetLastError = true)]
    private static extern bool EnumDependentServices(IntPtr service, uint state,
        IntPtr buffer, uint bufferSize, out uint bytesNeeded, out uint returned);

    private static void CheckName(string name)
    {
        if (name is not ("Spooler" or "Audiosrv"))
            throw new ArgumentException("Service outside closed catalog.", nameof(name));
    }

    private sealed class ServiceHandle : IDisposable
    {
        internal IntPtr Scm, Service;
        public void Dispose()
        {
            if (Service != IntPtr.Zero) CloseServiceHandle(Service);
            if (Scm != IntPtr.Zero) CloseServiceHandle(Scm);
        }
    }

    private static ServiceHandle Open(string name, uint access)
    {
        CheckName(name);
        var scm = OpenSCManager(null, null, ScManagerConnect);
        if (scm == IntPtr.Zero) throw new Win32Exception(Marshal.GetLastWin32Error());
        var service = OpenService(scm, name, access);
        if (service == IntPtr.Zero)
        {
            int error = Marshal.GetLastWin32Error();
            CloseServiceHandle(scm);
            throw new Win32Exception(error);
        }
        return new ServiceHandle { Scm = scm, Service = service };
    }

    private static int StateOf(IntPtr service)
    {
        int size = Marshal.SizeOf<ServiceStatusProcess>();
        var buffer = Marshal.AllocHGlobal(size);
        try
        {
            if (!QueryServiceStatusEx(service, 0, buffer, (uint)size, out _))
                throw new Win32Exception(Marshal.GetLastWin32Error());
            return (int)Marshal.PtrToStructure<ServiceStatusProcess>(buffer).CurrentState;
        }
        finally { Marshal.FreeHGlobal(buffer); }
    }

    private static void WaitState(string name, int wanted, int seconds = 30)
    {
        var deadline = DateTime.UtcNow.AddSeconds(seconds);
        while (DateTime.UtcNow < deadline)
        {
            using var handle = Open(name, ServiceQueryStatus);
            if (StateOf(handle.Service) == wanted) return;
            Thread.Sleep(250);
        }
        throw new TimeoutException("Service " + name + " did not reach expected state.");
    }

    private static string[] RunningDependents(string name)
    {
        using var handle = Open(name, ServiceEnumerateDependents | ServiceQueryStatus);
        EnumDependentServices(handle.Service, ServiceActive, IntPtr.Zero, 0,
            out uint needed, out _);
        if (needed == 0) return [];
        var buffer = Marshal.AllocHGlobal((int)needed);
        try
        {
            if (!EnumDependentServices(handle.Service, ServiceActive, buffer, needed,
                    out _, out uint returned))
                throw new Win32Exception(Marshal.GetLastWin32Error());
            var names = new List<string>();
            int stride = Marshal.SizeOf<EnumServiceStatus>();
            for (int i = 0; i < returned; i++)
            {
                var entry = Marshal.PtrToStructure<EnumServiceStatus>(buffer + i * stride);
                if (!string.IsNullOrEmpty(entry.ServiceName)) names.Add(entry.ServiceName);
            }
            return names.ToArray();
        }
        finally { Marshal.FreeHGlobal(buffer); }
    }

    private static void StartOne(string name)
    {
        using var handle = Open(name, ServiceStartAccess | ServiceQueryStatus);
        if (StateOf(handle.Service) == StateRunning) return;
        if (!StartService(handle.Service, 0, null))
        {
            int error = Marshal.GetLastWin32Error();
            if (error != 1056) throw new Win32Exception(error); // already running
        }
        WaitState(name, StateRunning);
    }

    private static void StopOne(string name)
    {
        using var handle = Open(name, ServiceStopAccess | ServiceQueryStatus);
        if (StateOf(handle.Service) == StateStopped) return;
        var status = new ServiceStatus();
        if (!ControlService(handle.Service, ServiceControlStop, ref status))
        {
            int error = Marshal.GetLastWin32Error();
            if (error != 1062) throw new Win32Exception(error); // not active
        }
        WaitState(name, StateStopped);
    }

    // Direct action (also the elevated helper body). Dependents that were
    // running are stopped first and restarted afterwards, in reverse.
    internal static bool ServiceActionDirect(string name, string action)
    {
        CheckName(name);
        try
        {
            switch (action)
            {
                case "start":
                    StartOne(name);
                    break;
                case "stop":
                    foreach (var dep in RunningDependents(name).Reverse()) StopOne(dep);
                    StopOne(name);
                    break;
                case "restart":
                    var dependents = RunningDependents(name);
                    foreach (var dep in dependents.Reverse()) StopOne(dep);
                    StopOne(name);
                    StartOne(name);
                    foreach (var dep in dependents) StartOne(dep);
                    break;
                default:
                    return false;
            }
            return true;
        }
        catch (Win32Exception) { throw; }
        catch { return false; }
    }

    internal static bool RunElevatedHelper(string[] args) =>
        args.Length == 3 && args[0] == HelperFlag
        && args[1] is "Spooler" or "Audiosrv"
        && args[2] is "start" or "restart" or "stop"
        && ServiceActionDirect(args[1], args[2]);

    internal static void ServiceAction(string name, string action)
    {
        CheckName(name);
        try
        {
            if (ServiceActionDirect(name, action)) return;
            throw new InvalidOperationException("Service action failed.");
        }
        catch (Win32Exception ex) when (ex.NativeErrorCode == 5)
        {
            // Access denied: one UAC elevation for this confirmed item only.
            var exe = Environment.ProcessPath
                ?? throw new InvalidOperationException("Executable path unavailable.");
            var info = new ProcessStartInfo(exe,
                HelperFlag + " " + name + " " + action)
            {
                UseShellExecute = true,
                Verb = "runas",
            };
            using var child = Process.Start(info)
                ?? throw new InvalidOperationException("Elevated helper did not start.");
            if (!child.WaitForExit(120_000) || child.ExitCode != 0)
                throw new InvalidOperationException("Elevated service action failed.");
        }
    }

    // ---- Explorer (current session only) ----
    private static Process? CurrentExplorer()
    {
        int session = Process.GetCurrentProcess().SessionId;
        string expected = ExpectedExplorerPath();
        foreach (var process in Process.GetProcessesByName("explorer"))
        {
            try
            {
                if (process.SessionId == session
                    && string.Equals(process.MainModule?.FileName, expected,
                        StringComparison.OrdinalIgnoreCase))
                    return process;
            }
            catch { }
            process.Dispose();
        }
        return null;
    }

    private static void WaitExplorer(int exceptPid, int seconds)
    {
        var deadline = DateTime.UtcNow.AddSeconds(seconds);
        while (DateTime.UtcNow < deadline)
        {
            using var explorer = CurrentExplorer();
            if (explorer is not null && explorer.Id != exceptPid) return;
            Thread.Sleep(250);
        }
        throw new TimeoutException("Explorer did not start.");
    }

    internal static void StartShell()
    {
        using var existing = CurrentExplorer();
        if (existing is not null) return;
        Process.Start(new ProcessStartInfo(ExpectedExplorerPath())
            { UseShellExecute = true })?.Dispose();
        WaitExplorer(0, 15);
    }

    internal static void RestartShell()
    {
        int oldPid;
        using (var explorer = CurrentExplorer()
            ?? throw new InvalidOperationException("Explorer not running."))
        {
            oldPid = explorer.Id;
            explorer.Kill();
            explorer.WaitForExit(10_000);
        }
        try
        {
            // Windows may relaunch the shell by itself (AutoRestartShell).
            WaitExplorer(oldPid, 3);
            return;
        }
        catch (TimeoutException) { }
        Process.Start(new ProcessStartInfo(ExpectedExplorerPath())
            { UseShellExecute = true })?.Dispose();
        WaitExplorer(oldPid, 15);
    }
}

internal sealed class RepairProductionSource : IRepairStateFixtureSource
{
    public string ScopeProof => RepairStateCollector.FixtureScope;
    public RepairRawCollection Read() => RepairProduction.CollectRaw();
}

internal sealed class RepairProductionStore : IRepairFixtureStore
{
    public string ScopeProof => RepairSession.FixtureScope;

    public bool TryRead(string identidade, out RepairFixtureState? state)
    {
        state = null;
        if (identidade is not ("servico:Spooler" or "servico:Audiosrv"
                or RepairSession.ExplorerIdentity)) return false;
        var raw = RepairProduction.CollectRaw();
        if (identidade is "servico:Spooler" or "servico:Audiosrv")
        {
            var name = identidade["servico:".Length..];
            var row = raw.Services.SingleOrDefault(s => s.Name == name);
            if (row is null) return false;
            string estado = row.State switch
            {
                "Running" => "em-execucao",
                "Stopped" => "parado",
                "StartPending" => "iniciando",
                "StopPending" => "parando",
                "Paused" => "pausado",
                "ContinuePending" => "continuando",
                _ => "desconhecido",
            };
            string tipo = row.StartMode switch
            {
                "Auto" when row.DelayedAutoStart == true => "automatico-atrasado",
                "Auto" when row.DelayedAutoStart == false => "automatico",
                "Manual" => "manual",
                "Disabled" => "desabilitado",
                _ => "desconhecido",
            };
            state = new RepairFixtureState(estado, tipo,
                row.DependenciesKnown ? row.Dependencies ?? [] : [],
                row.DependenciesKnown && row.Dependencies is not null,
                "", -1, "", 0);
            return true;
        }
        if (identidade == RepairSession.ExplorerIdentity)
        {
            var exact = raw.Explorers.Where(e =>
                e.User == raw.CurrentUser && e.SessionId == raw.CurrentSession
                && string.Equals(e.Path, raw.ExpectedExplorerPath,
                    StringComparison.OrdinalIgnoreCase)
                && e.ProcessId is > 0 && e.ProcessStartedAt is not null
                && !string.IsNullOrWhiteSpace(e.InstanceId)).ToArray();
            if (exact.Length == 1)
            {
                state = new RepairFixtureState("em-execucao", "nao-aplicavel", [], true,
                    exact[0].User!, exact[0].SessionId!.Value,
                    raw.ExpectedExplorerPath!, exact[0].ProcessId!.Value);
                return true;
            }
            if (exact.Length == 0 && raw.Explorers.Length == 0 && raw.ExplorerSearchComplete)
            {
                state = new RepairFixtureState("parado", "nao-aplicavel", [], true,
                    raw.CurrentUser!, raw.CurrentSession!.Value,
                    raw.ExpectedExplorerPath!, 0);
                return true;
            }
            return false;
        }
        return false;
    }

    private static string ServiceName(string identidade) =>
        identidade is "servico:Spooler" or "servico:Audiosrv"
            ? identidade["servico:".Length..]
            : throw new ArgumentException("Outside closed catalog.", nameof(identidade));

    public void StartService(string identidade) =>
        RepairProduction.ServiceAction(ServiceName(identidade), "start");
    public void RestartService(string identidade) =>
        RepairProduction.ServiceAction(ServiceName(identidade), "restart");
    public void StopService(string identidade) =>
        RepairProduction.ServiceAction(ServiceName(identidade), "stop");
    public void StartShell(string identidade)
    {
        if (identidade != RepairSession.ExplorerIdentity)
            throw new ArgumentException("Outside closed catalog.", nameof(identidade));
        RepairProduction.StartShell();
    }
    public void RestartShell(string identidade)
    {
        if (identidade != RepairSession.ExplorerIdentity)
            throw new ArgumentException("Outside closed catalog.", nameof(identidade));
        RepairProduction.RestartShell();
    }
}
