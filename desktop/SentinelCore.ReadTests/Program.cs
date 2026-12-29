using System.Text.Json;
using System.Net;
using System.Security.Principal;
using SentinelCore.Desktop;

// Fixed test-child entry point. No shell, user-supplied executable or production endpoint.
if (args.Length != 0)
{
    if (args.Length == 1 && args[0] == "--desk55-homolog")
        return SentinelCore.ReadTests.Desk55Homologation.Run();
    if (args.Length == 1 && args[0] == "--desk57-homolog")
        return SentinelCore.ReadTests.Desk57Homologation.Run();
    if (args.Length == 1 && args[0] == "--hash-budget-lab")
        return SentinelCore.ReadTests.HashBudgetLab.Run();
    if (args.Length == 1 && args[0] == "--wmi-lab-authorized")
        return await SentinelCore.ReadTests.WmiReadLab.RunAsync();
    if (args.Length == 1 && args[0] == "--maintenance-bound-fixture-child")
        return await SentinelCore.ReadTests.MaintenanceBoundReviewTests.RunChildAsync();
    if (args.Length == 1 && args[0] == "--maintenance-lease-fixture-child")
        return await SentinelCore.ReadTests.WindowsPipeLabTests.RunMaintenanceLeaseChildAsync();
    if (args.Length == 1 && args[0] == "--ipc-lab-child")
        return await SentinelCore.ReadTests.WindowsPipeLabTests.RunChildAsync();
    if (args.Length == 1 && args[0] == "--ipc-isolation-server")
        return await SentinelCore.ReadTests.WindowsPipeLabTests.RunIsolationServerAsync();
    if (args.Length is 2 or 3 && args[0] == "--ipc-isolation-probe")
        return await SentinelCore.ReadTests.WindowsPipeLabTests.RunIsolationProbeAsync(args[1], args.Length == 3 ? args[2] : null);
    return 1;
}


// Elevated token (e.g. GitHub windows-latest): only the suites that require a
// non-elevated interactive token are skipped, each test declared as SKIP with
// its real name and counted in the suite summary. Everything else runs.
bool elevatedToken = OperatingSystem.IsWindows() &&
    new WindowsPrincipal(WindowsIdentity.GetCurrent()).IsInRole(WindowsBuiltInRole.Administrator);
void SkipSuite(string summary, params string[] labels)
{
    for (int i = 0; i < labels.Length; i++)
        Console.WriteLine($"SKIP: {i + 1:00}/{labels.Length:00} {labels[i]} (elevated token; requires non-elevated)");
    Console.WriteLine(summary);
}
// Deterministic test fixtures; the production WMI adapter is never invoked here.
var queries = new List<string>();
string mode = "good";
Dictionary<string, object?>? Fake(string query, string[] fields)
{
    queries.Add(query);
    if (mode == "fail") throw new UnauthorizedAccessException();
    if (query.Contains(" FROM Win32_OperatingSystem")) return new()
    {
        ["Caption"] = "Test Windows", ["BuildNumber"] = "123", ["LastBootUpTime"] = "20200101120000.000000-180",
        ["TotalVisibleMemorySize"] = 1000ul, ["FreePhysicalMemory"] = mode == "badram" ? 1001ul : 400ul
    };
    if (query.Contains(" FROM Win32_ComputerSystem")) return new()
    { ["Manufacturer"] = "Example", ["Model"] = "Unit", ["UserName"] = "LAB\\test", ["Domain"] = "LAB" };
    if (query.Contains(" FROM Win32_PerfFormattedData_PerfOS_Processor")) return new()
    { ["PercentProcessorTime"] = mode == "badcpu" ? 101ul : 0ul };
    if (query.Contains(" FROM Win32_LogicalDisk")) return new()
    { ["Size"] = 1000ul, ["FreeSpace"] = mode == "baddisk" ? 1001ul : 250ul };
    throw new Exception("Unexpected query");
}
StatusSnapshot Run(string drive = "C:") => ReadStatus.Collect(Fake, "TEST-PC", drive, CancellationToken.None);
int count = 0;
void Assert(bool condition, string name)
{
    if (!condition) throw new Exception("FAIL: " + name);
    Console.WriteLine($"PASS: {++count:00}/10 {name}");
}
try
{
    var s = Run();
    Assert(s.Schema == 1 && s.Estacao == "TEST-PC" && s.Modelo == "Example Unit" && s.Windows == "Test Windows" && s.Usuario == "LAB\\test" && s.Dominio == "LAB" && s.Build == "123", "typed identity");
    Assert(s.CpuPct == 0, "real zero is not unknown");
    Assert(s.RamPct == 60 && s.RamTotal == 1024000, "memory units and usage");
    Assert(s.DiscoPctLivre == 25 && s.DiscoTotal == 1000 && s.DiscoUnidade == "C:" && s.DiscoLivreBytes == 250, "system disk free percentage");
    Assert(queries.SequenceEqual(new[] {
        "SELECT Caption,BuildNumber,LastBootUpTime,TotalVisibleMemorySize,FreePhysicalMemory FROM Win32_OperatingSystem",
        "SELECT UserName,Domain,Manufacturer,Model FROM Win32_ComputerSystem",
        "SELECT PercentProcessorTime FROM Win32_PerfFormattedData_PerfOS_Processor WHERE Name='_Total'",
        "SELECT Size,FreeSpace FROM Win32_LogicalDisk WHERE DeviceID='C:'" }) && s.BootUtc == new DateTimeOffset(2020,1,1,15,0,0,TimeSpan.Zero), "four fixed queries and UTC boot");
    Assert(ReadStatus.Parse(JsonSerializer.Serialize(s)) == s, "schema one JSON roundtrip");
    mode = "fail"; var unknown = Run();
    Assert(unknown.CpuPct is null && unknown.RamPct is null && unknown.RamTotal is null && unknown.DiscoPctLivre is null && unknown.DiscoTotal is null && unknown.DiscoUnidade is null && unknown.DiscoLivreBytes is null && unknown.BootUtc is null && unknown.Windows == "", "query failures stay unknown");
    mode = "badcpu"; var badCpu = Run(); mode = "badram"; var badRam = Run(); mode = "baddisk"; var badDisk = Run();
    Assert(badCpu.CpuPct is null && badCpu.RamPct == 60 && badRam.RamTotal is null && badRam.DiscoPctLivre == 25 && badDisk.DiscoTotal is null && badDisk.DiscoLivreBytes is null && badDisk.CpuPct == 0, "invalid metrics rejected independently");
    mode = "good"; queries.Clear(); var badDrive = Run("C:' OR 1=1");
    Assert(queries.Count == 3 && badDrive.DiscoTotal is null && ReadStatus.BootTime("invalid", DateTimeOffset.UtcNow) is null && ReadStatus.BootTime("99991231120000.000000+000", DateTimeOffset.UtcNow) is null, "invalid drive and boot rejected");
    queries.Clear(); using var cancelled = new CancellationTokenSource(); cancelled.Cancel(); bool stopped = false;
    try { ReadStatus.Collect(Fake, "TEST-PC", "C:", cancelled.Token); } catch (OperationCanceledException) { stopped = true; }
    Assert(stopped && queries.Count == 0, "cancel before queries");
    if (count != 10) return 1;
    Console.WriteLine("DESK-03A native: 10 tests passed.");
    int rules = 0;
    void Check(bool ok, string name)
    {
        if (!ok) throw new Exception("FAIL: " + name);
        Console.WriteLine($"PASS: {++rules:00}/10 {name}");
    }
    ReadDiagnosisResult Evaluate(int? cpu, int? ram, int? disk) =>
        ReadDiagnosis.Evaluate(s with { CpuPct = cpu, RamPct = ram, DiscoPctLivre = disk });
    var good = Evaluate(0, 74, 20);
    Check(good.Schema == 1 && good.ColetaUtc == s.ColetaUtc && good.Itens.Select(x => x.Id).SequenceEqual(new[] {"CPU-001","RAM-001","DISK-001"}), "stable rule ids and sample time");
    Check(good.Cobertura == "completa" && good.EstadoConhecido == "saudavel" && good.Itens.All(x => x.Estado == "saudavel") && good.Itens[0].Valor == 0, "known zero and normal boundaries");
    Check(Evaluate(85, 85, 20).Itens.Take(2).All(x => x.Estado == "atencao") && Evaluate(0, 77, 20).Itens[1].Estado == "elevado" && Evaluate(0, 77, 20).EstadoConhecido == "elevado", "CPU and RAM warning boundary and RAM elevado band");
    Check(Evaluate(100, 100, 20).EstadoConhecido == "atencao", "point sample not critical CPU or RAM");
    Check(Evaluate(0, 0, 10).Itens[2].Estado == "atencao" && Evaluate(0, 0, 19).Itens[2].Estado == "atencao", "disk warning boundaries");
    Check(Evaluate(0, 0, 9).EstadoConhecido == "critico" && Evaluate(0, 0, 0).Itens[2].Estado == "critico", "disk critical and zero free");
    var partial = Evaluate(null, 0, 9);
    Check(partial.Cobertura == "parcial" && partial.EstadoConhecido == "critico" && partial.Itens[0].Valor is null, "partial preserves known critical");
    var missing = Evaluate(null, null, null);
    Check(missing.Cobertura == "indisponivel" && missing.EstadoConhecido == "desconhecido" && missing.Itens.All(x => x.Estado == "desconhecido"), "all unknown is not healthy");
    Check(Evaluate(-1, 101, 20).Cobertura == "parcial" && Evaluate(null, 0, 20).Cobertura == "parcial", "invalid or missing values independent");
    Check(Evaluate(85, 0, 20).Itens.All(x => !string.IsNullOrWhiteSpace(x.Orientacao)) && JsonSerializer.Serialize(good).Contains("CPU-001"), "read-only recommendations and JSON");
    if (rules != 10) return 1;
    Console.WriteLine("DESK-03B rules: 10 tests passed.");
    int environment = 0;
    void EnvCheck(bool ok, string name)
    {
        if (!ok) throw new Exception("FAIL: " + name);
        Console.WriteLine($"PASS: {++environment:00}/10 {name}");
    }
    var serviceQueries = new List<string>();
    Dictionary<string, object?>? Services(string query, string[] fields)
    {
        serviceQueries.Add(query);
        return new() { ["State"] = "Running" };
    }
    var sample = ReadEnvironment.Collect(Services, () => true, () => true, CancellationToken.None);
    var env = ReadEnvironment.Evaluate(sample);
    EnvCheck(serviceQueries.SequenceEqual(new[] {
        "SELECT State FROM Win32_Service WHERE Name='RpcSs'", "SELECT State FROM Win32_Service WHERE Name='EventLog'",
        "SELECT State FROM Win32_Service WHERE Name='Winmgmt'" }), "fixed local service queries");
    EnvCheck(env.Schema == 1 && env.ColetaUtc == sample.ColetaUtc && env.Itens.Select(x => x.Id).SequenceEqual(new[] {"SVC-001","SVC-002","SVC-003","SEC-001","NET-001"}), "stable rule ids and sample time");
    EnvCheck(env.Cobertura == "completa" && env.Itens.All(x => x.Estado == "saudavel"), "known running and positive flags");
    var stoppedEnv = ReadEnvironment.Evaluate(sample with { Rpc = "Stopped", EventLog = "Paused", Wmi = "Start Pending" });
    EnvCheck(stoppedEnv.Itens.Take(3).All(x => x.Estado == "atencao"), "non-running services require attention");
    var missingEnv = ReadEnvironment.Evaluate(sample with { Rpc = null, EventLog = "Unknown", Wmi = "invalid", UacConfigured = null, LocalNetwork = null });
    EnvCheck(missingEnv.Cobertura == "indisponivel" && missingEnv.Itens.All(x => x.Estado == "desconhecido" && x.Valor is null), "unknown states never healthy");
    var partialEnv = ReadEnvironment.Evaluate(ReadEnvironment.Collect((q,f) => q.Contains("EventLog") ? throw new UnauthorizedAccessException() : new() { ["State"] = "Running" }, () => true, () => false, CancellationToken.None));
    EnvCheck(partialEnv.Cobertura == "parcial" && partialEnv.Itens[1].Estado == "desconhecido" && partialEnv.Itens[0].Estado == "saudavel" && partialEnv.Itens[4].Estado == "atencao", "independent service failure and offline state");
    EnvCheck(ReadEnvironment.UacValue(0) == false && ReadEnvironment.UacValue(1) == true && ReadEnvironment.UacValue(2) is null && ReadEnvironment.UacValue("1") is null && ReadEnvironment.UacValue(null) is null, "strict UAC registry value");
    var flags = ReadEnvironment.Evaluate(sample with { UacConfigured = false, LocalNetwork = false });
    EnvCheck(flags.Itens[3].Estado == "atencao" && flags.Itens[4].Estado == "atencao" && env.Itens[4].Orientacao.Contains("não comprova acesso"), "configuration and network limits");
    var unavailableFlags = ReadEnvironment.Collect(Services, () => throw new UnauthorizedAccessException(), () => throw new InvalidOperationException(), CancellationToken.None);
    EnvCheck(unavailableFlags.UacConfigured is null && unavailableFlags.LocalNetwork is null && unavailableFlags.Rpc == "Running" && JsonSerializer.Serialize(env).Contains("NET-001"), "independent flag errors and JSON");
    serviceQueries.Clear(); bool envCancelled = false;
    try { ReadEnvironment.Collect(Services, () => true, () => true, cancelled.Token); } catch (OperationCanceledException) { envCancelled = true; }
    EnvCheck(envCancelled && serviceQueries.Count == 0, "cancel before environment reads");
    if (environment != 10) return 1;
    Console.WriteLine("DESK-03C environment: 10 tests passed.");
    int security = 0;
    void SecCheck(bool condition, string name)
    {
        if (!condition) throw new Exception("FAIL: " + name);
        Console.WriteLine($"PASS: {++security:00}/10 {name}");
    }
    var providers = new List<uint>();
    var ss = ReadSecurity.Collect(p => { providers.Add(p); return (0, 0); }, () => 1u, CancellationToken.None);
    var sd = ReadSecurity.Evaluate(ss);
    SecCheck(providers.SequenceEqual(new uint[] {4,1}) && sd.Itens.Select(x => x.Id).SequenceEqual(new[] {"SEC-002","SEC-003","SEC-004"}) && sd.ColetaUtc == ss.ColetaUtc, "fixed providers and stable ids");
    SecCheck(sd.Cobertura == "completa" && sd.Itens.All(x => x.Estado == "saudavel"), "known good categories and protected volume");
    SecCheck(ReadSecurity.WscHealth(1,2) is null && ReadSecurity.WscHealth(-1,0) is null, "WSC non-success never trusted");
    SecCheck(ReadSecurity.WscHealth(0,1) is null && ReadSecurity.WscHealth(0,99) is null, "not monitored and invalid state unknown");
    var adverse = ReadSecurity.Evaluate(ss with { Antivirus = 2, Firewall = 3, BitLocker = false });
    SecCheck(adverse.Itens.All(x => x.Estado == "atencao") && adverse.Itens[1].Valor == "Suspenso (WSC)", "poor snoozed and unprotected require attention");
    SecCheck(ReadSecurity.ProtectionValue(0u) == false && ReadSecurity.ProtectionValue(1u) == true && ReadSecurity.ProtectionValue(2u) is null && ReadSecurity.ProtectionValue("1") is null && ReadSecurity.ProtectionValue(1) is null, "strict BitLocker property");
    var denied = ReadSecurity.Evaluate(ReadSecurity.Collect(p => p == 4 ? throw new UnauthorizedAccessException() : (0,2), () => throw new UnauthorizedAccessException(), CancellationToken.None));
    SecCheck(denied.Cobertura == "parcial" && denied.Itens[0].Estado == "desconhecido" && denied.Itens[1].Estado == "atencao" && denied.Itens[2].Estado == "desconhecido", "independent permission failures");
    var unknownSecurity = ReadSecurity.Evaluate(ss with { Antivirus = null, Firewall = 99, BitLocker = null });
    SecCheck(unknownSecurity.Cobertura == "indisponivel" && unknownSecurity.Itens.All(x => x.Estado == "desconhecido") && JsonSerializer.Serialize(unknownSecurity).Contains("SEC-004"), "all unknown and JSON");
    SecCheck(ReadSecurity.VolumeQuery("C:") == "SELECT ProtectionStatus FROM Win32_EncryptableVolume WHERE DriveLetter='C:'" && ReadSecurity.VolumeQuery("C:'") is null && ReadSecurity.VolumeQuery("") is null, "strict system volume query");
    providers.Clear(); bool secCancelled = false;
    try { ReadSecurity.Collect(p => { providers.Add(p); return (0,0); }, () => 1u, cancelled.Token); } catch (OperationCanceledException) { secCancelled = true; }
    SecCheck(secCancelled && providers.Count == 0, "cancel before security reads");
    if (security != 10) return 1;
    Console.WriteLine("DESK-03D security: 10 tests passed.");
    int net = 0;
    void NetCheck(bool condition, string name)
    {
        if (!condition) throw new Exception("FAIL: " + name);
        Console.WriteLine($"PASS: {++net:00}/10 {name}");
    }
    var ns = ReadNetwork.Collect(() => [new(true, true, true)], CancellationToken.None);
    var nd = ReadNetwork.Evaluate(ns);
    NetCheck(nd.Schema == 1 && nd.ColetaUtc == ns.ColetaUtc && nd.Itens.Select(x => x.Id).SequenceEqual(new[] {"NET-002","NET-003","NET-004"}), "stable network ids and sample time");
    NetCheck(nd.Cobertura == "completa" && nd.Itens.All(x => x.Estado == "saudavel"), "known configuration presence");
    NetCheck(ReadNetwork.IsUsableIPv4(IPAddress.Parse("192.0.2.10")) && !ReadNetwork.IsUsableIPv4(IPAddress.Parse("169.254.1.2")) && !ReadNetwork.IsUsableIPv4(IPAddress.Loopback) && !ReadNetwork.IsUsableIPv4(IPAddress.Any) && !ReadNetwork.IsUsableIPv4(IPAddress.Parse("224.0.0.1")) && !ReadNetwork.IsUsableIPv4(IPAddress.IPv6Loopback), "IPv4 excludes APIPA and special addresses");
    NetCheck(ReadNetwork.IsDnsAddress(IPAddress.Loopback) && ReadNetwork.IsDnsAddress(IPAddress.Parse("2001:db8::53")) && !ReadNetwork.IsDnsAddress(IPAddress.IPv6Any) && !ReadNetwork.IsDnsAddress(IPAddress.Parse("ff02::1")), "DNS permits local and IPv6 resolvers");
    var noNet = ReadNetwork.Evaluate(ns with { Interfaces = [] });
    NetCheck(noNet.Cobertura == "parcial" && noNet.Itens[0].Estado == "atencao" && noNet.Itens.Skip(1).All(x => x.Estado == "desconhecido"), "no active interfaces does not assert DNS absence");
    var absentNet = ReadNetwork.Evaluate(ns with { Interfaces = [new(false,false,false)] });
    NetCheck(absentNet.Itens.All(x => x.Estado == "atencao"), "known absent flags require attention");
    var partialNet = ReadNetwork.Evaluate(ns with { Interfaces = [new(true,false,null),new(null,true,false)] });
    NetCheck(partialNet.Cobertura == "parcial" && partialNet.Itens[0].Estado == "saudavel" && partialNet.Itens[1].Estado == "saudavel" && partialNet.Itens[2].Estado == "desconhecido", "per-rule aggregation preserves unknown and known presence");
    var failedNet = ReadNetwork.Evaluate(ReadNetwork.Collect(() => throw new UnauthorizedAccessException(), CancellationToken.None));
    NetCheck(failedNet.Cobertura == "indisponivel" && failedNet.Itens.All(x => x.Estado == "desconhecido") && ReadNetwork.ReadFlag(() => throw new InvalidOperationException()) is null, "read failures remain unknown");
    NetCheck(JsonSerializer.Serialize(nd).Contains("NET-004") && nd.Itens[2].Orientacao.Contains("não realiza resolução") && nd.Itens[1].Orientacao.Contains("não testa resposta"), "JSON and passive scope");
    bool netCalled = false, netCancelled = false;
    try { ReadNetwork.Collect(() => { netCalled = true; return []; }, cancelled.Token); } catch (OperationCanceledException) { netCancelled = true; }
    NetCheck(netCancelled && !netCalled, "cancel before network reads");
    if (net != 10) return 1;
    Console.WriteLine("DESK-03E network: 10 tests passed.");
    SentinelCore.ReadTests.IpcContractTests.Run();
    SentinelCore.ReadTests.IpcLabTests.RunAsync().GetAwaiter().GetResult();
    if (elevatedToken)
    {
        SkipSuite("DESK-04C2A pipe: 10 tests skipped (elevated token).",
            "real non-elevated token with nonzero session and logon SID", "first-instance collision rejected",
            "generic write denied by logon DACL", "local handles and OS endpoint PIDs verified",
            "typed simulated roundtrip over real pipe", "oversized header rejected without payload",
            "truncated frame rejected after disconnect", "mismatched response rejected",
            "pending connection cancellation", "pending read cancellation");
        SkipSuite("DESK-04C2B peers: 8 tests skipped (elevated token).",
            "distinct live processes and OS tokens with simulated roundtrip",
            "child denies unexpected server PID before application data",
            "server denies unexpected client PID", "real session evidence compared against wrong expectation",
            "real user evidence compared against wrong expectation", "invalid public preamble rejected without application decoding",
            "child disconnects before identification", "anonymous pipe token rejected without fallback");
        SkipSuite("DESK-04C3 isolation: 3 tests skipped (elevated token).",
            "probe target constrained to disposable pipe and explicit private IPv4",
            "actual distinct same-logon claimant rejected before application decoding",
            "actual server differs from separate live expected process and is denied");
    }
    else
    {
        SentinelCore.ReadTests.WindowsPipeLabTests.RunAsync().GetAwaiter().GetResult();
        await SentinelCore.ReadTests.WindowsPipeLabTests.RunPeerTestsAsync();
        await SentinelCore.ReadTests.WindowsPipeLabTests.RunIsolationTestsAsync();
    }
    SentinelCore.ReadTests.OperationAuthorizationLabTests.Run();
    SentinelCore.ReadTests.OperationAuditLabTests.Run();
    SentinelCore.ReadTests.HardwareTests.Run();
    SentinelCore.ReadTests.SoftwareTests.Run();
    SentinelCore.ReadTests.EventTests.Run();
    SentinelCore.ReadTests.StartupTests.Run();
    await SentinelCore.ReadTests.NetworkDetailsTests.RunAsync();
    SentinelCore.ReadTests.ReportTests.Run();
    SentinelCore.ReadTests.OperationSimulationTests.Run();
    SentinelCore.ReadTests.DefenderTests.Run();
    await SentinelCore.ReadTests.MonitoringLoopLabTests.RunAsync();
    SentinelCore.ReadTests.MachineMetricRulesTests.Run();
    await SentinelCore.ReadTests.MonitoringContractsTests.CollectAsync();
    SentinelCore.ReadTests.MonitoringContractsTests.History();
    SentinelCore.ReadTests.MonitoringContractsTests.Policy();
    await SentinelCore.ReadTests.MonitoringIntegrationTests.SessionAsync();
    SentinelCore.ReadTests.MonitoringIntegrationTests.Archive();
    SentinelCore.ReadTests.MonitoringIntegrationTests.Settings();
    SentinelCore.ReadTests.MonitoringRecoveryTests.Checkpoint();
    await SentinelCore.ReadTests.MonitoringRecoveryTests.ResumeAsync();
    SentinelCore.ReadTests.MonitoringRecoveryTests.Limits();
    await SentinelCore.ReadTests.WindowsMachineProviderTests.RunAsync();
    await SentinelCore.ReadTests.MonitoringPublicationTests.ProviderAsync();
    SentinelCore.ReadTests.MonitoringPublicationTests.Publication();
    SentinelCore.ReadTests.IntelligenceSignatureLabTests.Run();
    SentinelCore.ReadTests.PortableHistoryTests.Run();
    SentinelCore.ReadTests.MonitoringStorageRecoveryTests.Run();
    await SentinelCore.ReadTests.PortableTimingTests.RunAsync();
    await SentinelCore.ReadTests.SecurityTimingTests.RunAsync();
    SentinelCore.ReadTests.PortableAutoHistoryTests.Run();
    await SentinelCore.ReadTests.MonitoringHostTests.RunAsync();
    await SentinelCore.ReadTests.MonitoringProcessTests.RunAsync();
    SentinelCore.ReadTests.ServiceReadIdentityTests.Run();
    await SentinelCore.ReadTests.ServiceCompositionTests.RunAsync();
    await SentinelCore.ReadTests.ServiceExecutableTests.RunAsync();
    SentinelCore.ReadTests.PhysicalCheckpointTests.Run();
    await SentinelCore.ReadTests.BitLockerBackoffTests.RunAsync();
    SentinelCore.ReadTests.FileIntegrityTests.Run();
    SentinelCore.ReadTests.FileSignatureTests.Run();
    SentinelCore.ReadTests.FileSignatureTests.RunSignerDetails();
    SentinelCore.ReadTests.ApplicationCatalogTests.Run();
    SentinelCore.ReadTests.ApplicationBatchPlanTests.Run();
    SentinelCore.ReadTests.ApplicationBatchRunnerTests.Run();
    SentinelCore.ReadTests.UpdateCatalogueTests.Run();
    SentinelCore.ReadTests.UpdateTrustLabTests.Run();
    SentinelCore.ReadTests.UpdateHttpsCandidateTests.Run();
    SentinelCore.ReadTests.MaintenancePlanLabTests.Run();
    SentinelCore.ReadTests.UpdateTrustCheckpointLabTests.Run();
    SentinelCore.ReadTests.MaintenanceReadTests.Run();
    SentinelCore.ReadTests.MaintenanceExpandedTests.Run();
    SentinelCore.ReadTests.MaintenanceIdentityTests.Run();
    SentinelCore.ReadTests.MaintenanceIdentityTests.RunRemovalFixture();
    SentinelCore.ReadTests.MaintenanceReviewTests.Run();
    SentinelCore.ReadTests.MaintenanceIdentityTests.RunBatchFixture();
    SentinelCore.ReadTests.MaintenanceIdentityTests.RunPolicyFixture();
    if (elevatedToken)
        SkipSuite("DESK-13M/N maintenance identity lease fixture: 10 tests skipped (elevated token).",
            "real interactive non elevated process token", "fresh token evidence matches review",
            "wrong user logon and session evidence rejected", "invalid fixture bootstrap refused",
            "distinct process denied while reservation held", "independent fixture reservation admitted",
            "reservation retained across observations", "fresh process admitted after release",
            "live child token matches and parent sees held reservation",
            "fresh reservation after owned child termination");
    else
        await SentinelCore.ReadTests.WindowsPipeLabTests.RunMaintenanceLeaseFixtureAsync();
    if (elevatedToken)
    {
        // These three fixtures also require the non-elevated interactive
        // maintenance token (TryMaintenanceToken rejects elevation), so in
        // an elevated runner they skip declared, never abort mid-suite.
        SkipSuite("DESK-13O/P integrated maintenance fixture: 10 tests skipped (elevated token).",
            "unknown policy and invalid selection refused", "refusal burns integrated review",
            "revoked fixture policy denies and consumes review",
            "occupied reservation burns review and releases normally",
            "reservation held through verification and unselected slot preserved",
            "two verified slots and ordered logical accounting",
            "changed snapshot stops remaining targets", "locked slot stops remaining targets",
            "cancellation preserves prior confirmation and prevents replay",
            "simulated missing confirmation stops batch without retry");
        SkipSuite("DESK-13Q/R maintenance root and scope fixture: 12 tests skipped (elevated token).",
            "fixed current user root only", "redirected and nonlocal roots denied",
            "windows overlap and aliases denied", "real known root metadata verified",
            "physical fixture root rechecked", "distinct physical roots have distinct reservation keys",
            "missing and nonlocal directories refused", "cancelled root observation refused",
            "same root independent observations share reservation",
            "distinct child refused while scope held", "independent physical scope admitted",
            "scope released and fixtures preserved");
        SkipSuite("DESK-13S/T maintenance authority and admission: 12 tests skipped (elevated token).",
            "native own token matches homologated evidence",
            "missing production authority denies without fallback",
            "signed authority bound to current user scope",
            "consent and explicit policy denial take precedence", "wrong or missing user denied",
            "generation floor and expiry enforced",
            "wrong anchor altered bytes and noncanonical policy denied",
            "native preflight denies missing policy refusal and wrong session",
            "native shared scope refuses second reservation",
            "independent physical scope admitted without file mutation",
            "cancelled observation does not silently release reservation",
            "released scope admitted and fixture preserved");
    }
    else
    {
        SentinelCore.ReadTests.MaintenanceIdentityTests.RunIntegratedFixture();
        SentinelCore.ReadTests.MaintenanceRootGuardTests.Run();
        SentinelCore.ReadTests.MaintenanceAdmissionTests.Run();
    }
    if (elevatedToken)
    {
        // Same non-elevated interactive principal requirement
        // (MaintenancePrincipal.Observe rejects elevation): declared skips.
        SkipSuite("DESK-13U/V protected source and bound review: 12 tests skipped (elevated token).",
            "trusted owner and read only users accepted",
            "untrusted owner write and absent dacl denied",
            "canonical envelope bound without production enrollment",
            "stale malformed and oversized envelopes denied",
            "signed revocation denies and changes observation",
            "physical leaf evidence distinguishes equal length files",
            "closed bounded selection rejects aliases and missing targets",
            "refusal consumes physical review",
            "selection and current policy bound to one admission",
            "distinct process blocked and revoked review sealed",
            "distinct process admitted after release",
            "changed metadata seals review and preserves all fixtures");
        SkipSuite("DESK-13W/X provisioning plan and executor fixture: 12 tests skipped (elevated token).",
            "explicit initial provisioning plan without enrollment",
            "successor bound to exact predecessor",
            "generation and floor regressions refused",
            "wrong authority user and corrupt predecessor refused",
            "detached revocation plan retains signed denial",
            "refusal seals executor without mutation",
            "revocation at exclusive handle blocks entire batch",
            "changed snapshot stops remaining targets",
            "exclusive handle contention preserves fixtures",
            "pre cancellation burns review without removal",
            "cancellation preserves confirmed bytes and prevents replay",
            "same handle disposition confirms two selected slots only");
        SkipSuite("DESK-13Y/Z publication and visual selection: 10 tests skipped (elevated token).",
            "preview does not write policy",
            "unknown is not confirmed absence",
            "changed predecessor blocks publication",
            "initial publication requires exact readback",
            "revocation confirmed and rollback refused",
            "unconfirmed publication never retries",
            "cancelled publication does not write",
            "flat row binds observed physical identity",
            "mixed scope missing and duplicate evidence refused",
            "changed metadata refuses confirmation without removal");
        SkipSuite("DESK-14A cleanup session composition: 13 tests skipped (elevated token).",
            "production entry denied without provisioned authority",
            "closed selection rejects empty aliases duplicates and missing targets",
            "refusal consumes the session without observation",
            "bound observation completes with progress and preserves fixtures",
            "completed session cannot be replayed",
            "revoked fresh policy refuses before admission",
            "pre cancellation stops without mutation",
            "confirmation binds session selection principal scope and expiry",
            "mid cancellation preserves confirmed observed bytes",
            "progress callback failure blocks preserving observed bytes",
            "dispose is idempotent and refuses later use",
            "mid block preserves confirmed observed bytes",
            "fixture disposition removes only the selected disposable slots");
        SkipSuite("DESK-14B cleanup confirmation flow: 12 tests skipped (elevated token).",
            "initial selection empty and nothing pre-marked or prepared",
            "production unavailable without confirmation panel or fallback",
            "confirmed subset only completes with distinct per-target bytes",
            "refusal means do not execute and preserves fixtures",
            "reprepare and reconfirm after refusal uses a new session",
            "confirmation timeout expires without execution",
            "confirmation never cloned or reissued with fresh validity",
            "selection change invalidates preparation and confirmation",
            "windows scope duplicates and visible limits rejected before session",
            "refresh exception structured as blocked preserving observed bytes",
            "cancellation structured preserving observed bytes",
            "dispose during run seals flow without deadlock or exception");
        SkipSuite("DESK-14B confirmation binding: 8 tests skipped (elevated token).",
            "foreign confirmation with distinct selection size refused",
            "selection digest divergence refused",
            "principal divergence refused",
            "windows scope never widens current user confirmation",
            "expired presentation consumes session without observation",
            "reused confirmation refused after single use",
            "validity above ceiling clamped to two minutes",
            "bound confirmation observes exact distinct byte total");
        SkipSuite("DESK-14C progress cancellation results: 12 tests skipped (elevated token).",
            "progress monotonic per target with observed bytes only",
            "completed result reconciles count and bytes exactly",
            "cancel during preserves observed and reconciles partial",
            "indeterminate blocked stops without retry and preserves bytes",
            "cancel before start deterministic with nothing observed",
            "cancel after completion does not rewrite completed result",
            "partial headline never completion and never freed bytes",
            "production unavailable summary promises no freed bytes",
            "defect distinguished from ordinary block without retry",
            "dispose during run deterministic end state reconciles",
            "per-target outcomes exact with distinct bytes and labels",
            "reconciliation invariant holds for blocked pending mix");
    }
    else
    {
        await SentinelCore.ReadTests.MaintenanceBoundReviewTests.RunAsync();
        SentinelCore.ReadTests.MaintenanceExecutorFixtureTests.Run();
        SentinelCore.ReadTests.MaintenancePublicationSelectionTests.Run();
        SentinelCore.ReadTests.MaintenanceCleanupSessionTests.Run();
        SentinelCore.ReadTests.MaintenanceCleanupFlowTests.Run();
        SentinelCore.ReadTests.MaintenanceConfirmationTests.Run();
        SentinelCore.ReadTests.MaintenanceCleanupProgressTests.Run();
    }
    SentinelCore.ReadTests.StartupPlanTests.Run();
    SentinelCore.ReadTests.StartupSessionTests.Run();
    SentinelCore.ReadTests.StartupFlowTests.Run();
    SentinelCore.ReadTests.RepairPlanTests.Run();
    SentinelCore.ReadTests.RepairSessionTests.Run();
    SentinelCore.ReadTests.RepairFlowTests.Run();
    SentinelCore.ReadTests.SecurityInspectionTests.Run();
    SentinelCore.ReadTests.DefenderHistoryTests.Run();
    await SentinelCore.ReadTests.SecurityInspectionFlowTests.RunAsync();
    await SentinelCore.ReadTests.UpdateCheckFlowTests.RunAsync();
    await SentinelCore.ReadTests.UpdateFixtureSourceTests.RunAsync();
    SentinelCore.ReadTests.UpdateCheckUiTests.Run();
    SentinelCore.ReadTests.RepairStateCollectorTests.Run();
    SentinelCore.ReadTests.SafeCleanupTests.Run();
    SentinelCore.ReadTests.RealFunctionsTests.Run();
    SentinelCore.ReadTests.UpdateProductionTests.Run();
    SentinelCore.ReadTests.CacheCleanupTests.Run();
    SentinelCore.ReadTests.AntivirusScanTests.Run();
    SentinelCore.ReadTests.AntivirusFolderTests.Run();
    SentinelCore.ReadTests.DownloadsMonitorTests.Run();
    SentinelCore.ReadTests.ActiveProcessTests.Run();
    SentinelCore.ReadTests.AntivirusRulesScheduleTests.Run();
    SentinelCore.ReadTests.RansomwareBackupTests.Run();
    SentinelCore.ReadTests.SafeUrlTests.Run();
    SentinelCore.ReadTests.ReviewFixesTests.Run();
    SentinelCore.ReadTests.EmailGuardTests.Run();
    SentinelCore.ReadTests.AntivirusSystemTests.Run();
    SentinelCore.ReadTests.RealtimeMonitorTests.Run();
    SentinelCore.ReadTests.SignatureFeedTests.Run();
    SentinelCore.ReadTests.NetworkReputationTests.Run();
    SentinelCore.ReadTests.UpdateNoticeTests.Run();
    SentinelCore.ReadTests.QuarantineExternalTests.Run();
    SentinelCore.ReadTests.AdvancedMaintenanceTests.Run();
    SentinelCore.ReadTests.ActionHistoryTests.Run();
    SentinelCore.ReadTests.SystemUndoSecurityTests.Run();
    return 0;
}
catch (Exception ex) { Console.Error.WriteLine(ex.Message); return 1; }

