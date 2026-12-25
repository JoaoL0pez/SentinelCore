"""DESK-08C/D: portable opt-in schedule and bounded metric history."""
import unittest
from pathlib import Path
import xml.etree.ElementTree as ET

D = Path(__file__).resolve().parents[1] / 'desktop/SentinelCore.Desktop'


class PortableMonitoringTests(unittest.TestCase):
    def setUp(self):
        self.host = (D/'MainWindow.xaml.cs').read_text(encoding='utf-8')
        self.monitor = (D/'PortableMonitoring.cs').read_text(encoding='utf-8')
        self.js = (D/'dashboard.js').read_text(encoding='utf-8')
        self.html = (D/'dashboard.html').read_text(encoding='utf-8')

    def test_off_by_default_and_native_opt_in(self):
        self.assertIn('private int monitorMinutes;', self.monitor)
        self.assertIn('new[] { 0, 5, 15 }', self.monitor)
        self.assertIn('minutes is not (0 or 5 or 15)', self.monitor)
        self.assertIn('item.Click += (_, _) => SetAutomaticMinutes(minutes)', self.monitor)
        root = ET.parse(D/'MainWindow.xaml').getroot()
        btn = next(e for e in root.iter() if e.get('{http://schemas.microsoft.com/winfx/2006/xaml}Name')=='MonitorButton')
        self.assertEqual(btn.get('IsEnabled'), 'False')
        self.assertIn('desligado', btn.get('Content'))

    def test_single_timer_and_completion_relative_schedule(self):
        self.assertEqual(self.monitor.count('new DispatcherTimer('), 1)
        self.assertIn('TimeSpan.FromMinutes(monitorMinutes)', self.monitor)
        self.assertIn('monitorTimer?.Stop();', self.host.split('collecting = true;')[1].split('bool cycleComplete')[0])
        self.assertIn('AfterMonitorCycle(cycleComplete);', self.host)
        self.assertIn('else ArmAutomaticMonitoring();', self.monitor)

    def test_no_overlap_or_new_collection_path(self):
        tick = self.monitor.split('private async void OnAutomaticTick')[1].split('private void RunMonitorModal')[0]
        self.assertLess(tick.index('monitorTimer?.Stop()'),tick.index('await CollectDesktopAsync'))
        self.assertIn('refreshBlocked || collecting || monitorMinutes == 0', tick)
        self.assertIn('await CollectDesktopAsync(Panel.CoreWebView2, automatic: true)', tick)
        self.assertNotIn('ReadStatus.CollectAsync', self.monitor)
        self.assertEqual(self.host.count('ReadStatus.CollectAsync'),1)

    def test_foreground_and_modal_guards(self):
        self.assertIn('!IsActive || WindowState == WindowState.Minimized || monitorModal || monitorMenu?.IsOpen == true', self.monitor)
        self.assertEqual(self.host.count('RunMonitorModal('),5)
        self.assertIn('monitorModal = true;', self.monitor)
        self.assertIn('monitorModal = false;', self.monitor)
        self.assertIn('ExportCurrentReport(currentReport)', self.host)

    def test_timeout_unavailable_close_and_error_stop(self):
        self.assertIn('report.RegrasConhecidas == 0', self.monitor)
        self.assertIn('MonitorButton.IsEnabled = RefreshButton.IsEnabled;', self.monitor)
        self.assertIn('monitorMinutes = 0;', self.monitor)
        for mark in ('private void ShowError(', 'protected override void OnClosed('):
            self.assertIn('StopAutomaticMonitoring();', self.host.split(mark)[1])

    def test_minimized_metric_projection_and_elapsed_time(self):
        summary = self.host.split('var summary = new PortableCycle(')[1].split('));')[0]
        for x in ('Schema: 2','MedidaUtc: snapshot?.ColetaUtc','CpuPct: snapshot?.CpuPct',
                  'RamPct: snapshot?.RamPct','DiscoPctLivre: snapshot?.DiscoPctLivre',
                  'DuracaoMs: elapsed.ElapsedMilliseconds','TempoLimite: refreshBlocked',
                  'Origem: automatic ? "periodica" : "manual"'):
            self.assertIn(x,summary)
        self.assertIn('Stopwatch.StartNew()',self.host)
        for x in ('Estacao','Usuario','Dominio','DiscoUnidade','Serial'):
            self.assertNotIn(x,summary)

    def test_renderer_strict_metrics_and_unknowns(self):
        self.assertIn('x===null || (Number.isInteger(x)&&x>=0&&x<=100)',self.js)
        self.assertIn('!metrics.every(percent)',self.js)
        self.assertIn("x===null?'Desconhecido':x+'%'",self.js)
        self.assertIn('summary.MedidaUtc===null ? metrics.some(x=>x!==null)',self.js)
        self.assertIn('Number.isSafeInteger(summary.DuracaoMs)',self.js)
        self.assertIn('a===null||b===null',self.js)

    def test_volatile_history_and_no_claim_of_continuous_service(self):
        self.assertIn('if (sessionHistory.length>20) sessionHistory.pop()', self.js)
        self.assertIn('pontos percentuais',self.html)
        self.assertIn('somente com janela ativa',self.html)
        self.assertIn('desaparece ao fechar',self.html)
        for x in ('localStorage','sessionStorage','indexedDB','fetch(', 'chrome.webview'):
            self.assertNotIn(x,self.js)
        for x in ('Task.Run','System.Timers','ServiceController','HttpClient'):
            self.assertNotIn(x,self.monitor)
