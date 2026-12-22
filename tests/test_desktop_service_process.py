"""SVC-01D/E: test-only independent worker contract."""
import unittest
from pathlib import Path

ROOT = Path(__file__).resolve().parents[1] / 'desktop'
TESTS = ROOT / 'SentinelCore.ReadTests'
WORKER = ROOT / 'SentinelCore.ServiceLab'


class MonitoringProcessContracts(unittest.TestCase):
    def test_worker_is_explicit_and_isolated(self):
        worker = (WORKER / 'MonitoringProcessLab.cs').read_text(encoding='utf-8')
        entry = (WORKER / 'Program.cs').read_text(encoding='utf-8')
        self.assertIn('args.Length == 1 && args[0] == "--monitoring-lab-child"', entry)
        self.assertIn('Console.IsInputRedirected', worker)
        self.assertIn('new MonitoringSettings(1, 1, 1, 1, 2, 1)', worker)
        for forbidden in ('WindowsMachineProvider', 'System.Management', 'File.', 'Registry', 'NamedPipe', 'ServiceController', 'Process.Start'):
            self.assertNotIn(forbidden, worker)
        for path in (ROOT / 'SentinelCore.Desktop').glob('*.cs*'):
            self.assertNotIn('MonitoringProcessLab', path.read_text(encoding='utf-8'))

    def test_closed_protocol_and_bounded_lifecycle(self):
        worker = (WORKER / 'MonitoringProcessLab.cs').read_text(encoding='utf-8')
        parent = (TESTS / 'MonitoringProcessTests.cs').read_text(encoding='utf-8')
        for guard in ('start != Start', 'decision != Stop', 'TimeSpan.FromSeconds(15)', 'cycles is < 1 or > 2', 'runtime.PublishStopped(host)', 'await EmitAsync(Terminal)'):
            self.assertIn(guard, worker)
        self.assertIn('UseShellExecute = false', parent)
        self.assertIn('TimeSpan.FromSeconds(20)', parent)
        self.assertIn('child.Id != Environment.ProcessId', parent)
        self.assertIn('SVC-01D/E process lifecycle lab: 6 tests passed.', parent)
        self.assertIn('await SentinelCore.ReadTests.MonitoringProcessTests.RunAsync();', (TESTS / 'Program.cs').read_text(encoding='utf-8'))
