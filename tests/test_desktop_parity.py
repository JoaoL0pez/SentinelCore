"""Cross-layer source contracts; not a substitute for Windows runtime tests."""
import re
import unittest
from pathlib import Path
from xml.etree import ElementTree as ET

ROOT = Path(__file__).resolve().parents[1]
DESKTOP = ROOT / 'desktop/SentinelCore.Desktop'


def read(name):
    return (DESKTOP / name).read_text(encoding='utf-8')


class DesktopParityTests(unittest.TestCase):
    def test_rule_catalogue_same_in_native_panel_and_report(self):
        js = read('dashboard.js').split('const catalogue = Object.freeze([')[1].split(']);')[0]
        report = read('ReadReport.cs').split('[] Catalog = [')[1].split('];')[0]
        panel_ids = re.findall(r"\['([A-Z]+-\d{3})',", js)
        report_ids = re.findall(r'\("([A-Z]+-\d{3})",', report)
        native_ids = []
        for name in ('ReadDiagnosis', 'ReadEnvironment', 'ReadSecurity', 'ReadNetwork'):
            native_ids.extend(re.findall(r'"([A-Z]+-\d{3})"', read(name + '.cs')))
        core = (DESKTOP.parent / "SentinelCore.Core/MachineMetricRules.cs").read_text(encoding="utf-8")
        native_ids.extend(re.findall(r'"([A-Z]+-\d{3})"', core))
        self.assertEqual(len(panel_ids), 14)
        self.assertEqual(len(set(panel_ids)), 14)
        self.assertEqual(panel_ids, report_ids)
        self.assertCountEqual(panel_ids, native_ids)

    def test_closed_snapshot_projection_contract(self):
        expected = ['Snapshot', 'Environment', 'Security', 'Network', 'Hardware',
                    'Software', 'Events', 'Startup', 'NetworkDetails', 'Defender']
        host = read('MainWindow.xaml.cs')
        js = read('dashboard.js')
        self.assertEqual(re.findall(r'ExecuteScriptAsync\("window\.setDesktop(\w+)\(', host), ['Cycle'] + expected + ['Cycle'])
        self.assertEqual(re.findall(r'window\.setDesktop(\w+)=function', js), expected + ['Cycle', 'Archive'])
        self.assertEqual(host.count('ExecuteScriptAsync('), len(expected) + 3)  # bootstrap readiness and two cycle boundaries
        self.assertLess(host.index('window.setDesktopNetworkDetails('), host.index('ReadReport.Create('))
        for term in ('WebMessageReceived', 'AddHostObjectToScript', 'Process.Start', 'HttpClient'):
            self.assertNotIn(term, host)
        for term in ('PreparePageActions(core);', 'AreHostObjectsAllowed = false',
                     'args.Cancel = true', '403, "Blocked"', 'closing.Cancel()'):
            self.assertIn(term, host)

    def test_defender_is_supplemental_read_only(self):
        source = read('ReadDefender.cs')
        host = read('MainWindow.xaml.cs')
        js = read('dashboard.js')
        self.assertIn('SELECT * FROM MSFT_MpComputerStatus', source)
        self.assertIn('TimeSpan.FromSeconds(12)', source)
        self.assertLess(host.index('ReadReport.Create('), host.index('ReadDefender.CollectAsync('))
        self.assertIn('hardwareFailure != "timeout"', host)
        self.assertNotIn('Defender', read('ReadReport.cs'))
        renderer = js.split('window.setDesktopDefender=function')[1].split('// DESK-08A/B:')[0]
        self.assertIn('replaceChildren', renderer)
        self.assertNotIn('renderRules', renderer)
        for forbidden in ('InvokeMethod', 'Process.Start', 'Update-MpSignature', 'Set-MpPreference', 'ComputerID'):
            self.assertNotIn(forbidden, source)

    def test_native_gesture_allowlist_and_failure_closes_controls(self):
        names = {'NetworkToolsButton': 'OnNetworkToolsClick',
                 'ExportReportButton': 'OnExportReportClick',
                 'OperationLabButton': 'OnOperationLabClick',
                 'RefreshButton': 'OnRefreshClick', 'MonitorButton': 'OnMonitorClick', 'HistoryButton': 'OnHistoryClick'}
        xml = ET.fromstring(read('MainWindow.xaml'))
        buttons = xml.findall('.//{http://schemas.microsoft.com/winfx/2006/xaml/presentation}Button')
        self.assertEqual(len(buttons), len(names))
        xname = '{http://schemas.microsoft.com/winfx/2006/xaml}Name'
        self.assertEqual({b.get(xname): b.get('Click') for b in buttons}, names)
        host = read('MainWindow.xaml.cs')
        error = host.split('private void ShowError(')[1].split('protected override')[0]
        for b in buttons:
            self.assertEqual(b.get('IsEnabled'), 'False')
            name = b.get(xname)
            handler = re.split(r'private (?:async )?void ' + names[name] + r'\(', host)[1]
            self.assertIn('if (closed || !' + name + '.IsEnabled', handler.split('\n    }')[0])
            self.assertIn(name + '.IsEnabled = false;', error)
        self.assertIn('report = null;', error)

    def test_desktop_privilege_and_dependency_boundary(self):
        manifest = ET.fromstring(read('app.manifest'))
        levels = manifest.findall('.//{urn:schemas-microsoft-com:asm.v3}requestedExecutionLevel')
        self.assertEqual(len(levels), 1)
        self.assertEqual(levels[0].attrib, {'level': 'asInvoker', 'uiAccess': 'false'})
        project = ET.fromstring(read('SentinelCore.Desktop.csproj'))
        self.assertEqual(project.findall('.//ProjectReference'), [])
        self.assertCountEqual([x.get('Include') for x in project.findall('.//Compile')],
                              ['../SentinelCore.Core/OperationAuthorizationLab.cs',
                               '../SentinelCore.Core/OperationAuditLab.cs',
                               '../SentinelCore.Core/MachineMetricRules.cs'])
        self.assertEqual([x.get('Include') for x in project.findall('.//EmbeddedResource')],
                         ['obj/desktop-mock.html'])
        for node in project.findall('.//None'):
            if node.get('Update') == 'ReadStatus.ps1':
                self.assertEqual(node.get('CopyToOutputDirectory'), 'Never')
                self.assertEqual(node.get('CopyToPublishDirectory'), 'Never')
                break
        else:
            self.fail('Historical PowerShell collector exclusion missing')

    def test_all_legacy_tasks_have_explicit_limited_disposition(self):
        legacy = (ROOT / 'src/06_tarefas.ps1').read_text(encoding='utf-8-sig')
        dispatcher = legacy.split('function Executar-Tarefa(')[1].split('default')[0]
        tasks = re.findall(r"(?m)^\s*'([a-z-]+)'\s*\{", dispatcher)
        matrix = (ROOT / 'docs/PARIDADE_DESKTOP.md').read_text(encoding='utf-8')
        table = matrix.split('### Despachante legado e cobertura atual')[1].split('### Capacidades')[0]
        rows = re.findall(r'(?m)^\| `([a-z-]+)` \| (Parcial|Simulação|Bloqueado) \| (.+) \|$', table)
        self.assertEqual(len(tasks), 14)
        self.assertCountEqual(tasks, [row[0] for row in rows])
        self.assertEqual({key: state for key, state, _ in rows}, {
            'diagnostico': 'Parcial', 'analise': 'Parcial', 'corrigir': 'Simulação',
            'limpeza': 'Bloqueado', 'otimizar': 'Bloqueado', 'inicializacao': 'Parcial',
            'inicializacao-alterar': 'Bloqueado', 'rede': 'Parcial', 'reparo': 'Bloqueado',
            'atualizacoes-buscar': 'Bloqueado', 'atualizacoes-instalar': 'Bloqueado',
            'inventario': 'Parcial', 'completa': 'Bloqueado', 'desfazer': 'Bloqueado'})
        self.assertTrue(all(detail.strip() for _, _, detail in rows))
