"""Static contract checks, not evidence of Windows containment."""
import unittest
from pathlib import Path
ROOT = Path(__file__).resolve().parents[1] / 'desktop'
D = ROOT / 'SentinelCore.Desktop'
T = ROOT / 'SentinelCore.ReadTests'

class RootGuardBoundaries(unittest.TestCase):
    def test_read_only_fixed_scope(self):
        text = (D / 'MaintenanceRootGuard.cs').read_text(encoding='utf-8-sig')
        for marker in ('scope != TemporaryScope.CurrentUser', 'Environment.SpecialFolder.UserProfile', 'Environment.SpecialFolder.LocalApplicationData', 'Overlaps(profile, windows)', 'CreateFileW(directory, 0x80, 3', '0x02200000', 'GetFinalPathNameByHandleW', 'guard.Recheck(token)'):
            self.assertIn(marker, text)
        for forbidden in ('File.Delete(', 'Directory.Delete(', 'SetFileInformationByHandle', 'EnumerateFiles', 'FileStream', 'Process.Start'):
            self.assertNotIn(forbidden, text.split('#if SENTINELCORE_EXECUTOR_FIXTURE', 1)[0] + text.split('#endif', 1)[1])
        for path in D.glob('*.cs'):
            if path.name not in ('MaintenanceRootGuard.cs', 'MaintenanceNativeAdmission.cs', 'MaintenanceBoundReview.cs', 'MaintenanceRead.cs', 'MaintenancePhysicalSelection.cs', 'MaintenanceCleanupSession.cs'):
                self.assertNotIn('MaintenanceRootGuard', path.read_text(encoding='utf-8-sig'))

    def test_scope_stable_and_fixture_only_reservation(self):
        text = (D / 'MaintenanceRootGuard.cs').read_text(encoding='utf-8-sig')
        fixture = (T / 'MaintenanceRootGuardTests.cs').read_text(encoding='utf-8-sig')
        self.assertIn('ScopeReservationId(DirectoryIdentity key)', text)
        self.assertIn('SHA256.HashData(bytes)', text)
        self.assertNotIn('Guid.NewGuid()', text)
        for marker in ('ScopeReservationId(second.RootKey)', 'TryReserveMaintenanceFixture(id, own)', 'Probe(secondId) == WindowsPipeLabTests.LeaseBusy', 'Probe(other) == 0', 'Directory.CreateTempSubdirectory', 'FileMode.CreateNew'):
            self.assertIn(marker, fixture)
        self.assertNotIn('Directory.Delete(a, true)', fixture)
        composed = (T / 'MaintenanceIntegratedFixtureTests.cs').read_text(encoding='utf-8-sig')
        self.assertIn('ScopeReservationId(new(context.Root.Volume, context.Root.Index))', composed)
        self.assertIn('plan.ReservationId != independentReview.ReservationId', composed)
        self.assertIn('independentReview.Execute(true, true).Accepted', composed)
        self.assertIn('rootGuard.Recheck(token)', composed)
        self.assertLess(composed.index('using var rootGuard'), composed.index('using var reservation'))
