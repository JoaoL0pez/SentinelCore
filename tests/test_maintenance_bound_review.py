"""Static boundaries for candidate; no native ACL or physical evidence claimed."""
import unittest
from pathlib import Path
D = Path(__file__).resolve().parents[1] / 'desktop/SentinelCore.Desktop'
T = D.parent / 'SentinelCore.ReadTests'

class BoundReviewBoundaries(unittest.TestCase):
    def test_fixed_read_only_source_and_no_production_entry(self):
        source = (D / 'MaintenancePolicySource.cs').read_text(encoding='utf-8-sig')
        for marker in ('RegistryHive.LocalMachine, RegistryView.Registry64', 'PolicyEnvelopeV1', 'RegGetKeySecurity', 'ProtectedDescriptor', 'RegQueryValueExW', 'MaxEnvelope = 4096', 'SequenceEqual(second)', 'MaintenanceAuthority.Verify'):
            self.assertIn(marker, source)
        self.assertIn('LoadProduction() => null', (D / 'MaintenanceAuthority.cs').read_text())
        session = (D / 'MaintenanceCleanupSession.cs').read_text()
        for marker in ('TryOpenProduction(CancellationToken token)', 'MaintenanceAuthority.LoadProduction() is null', 'review.ObserveNext(refresh, token)', 'CleanupSessionState.Cancelled', 'CleanupConfirmation', 'confirmation.SelectionDigest == selectionDigest', 'TemporaryScope.CurrentUser', 'TargetBytes'):
            self.assertIn(marker, session)
        gated = session.split('#if SENTINELCORE_EXECUTOR_FIXTURE', 1)[1].split('#endif', 1)[0]
        self.assertIn('ExecuteFixture(', gated)
        self.assertNotIn('ExecuteFixture(', session.split('#if SENTINELCORE_EXECUTOR_FIXTURE', 1)[0])
        self.assertNotIn('RegistryHive.CurrentUser', source)
        for path in D.glob('*.cs'):
            if path.name not in ('MaintenancePolicySource.cs', 'MaintenanceBoundReview.cs', 'MaintenanceProvisioningPlan.cs', 'MaintenanceCleanupSession.cs'):
                for name in ('MaintenancePolicySource', 'MaintenanceBoundReview'):
                    self.assertNotIn(name, path.read_text(encoding='utf-8-sig'))

    def test_bound_read_only_selection_and_native_child(self):
        review = (D / 'MaintenanceBoundReview.cs').read_text()
        source = (D / 'MaintenancePolicySource.cs').read_text()
        root = (D / 'MaintenanceRootGuard.cs').read_text()
        for marker in ('MaxTargets = 32', 'MaxBytes = 64L', 'consumed = true', 'fresh.Digest == policy.Digest', 'ObserveLeaf(rows[next].Name', 'sealedReview = true', 'lock (gate)', 'admission?.Dispose()'):
            self.assertIn(marker, review)
        for marker in ('ObserveLeaf(', 'info.Links != 1', 'CreateFileW(path, 0x80, 1', 'Read() != before', 'MaintenanceRead.Classify'):
            self.assertIn(marker, root)
        for text in (review.split('#if SENTINELCORE_EXECUTOR_FIXTURE', 1)[0] + review.split('#endif', 1)[1], source, root.split('#if SENTINELCORE_EXECUTOR_FIXTURE', 1)[0] + root.split('#endif', 1)[1]):
            for forbidden in ('File.Delete(', 'Directory.Delete(', 'SetFileInformationByHandle', 'Registry.SetValue(', 'CreateSubKey(', 'Process.Start('):
                self.assertNotIn(forbidden, text)
        child = (T / 'MaintenanceBoundReviewTests.cs').read_text()
        for marker in ('Directory.CreateTempSubdirectory("sc-bound-")', 'await Probe(path) == 2', 'await Probe(path) == 0', 'FileMode.CreateNew'):
            self.assertIn(marker, child)
