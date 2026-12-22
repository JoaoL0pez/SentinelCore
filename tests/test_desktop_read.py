import sys
import tempfile
import unittest
import xml.etree.ElementTree as ET
from pathlib import Path
sys.path.insert(0, str(Path(__file__).resolve().parents[1]/'tools'))
import build_desktop as d
from contexto_integridade import desktop_bundle_hash, DESKTOP_EXE, fingerprint

class DesktopReadTests(unittest.TestCase):
    def assert_only_reviewed_pure_links(self, desktop):
        project = ET.fromstring(desktop)
        self.assertEqual(project.findall('.//ProjectReference'), [])
        self.assertEqual([(x.get('Include'), x.get('Link')) for x in project.findall('.//Compile')], [
            ('../SentinelCore.Core/OperationAuthorizationLab.cs', 'OperationAuthorizationLab.cs'),
            ('../SentinelCore.Core/OperationAuditLab.cs', 'OperationAuditLab.cs'),
            ('../SentinelCore.Core/MachineMetricRules.cs', 'MachineMetricRules.cs')])
        self.assertNotIn('Ipc', desktop)
        self.assertNotIn('WindowsPipe', desktop)

    def test_machine_provider_separate_fixed_local_queries(self):
        source=(d.ROOT/'desktop/SentinelCore.MachineRead/WindowsMachineProvider.cs').read_text()
        for term in ('MachineCollectorLab','DriveType=3','PercentProcessorTime','FreePhysicalMemory',
                     'Environment.SystemDirectory','TimeSpan.FromSeconds(8)','Task.Run','ThrowIfCancellationRequested'):
            self.assertIn(term,source)
        for term in ('UserName','Registry','Process.Start','HttpClient','WaitAsync','File.Write','RunAs'):
            self.assertNotIn(term,source)
        project=(d.ROOT/'desktop/SentinelCore.ReadTests/SentinelCore.ReadTests.csproj').read_text()
        self.assertIn('WindowsMachineProvider.cs',project)
        self.assertNotIn('WindowsMachineProvider',(d.ROOT/d.PROJECT/'SentinelCore.Desktop.csproj').read_text())

    def test_provider_binding_and_publication_are_laboratory_only(self):
        desktop=(d.ROOT/d.PROJECT/'SentinelCore.Desktop.csproj').read_text()
        self.assert_only_reviewed_pure_links(desktop)
        provider=(d.ROOT/'desktop/SentinelCore.MachineRead/WindowsMachineProvider.cs').read_text()
        store=(d.ROOT/'desktop/SentinelCore.Core/MonitoringCheckpointStoreLab.cs').read_text()
        program=(d.ROOT/'desktop/SentinelCore.ReadTests/Program.cs').read_text()
        self.assertIn('limits.Allows(settings)',provider)
        self.assertIn('CompareExchange(ref ownership, 2, 0)',provider)
        self.assertIn('generation != expectedGeneration',store)
        self.assertIn('RestoreCheckpoint(bytes, settings, now)',store)
        self.assertIn('previous = current',store)
        for name in ('MonitoringCheckpointStoreLab','WindowsMachineProvider'):
            self.assertNotIn(name,desktop)
        for term in ('File.', 'Directory.', 'HttpClient', 'ServiceController', 'DllImport', 'Process.Start'):
            self.assertNotIn(term,store)
        self.assertIn('MonitoringPublicationTests.ProviderAsync()',program)
        self.assertIn('MonitoringPublicationTests.Publication()',program)

    def test_source_collector_in_fingerprint(self):
        with tempfile.TemporaryDirectory() as td:
            root=Path(td); p=root/d.PROJECT; p.mkdir(parents=True)
            before=fingerprint(root); (p/'ReadStatus.ps1').write_text('collector')
            self.assertNotEqual(before,fingerprint(root))

    def test_bundle_requires_dll_and_management_dependency(self):
        with tempfile.TemporaryDirectory() as td:
            root=Path(td); exe=root/DESKTOP_EXE; exe.parent.mkdir(parents=True); exe.write_bytes(b'host')
            self.assertIsNone(desktop_bundle_hash(root))
            for n in ('SentinelCore.dll','SentinelCore.deps.json','SentinelCore.runtimeconfig.json','System.Management.dll'):
                (exe.parent/n).write_bytes(b'fixture')
            before=desktop_bundle_hash(root); self.assertEqual(len(before),64)
            (exe.parent/'SentinelCore.dll').write_bytes(b'changed')
            self.assertNotEqual(before,desktop_bundle_hash(root))
            (exe.parent/'System.Management.dll').unlink(); self.assertIsNone(desktop_bundle_hash(root))

    def test_bundle_includes_nested_dependency(self):
        with tempfile.TemporaryDirectory() as td:
            root=Path(td); p=(root/DESKTOP_EXE).parent; p.mkdir(parents=True)
            for n in ('SentinelCore.exe','SentinelCore.dll','SentinelCore.deps.json','SentinelCore.runtimeconfig.json','System.Management.dll'):
                (p/n).write_bytes(b'fixture')
            before=desktop_bundle_hash(root); (p/'lib').mkdir(); (p/'lib/native.dll').write_bytes(b'dependency')
            self.assertNotEqual(before,desktop_bundle_hash(root))

    def test_fixed_collector_without_elevation_or_user_arguments(self):
        cs=(d.ROOT/d.PROJECT/'ReadStatus.cs').read_text()
        for text in ('ManagementObjectSearcher','root\\cimv2','TimeSpan.FromSeconds(45)','JsonUnmappedMemberHandling.Disallow','Task.Run','WaitAsync'):
            self.assertIn(text,cs)
        for text in ('RunAs','Bypass','-EncodedCommand','-Command','Process.Start','powershell.exe'):
            self.assertNotIn(text,cs)

    def test_host_push_only(self):
        cs=(d.ROOT/d.PROJECT/'MainWindow.xaml.cs').read_text()
        self.assertIn('JsonSerializer.Serialize(snapshot)',cs)
        self.assertIn('ReadStatus.CollectAsync(closing.Token)',cs)
        self.assertIn('PreparePageActions(core);', cs)
        self.assertIn('closing.Cancel()',cs)
        self.assertNotIn('WebMessageReceived',cs)

    def test_no_mock_status_or_periodic_collection(self):
        html=d.render_mock()
        self.assertNotIn('FIX.status',html)
        self.assertNotIn('S.stT = setInterval',html)
        self.assertIn('Diagnóstico básico · sem índice global',html)
        self.assertIn('Os outros módulos são simulados ou indisponíveis',html)
        self.assertIn("v == null ? 'Desconhecido'",html)

    def test_native_dependency_packaged_not_script(self):
        csproj=(d.ROOT/d.PROJECT/'SentinelCore.Desktop.csproj').read_text()
        self.assertIn('PackageReference Include="System.Management"',csproj)
        self.assertIn('Update="ReadStatus.ps1" CopyToOutputDirectory="Never"',csproj)

    def test_bundle_rejects_stale_collector(self):
        with tempfile.TemporaryDirectory() as td:
            root=Path(td); p=(root/DESKTOP_EXE).parent; p.mkdir(parents=True)
            for n in ('SentinelCore.exe','SentinelCore.dll','SentinelCore.deps.json','SentinelCore.runtimeconfig.json','System.Management.dll'):
                (p/n).write_bytes(b'fixture')
            self.assertIsNotNone(desktop_bundle_hash(root))
            (p/'ReadStatus.ps1').write_bytes(b'legacy')
            self.assertIsNone(desktop_bundle_hash(root))

    def test_native_diagnosis_only_from_host(self):
        html=d.render_mock()
        self.assertIn("p === 'diagnostico') c.innerHTML = pgDesktopDiagnosis()",html)
        self.assertIn("['analise','inicializacao'].includes(body.tarefa)",html)
        self.assertNotIn("['diagnostico','analise','inicializacao'].includes",html)
        self.assertIn('Coleta parcial',html)
        cs=(d.ROOT/d.PROJECT/'MainWindow.xaml.cs').read_text()
        self.assertIn('ReadDiagnosis.Evaluate(snapshot)',cs)
        self.assertIn('JsonSerializer.Serialize(diagnosis)',cs)
        self.assertIn('PreparePageActions(core);', cs)
        rules=(d.ROOT/d.PROJECT/'ReadDiagnosis.cs').read_text()
        for term in ('ManagementObjectSearcher','Process.Start','File.Write','Registry','powershell.exe'):
            self.assertNotIn(term,rules)

    def test_environment_push_only_and_independent(self):
        cs=(d.ROOT/d.PROJECT/'MainWindow.xaml.cs').read_text()
        self.assertLess(cs.index('window.setDesktopSnapshot('),cs.index('ReadEnvironment.CollectAsync'))
        self.assertIn('if (failure != "timeout")',cs)
        self.assertIn('window.setDesktopEnvironment(',cs)
        self.assertIn('PreparePageActions(core);', cs)
        source=(d.ROOT/d.PROJECT/'ReadEnvironment.cs').read_text()
        for term in ('Service("RpcSs")','Service("EventLog")','Service("Winmgmt")','writable: false','GetIsNetworkAvailable','TimeSpan.FromSeconds(35)'):
            self.assertIn(term,source)
        for term in ('Process.Start','SetValue(','DeleteValue(','RunAs','Bypass','Ping(','HttpClient'):
            self.assertNotIn(term,source)
        html=d.render_mock()
        self.assertIn('Coleta de ambiente indisponível',html)
        self.assertIn('Sem teste de internet, gateway ou DNS',html)

    def test_security_push_only_and_independent(self):
        cs=(d.ROOT/d.PROJECT/'MainWindow.xaml.cs').read_text()
        self.assertLess(cs.index('window.setDesktopEnvironment('),cs.index('ReadSecurity.CollectAsync'))
        self.assertIn('!environmentTimedOut',cs)
        self.assertIn('window.setDesktopSecurity(',cs)
        self.assertIn('PreparePageActions(core);', cs)
        source=(d.ROOT/d.PROJECT/'ReadSecurity.cs').read_text()
        for term in ('WscGetSecurityProviderHealth','DllImportSearchPath.System32','SELECT ProtectionStatus','MicrosoftVolumeEncryption','TimeSpan.FromSeconds(20)'):
            self.assertIn(term,source)
        for term in ('Process.Start','SetValue(','InvokeMethod','RunAs','Bypass','HttpClient','RecoveryPassword'):
            self.assertNotIn(term,source)
        html=d.render_mock()
        self.assertIn('Coleta de segurança indisponível',html)
        self.assertIn('não avalia todos os perfis do firewall',html)

    def test_network_push_only_and_passive(self):
        cs=(d.ROOT/d.PROJECT/'MainWindow.xaml.cs').read_text()
        self.assertLess(cs.index('window.setDesktopSecurity('),cs.index('ReadNetwork.CollectAsync'))
        self.assertIn('window.setDesktopNetwork(',cs)
        self.assertIn('PreparePageActions(core);', cs)
        source=(d.ROOT/d.PROJECT/'ReadNetwork.cs').read_text()
        for term in ('GetAllNetworkInterfaces','GetIPProperties','UnicastAddresses','GatewayAddresses','DnsAddresses','TimeSpan.FromSeconds(10)'):
            self.assertIn(term,source)
        for term in ('Process.Start','Ping(','HttpClient','Dns.GetHost','Socket(','RunAs','Bypass'):
            self.assertNotIn(term,source)
        html=d.render_mock()
        self.assertIn('Coleta de rede indisponível',html)
        self.assertIn('Sem ping, resolução DNS, teste de internet',html)

    def test_ipc_contract_only_linked_to_tests(self):
        core = d.ROOT / "desktop/SentinelCore.Core"
        contract = (core / "IpcContract.cs").read_text()
        project = (core / "SentinelCore.Core.csproj").read_text()
        test_project = (d.ROOT / "desktop/SentinelCore.ReadTests/SentinelCore.ReadTests.csproj").read_text()
        desktop = (d.ROOT / d.PROJECT / "SentinelCore.Desktop.csproj").read_text()
        self.assertIn("SentinelCore.Core.csproj", test_project)
        self.assert_only_reviewed_pure_links(desktop)
        self.assertIn("MaxPayloadBytes = 4096", contract)
        self.assertNotIn("PackageReference", project)
        for term in ("NamedPipeServerStream", "NamedPipeClientStream", "Process.Start",
                     "File.Write", "Registry", "HttpClient", "Socket(", "DllImport"):
            self.assertNotIn(term, contract)

    def test_lab_identity_and_framing_not_wired_to_runtime(self):
        core = d.ROOT / "desktop/SentinelCore.Core"
        policy = (core / "IpcLabIdentity.cs").read_text()
        framing = (core / "IpcFrameStream.cs").read_text()
        desktop = (d.ROOT / d.PROJECT / "SentinelCore.Desktop.csproj").read_text()
        self.assert_only_reviewed_pure_links(desktop)
        self.assertIn("AllowsSimulatedExchange", policy)
        self.assertIn("ChannelAclVerified == true", policy)
        self.assertIn("ReadExactlyAsync", framing)
        self.assertLess(framing.index("length > IpcContract.MaxPayloadBytes"), framing.index("new byte[IpcContract.HeaderBytes + (int)length]"))
        self.assertIn("CancelAfter(Deadline)", framing)
        for term in ("NamedPipeServerStream", "NamedPipeClientStream", "DllImport", "Process.Start", "Registry", "Socket("):
            self.assertNotIn(term, policy + framing)

    def test_windows_pipe_lab_is_test_only(self):
        source = (d.ROOT / "desktop/SentinelCore.ReadTests/WindowsPipeLabTests.cs").read_text()
        program = (d.ROOT / "desktop/SentinelCore.ReadTests/Program.cs").read_text()
        desktop = (d.ROOT / d.PROJECT / "SentinelCore.Desktop.csproj").read_text()
        self.assertIn("WindowsPipeLabTests.RunAsync", program)
        self.assert_only_reviewed_pure_links(desktop)
        self.assertNotIn("WindowsPipeLabTests", desktop)
        for term in ("FirstInstance", "RejectRemote", "ClientRights = 0x00120183", "GetTokenInformation", "GetNamedPipeClientProcessId", "GetNamedPipeServerProcessId", "IdentificationSqos"):
            self.assertIn(term, source)
        for term in ("Process.Start", "Registry", "HttpClient", '"runas"', "ImpersonateNamedPipeClient"):
            self.assertNotIn(term, source)

    def test_peer_identity_lab_is_not_production(self):
        source = (d.ROOT / "desktop/SentinelCore.ReadTests/WindowsPipePeerTests.cs").read_text()
        program = (d.ROOT / "desktop/SentinelCore.ReadTests/Program.cs").read_text()
        desktop = (d.ROOT / d.PROJECT / "SentinelCore.Desktop.csproj").read_text()
        self.assertIn("--ipc-lab-child", program)
        self.assertIn("RunPeerTestsAsync", program)
        self.assertNotIn("WindowsPipePeerTests", desktop)
        self.assert_only_reviewed_pure_links(desktop)
        for term in ("OpenProcessToken", "OpenThreadToken", "GetNamedPipeClientSessionId", "GetNamedPipeServerSessionId", "RequireNoThreadToken", "RedirectStandardInput = true", "UseShellExecute = false", "ChildDeniedServer"):
            self.assertIn(term, source)
        self.assertLess(source.index("if (!ServerMatches(client"), source.index("IpcFrameStream.WriteRequestAsync"))
        self.assertLess(source.index("var peer = ReadPipeClientToken(server)"), source.index("IpcFrameStream.ReadRequestAsync"))
        for term in ("Process.GetProcesses", "Registry", "HttpClient", '"runas"', "ServiceController"):
            self.assertNotIn(term, source)

    def test_isolation_probe_is_access_only_and_test_only(self):
        source = (d.ROOT / "desktop/SentinelCore.ReadTests/WindowsPipeIsolationTests.cs").read_text()
        program = (d.ROOT / "desktop/SentinelCore.ReadTests/Program.cs").read_text()
        desktop = (d.ROOT / d.PROJECT / "SentinelCore.Desktop.csproj").read_text()
        self.assertIn("--ipc-isolation-server", program)
        self.assertIn("--ipc-isolation-probe", program)
        self.assertIn("RunIsolationTestsAsync", program)
        self.assert_only_reviewed_pure_links(desktop)
        self.assertNotIn("WindowsPipeIsolationTests", desktop)
        self.assertIn("CreateServer(name, own.LogonSid)", source)
        self.assertIn("LAB_ACCESS_DENIED 5", source)
        self.assertIn("LAB_TIMEOUT_INCONCLUSIVE", source)
        self.assertIn("ReceiveLab(server, connection, expected", source)
        for term in ("IpcFrameStream", "Registry", "HttpClient", "ServiceController", '"runas"', "Process.GetProcesses"):
            self.assertNotIn(term, source)

    def test_authorization_is_simulation_only(self):
        source = (d.ROOT / "desktop/SentinelCore.Core/OperationAuthorizationLab.cs").read_text()
        program = (d.ROOT / "desktop/SentinelCore.ReadTests/Program.cs").read_text()
        desktop = (d.ROOT / d.PROJECT / "SentinelCore.Desktop.csproj").read_text()
        self.assertIn("OperationAuthorizationLabTests.Run()", program)
        self.assert_only_reviewed_pure_links(desktop)
        for term in ("Process.Start", "ServiceController", "DllImport", "Registry", "HttpClient", "NamedPipe", "System.Management", "Action<", "Func<"):
            self.assertNotIn(term, source)
        self.assertIn("return LabDecision.Simulated", source)

    def test_monitoring_lab_is_not_linked_to_desktop(self):
        source = (d.ROOT / "desktop/SentinelCore.Core/MonitoringLoopLab.cs").read_text(encoding="utf-8")
        program = (d.ROOT / "desktop/SentinelCore.ReadTests/Program.cs").read_text(encoding="utf-8")
        desktop = (d.ROOT / d.PROJECT / "SentinelCore.Desktop.csproj").read_text(encoding="utf-8")
        self.assertIn("await SentinelCore.ReadTests.MonitoringLoopLabTests.RunAsync()", program)
        self.assert_only_reviewed_pure_links(desktop)
        self.assertNotIn("MonitoringLoopLab", desktop)
        for term in ("Process.Start", "ServiceController", "DllImport", "Registry", "HttpClient", "NamedPipe", "File.", "Directory.", "System.Management"):
            self.assertNotIn(term, source)

    def test_machine_metric_rules_are_pure_and_shared(self):
        source = (d.ROOT / "desktop/SentinelCore.Core/MachineMetricRules.cs").read_text(encoding="utf-8")
        adapter = (d.ROOT / d.PROJECT / "ReadDiagnosis.cs").read_text(encoding="utf-8")
        program = (d.ROOT / "desktop/SentinelCore.ReadTests/Program.cs").read_text(encoding="utf-8")
        self.assertIn("MachineMetricRules.Evaluate(sample.CpuPct, sample.RamPct, sample.DiscoPctLivre)", adapter)
        self.assertIn("MachineMetricRulesTests.Run()", program)
        for term in ("System.Management", "Process.Start", "Registry", "HttpClient", "File.", "Directory.", "MonitoringLoopLab", "StatusSnapshot"):
            self.assertNotIn(term, source)

    def test_monitoring_contracts_stay_isolated(self):
        desktop = (d.ROOT / d.PROJECT / "SentinelCore.Desktop.csproj").read_text(encoding="utf-8")
        program = (d.ROOT / "desktop/SentinelCore.ReadTests/Program.cs").read_text(encoding="utf-8")
        self.assert_only_reviewed_pure_links(desktop)
        for name in ("MachineCollectorLab", "MonitoringHistoryLab", "MonitoringPolicy"):
            source = (d.ROOT / f"desktop/SentinelCore.Core/{name}.cs").read_text(encoding="utf-8")
            self.assertNotIn(name, desktop)
            for term in ("Process.Start", "ServiceController", "DllImport", "Registry", "HttpClient", "NamedPipe", "File.", "Directory.", "System.Management"):
                self.assertNotIn(term, source)
        for method in ("CollectAsync", "History", "Policy"):
            self.assertIn(f"MonitoringContractsTests.{method}()", program)

    def test_monitoring_integration_stays_isolated(self):
        desktop = (d.ROOT / d.PROJECT / "SentinelCore.Desktop.csproj").read_text(encoding="utf-8")
        program = (d.ROOT / "desktop/SentinelCore.ReadTests/Program.cs").read_text(encoding="utf-8")
        self.assert_only_reviewed_pure_links(desktop)
        for name in ("MonitoringSessionLab", "MonitoringDataLab"):
            source = (d.ROOT / f"desktop/SentinelCore.Core/{name}.cs").read_text(encoding="utf-8")
            self.assertNotIn(name, desktop)
            for term in ("Process.Start", "ServiceController", "DllImport", "Registry", "HttpClient", "NamedPipe", "File.", "Directory.", "System.Management"):
                self.assertNotIn(term, source)
        for method in ("SessionAsync", "Archive", "Settings"):
            self.assertIn(f"MonitoringIntegrationTests.{method}()", program)

    def test_monitoring_recovery_stays_isolated(self):
        desktop = (d.ROOT / d.PROJECT / "SentinelCore.Desktop.csproj").read_text(encoding="utf-8")
        program = (d.ROOT / "desktop/SentinelCore.ReadTests/Program.cs").read_text(encoding="utf-8")
        self.assert_only_reviewed_pure_links(desktop)
        for name in ("MonitoringHistoryLab", "MonitoringDataLab", "MonitoringSessionLab", "MonitoringLoopLab", "MonitoringPolicyLimits"):
            source = (d.ROOT / f"desktop/SentinelCore.Core/{name}.cs").read_text(encoding="utf-8")
            self.assertNotIn(name, desktop)
            for term in ("Process.Start", "ServiceController", "DllImport", "Registry", "HttpClient", "NamedPipe", "File.", "Directory.", "System.Management"):
                self.assertNotIn(term, source)
        for method in ("Checkpoint", "ResumeAsync", "Limits"):
            self.assertIn(f"MonitoringRecoveryTests.{method}()", program)

    def test_audit_is_simulation_only(self):
        source = (d.ROOT / "desktop/SentinelCore.Core/OperationAuditLab.cs").read_text()
        program = (d.ROOT / "desktop/SentinelCore.ReadTests/Program.cs").read_text()
        desktop = (d.ROOT / d.PROJECT / "SentinelCore.Desktop.csproj").read_text()
        self.assertIn("OperationAuditLabTests.Run()", program)
        self.assert_only_reviewed_pure_links(desktop)
        for term in ("Process.Start", "ServiceController", "DllImport", "Registry", "HttpClient", "NamedPipe", "File.", "Directory.", "Action<", "Func<"):
            self.assertNotIn(term, source)
        self.assertIn("Array.AsReadOnly(events.ToArray())", source)
        self.assertLess(source.index("if (!CanRecord()) return LabDecision.Denied"), source.index("policy.Grant("))
