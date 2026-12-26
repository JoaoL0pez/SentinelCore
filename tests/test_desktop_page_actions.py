"""DESK-09A/B: restricted local UI intents, never privileged dispatch."""
import re
import sys
import unittest
from pathlib import Path
from html.parser import HTMLParser
import xml.etree.ElementTree as ET

ROOT = Path(__file__).resolve().parents[1]
D = ROOT/'desktop/SentinelCore.Desktop'
sys.path.insert(0, str(ROOT/'tools'))
import build_desktop as build


class ActionsParser(HTMLParser):
    def __init__(self):
        super().__init__()
        self.page = None
        self.actions = []

    def handle_starttag(self, tag, attrs):
        attrs = dict(attrs)
        if tag == 'section' and attrs.get('id') in {'dashboard','diagnostico','seguranca','solucoes','historico','configuracoes'}:
            self.page = attrs['id']
        if tag == 'button' and 'data-native-action' in attrs:
            self.actions.append((self.page, attrs['data-native-action'], 'disabled' in attrs))


class PageActionsTests(unittest.TestCase):
    def setUp(self):
        self.host = (D/'MainWindow.xaml.cs').read_text(encoding='utf-8')
        self.actions = (D/'PageActions.cs').read_text(encoding='utf-8')
        self.renderer = (D/'page_actions.js').read_text(encoding='utf-8')
        self.html = build.render_desktop()

    def test_actions_are_located_in_corresponding_pages_and_disabled_initially(self):
        parser = ActionsParser(); parser.feed(self.html)
        self.assertEqual(parser.actions, [
            ('dashboard','refresh',True),('dashboard','maintenance',True),('dashboard','startup',True),('dashboard','antivirus',True),('dashboard','advanced',True),('diagnostico','refresh',True),('diagnostico','maintenance',True),('diagnostico','startup',True),('diagnostico','repairs',True),('diagnostico','export',True),
            ('diagnostico','network',True),('seguranca','antivirus',True),('seguranca','refresh',True),('seguranca','integrity',True),('seguranca','antivirus',True),('solucoes','maintenance',True),('solucoes','startup',True),('solucoes','repairs',True),('solucoes','antivirus',True),('solucoes','maintenance',True),('solucoes','startup',True),('solucoes','repairs',True),('solucoes','advanced',True),('solucoes','refresh',True),('solucoes','network',True),('historico','save-history',True),('historico','open-history',True),
            ('historico','timing',True),('historico','auto-history',True),('configuracoes','monitor-off',True),
            ('configuracoes','monitor-5',True),('configuracoes','monitor-15',True),('configuracoes','updates',True)])

    def test_toolbar_replaced_by_status_and_lab_is_explicit_opt_in(self):
        root = ET.parse(D/'MainWindow.xaml').getroot()
        name = '{http://schemas.microsoft.com/winfx/2006/xaml}Name'
        toolbar = next(e for e in root.iter() if e.get(name)=='Toolbar')
        self.assertEqual(toolbar.get('DockPanel.Dock'),'Bottom')
        ns = '{http://schemas.microsoft.com/winfx/2006/xaml/presentation}'
        self.assertTrue(all(e.get('Visibility')=='Collapsed' for e in root.iter(ns+'Button')))
        self.assertIn('SequenceEqual(new[] { "--laboratorio" })',self.actions)
        self.assertIn('OperationLabButton.Visibility != Visibility.Visible',self.host)
        self.assertNotIn('OnOperationLabClick', self.actions)
        self.assertNotIn('DESK-06B1 · Leitura local',self.html)

    def test_channel_prepared_before_navigation_and_activated_only_after_readiness(self):
        self.assertLess(self.host.index('PreparePageActions(core);'), self.host.index('core.Navigate(PanelUri);'))
        self.assertLess(self.host.index('if (ready == "true")'), self.host.index('EnablePageActions(core);'))
        prepare = self.actions.split('private void PreparePageActions(')[1].split('private void EnablePageActions(')[0]
        self.assertIn('core.WebMessageReceived += OnPageAction;',prepare)
        self.assertIn('core.Settings.IsWebMessageEnabled = true;',prepare)
        self.assertNotIn('pageActionsReady = true',prepare)
        self.assertIn('!documentServed',self.actions)
        self.assertIn('AreHostObjectsAllowed = false',self.host)
        self.assertIn('403, "Blocked"',self.host)
        self.assertIn('core.FrameNavigationStarting += (_, args) => args.Cancel = true;',self.host)
        self.assertIn('core.WebMessageReceived -= OnPageAction;',self.actions)
        for mark in ('private void ShowError(', 'protected override void OnClosed('):
            self.assertIn('DisablePageActions();',self.host.split(mark)[1])

    def test_closed_native_catalogue_and_source_checks(self):
        dispatch = self.actions.split('private async void OnPageAction(')[1]
        catalogue = re.findall(r'case "\\"([a-z0-9-]+)\\"" when',dispatch)
        self.assertEqual(catalogue,['refresh','export','network','integrity','maintenance','startup','repairs','antivirus','advanced','updates','save-history','open-history','auto-history','timing','monitor-off','monitor-5','monitor-15'])
        for term in ('args.Source, PanelUri, StringComparison.Ordinal', 'core.Source, PanelUri, StringComparison.Ordinal',
                     'ReferenceEquals(sender, core)', 'args.AdditionalObjects is { Count: > 0 }', 'default: return;', 'args.WebMessageAsJson'):
            self.assertIn(term,dispatch)
        for term in ('File.', 'Process.Start','Registry','HttpClient','NamedPipe','ServiceController','ExecuteScriptAsync','OnOperationLabClick','TryGetWebMessageAsString'):
            self.assertNotIn(term,self.actions)

    def test_serialized_dispatch_and_modal_deferral(self):
        dispatch = self.actions.split('private async void OnPageAction(')[1]
        self.assertIn('pageActionPending || !pageActionsReady || closed || panelFailed || collecting || monitorModal || !IsActive',dispatch)
        self.assertLess(dispatch.index('pageActionPending = true;'),dispatch.index('Dispatcher.Yield('))
        self.assertLess(dispatch.index('Dispatcher.Yield('),dispatch.index('OnExportReportClick('))
        self.assertIn('finally { pageActionPending = false; PublishPageActions(); }',dispatch)
        self.assertIn('|| pageActionPending', (D/'PortableMonitoring.cs').read_text())
        self.assertIn('!collecting && !monitorModal && !pageActionPending',self.actions)

    def test_native_capabilities_rechecked_and_dialogs_preserved(self):
        for term in ('RefreshButton.IsEnabled && !refreshBlocked', 'ExportReportButton.IsEnabled && report is not null',
                     'NetworkToolsButton.IsEnabled', 'HistoryButton.IsEnabled && portableHistory.Count > 0',
                     'HistoryButton.IsEnabled && lastCycleTiming is not null', 'MonitorButton.IsEnabled && !refreshBlocked'):
            self.assertIn(term,self.actions)
        self.assertIn('OnNetworkToolsClick(NetworkToolsButton, new RoutedEventArgs());',self.actions)
        self.assertIn('new NetworkProbeWindow(this, closing.Token).ShowDialog()',self.host)
        self.assertIn('if (dialog.ShowDialog(this) != true) return;',self.host)
        archive=(D/'PortableHistoryWindow.cs').read_text()
        self.assertIn('if (dialog.ShowDialog(this) != true) return;',archive)
        self.assertIn('ShowLastCycleTiming();',self.actions)

    def test_renderer_isolated_fixed_click_and_state_only(self):
        self.assertEqual(self.renderer.count('bridge.postMessage('),1)
        for term in ('event.isTrusted', 'control.disabled', "control.closest('[hidden]')", 'Object.hasOwn(catalogue,intent)',
                     'state.schema === 1', 'typeof state[key] === \'boolean\'', '[0,5,15].includes(state.minutes)'):
            self.assertIn(term,self.renderer)
        self.assertIn('control.disabled = !valid', self.renderer)
        self.assertIn('status.textContent',self.renderer)
        self.assertNotIn('/* PAGE_ACTIONS_SCRIPT */',self.html)
        self.assertIn(self.renderer,self.html)
        self.assertNotIn('chrome.webview', (D/'dashboard.js').read_text())
        for term in ('innerHTML','eval(', 'fetch(', 'localStorage', 'postMessageWithAdditionalObjects'):
            self.assertNotIn(term,self.renderer)

    def test_state_refreshed_at_collection_and_modal_boundaries(self):
        self.assertIn('ToolbarStatus.Text = "Leitura local · coletando…";\n        PublishPageActions();',self.host)
        self.assertIn('AfterMonitorCycle(cycleComplete);\n            PublishPageActions();',self.host)
        self.assertIn('core.PostWebMessageAsJson(JsonSerializer.Serialize(new',self.actions)
        self.assertIn('minutes = monitorMinutes',self.actions)
        for filename in ('PortableMonitoring.cs','PortableHistoryWindow.cs'):
            self.assertGreaterEqual((D/filename).read_text().count('PublishPageActions();'),2)


if __name__ == '__main__':
    unittest.main()
