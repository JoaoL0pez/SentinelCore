"""Static build gate and contract checks; native execution requires Windows ReadTests."""
from pathlib import Path
import unittest

D = Path(__file__).resolve().parents[1] / 'desktop/SentinelCore.Desktop'
T = D.parent / 'SentinelCore.ReadTests'
SYMBOL = 'SENTINELCORE_EXECUTOR_FIXTURE'


class ExecutorFixtureBoundaries(unittest.TestCase):
    def test_mutation_is_compiled_only_into_readtests(self):
        root = (D / 'MaintenanceRootGuard.cs').read_text()
        review = (D / 'MaintenanceBoundReview.cs').read_text()
        for name, marker in [('MaintenanceRootGuard.cs', 'SetFileInformationByHandle'), ('MaintenanceBoundReview.cs', 'ExecuteFixture(')]:
            text = (D / name).read_text()
            before, rest = text.split('#if ' + SYMBOL, 1)
            gated, after = rest.split('#endif', 1)
            self.assertIn(marker, gated)
            self.assertNotIn(marker, before + after)
        self.assertIn('$(DefineConstants);' + SYMBOL, (T / 'SentinelCore.ReadTests.csproj').read_text())
        self.assertNotIn(SYMBOL, (D / 'SentinelCore.Desktop.csproj').read_text())
        self.assertIn('LoadProduction() => null', (D / 'MaintenanceAuthority.cs').read_text())
        for path in D.glob('*.cs'):
            if path.name not in {'MaintenanceRootGuard.cs', 'MaintenanceBoundReview.cs', 'MaintenanceCleanupSession.cs'}:
                text = path.read_text(encoding='utf-8-sig')
                self.assertNotIn('ExecuteFixture(', text)
                self.assertNotIn('RemoveReviewedLeaf(', text)
        for marker in ('CreateFileW(path, 0x00010080, 0', 'ReadLeaf(handle, path, expected.Name', '!authorize()',
                       'SetFileInformationByHandle(handle, 4, ref disposition, 1)', 'error == 2', 'Recheck(CancellationToken.None)'):
            self.assertIn(marker, root)
        self.assertIn('if (outcomes[i] != MaintenanceRemovalState.Removed) break;', review)
        self.assertIn('confirmed += rows[i].Bytes', review)
        self.assertIn('finally { sealedReview = true; admission?.Dispose(); }', review)
        self.assertNotIn('File.Delete(', root + review)

    def test_provisioning_is_a_detached_plan_not_machine_write(self):
        text = (D / 'MaintenanceProvisioningPlan.cs').read_text()
        for marker in ('trustedPin.Length != 32', '(current is null) != confirmedAbsent', 'next.KeyDigest != pin',
                       'next.Authority.UserSid != expectedUser', 'next.Floor != next.Authority.Generation',
                       'next.Floor <= prior.Floor', 'MatchesPredecessor', 'CopyEnvelope()'):
            self.assertIn(marker, text)
        for marker in ('RegistryKey', 'Registry.SetValue', 'CreateSubKey', 'Process.Start', 'File.Write', 'RSA.Create'):
            self.assertNotIn(marker, text)
        fixture = (T / 'MaintenanceExecutorFixtureTests.cs').read_text()
        self.assertIn('Directory.CreateTempSubdirectory("sc-executor-")', fixture)
        self.assertIn('FileMode.CreateNew', fixture)
        self.assertIn('string[] names = ["a.tmp", "b.tmp", "note.txt"]', fixture)
        self.assertNotIn('Directory.Delete(path, true)', fixture)
        self.assertNotIn('RunChild', fixture)
