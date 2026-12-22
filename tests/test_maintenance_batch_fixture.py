"""Static boundary checks; actual disposition is exercised only in Windows ReadTests."""
import unittest
from pathlib import Path
ROOT = Path(__file__).resolve().parents[1]
D = ROOT / 'desktop/SentinelCore.Desktop'
T = ROOT / 'desktop/SentinelCore.ReadTests'

class BatchFixtureBoundaries(unittest.TestCase):
    def test_closed_batch_and_indeterminate_accounting(self):
        text = (T/'MaintenanceBatchFixtureTests.cs').read_text(encoding='utf-8-sig')
        for marker in ('slots.Length is < 1 or > 2', 'grant.Rehearse', 'row.Expected, trace', 'outcome == BatchOutcome.Removed ? bytes : 0', 'halted = Halt(trace.Outcome)', 'Directory.CreateTempSubdirectory', 'FileMode.CreateNew'):
            self.assertIn(marker, text)
        self.assertNotIn('Directory.Delete(root, true)', text)
        for path in D.glob('*.cs'):
            self.assertNotIn('FixtureBatch', path.read_text(encoding='utf-8-sig'))
    def test_native_disposition_trace_and_handoff(self):
        text = (T/'MaintenanceRemovalTests.cs').read_text(encoding='utf-8-sig')
        self.assertLess(text.index('trace.Outcome = BatchOutcome.Indeterminate'), text.index('if (!SetFileInformationByHandle'))
        self.assertIn('absent && trace is not null', text)
        for path in ('AGENTS.md', 'docs/FLUXO_OPERACIONAL.md'):
            self.assertIn('somente', (ROOT/path).read_text(encoding='utf-8-sig'))
        self.assertIn('envie normalmente somente', (ROOT/'docs/FLUXO_OPERACIONAL.md').read_text(encoding='utf-8-sig'))
