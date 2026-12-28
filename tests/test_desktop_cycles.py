"""DESK-08A/B: static lifecycle and minimized session-history contracts."""
import unittest
from pathlib import Path
import xml.etree.ElementTree as ET

ROOT = Path(__file__).resolve().parents[1] / 'desktop/SentinelCore.Desktop'


class DesktopCycleTests(unittest.TestCase):
    def setUp(self):
        self.host = (ROOT/'MainWindow.xaml.cs').read_text(encoding='utf-8')
        self.js = (ROOT/'dashboard.js').read_text(encoding='utf-8')
        self.html = (ROOT/'dashboard.html').read_text(encoding='utf-8')
        self.cycle = self.host.split('private async Task CollectDesktopAsync(')[1].split('private async void OnRefreshClick(')[0]

    def test_manual_gesture_and_initial_share_one_pipeline(self):
        self.assertEqual(self.host.count('ReadStatus.CollectAsync(closing.Token)'), 1)
        self.assertIn('await CollectDesktopAsync(core);', self.host)
        self.assertIn('await CollectDesktopAsync(Panel.CoreWebView2);', self.host)
        self.assertIn('collecting || refreshBlocked', self.cycle)
        self.assertIn('collecting = true;', self.cycle)
        self.assertIn('finally', self.cycle)
        self.assertIn('collecting = false;', self.cycle)
        self.assertIn('monitorTimer?.Stop();', self.cycle)

    def test_refresh_invalidates_old_report_before_reading(self):
        for term in ('RefreshButton.IsEnabled = false;', 'ExportReportButton.IsEnabled = false;', 'report = null;', 'window.setDesktopCycle(null);'):
            self.assertLess(self.cycle.index(term), self.cycle.index('ReadStatus.CollectAsync'))
        self.assertLess(self.cycle.index('ReadDefender.CollectAsync'), self.cycle.index('Serialize(summary)'))
        self.assertLess(self.cycle.index('Serialize(summary)'), self.cycle.index('ExportReportButton.IsEnabled = true;'))
        self.assertIn('cycleComplete && report is not null', self.cycle)

    def test_all_timeout_paths_prevent_repeat_even_if_worker_outlives_deadline(self):
        self.assertEqual(self.cycle.count('catch (TimeoutException)'), 10)
        self.assertEqual(self.cycle.count('catch (TimeoutException) { refreshBlocked = true;'), 10)
        self.assertIn('!refreshBlocked && cycleComplete', self.cycle)
        self.assertIn('hardwareFailure != "timeout"', self.cycle)
        self.assertIn('!environmentTimedOut && !securityTimedOut', self.cycle)

    def test_failure_and_close_do_not_reenable_controls(self):
        error = self.host.split('private void ShowError(')[1].split('protected override')[0]
        self.assertIn('panelFailed = true;', error)
        self.assertIn('RefreshButton.IsEnabled = false;', error)
        self.assertIn('!closed && !panelFailed && !refreshBlocked', self.cycle)
        self.assertIn('closing.Cancel();', self.host)
        self.assertIn('if (closed || panelFailed) return;', self.cycle)

    def test_renderer_reset_removes_prior_data_and_preserves_history(self):
        begin = self.js.split('window.setDesktopCycle=function')[1].split('if (!cyclePending)')[0]
        self.assertIn('snapshot=undefined; snapshotFailure=undefined;', begin)
        self.assertIn('groups[key]=undefined', begin)
        self.assertIn("['Hardware','Software','Events','Startup','NetworkDetails','Defender']", begin)
        self.assertIn("(null,'pending')", begin)
        self.assertNotIn('sessionHistory.', begin)
        # DESK-63: faixa zerada pelo progresso (0 de 14, analisando).
        self.assertIn('collectionTerminal = false;', begin)

    def test_projection_only_counts_and_time(self):
        summary = self.cycle.split('var summary = new PortableCycle(')[1].split('));')[0]
        for term in ('Schema: 2', 'ColetaUtc', 'Conhecidas', 'SemAlerta', 'Atencao', 'Critico', 'CpuPct', 'RamPct', 'DiscoPctLivre'):
            self.assertIn(term, summary)
        for term in ('Usuario','Estacao','Dominio','Serial','Secoes','IdColeta','Percentual'):
            self.assertNotIn(term, summary)
        self.assertIn('counts[0]!==counts[1]+counts[2]+counts[3]', self.js)
        self.assertIn('if (!cyclePending) return;', self.js)

    def test_history_is_bounded_and_volatile(self):
        self.assertIn('if (sessionHistory.length>20) sessionHistory.pop()', self.js)
        self.assertIn('sessionHistory.unshift', self.js)
        self.assertIn('14-item.known', self.js)
        self.assertIn('desaparece ao fechar', self.html)
        self.assertIn('Exportar relatório salva apenas a coleta atual', self.html)
        for term in ('localStorage', 'sessionStorage', 'indexedDB', 'fetch(', 'chrome.webview'):
            self.assertNotIn(term, self.js)

    def test_native_button_starts_disabled_and_has_high_contrast_style(self):
        root = ET.parse(ROOT/'MainWindow.xaml').getroot()
        name = '{http://schemas.microsoft.com/winfx/2006/xaml}Name'
        button = next(x for x in root.iter() if x.get(name)=='RefreshButton')
        self.assertEqual(button.get('IsEnabled'), 'False')
        self.assertEqual(button.get('Click'), 'OnRefreshClick')
        self.assertEqual(button.get('Style'), '{StaticResource ToolbarButtonStyle}')
        self.assertIn('OperationLabButton, RefreshButton', (ROOT/'WindowAppearance.cs').read_text())
        self.assertIn('PreparePageActions(core);', self.host)
