"""Static boundaries; C# fixture assertions run in the Windows validator."""
import unittest
from pathlib import Path

ROOT = Path(__file__).resolve().parents[1]
D = ROOT / 'desktop/SentinelCore.Desktop'


class MaintenanceCheckpointBoundaries(unittest.TestCase):
    def test_no_runtime_callers(self):
        for source in D.glob('*.cs'):
            if source.name not in ('MaintenancePlanLab.cs', 'UpdateTrustCheckpointLab.cs'):
                text = source.read_text(encoding='utf-8')
                self.assertNotIn('UpdateTrustCheckpointLab.', text)
                if source.name != 'MaintenanceRead.cs':
                    self.assertNotIn('MaintenancePlanLab.', text)

    def test_no_mutation_or_collection(self):
        for name in ('MaintenancePlanLab.cs', 'UpdateTrustCheckpointLab.cs'):
            text = (D / name).read_text(encoding='utf-8')
            for marker in ('File.', 'Directory.', 'Registry.', 'Process.Start', 'HttpClient', 'Environment.GetFolderPath', 'FileStream'):
                self.assertNotIn(marker, text)

    def test_checkpoint_requires_external_anchor_and_exact_verification(self):
        text = (D / 'UpdateTrustCheckpointLab.cs').read_text(encoding='utf-8')
        for marker in ('trustedDigest', 'trustedMinimumGeneration', 'expectedKeyDigest', 'FixedTimeEquals',
                       'VerifyWithGeneration', 'proposed.CompareTo(previous) <= 0', 'now < state.ObservedUtc'):
            self.assertIn(marker, text)
