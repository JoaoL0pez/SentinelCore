"""Offline boundary checks; native behavior is covered by the Windows test runner."""
import unittest
from pathlib import Path

ROOT = Path(__file__).resolve().parents[1]
D = ROOT / 'desktop/SentinelCore.Desktop'


class UpdateTrustLabTests(unittest.TestCase):
    def test_no_live_provider_or_execution(self):
        for name in ('UpdateTransportLab.cs', 'UpdateManifestLab.cs'):
            text = (D / name).read_text(encoding='utf-8')
            for forbidden in ('HttpClient', 'HttpWebRequest', 'WebClient', 'Process.Start', 'File.', 'Directory.', 'Registry.', 'DownloadFile', 'WriteAllBytes'):
                self.assertNotIn(forbidden, text)
        for source in D.glob('*.cs'):
            if source.name not in ('UpdateTransportLab.cs', 'UpdateManifestLab.cs', 'UpdateHttpsCandidate.cs', 'UpdateTrustCheckpointLab.cs'):
                text = source.read_text(encoding='utf-8')
                self.assertNotIn('UpdateTransportLab.', text)
                self.assertNotIn('UpdateManifestLab.', text)

    def test_fixed_origin_and_detached_trust(self):
        transport = (D / 'UpdateTransportLab.cs').read_text(encoding='utf-8')
        manifest = (D / 'UpdateManifestLab.cs').read_text(encoding='utf-8')
        self.assertIn('https://api.github.com/repos/{UpdateCatalogue.OfficialRepository}/releases?', transport)
        self.assertIn('response.Status != 200', transport)
        self.assertIn('ImportSubjectPublicKeyInfo(anchor', manifest)
        self.assertIn('RSASignaturePadding.Pss', manifest)
        self.assertIn('generation <= trustedGeneration', manifest)
        self.assertIn('CryptographicOperations.FixedTimeEquals', manifest)
        self.assertIn('expected.CompareTo(current) <= 0', manifest)

    def test_https_candidate_has_no_runtime_caller(self):
        text = (D / 'UpdateHttpsCandidate.cs').read_text(encoding='utf-8')
        for marker in ('AllowAutoRedirect = false', 'UseCookies = false', 'Credentials = null',
                       'ResponseHeadersRead', 'MaxResponseHeadersLength = 16', 'ReadAsync',
                       'token.ThrowIfCancellationRequested()', 'UpdateCatalogue.MaxBytes'):
            self.assertIn(marker, text)
        for marker in ('RemoteCertificateValidationCallback =', 'Process.Start', 'File.', 'Authorization ='):
            self.assertNotIn(marker, text)
        for source in D.glob('*.cs'):
            if source.name != 'UpdateHttpsCandidate.cs':
                self.assertNotIn('UpdateHttpsCandidate.', source.read_text(encoding='utf-8'))
