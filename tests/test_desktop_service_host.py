"""SVC-01C: lifecycle host remains isolated from portable production runtime."""
import unittest
from pathlib import Path

ROOT = Path(__file__).resolve().parents[1]
DESKTOP = ROOT / 'desktop/SentinelCore.Desktop'
CORE = ROOT / 'desktop/SentinelCore.Core'
READTESTS = ROOT / 'desktop/SentinelCore.ReadTests'


class MonitoringHostContractTests(unittest.TestCase):
    def test_candidate_host_uses_injected_session_only(self):
        source = (CORE / 'MonitoringHostLab.cs').read_text(encoding='utf-8')
        self.assertIn('new MachineCollectorLab(cpu, ram, disk)', source)
        self.assertIn('await session.RunAsync(lifetime)', source)
        self.assertIn('if (!limits.Allows(settings))', source)
        for forbidden in ('System.Management', 'Process.Start', 'ServiceController', 'HttpClient',
                          'File.', 'Directory.', 'Registry', 'WindowsMachineProvider', 'NamedPipe'):
            self.assertNotIn(forbidden, source)
        for path in DESKTOP.glob('*.cs*'):
            self.assertNotIn('MonitoringHostLab', path.read_text(encoding='utf-8'))

    def test_checkpoint_and_observation_have_distinct_guards(self):
        source = (CORE / 'MonitoringHostLab.cs').read_text(encoding='utf-8')
        self.assertIn('if (phase != MonitoringHostPhase.Created)', source)
        self.assertIn('if (phase != MonitoringHostPhase.Stopped)', source)
        self.assertIn('stop.IsCancellationRequested || worker.Phase == MonitoringPhase.Stopped', source)
        self.assertIn('worker.Phase is MonitoringPhase.Waiting or MonitoringPhase.Degraded', source)
        self.assertIn('await SentinelCore.ReadTests.MonitoringHostTests.RunAsync();',
                      (READTESTS / 'Program.cs').read_text(encoding='utf-8'))
        self.assertIn('SVC-01C host lifecycle lab: 8 tests passed.',
                      (READTESTS / 'MonitoringHostTests.cs').read_text(encoding='utf-8'))
