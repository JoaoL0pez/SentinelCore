import unittest
from pathlib import Path
D = Path(__file__).resolve().parents[1] / "desktop" / "SentinelCore.Desktop"

class FileSignatureContractTests(unittest.TestCase):
    def test_cache_only_native_policy(self):
        s = (D / "FileSignature.cs").read_text(encoding="utf-8")
        for mark in ("CacheOnlyUrlRetrieval = 0x1000", "RevocationCheckNone = 0x10", "DisableMd2Md4 = 0x2000", "UIChoice = 2", "StateAction = 1", "StateAction = 2", "DllImportSearchPath.System32", "new IntPtr(-1)", "DangerousRelease()", "Marshal.FreeHGlobal"):
            self.assertIn(mark, s)
        self.assertNotIn("Process.Start", s)

    def test_opt_in_and_same_handle(self):
        s = (D / "FileIntegrity.cs").read_text(encoding="utf-8")
        w = (D / "FileIntegrityWindow.cs").read_text(encoding="utf-8")
        self.assertIn("bool inspectSignature = false", s)
        self.assertIn("FileSignature.VerifyLocal(path, stream, token)", s)
        self.assertIn("signature.IsChecked == true", w)
        self.assertIn("signature.IsEnabled = false", w)
        self.assertIn("signature.Unchecked", w)

    def test_no_renderer_or_persistence(self):
        s = (D / "FileSignature.cs").read_text(encoding="utf-8")
        for mark in ("PostWebMessage", "File.Write", "HttpClient", "Process.Start", "JsonSerializer"):
            self.assertNotIn(mark, s)
        self.assertNotIn("FileSignature", (D / "MainWindow.xaml.cs").read_text(encoding="utf-8"))
        self.assertIn("Sem verificação de revogação atual", s)

    def test_same_provider_state_and_bounded_certificate(self):
        s = (D / "FileSignature.cs").read_text(encoding="utf-8")
        for mark in ("TryReadSigner(data.StateData)", "WTHelperGetProvSignerFromChain(provider, 0, false, 0)", "WTHelperGetProvCertFromChain(signer, 0)", "context.Length > MaxCertificateBytes", "X509CertificateLoader.LoadCertificate(encoded)", "SHA256.HashData(certificate.RawData)", "code == 0 ? result with"):
            self.assertIn(mark, s)
        self.assertLess(s.index("data.StateAction = 2"), s.index("Marshal.FreeHGlobal(file)"))
        for mark in ("CreateFromSignedFile", "X509Chain", "X509Store", "HttpClient", "File.Open"):
            self.assertNotIn(mark, s)
