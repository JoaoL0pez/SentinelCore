"""Static boundaries for the composed disposable maintenance fixture; not native proof."""
import unittest
from pathlib import Path
ROOT = Path(__file__).resolve().parents[1]
T = ROOT / 'desktop/SentinelCore.ReadTests'
D = ROOT / 'desktop/SentinelCore.Desktop'

class IntegratedFixtureBoundaries(unittest.TestCase):
    def test_admission_on_exclusive_handle_and_reservation_lifetime(self):
        text = (T/'MaintenanceIntegratedFixtureTests.cs').read_text(encoding='utf-8-sig')
        identity = (T/'MaintenanceIdentityTests.cs').read_text(encoding='utf-8-sig')
        for marker in ('policy.Start(policy.Id', 'using var reservation', 'TryReserveMaintenanceFixture(ReservationId, principal)', 'policy.CheckNext(Current(snapshot.Root)', 'watch.Elapsed', 'row.Evidence, trace, Admit', 'afterVerification?.Invoke()', 'finally { policy.Close(); }'):
            self.assertIn(marker, text)
        self.assertLess(identity.index('snapshot != removalExpected'), identity.index('!admitFixture(snapshot)'))
        self.assertLess(identity.index('!admitFixture(snapshot)'), identity.index('!RemoveOwnedFixture(target, path, trace)'))
        self.assertIn('removalExpected is null ? ShareRead : 0u', identity)
        self.assertLess(text.index('using var reservation'), text.index('afterVerification?.Invoke()'))
        self.assertIn('trace.Outcome != BatchOutcome.Removed || token.IsCancellationRequested', text)
        self.assertIn('trace.Outcome = BatchOutcome.Indeterminate', text)

    def test_disposable_slots_only_and_no_production_caller(self):
        text = (T/'MaintenanceIntegratedFixtureTests.cs').read_text(encoding='utf-8-sig')
        for marker in ('Directory.CreateTempSubdirectory', 'FileMode.CreateNew', 'slots.Length is < 1 or > 2', 'slots.Any(x => x is not ("a.tmp" or "b.tmp"))', 'Directory.Delete(root);'):
            self.assertIn(marker, text)
        self.assertNotIn('Directory.Delete(root, true)', text)
        self.assertNotIn('SetFileInformationByHandle(', text)
        for path in D.glob('*.cs'):
            self.assertNotIn('IntegratedFixture', path.read_text(encoding='utf-8-sig'))
