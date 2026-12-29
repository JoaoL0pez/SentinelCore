import re
import sys
import unittest
from html.parser import HTMLParser
from pathlib import Path

sys.path.insert(0, str(Path(__file__).resolve().parents[1] / 'tools'))
import build_desktop as d


class LayoutParser(HTMLParser):
    def __init__(self):
        super().__init__()
        self.ids = []
        self.buttons = []
        self.remote = []

    def handle_starttag(self, tag, attrs):
        attrs = dict(attrs)
        if 'id' in attrs:
            self.ids.append(attrs['id'])
        if tag == 'button':
            self.buttons.append(attrs)
        for name in ('src', 'href', 'action'):
            if name in attrs and attrs[name] and not attrs[name].startswith('#'):
                self.remote.append(attrs[name])


class DesktopLayoutTests(unittest.TestCase):
    def setUp(self):
        self.html = d.render_desktop()
        self.js = (d.ROOT / d.PROJECT / 'dashboard.js').read_text(encoding='utf-8')
        self.parser = LayoutParser()
        self.parser.feed(self.html)

    def test_sidebar_artwork_is_viewport_bound_on_desktop(self):
        block = self.html.split('/* DESK-06D1:', 1)[1].split('/* DESK-06A3:', 1)[0]
        self.assertIn('@media(min-width:761px)', block)
        self.assertIn('.sidebar {position:sticky;top:0;align-self:start;height:100vh;}', block)
        self.assertRegex(self.html, r'\.sidebar \.facets \{ top:auto; bottom:0;')
        self.assertIn('.sidebar .facets { height:51%;', self.html)

    def test_sidebar_short_viewport_navigation_and_narrow_fallback(self):
        block = self.html.split('/* DESK-06D1:', 1)[1].split('/* DESK-06A3:', 1)[0]
        self.assertIn('.sidebar .brand,.sidebar .side-foot {flex:none;}', block)
        self.assertIn('.sidebar nav {min-height:0;overflow-y:auto;', block)
        self.assertIn('@media(min-width:761px) and (max-height:640px)', block)
        self.assertIn('.sidebar {padding:16px 10px 12px;}', block)
        self.assertIn('.sidebar .brand {margin-bottom:14px;}', block)
        self.assertIn('.sidebar nav button {padding:8px 10px;font-size:13px;}', block)
        self.assertIn('.sidebar .side-foot {padding-top:8px;font-size:11px;}', block)
        self.assertIn('.side-foot,.sidebar .facets {display:none}', self.html)
        self.assertNotIn('position:fixed', block)

    def test_matte_identity_replaces_generic_ai_patterns(self):
        block = self.html.split('/* DESK-54 matte identity:', 1)[1].split('/* DESK-58 LED identity', 1)[0]
        self.assertIn('.facets,.shell>.ambient,.page-banner::after { display:none !important; }', block)
        self.assertIn('background:var(--surface)', block)
        self.assertIn('border-radius:14px 14px 14px 4px', block)
        self.assertIn('--bg:#F3F1EC', block)
        self.assertNotIn('linear-gradient', block)
        self.assertNotIn('radial-gradient', block)
        led = self.html.split('/* DESK-58 LED identity', 1)[1].split('</style>', 1)[0]
        self.assertIn('.facets,.shell>.ambient { display:block !important; }', led)
        self.assertIn('box-shadow:0 0 18px', led)
        self.assertNotIn('backdrop-filter', block)
        self.assertIn('Você confirma cada ação', self.html)

    def test_actual_build_uses_new_document(self):
        source = Path(d.__file__).read_text(encoding='utf-8')
        self.assertIn('target.write_text(render_desktop(),', source)
        self.assertEqual(self.html, d.render_desktop())
        self.assertIn('window.desktopReady=true', self.html)
        self.assertNotIn('/* DESKTOP_SCRIPT */', self.html)

    def test_unique_ids_six_pages_and_disabled_tools(self):
        self.assertEqual(len(self.parser.ids), len(set(self.parser.ids)))
        pages = [b['data-page'] for b in self.parser.buttons if 'data-page' in b]
        self.assertEqual(pages, ['dashboard','diagnostico','seguranca','solucoes','historico','configuracoes'])
        self.assertTrue(all(p in self.parser.ids for p in pages))
        visual = [b for b in self.parser.buttons if 'data-visual-preference' in b]
        self.assertEqual([b['data-visual-preference'] for b in visual], ['save','reset'])
        self.assertTrue(all('disabled' in b for b in visual))
        actions = [b for b in self.parser.buttons if 'data-page' not in b and 'data-filter' not in b and 'data-rule-filter' not in b and 'data-visual-preference' not in b]
        shortcuts = [b for b in actions if 'data-local-page' in b]
        self.assertEqual([b['data-local-page'] for b in shortcuts], ['seguranca','diagnostico'])
        # DESK-60: o unico botao estatico sem acao nativa e o
        # "Ver detalhes" clicavel do cartao principal.
        details = [b for b in actions if b.get('class') == 'detail-toggle']
        self.assertEqual(len(details), 1)
        self.assertEqual(details[0].get('aria-expanded'), 'false')
        self.assertEqual(details[0].get('aria-controls'), 'hero-detail')
        self.assertEqual(len([b for b in actions if 'data-native-action' not in b and 'data-local-page' not in b and b.get('class') != 'detail-toggle']), 0)
        self.assertEqual(len([b for b in actions if 'data-native-action' in b]), 33)
        self.assertTrue(all('disabled' in b for b in actions if 'data-local-page' not in b and b.get('class') != 'detail-toggle'))
        self.assertTrue(all('disabled' not in b for b in shortcuts))

    def test_contract_matches_all_native_rule_ids(self):
        catalogue = set(re.findall(r"\['([A-Z]+-\d{3})',", self.js.split('const stateLabels')[0]))
        native = set()
        for name in ('ReadDiagnosis','ReadEnvironment','ReadSecurity','ReadNetwork'):
            source = (d.ROOT / d.PROJECT / (name+'.cs')).read_text(encoding='utf-8')
            native.update(re.findall(r'"([A-Z]+-\d{3})"',source))
        core = (d.ROOT / "desktop/SentinelCore.Core/MachineMetricRules.cs").read_text(encoding="utf-8")
        native.update(re.findall(r'"([A-Z]+-\d{3})"', core))
        self.assertEqual(catalogue,native)
        self.assertEqual(len(native),14)

    def test_no_fixture_data_or_historical_claim(self):
        for term in ('ESTAÇÃO-DEMO','14%','46%','38%','Exemplo ·','Gráfico ilustrativo','FIX.results','setInterval('):
            self.assertNotIn(term,self.html)
        self.assertIn('Sem série histórica disponível',self.html)
        self.assertIn('Nenhuma coleta concluída nesta sessão',self.html)
        self.assertIn('Verificar agora',self.html)

    def test_snapshot_renderer_no_html_injection(self):
        for method in ('Snapshot','Environment','Security','Network'):
            self.assertIn('window.setDesktop'+method+'=function',self.js)
        for term in ('innerHTML','outerHTML','insertAdjacentHTML','eval(','chrome.webview','fetch(','localStorage','XMLHttpRequest','WebSocket'):
            self.assertNotIn(term,self.js)
        self.assertIn('textContent',self.js)
        self.assertEqual(self.parser.remote,[])
        self.assertIn("connect-src 'none'",self.html)
        self.assertIn("frame-src 'none'",self.html)

    def test_effects_and_unknown_values(self):
        self.assertIn('data-effects="full" data-theme="dark"',self.html)
        self.assertIn('prefers-reduced-motion',self.html)
        self.assertIn('visibilitychange',self.js)
        self.assertIn('value===null?\'Desconhecido\':value+\'%\'',self.js)
        self.assertIn("state=data===undefined ? 'pending'",self.js)
        self.assertIn('matches.length===1',self.js)

    def test_metric_severity_and_disk_consumption_contract(self):
        for id in ('state-cpu','state-ram','state-disk','label-disk','free-disk'):
            self.assertIn(id,self.parser.ids)
        for term in ('diagnosis.ColetaUtc===s?.ColetaUtc','finding?.Valor===raw','invert?100-raw:raw',
                     'track.dataset.state=stateLabels[state][1]', 'gib(total-free)', 'gib(free)', 'DiscoUnidade'):
            self.assertIn(term,self.js)
        for state in ('attention','critical','unknown'):
            self.assertIn(f'.track[data-state="{state}"] span',self.html)
            self.assertIn(f'html[data-theme="light"] .track[data-state="{state}"] span',self.html)
        self.assertNotIn('raw>=85',self.js)

    def test_hardware_is_host_push_only_and_separate(self):
        self.assertIn('hardware-list', self.parser.ids)
        self.assertIn('hardware-status', self.parser.ids)
        self.assertIn('window.setDesktopHardware=function', self.js)
        self.assertIn('Number.isSafeInteger', self.js)
        self.assertIn('Nenhum reportado', self.js)
        host = (d.ROOT / d.PROJECT / 'MainWindow.xaml.cs').read_text(encoding='utf-8')
        self.assertLess(host.index('window.setDesktopNetwork('), host.index('ReadHardware.CollectAsync'))
        self.assertIn('!environmentTimedOut && !securityTimedOut', host)
        self.assertIn('JsonSerializer.Serialize(hardware)', host)
        self.assertIn('PreparePageActions(core);', host)

    def test_hardware_fixed_local_queries_and_limits(self):
        source = (d.ROOT / d.PROJECT / 'ReadHardware.cs').read_text(encoding='utf-8')
        for term in ('root\\cimv2', 'Win32_PhysicalMemory', 'WHERE DriveType=3', 'result.Count == limit',
                     'TimeSpan.FromSeconds(45)', 'WaitAsync(token)', 'ThrowIfCancellationRequested'):
            self.assertIn(term, source)
        for term in ('Win32_Product', 'Process.Start', 'InvokeMethod', 'File.Write', 'SetValue(', 'HttpClient', 'RunAs'):
            self.assertNotIn(term, source)
        test_project = d.ROOT / 'desktop/SentinelCore.ReadTests/SentinelCore.ReadTests.csproj'
        self.assertIn('ReadHardware.cs', test_project.read_text(encoding='utf-8'))
        self.assertIn('HardwareTests.Run()', test_project.with_name('Program.cs').read_text(encoding='utf-8'))

    def test_software_local_read_only_contract(self):
        source = (d.ROOT / d.PROJECT / 'ReadSoftware.cs').read_text(encoding='utf-8')
        for term in ('RegistryHive.LocalMachine', 'RegistryHive.CurrentUser', 'RegistryView.Registry64',
                     'RegistryView.Registry32', 'writable: false', 'DoNotExpandEnvironmentNames',
                     'TimeSpan.FromSeconds(20)', 'Take(Limit)', 'ThrowIfCancellationRequested'):
            self.assertIn(term, source)
        for term in ('Win32_Product', 'UninstallString', 'SetValue(', 'DeleteSubKey', 'RegistryHive.Users',
                     'OpenRemoteBaseKey', 'Process.Start', 'File.Write', 'HttpClient'):
            self.assertNotIn(term, source)
        host = (d.ROOT / d.PROJECT / 'MainWindow.xaml.cs').read_text(encoding='utf-8')
        self.assertIn('ReadSoftware.CollectAsync(closing.Token)', host)
        self.assertIn('JsonSerializer.Serialize(software)', host)
        self.assertIn('PreparePageActions(core);', host)
        project = d.ROOT / 'desktop/SentinelCore.ReadTests/SentinelCore.ReadTests.csproj'
        self.assertIn('ReadSoftware.cs', project.read_text(encoding='utf-8'))
        self.assertIn('SoftwareTests.Run()', project.with_name('Program.cs').read_text(encoding='utf-8'))

    def test_software_filters_and_bounded_rendering(self):
        for id in ('software-status', 'software-search', 'software-scope', 'software-page', 'software-count', 'software-list'):
            self.assertIn(id, self.parser.ids)
        for term in ('window.setDesktopSoftware=function', 'entries.length<=1536', 'filtered.slice(softwarePage*50',
                     "addEventListener('input'", "x.Estado==='consultada'", 'replaceChildren', 'softwareScopes'):
            self.assertIn(term, self.js)
        self.assertIn('não inclui todos os aplicativos Store', self.html)
        self.assertIn('Registros distintos podem corresponder ao mesmo programa', self.html)

    def test_events_bounded_read_only_host_contract(self):
        source = (d.ROOT / d.PROJECT / 'ReadEvents.cs').read_text(encoding='utf-8')
        for term in ('["System", "Application"]', 'Level=1 or Level=2 or Level=3', 'AddDays(-7)',
                     'PathType.LogName', 'ReverseDirection = true', 'TolerateQueryErrors = false',
                     'Limit = 100', 'TimeSpan.FromSeconds(20)', 'WaitAsync(token)', 'ThrowIfCancellationRequested'):
            self.assertIn(term, source)
        for term in ('FormatDescription(', 'ToXml(', '.Properties', 'ClearLog(', 'EventLogSession(', 'Process.Start', 'File.Write', 'HttpClient'):
            self.assertNotIn(term, source)
        host = (d.ROOT / d.PROJECT / 'MainWindow.xaml.cs').read_text(encoding='utf-8')
        self.assertIn('ReadEvents.CollectAsync(closing.Token)', host)
        self.assertIn('JsonSerializer.Serialize(events)', host)
        self.assertIn('PreparePageActions(core);', host)
        project = d.ROOT / 'desktop/SentinelCore.ReadTests/SentinelCore.ReadTests.csproj'
        self.assertIn('ReadEvents.cs', project.read_text(encoding='utf-8'))
        self.assertIn('EventTests.Run()', project.with_name('Program.cs').read_text(encoding='utf-8'))

    def test_event_filters_and_bounded_rendering(self):
        for id in ('events-status', 'events-channel', 'events-level', 'events-period', 'events-page', 'events-count', 'events-list'):
            self.assertIn(id, self.parser.ids)
        for term in ('window.setDesktopEvents=function', 'entries.length<=200', 'filtered.slice(eventsPage*25',
                     'Date.parse(x.HorarioUtc)>=cutoff', 'replaceChildren', 'eventChannels', 'eventLevels'):
            self.assertIn(term, self.js)
        self.assertIn('Sem mensagens brutas ou dados internos do evento', self.html)
        self.assertIn('Não comprova ausência de falhas', self.html)

    def test_startup_local_read_only_contract(self):
        source = (d.ROOT / d.PROJECT / 'ReadStartup.cs').read_text(encoding='utf-8')
        for term in ('RegistryHive.LocalMachine', 'RegistryHive.CurrentUser', 'RegistryView.Registry32', 'RegistryView.Registry64', 'StartupApproved', 'GetValueNames()', 'writable: false', 'TimeSpan.FromSeconds(20)', 'Take(Limit)', 'ThrowIfCancellationRequested'):
            self.assertIn(term, source)
        for term in ('run.GetValue(', 'SetValue(', 'DeleteValue(', 'RegistryHive.Users', 'OpenRemoteBaseKey', 'Process.Start', 'File.Write', 'HttpClient'):
            self.assertNotIn(term, source)
        host = (d.ROOT / d.PROJECT / 'MainWindow.xaml.cs').read_text(encoding='utf-8')
        self.assertIn('ReadStartup.CollectAsync(closing.Token)', host)
        self.assertIn('JsonSerializer.Serialize(startup)', host)
        self.assertIn('PreparePageActions(core);', host)
        project = d.ROOT / 'desktop/SentinelCore.ReadTests/SentinelCore.ReadTests.csproj'
        self.assertIn('ReadStartup.cs', project.read_text(encoding='utf-8'))
        self.assertIn('StartupTests.Run()', project.with_name('Program.cs').read_text(encoding='utf-8'))

    def test_startup_filters_and_bounded_rendering(self):
        for id in ('startup-status', 'startup-search', 'startup-scope', 'startup-state', 'startup-page', 'startup-count', 'startup-list'):
            self.assertIn(id, self.parser.ids)
        for term in ('window.setDesktopStartup=function', 'entries.length<=1536', 'filtered.slice(startupPage*25', 'startupStates', 'replaceChildren'):
            self.assertIn(term, self.js)
        self.assertIn('Estado registrado quando reconhecível', self.html)
        self.assertIn('Sem comandos ou argumentos', self.html)

    def test_network_details_passive_and_bounded(self):
        source = (d.ROOT / d.PROJECT / 'ReadNetworkDetails.cs').read_text(encoding='utf-8')
        for term in ('GetAllNetworkInterfaces', 'GetIPProperties', 'GetPhysicalAddress', 'IsDhcpEnabled', 'UnicastAddresses', 'GatewayAddresses', 'DnsAddresses', 'AdapterLimit = 64', 'AddressLimit = 32', 'TimeSpan.FromSeconds(10)'):
            self.assertIn(term, source)
        for term in ('Ping(', 'Dns.GetHost', 'Process.Start', 'SetValue(', 'HttpClient', 'Socket('):
            self.assertNotIn(term, source)
        for id in ('network-details-status', 'network-details-list'):
            self.assertIn(id, self.parser.ids)
        for term in ('window.setDesktopNetworkDetails=function', 'rows.length<=64', 'x.length<=32', 'replaceChildren'):
            self.assertIn(term, self.js)
        host = (d.ROOT / d.PROJECT / 'MainWindow.xaml.cs').read_text(encoding='utf-8')
        self.assertIn('ReadNetworkDetails.CollectAsync(closing.Token)', host)
        self.assertIn('JsonSerializer.Serialize(details)', host)
        self.assertIn('PreparePageActions(core);', host)

    def test_active_network_requires_native_dialog_gesture(self):
        host = (d.ROOT / d.PROJECT / 'MainWindow.xaml.cs').read_text(encoding='utf-8')
        xaml = (d.ROOT / d.PROJECT / 'MainWindow.xaml').read_text(encoding='utf-8')
        dialog = (d.ROOT / d.PROJECT / 'NetworkProbeWindow.cs').read_text(encoding='utf-8')
        probe = (d.ROOT / d.PROJECT / 'NetworkProbe.cs').read_text(encoding='utf-8')
        self.assertIn('Click="OnNetworkToolsClick"', xaml)
        self.assertIn('new NetworkProbeWindow(this, closing.Token).ShowDialog()', host.split('private void OnNetworkToolsClick')[1])
        self.assertNotIn('NetworkProbe.', host)
        self.assertNotIn('WebMessageReceived', host)
        for term in ('gateway.Click +=', 'dns.Click +=', 'SelectGateway(current)', 'DnsName(target.Text)', 'lifetime.Cancel()', 'if (busy || closed)'):
            self.assertIn(term, dialog)
        for term in ('Attempts = 4', 'PingTimeoutMs = 1000', 'Dns.GetHostAddressesAsync', 'TimeSpan.FromSeconds(5)', 'ThrowIfCancellationRequested'):
            self.assertIn(term, probe)
        for term in ('Process.Start', 'HttpClient', 'Registry', 'SetValue(', 'RunAs'):
            self.assertNotIn(term, probe+dialog)
        project = d.ROOT / 'desktop/SentinelCore.ReadTests/SentinelCore.ReadTests.csproj'
        self.assertIn('NetworkProbe.cs', project.read_text(encoding='utf-8'))
        self.assertIn('NetworkDetailsTests.RunAsync()', project.with_name('Program.cs').read_text(encoding='utf-8'))

    def test_report_native_export_and_no_generic_renderer_bridge(self):
        host = (d.ROOT / d.PROJECT / 'MainWindow.xaml.cs').read_text(encoding='utf-8')
        xaml = (d.ROOT / d.PROJECT / 'MainWindow.xaml').read_text(encoding='utf-8')
        self.assertIn('Click="OnExportReportClick"', xaml)
        self.assertIn('PreparePageActions(core);', host)
        self.assertNotIn('WebMessageReceived', host)
        self.assertIn('ReadReport.Create(DateTimeOffset.UtcNow', host)
        self.assertIn('if (dialog.ShowDialog(this) != true) return;', host)
        self.assertIn('ReadReport.SaveNew(dialog.FileName', host)
        self.assertIn('ExportReportButton.IsEnabled = false', host)
        self.assertNotIn('OnExportReportClick', self.js)

    def test_report_minimized_projection_and_new_files(self):
        source = (d.ROOT / d.PROJECT / 'ReadReport.cs').read_text(encoding='utf-8')
        for term in ('ReportSnapshot', 'Guid.NewGuid()', 'WebUtility.HtmlEncode', 'Content-Security-Policy', 'FileMode.CreateNew', 'overwrite: false', 'DriveType.Fixed'):
            self.assertIn(term, source)
        for term in ('SerialBios', '.Usuario', '.Dominio', '.Mac', '.IPv4', '.Gateways', '.Provedor', '.Interpretacao', 'HttpClient', 'Process.Start', 'ExecuteScriptAsync'):
            self.assertNotIn(term, source)
        project = d.ROOT / 'desktop/SentinelCore.ReadTests/SentinelCore.ReadTests.csproj'
        self.assertIn('ReadReport.cs', project.read_text(encoding='utf-8'))
        self.assertIn('ReportTests.Run()', project.with_name('Program.cs').read_text(encoding='utf-8'))

    def test_operations_native_simulation_only(self):
        host = (d.ROOT / d.PROJECT / 'MainWindow.xaml.cs').read_text(encoding='utf-8')
        xaml = (d.ROOT / d.PROJECT / 'MainWindow.xaml').read_text(encoding='utf-8')
        dialog = (d.ROOT / d.PROJECT / 'OperationSimulationWindow.cs').read_text(encoding='utf-8')
        model = (d.ROOT / d.PROJECT / 'OperationSimulation.cs').read_text(encoding='utf-8')
        self.assertIn('Click="OnOperationLabClick"', xaml)
        self.assertIn('new OperationSimulationWindow(this).ShowDialog()', host)
        self.assertIn('OperationLabButton.IsEnabled = false', host)
        self.assertIn('PreparePageActions(core);', host)
        self.assertNotIn('WebMessageReceived', host)
        self.assertNotIn('OnOperationLabClick', self.js)
        for term in ('SIMULAÇÃO EXCLUSIVA', 'run.Click +=', 'simulation.Run(', 'simulation.Close()', 'IsEnabled = false'):
            self.assertIn(term, dialog)
        for term in ('OperationAuditLab', 'audit.Grant(', 'audit.Consume(', 'audit.Revoke(', 'audit.Disconnect()', 'Enum.IsDefined(scenario)'):
            self.assertIn(term, model)
        for term in ('Process.Start', 'ServiceController', 'Registry', 'HttpClient', 'NamedPipe', 'DllImport', 'File.', 'WindowsIdentity', 'RunAs', 'ExecuteScriptAsync'):
            self.assertNotIn(term, model+dialog)

    def test_operation_simulation_uses_only_fixed_lab_sources(self):
        project = (d.ROOT / d.PROJECT / 'SentinelCore.Desktop.csproj').read_text(encoding='utf-8')
        self.assertNotIn('ProjectReference', project)
        self.assertIn('OperationAuthorizationLab.cs', project)
        self.assertIn('OperationAuditLab.cs', project)
        self.assertNotIn('IpcContract.cs', project)
        tests = d.ROOT / 'desktop/SentinelCore.ReadTests'
        self.assertIn('OperationSimulation.cs', (tests / 'SentinelCore.ReadTests.csproj').read_text(encoding='utf-8'))
        self.assertIn('OperationSimulationTests.Run()', (tests / 'Program.cs').read_text(encoding='utf-8'))
