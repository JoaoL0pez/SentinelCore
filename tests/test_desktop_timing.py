"""DESK-08H/I: timings remain local, explicit and bound to the latest cycle."""
import unittest
from pathlib import Path

D = Path(__file__).resolve().parents[1] / 'desktop/SentinelCore.Desktop'

class TimingContracts(unittest.TestCase):
    def setUp(self):
        self.host = (D/'MainWindow.xaml.cs').read_text(encoding='utf-8')
        self.window = (D/'PortableHistoryWindow.cs').read_text(encoding='utf-8')
        self.timing = (D/'PortableCycleTiming.cs').read_text(encoding='utf-8')
        self.cycle = self.host.split('private async Task CollectDesktopAsync(')[1].split('private async void OnRefreshClick(')[0]

    def test_all_existing_collector_awaits_instrumented_once(self):
        sources = dict(zip(('Status','Environment','Security','Network','Hardware','Software','Events','Startup','NetworkDetails','Defender'),
                           ('status','environment','security','network','hardware','software','events','startup','network_details','defender')))
        for collector, source in sources.items():
            suffix = ', details => securityDetails = details' if source == 'security' else ''
            self.assertEqual(self.cycle.count(f'timing.MeasureAsync("{source}", () => Read{collector}.CollectAsync(closing.Token{suffix}))'), 1)
        self.assertEqual(self.cycle.count('timing.MeasureAsync('), 10)
        self.assertEqual(self.cycle.count('catch (TimeoutException) { refreshBlocked = true;'), 10)

    def test_only_completed_current_cycle_visible(self):
        self.assertLess(self.cycle.index('lastCycleTiming = null;'), self.cycle.index('ReadStatus.CollectAsync'))
        self.assertLess(self.cycle.index('RememberPortableCycle(summary);'), self.cycle.index('lastCycleTiming = timing.Complete('))
        self.assertLess(self.cycle.index('lastCycleTiming = timing.Complete('), self.cycle.index('HistoryButton.IsEnabled = true;'))
        self.assertIn('lastCycleTiming = null;', self.host.split('private void ShowError(')[1])

    def test_explicit_read_only_dialog_does_not_write_or_enable_ipc(self):
        dialog = self.window.split('private void ShowLastCycleTiming()')[1].split('private void OpenHistoryMenu()')[0]
        for required in ('collecting || monitorModal','RunMonitorModal(', 'IsReadOnly = true', 'dialog.ShowDialog()', 'JsonSerializer.Serialize(current'):
            self.assertIn(required, dialog)
        for forbidden in ('File.', 'Clipboard.', 'ExecuteScriptAsync', 'SaveFileDialog', 'Process.'):
            self.assertNotIn(forbidden, dialog)
        self.assertIn('PreparePageActions(core);', self.host)

    def test_report_contract_does_not_include_raw_collector_values(self):
        report = self.timing.split('internal sealed class')[0]
        for forbidden in ('Snapshot', 'Exception', 'Path', 'Usuario', 'Estacao', 'ColetaUtc'):
            self.assertNotIn(forbidden, report)
        for required in ('DuracaoMs', 'ForaDosColetoresMs', 'TempoLimite', 'Fontes'):
            self.assertIn(required, report)

    def test_native_suite_is_linked(self):
        testroot = D.parent/'SentinelCore.ReadTests'
        self.assertIn('PortableCycleTiming.cs', (testroot/'SentinelCore.ReadTests.csproj').read_text())
        self.assertIn('await SentinelCore.ReadTests.PortableTimingTests.RunAsync()', (testroot/'Program.cs').read_text())
        self.assertIn('DESK-08H collector timing: 8 tests passed.', (testroot/'PortableTimingTests.cs').read_text())

    def test_security_details_nested_only_after_success(self):
        security = (D/'ReadSecurity.cs').read_text()
        self.assertIn('Observe(ReadWsc, () => BitLockerBackoff.Read(ReadBitLocker, token), token', security)
        self.assertLess(security.index('await work.WaitAsync(token)'), security.index('observe?.Invoke(observation.Timings)'))
        self.assertIn('TimeSpan.FromSeconds(20)', security)
        self.assertIn('securityDetails = null;', self.cycle)
        self.assertIn('securityDetails?.ToArray()', self.timing)
        self.assertIn('total - sum, rows', self.timing)

    def test_security_timing_suite_linked(self):
        testroot = D.parent/'SentinelCore.ReadTests'
        self.assertIn('await SentinelCore.ReadTests.SecurityTimingTests.RunAsync()', (testroot/'Program.cs').read_text())
        self.assertIn('DESK-08J security timing: 6 tests passed.', (testroot/'SecurityTimingTests.cs').read_text())
