using System.IO;
using SentinelCore.Desktop;

namespace SentinelCore.ReadTests;

internal static class MaintenanceRootGuardTests
{
    internal static void Run()
    {
        int count = 0;
        void Check(bool ok, string label)
        {
            if (!ok) throw new InvalidOperationException("DESK-13Q/R failed: " + label);
            Console.WriteLine($"PASS: {++count:00}/12 {label}");
        }
        var token = CancellationToken.None;
        const string profile = @"C:\Users\Fixture", local = @"C:\Users\Fixture\AppData\Local", windows = @"C:\Windows";
        string? Select(TemporaryScope scope, string p = profile, string l = local, string w = windows) => MaintenanceRootGuard.SelectRoot(scope, p, l, w);
        Check(Select(TemporaryScope.CurrentUser) == local + @"\Temp" && Select(TemporaryScope.Windows) is null && Select((TemporaryScope)99) is null, "fixed current user root only");
        Check(Select(TemporaryScope.CurrentUser, l: @"D:\Redirected") is null && Select(TemporaryScope.CurrentUser, p: @"\\server\profile") is null, "redirected and nonlocal roots denied");
        Check(Select(TemporaryScope.CurrentUser, w: @"C:\Users") is null && Select(TemporaryScope.CurrentUser, l: local + @"\..\Local") is null, "windows overlap and aliases denied");
        var own = WindowsPipeLabTests.TryMaintenanceToken() ?? throw new InvalidOperationException("Fixture token unavailable.");
        using (var real = MaintenanceRootGuard.TryOpenCurrentUser(TemporaryScope.CurrentUser, token))
            Check((real is null || (real.RootKey.Index != 0 && real.Recheck(token))) && WindowsPipeLabTests.TryMaintenanceToken() == own &&
                MaintenanceRootGuard.TryOpenCurrentUser(TemporaryScope.Windows, token) is null, real is null ? "real known root unavailable without mutation" : "real known root metadata verified");
        var temp = Path.GetTempPath().TrimEnd('\\'); FileIntegrity.CheckDirectoryPath(temp, token);
        string a = Directory.CreateTempSubdirectory("sc-scope-a-").FullName;
        string b = Directory.CreateTempSubdirectory("sc-scope-b-").FullName;
        try
        {
            using (var f = new FileStream(Path.Combine(a, "note.txt"), FileMode.CreateNew, FileAccess.Write, FileShare.None)) f.WriteByte(1);
            using var first = MaintenanceRootGuard.OpenDirectory(a, token) ?? throw new InvalidOperationException("Fixture root unavailable.");
            using var second = MaintenanceRootGuard.OpenDirectory(a, token) ?? throw new InvalidOperationException("Second observation unavailable.");
            using var independent = MaintenanceRootGuard.OpenDirectory(b, token) ?? throw new InvalidOperationException("Independent root unavailable.");
            Check(first.RootKey == second.RootKey && first.Recheck(token) && second.Recheck(token), "physical fixture root rechecked");
            var id = MaintenanceRootGuard.ScopeReservationId(first.RootKey);
            var other = MaintenanceRootGuard.ScopeReservationId(independent.RootKey);
            Check(first.RootKey != independent.RootKey && id != other, "distinct physical roots have distinct reservation keys");
            Check(MaintenanceRootGuard.OpenDirectory(Path.Combine(a, "absent"), token) is null && MaintenanceRootGuard.OpenDirectory(@"\\server\share", token) is null, "missing and nonlocal directories refused");
            using var cancelled = new CancellationTokenSource(); cancelled.Cancel(); bool rejected = false;
            try { using var unused = MaintenanceRootGuard.OpenDirectory(a, cancelled.Token); }
            catch (OperationCanceledException) { rejected = true; }
            Check(rejected, "cancelled root observation refused");
            var secondId = MaintenanceRootGuard.ScopeReservationId(second.RootKey);
            Check(id == secondId && first.RootKey == second.RootKey, "same root independent observations share reservation");
            int Probe(Guid value) => WindowsPipeLabTests.ProbeLease(value).GetAwaiter().GetResult();
            using (var lease = WindowsPipeLabTests.TryReserveMaintenanceFixture(id, own) ?? throw new InvalidOperationException("Scope reservation unavailable."))
            {
                Check(Probe(secondId) == WindowsPipeLabTests.LeaseBusy && second.Recheck(token), "distinct child refused while scope held");
                Check(Probe(other) == 0 && Probe(secondId) == WindowsPipeLabTests.LeaseBusy, "independent physical scope admitted");
            }
            Check(Probe(secondId) == 0 && first.Recheck(token) && independent.Recheck(token) && File.Exists(Path.Combine(a, "note.txt")), "scope released and fixtures preserved");
        }
        finally
        {
            File.Delete(Path.Combine(a, "note.txt")); Directory.Delete(a); Directory.Delete(b);
        }
        Console.WriteLine("DESK-13Q/R maintenance root and scope fixture: 12 tests passed.");
    }
}
