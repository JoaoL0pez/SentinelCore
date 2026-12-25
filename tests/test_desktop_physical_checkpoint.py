"""SVC-05J physical checkpoint experiment stays within test-only fixtures."""
import unittest
from pathlib import Path

ROOT = Path(__file__).resolve().parents[1] / 'desktop'
TESTS = ROOT / 'SentinelCore.ReadTests'


class PhysicalCheckpointContracts(unittest.TestCase):
    def test_fixture_owns_root_and_uses_fixed_paths(self):
        source = (TESTS / 'PhysicalCheckpointLab.cs').read_text(encoding='utf-8-sig')
        for term in ('Directory.CreateTempSubdirectory(', '"odd.bin"', '"even.bin"', '"candidate.tmp"', 'recursive: false', 'FileMode.CreateNew', 'Flush(flushToDisk: true)', 'File.Move(StagePath, target)', 'File.Replace(StagePath, target, null)'):
            self.assertIn(term, source)
        for folder in ('SentinelCore.ServiceLab', 'SentinelCore.Desktop', 'SentinelCore.Core'):
            for path in (ROOT / folder).glob('*.cs'):
                self.assertNotIn('PhysicalCheckpointLab', path.read_text(encoding='utf-8-sig'))

    def test_recovery_rechecks_exact_bytes_and_rejects_ambiguous_state(self):
        source = (TESTS / 'PhysicalCheckpointLab.cs').read_text(encoding='utf-8-sig')
        self.assertIn('ReadSlot(StagePath).State != StorageSlotState.Absent', source)
        self.assertIn('MonitoringStorageRecoveryLab.AssessPublication', source)
        self.assertIn('pair.Current.Version!.Bytes : null', source)
        self.assertIn('blocked = true; return null;', source)
        self.assertIn('SentinelCore.ReadTests.PhysicalCheckpointTests.Run();', (TESTS / 'Program.cs').read_text(encoding='utf-8-sig'))
        self.assertIn('SVC-05J physical checkpoint fixture: 8 tests passed.', (TESTS / 'PhysicalCheckpointTests.cs').read_text(encoding='utf-8-sig'))
