import pathlib
import unittest

ROOT = pathlib.Path(__file__).resolve().parents[1]
SOURCE = ROOT / "desktop/SentinelCore.Desktop/SingleWindowUpdatePages.cs"
DOC = ROOT / "docs/UX4D_ATUALIZACOES_JANELA_UNICA.md"


class Ux4dUpdateTests(unittest.TestCase):
    @classmethod
    def setUpClass(cls):
        cls.source = SOURCE.read_text(encoding="utf-8")
        cls.doc = " ".join(DOC.read_text(encoding="utf-8").lower().split())

    def test_contract_executes_nothing(self):
        for forbidden in ("File.Delete", "File.Copy", "Process.Start",
                          "runas", "Directory.Delete", "Registry.",
                          "schtasks", "HttpClient", "UpdateProduction.",
                          "UpdateNotice.", "Download", "WebClient"):
            # "download" as a word in comments is fine; calls are not.
            if forbidden == "Download":
                self.assertNotIn("Download(", self.source)
                continue
            self.assertNotIn(forbidden, self.source)

    def test_renderer_never_authorizes(self):
        self.assertIn("renderer NEVER authorizes", self.source)
        self.assertIn("OpaqueItemId", self.source)
        self.assertIn("PendingConfirmation", self.source)
        self.assertIn('"atualizacoes"', self.source)
        self.assertIn("SingleWindowFlag.IsEnabled", self.source)
        self.assertIn("fixed official", self.source)

    def test_native_consent_two_steps_safe_default(self):
        self.assertIn("Consent is ALWAYS native", self.source)
        self.assertIn("RequiresNativeConsent", self.source)
        for action in ("VerificarAtualizacoes", "BaixarEInstalar",
                       "AtivarAvisoOpcional"):
            self.assertIn(f"UpdateActionKind.{action}", self.source)
        self.assertIn("EnterConfirms = false", self.source)
        self.assertIn("consentimento sempre nativo", self.doc)
        self.assertIn("enter nunca confirma", self.doc)
        self.assertIn("desativar e dispensar versão nunca exigem "
                      "consentimento", self.doc)

    def test_nothing_automatic_notice_off_by_default(self):
        self.assertIn("Automatic", self.source)
        self.assertIn("nothing is downloaded or", self.source.lower())
        self.assertIn("desligado por padrão", self.doc)
        self.assertIn("no máximo uma consulta por dia", self.doc)
        self.assertIn("nada é baixado ou instalado automaticamente",
                      self.doc)

    def test_honest_update_state(self):
        self.assertIn("ClaimsUpToDate", self.source)
        self.assertIn("ClaimsAvailable", self.source)
        self.assertIn("Desconhecido", self.source)
        self.assertIn("nunca \"em dia\"", self.doc)
        self.assertIn("versão instalada desconhecida", self.doc)
        self.assertIn("sem downgrade", self.doc)
        self.assertIn("prerelease", self.doc)

    def test_hash_is_not_publisher_authentication(self):
        self.assertIn("does not authenticate the publisher",
                      self.source)
        self.assertIn("não autentica o publicador", self.doc)
        self.assertIn("build não assinada declarada", self.doc)
        self.assertIn("divergência apaga o parcial", self.doc)

    def test_limits_and_cancellation_declared(self):
        self.assertIn("MaxSetupBytes", self.source)
        self.assertIn("UnknownSizeCount", self.source)
        self.assertIn("PrereleaseCount", self.source)
        self.assertIn("cancelamento do download idempotente", self.doc)
        self.assertIn("nunca um palpite", self.doc)

    def test_doc_preserves_gates(self):
        for phrase in ("desligada por padrão", "homologação interativa",
                       "rollback", "one-shot", "revisão cruzada",
                       "ux-4d fecha"):
            self.assertIn(phrase, self.doc)


if __name__ == "__main__":
    unittest.main()
