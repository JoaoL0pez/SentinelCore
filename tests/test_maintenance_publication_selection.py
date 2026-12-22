"""Static isolation only. Native publish is not invoked by the test runner."""
from pathlib import Path
import unittest
R = Path(__file__).resolve().parents[1] / 'desktop'
D = R / 'SentinelCore.Desktop'
P = R / 'SentinelCore.PolicyProvisioner'
T = R / 'SentinelCore.ReadTests'

class PublicationSelectionBoundaries(unittest.TestCase):
    def test_separate_administrative_candidate(self):
        native = (P/'Program.cs').read_text(encoding="utf-8")
        for marker in ('--preview', '--publish-isolated', 'publish && !IsAdministrator()', 'RegistryHive.LocalMachine, RegistryView.Registry64', 'ProtectedKey', 'result == 2', 'RegistryValueKind.Binary', '.Flush()', 'LocalPolicyFile', 'reservation.WaitOne(0)'):
            self.assertIn(marker, native)
        for marker in ('CreateSubKey', 'DeleteSubKey', 'RegistryHive.CurrentUser', 'Process.Start', 'SetAccessControl'):
            self.assertNotIn(marker, native)
        self.assertNotIn('PolicyProvisioner', (D/'SentinelCore.Desktop.csproj').read_text(encoding="utf-8"))
        self.assertNotIn('Program.cs" Link=', (T/'SentinelCore.ReadTests.csproj').read_text(encoding="utf-8"))
        self.assertIn('LoadProduction() => null', (D/'MaintenanceAuthority.cs').read_text(encoding="utf-8"))
        coordinator = (P/'PolicyPublication.cs').read_text(encoding="utf-8")
        for marker in ('!prior.Known', 'plan.PreviousDigest ?? "ABSENT"', 'plan.MatchesPredecessor', 'if (!publish)', 'attempted = true', 'SequenceEqual(plan.CopyEnvelope())', 'PublicationState.Indeterminate'):
            self.assertIn(marker, coordinator)
    def test_visual_check_never_dispatches_mutation(self):
        read = (D/'MaintenanceRead.cs').read_text(encoding="utf-8")
        ui = (D/'MaintenanceWindow.cs').read_text(encoding="utf-8")
        selection = (D/'MaintenancePhysicalSelection.cs').read_text(encoding="utf-8")
        for marker in ('name == item.Name', 'physicalRoot.ObserveLeaf(item.Name', 'evidence.Created', 'evidence.Written', 'evidence.Attributes', 'Physical = evidence'):
            self.assertIn(marker, read)
        for marker in ('capturePhysical: true', 'physicalButton.Click += async', 'MaintenancePhysicalSelection.Check(selection', 'Nenhuma autorização de limpeza', 'physicalSummary.Text = ""'):
            self.assertIn(marker, ui)
        for marker in ('rows.Count is < 1 or > 32', 'row.Depth != 0', '64L * 1024 * 1024', 'ids.Add(item.File)', '!= row.Physical'):
            self.assertIn(marker, selection)
        for marker in ('ExecuteFixture(', 'RemoveReviewedLeaf(', 'File.Delete(', 'SetFileInformationByHandle', 'MaintenanceNativeAdmission', 'PolicyPublication'):
            self.assertNotIn(marker, ui + selection)
