"""Static isolation checks; Windows exercises actual read-only fixture evidence."""
import unittest
from pathlib import Path
ROOT = Path(__file__).resolve().parents[1]
D = ROOT / 'desktop/SentinelCore.Desktop'
T = ROOT / 'desktop/SentinelCore.ReadTests'

class PolicyFixtureBoundaries(unittest.TestCase):
    def test_policy_is_test_only_and_read_only(self):
        text = (T/'MaintenancePolicyFixtureTests.cs').read_text(encoding='utf-8-sig')
        for marker in ('c.Allowed == true', 'c.Scope == TemporaryScope.CurrentUser', '!c.Principal.Elevated', 'current != expected', 'active != this', 'evidence != rows[next].Evidence', 'monotonicElapsed >= Budget', 'Observe(other, "a.tmp", now)'):
            self.assertIn(marker, text)
        self.assertNotIn('RemoveOwnedFixture(', text)
        self.assertNotIn('SetFileInformationByHandle(', text)
        self.assertNotIn('removalExpected:', text)
        for path in D.glob('*.cs'):
            self.assertNotIn('PolicyReview', path.read_text(encoding='utf-8-sig'))
    def test_fixture_teardown_not_recursive(self):
        text = (T/'MaintenancePolicyFixtureTests.cs').read_text(encoding='utf-8-sig')
        self.assertEqual(text.count('File.Delete('), 1)
        self.assertIn('FileMode.CreateNew', text)
        self.assertIn('Directory.CreateTempSubdirectory', text)
        self.assertNotIn('Directory.Delete(directory, true)', text)
