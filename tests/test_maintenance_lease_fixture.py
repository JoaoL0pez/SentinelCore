"""Static checks for the test-only identity and lease fixture boundary."""
import unittest
from pathlib import Path
ROOT = Path(__file__).resolve().parents[1]
T = ROOT / 'desktop/SentinelCore.ReadTests'
D = ROOT / 'desktop/SentinelCore.Desktop'

class MaintenanceLeaseFixtureBoundaries(unittest.TestCase):
    def test_real_evidence_and_closed_test_entry(self):
        source = (T/'MaintenanceLeaseFixtureTests.cs').read_text(encoding='utf-8-sig')
        for marker in ('RequireNoThreadToken()', 'CurrentLabToken()', 'ReadLabToken(identity.AccessToken) != processToken',
                       'WindowsIdentity.GetCurrent(TokenAccessLevels.Query | TokenAccessLevels.Duplicate)',
                       'WellKnownSidType.InteractiveSid', 'ProcessToken(parent) != own', 'ProcessToken(child.SafeHandle) == own',
                       'id == Guid.Empty', 'mode > 1', 'CreateServer(LeaseName(id), own.LogonSid)'):
            self.assertIn(marker, source)
        self.assertNotIn('TokenAccessLevels.MaximumAllowed', source)
        self.assertNotIn('TokenAccessLevels.AllAccess', source)
        self.assertIn('args.Length == 1 && args[0] == "--maintenance-lease-fixture-child"', (T/'Program.cs').read_text(encoding='utf-8-sig'))
        for path in D.glob('*.cs'):
            self.assertNotIn('MaintenanceLeaseFixture', path.read_text(encoding='utf-8-sig'))
    def test_no_cleanup_dispatch_or_pipe_transport(self):
        source = (T/'MaintenanceLeaseFixtureTests.cs').read_text(encoding='utf-8-sig')
        for forbidden in ('RemoveOwnedFixture(', 'SetFileInformationByHandle(', 'File.Delete(', 'Directory.Delete(', 'ConnectClient(', 'WaitForConnectionAsync(', 'IpcFrameStream.', 'Process.GetProcessById('):
            self.assertNotIn(forbidden, source)
        self.assertIn('UseShellExecute = false', source)
        self.assertIn('child.Kill()', source)
        self.assertIn('StopOwnedLeaseChild(child)', source)
