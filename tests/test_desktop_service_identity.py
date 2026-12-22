"""SVC-03A/B: synthetic Session 0 identity boundary, no production integration."""
import unittest
from pathlib import Path

ROOT = Path(__file__).resolve().parents[1] / 'desktop'
CORE = ROOT / 'SentinelCore.Core'


class ServiceIdentityContracts(unittest.TestCase):
    def test_identity_evidence_and_role_separation(self):
        source = (CORE / 'ServiceReadIdentityLab.cs').read_text(encoding='utf-8')
        for guard in ('value.UserSid == "S-1-5-19"', 'value.SessionId == 0', 'clientAuthorized != true',
                      'IpcLabIdentityPolicy.MatchesFixture', 'observedService.Identity == expectedService',
                      'observedService.ServiceSidEnabled == true', 'observedService.ProtectedDeploymentVerified == true',
                      'observedService.LeastPrivilegeVerified == true', 'observedService.ChannelAclVerified == true'):
            self.assertIn(guard, source)
        for path in (ROOT / 'SentinelCore.Desktop').glob('*.cs*'):
            self.assertNotIn('ServiceReadIdentityLab', path.read_text(encoding='utf-8'))
        for forbidden in ('NamedPipe', 'WindowsIdentity', 'ServiceController', 'Process.Start', 'File.', 'Registry', 'HttpClient'):
            self.assertNotIn(forbidden, source)

    def test_denial_precedes_decode_and_simulation(self):
        source = (CORE / 'ServiceReadIdentityLab.cs').read_text(encoding='utf-8')
        exchange = source.split('public static IpcResponse? ExchangeFixture', 1)[1]
        self.assertLess(exchange.index('AllowsSimulatedRead'), exchange.index('IpcContract.TryDecodeRequest'))
        self.assertLess(exchange.index('IpcContract.TryDecodeRequest'), exchange.index('IpcContract.Simulate'))
        self.assertIn('ServiceReadIdentityTests.Run();', (ROOT / 'SentinelCore.ReadTests/Program.cs').read_text(encoding='utf-8'))
        self.assertIn('SVC-03A/B service read identity lab: 8 tests passed.',
                      (ROOT / 'SentinelCore.ReadTests/ServiceReadIdentityTests.cs').read_text(encoding='utf-8'))
