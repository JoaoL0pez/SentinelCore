"""SVC-03C/05I/01F: composition stays confined to laboratory runtime."""
import unittest
from pathlib import Path

ROOT = Path(__file__).resolve().parents[1] / 'desktop'
CORE = ROOT / 'SentinelCore.Core'
TESTS = ROOT / 'SentinelCore.ReadTests'


class ServiceCompositionContracts(unittest.TestCase):
    def test_authority_precedes_stream_and_status_has_no_wire_payload(self):
        src = (CORE / 'ServiceReadChannelLab.cs').read_text(encoding='utf-8')
        self.assertLess(src.index('AllowsSimulatedRead'), src.index('IpcFrameStream.ReadRequestAsync'))
        self.assertLess(src.index('IpcFrameStream.ReadRequestAsync'), src.index('host.Observe()'))
        self.assertIn('Interlocked.Exchange(ref used, 1)', src)
        self.assertIn('TimeSpan.FromSeconds(5)', src)
        self.assertIn('IpcFrameStream.WriteResponseAsync(output, response, deadline.Token)', src)
        self.assertIn('IpcResponseStatus.Unavailable : IpcResponseStatus.Simulated', src)

    def test_publication_uses_owned_terminal_checkpoint_and_independent_anchor(self):
        src = (CORE / 'MonitoringRuntimeLab.cs').read_text(encoding='utf-8')
        self.assertIn('ReferenceEquals(active, host)', src)
        self.assertLess(src.index('phase != MonitoringHostPhase.Stopped'), src.index('host.ExportStoppedCheckpoint()'))
        self.assertLess(src.index('var intended = new StorageAnchor'), src.index('store.Publish(anchor.Generation'))
        self.assertLess(src.index('AssessPublication(anchor, intended'), src.index('anchor = intended;'))
        self.assertIn('checkpoint.LastSequence == lastSequence', src)
        self.assertIn('blocked = true', src)

    def test_recovery_is_exclusive_and_no_fallback(self):
        src = (CORE / 'MonitoringRuntimeLab.cs').read_text(encoding='utf-8')
        self.assertIn('blocked || active is not null', src)
        self.assertIn('recovery == StorageRecovery.Empty', src)
        self.assertIn('recovery == StorageRecovery.CurrentCandidate', src)
        self.assertIn('Recovery refused; no fresh fallback.', src)
        self.assertIn('MonitoringSessionLab.Recover', (CORE / 'MonitoringHostLab.cs').read_text(encoding='utf-8'))
        self.assertIn('runtime.PublishStopped(host)', (ROOT / 'SentinelCore.ServiceLab' / 'MonitoringProcessLab.cs').read_text(encoding='utf-8'))

    def test_lab_has_no_production_reference_or_io_adapter(self):
        for name in ('MonitoringRuntimeLab', 'ServiceReadChannelLab'):
            src = (CORE / (name + '.cs')).read_text(encoding='utf-8')
            for forbidden in ('NamedPipe', 'ServiceController', 'Process.Start', 'File.', 'Directory.', 'Registry', 'HttpClient', 'WindowsMachineProvider'):
                self.assertNotIn(forbidden, src)
            for path in (ROOT / 'SentinelCore.Desktop').glob('*.cs*'):
                self.assertNotIn(name, path.read_text(encoding='utf-8'))
        self.assertIn('await SentinelCore.ReadTests.ServiceCompositionTests.RunAsync();', (TESTS / 'Program.cs').read_text(encoding='utf-8'))
        self.assertIn('SVC-03C/05I/01F service composition lab: 12 tests passed.', (TESTS / 'ServiceCompositionTests.cs').read_text(encoding='utf-8'))
