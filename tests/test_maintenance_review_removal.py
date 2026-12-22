"""Static isolation checks; native execution remains a Windows gate."""
import unittest
from pathlib import Path
ROOT = Path(__file__).resolve().parents[1]
D = ROOT / 'desktop/SentinelCore.Desktop'
T = ROOT / 'desktop/SentinelCore.ReadTests'

class ReviewRemovalBoundaries(unittest.TestCase):
    def test_review_is_bounded_local_and_informational(self):
        source = (D/'MaintenanceRead.cs').read_text(encoding='utf-8-sig')
        window = (D/'MaintenanceWindow.cs').read_text(encoding='utf-8-sig')
        for marker in ('MaxReviewRows = 128', 'review.Count + rows.Count < MaxReviewRows', 'item.Name.Select', 'UnicodeCategory.Format', 'MaintenancePlanLab.Estimate(observation, token).LogicalBytes.HasValue'):
            self.assertIn(marker, source)
        for marker in ('Revisar candidatos observados', 'SelectionMode.Multiple', 'ClearReview();', 'rows.ToArray()', 'Nenhuma autorização de limpeza'):
            self.assertIn(marker, window)
        for marker in ('FullName', 'RemoveOwnedFixture', 'SetFileInformationByHandle', 'MaintenanceExecutionLab'):
            self.assertNotIn(marker, window)

    def test_disposition_is_test_only_and_verified(self):
        source = (T/'MaintenanceRemovalTests.cs').read_text(encoding='utf-8-sig')
        identity = (T/'MaintenanceIdentityTests.cs').read_text(encoding='utf-8-sig')
        for p in D.glob('*.cs'):
            text = p.read_text(encoding='utf-8-sig')
            if p.name == 'MaintenanceRootGuard.cs':
                text = text.split('#if SENTINELCORE_EXECUTOR_FIXTURE', 1)[0] + text.split('#endif', 1)[1]
            for marker in ('RemoveOwnedFixture', 'RunRemovalFixture', 'SetFileInformationByHandle', 'FixtureDeleteAccess'):
                self.assertNotIn(marker, text)
        for marker in ('snapshot != removalExpected', 'removalExpected is not null && slot is not', 'removalExpected is null ? ShareRead : 0u'):
            self.assertIn(marker, identity)
        for marker in ('Directory.CreateTempSubdirectory', 'FileMode.CreateNew', 'SetFileInformationByHandle(target, 4', 'target.Dispose()', 'check.IsInvalid && error == 2'):
            self.assertIn(marker, source)
        self.assertNotIn('Directory.Delete(root, true)', source)
        self.assertNotIn('DeleteFileW', source)
