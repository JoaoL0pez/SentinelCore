"""Static boundaries, not proof of native policy provisioning or execution."""
import unittest
from pathlib import Path
D = Path(__file__).resolve().parents[1] / 'desktop/SentinelCore.Desktop'
T = D.parent / 'SentinelCore.ReadTests'

class MaintenanceNativeAdmissionBoundaries(unittest.TestCase):
    def test_authority_is_pinned_and_production_disabled(self):
        policy = (D / 'MaintenanceAuthority.cs').read_text(encoding='utf-8-sig')
        for marker in ('LoadProduction() => null', 'expectedKeyDigest', 'FixedTimeEquals(SHA256.HashData(spki)', 'RSASignaturePadding.Pss', 'minimumGeneration', 'scope == TemporaryScope.CurrentUser', 'allowed && consent', 'now < expires'):
            self.assertIn(marker, policy)
        admission = (D / 'MaintenanceNativeAdmission.cs').read_text(encoding='utf-8-sig')
        production = admission.split('TryOpenCurrentUser(', 1)[1].split('// Internal preflight component', 1)[0]
        self.assertIn('MaintenanceAuthority.LoadProduction()', production)
        self.assertNotIn('TryPrepare(', production)
        self.assertNotIn('OpenDirectory(', production)

    def test_native_scope_lease_and_no_mutation_or_ui_dispatch(self):
        admission = (D / 'MaintenanceNativeAdmission.cs').read_text(encoding='utf-8-sig')
        principal = (D / 'MaintenancePrincipal.cs').read_text(encoding='utf-8-sig')
        for marker in ('MaintenanceRootGuard.ScopeReservationId(root.RootKey)', 'CreateNamedPipeW(name, 3 | 0x40000000 | 0x00080000, 0x00000008, 1', 'D:P(A;;0x00120183', 'root.Recheck(token)', 'MaintenancePrincipal.Observe() != expected', 'sealedReview = true', 'lease.Dispose()'):
            self.assertIn(marker, admission)
        for marker in ('RequireNoThreadToken()', 'TokenAccessLevels.Query | TokenAccessLevels.Duplicate', 'WellKnownSidType.InteractiveSid', 'GetTokenInformation(token, 20', 'GetTokenInformation(token, 28'):
            self.assertIn(marker, principal)
        names = {'MaintenanceAuthority.cs', 'MaintenanceNativeAdmission.cs', 'MaintenancePrincipal.cs'}
        for path in D.glob('*.cs'):
            text = path.read_text(encoding='utf-8-sig')
            if path.name in names:
                for forbidden in ('File.Delete(', 'Directory.Delete(', 'SetFileInformationByHandle', 'WaitForConnection', 'ConnectClient', 'Process.Start(', 'Registry.SetValue('):
                    self.assertNotIn(forbidden, text)
            elif path.name not in {'MaintenancePolicySource.cs', 'MaintenanceBoundReview.cs', 'MaintenanceProvisioningPlan.cs', 'MaintenanceCleanupSession.cs'}:
                for name in names:
                    self.assertNotIn(name[:-3], text)
        fixture = (T / 'MaintenanceAdmissionTests.cs').read_text(encoding='utf-8-sig')
        self.assertIn('Directory.CreateTempSubdirectory', fixture)
        self.assertIn('FileMode.CreateNew', fixture)
        self.assertNotIn('Directory.Delete(a, true)', fixture)
