using SentinelCore.Desktop;
namespace SentinelCore.ReadTests;
internal static class ActiveProcessTests
{
    private static int index;
    private static void Check(bool ok, string label)
    { index++; if (!ok) throw new InvalidOperationException("DESK-31 failed: "+label);
      Console.WriteLine($"PASS: {index:D2}/08 {label}"); }
    internal static void Run()
    {
        Check(ActiveProcessQuarantine.IsProtectedName("explorer.exe"), "explorer protected never eligible");
        Check(ActiveProcessQuarantine.IsProtectedName("MsMpEng"), "defender protected never eligible");
        Check(!ActiveProcessQuarantine.IsEligibleIdentity(4,"x",@"C:\Users\u\x.exe",1,1,99), "system pid refused");
        Check(!ActiveProcessQuarantine.IsEligibleIdentity(99,"x",@"C:\Users\u\x.exe",1,1,99), "own process refused");
        Check(!ActiveProcessQuarantine.IsEligibleIdentity(50,"x",@"C:\Users\u\x.exe",2,1,99), "other session refused");
        Check(ActiveProcessQuarantine.IsEligibleIdentity(50,"boleto.pdf", @"C:\Users\u\Downloads\boleto.pdf.exe",1,1,99), "chosen user process eligible identity");
        var scan = new AntivirusScanResult(true,"concluido","x.exe",1,"abc","alto-risco",[]);
        var chosen = new ActiveProcessInfo(50,"x", @"C:\Users\u\x.exe", DateTime.UtcNow,1,scan);
        Check(!ActiveProcessQuarantine.QuarantineChosenProduction(chosen,false,default).Accepted, "without consent nothing terminated or moved");
        Check(ActiveProcessQuarantine.QuarantineChosenProduction(chosen,false,default).State=="sem-consentimento", "consent state explicit");
        Console.WriteLine("DESK-31 active process consented quarantine: 8 tests passed.");
    }
}
