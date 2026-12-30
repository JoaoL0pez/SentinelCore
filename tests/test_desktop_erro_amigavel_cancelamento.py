import pathlib
import unittest

ROOT = pathlib.Path(__file__).resolve().parents[1]
DESKTOP = ROOT / "desktop/SentinelCore.Desktop"
FRIENDLY = DESKTOP / "FriendlyError.cs"
WINDOW = DESKTOP / "UpdateRealWindow.cs"
PROD = DESKTOP / "UpdateProduction.cs"
DOC = ROOT / "docs/ERRO_AMIGAVEL_CANCELAMENTO_ATUALIZADOR.md"


class FriendlyErrorTests(unittest.TestCase):
    @classmethod
    def setUpClass(cls):
        cls.friendly = FRIENDLY.read_text(encoding="utf-8")
        cls.window = WINDOW.read_text(encoding="utf-8")
        cls.prod = PROD.read_text(encoding="utf-8")
        cls.doc = " ".join(DOC.read_text(encoding="utf-8").lower().split())

    def test_aud76_no_raw_exception_message_on_ui_surface(self):
        # AUD-76: nenhum .cs da superficie desktop expoe ex.Message.
        offenders = [p.name for p in DESKTOP.glob("*.cs")
                     if "ex.Message" in p.read_text(encoding="utf-8")]
        self.assertEqual(offenders, [])
        self.assertNotIn("ex.Message", self.friendly)

    def test_aud76_friendly_categories_with_next_step(self):
        for category in ("OperationCanceledException", "HttpRequestException",
                         "TimeoutException", "UnauthorizedAccessException",
                         "IOException"):
            self.assertIn(category, self.friendly)
        self.assertIn("tente novamente", self.friendly.lower())
        self.assertIn("sem executar como administrador", self.friendly)
        # Superficies trocadas usam o mapeador, nao texto cru.
        for name in ("MainWindow.xaml.cs", "PageActions.cs",
                     "PortableMonitoring.cs", "AdvancedMaintenanceWindow.cs",
                     "UpdateRealWindow.cs"):
            self.assertIn("FriendlyError.Describe(ex)",
                          (DESKTOP / name).read_text(encoding="utf-8"), name)

    def test_aud40_window_cancels_check_and_download(self):
        self.assertNotIn("CancellationToken.None", self.window)
        self.assertIn('Content = "Cancelar"', self.window)
        self.assertIn("cancel.Click += (_, _) => active?.Cancel();", self.window)
        # Fechar a janela cancela a operacao em andamento.
        self.assertIn("Closing += (_, _) => { windowClosed = true; active?.Cancel(); };",
                      self.window)
        self.assertIn("CheckAsync(installed!, source.Token)", self.window)
        self.assertIn("candidate, directory, source.Token, progress", self.window)
        self.assertEqual(self.window.count("catch (OperationCanceledException)"), 2)
        self.assertIn("Verificação cancelada. Nada foi baixado.", self.window)
        self.assertIn("Atualização cancelada. Nada foi executado.", self.window)

    def test_aud40_installer_never_opens_after_cancel_or_close(self):
        guard = "if (source.IsCancellationRequested || windowClosed) return;"
        self.assertIn(guard, self.window)
        # Guarda final fica entre o re-hash e o Process.Start.
        self.assertLess(self.window.index("ReverifySetup"),
                        self.window.index(guard))
        self.assertLess(self.window.index(guard),
                        self.window.index("Process.Start"))

    def test_aud40_progress_is_real_bytes(self):
        self.assertIn("IProgress<long>? progress = null", self.prod)
        self.assertIn("progress?.Report(total);", self.prod)
        self.assertIn("new Progress<long>", self.window)
        self.assertIn("de {totalMb} MB", self.window)
        self.assertIn("nada é executado até o SHA-256 conferir", self.window)

    def test_aud40_no_total_timeout_inactivity_only(self):
        self.assertIn("Timeout = Timeout.InfiniteTimeSpan", self.prod)
        self.assertNotIn("TimeSpan.FromMinutes(5)", self.prod)
        self.assertIn("InactivityTimeoutSeconds = 60", self.prod)
        self.assertIn("HeaderTimeoutSeconds = 60", self.prod)
        # Timeout de inatividade/cabecalho vira indisponivel (null),
        # cancelamento do usuario continua propagando.
        self.assertIn("when (!token.IsCancellationRequested)", self.prod)
        self.assertIn("if (ex is OperationCanceledException) throw;", self.prod)

    def test_aud40_partial_deleted_after_streams_close(self):
        self.assertIn("var refused = false;", self.prod)
        self.assertIn("if (refused) return Cleanup(partial);", self.prod)
        # Cleanup do parcial nao acontece mais dentro do using do arquivo.
        self.assertLess(self.prod.index("if (total != candidate.SetupSize) refused = true;"),
                        self.prod.index("if (refused) return Cleanup(partial);"))

    def test_aud40_retention_keeps_one_setup_scoped(self):
        self.assertIn("PruneOldSetups(destinationDirectory);", self.prod)
        self.assertIn('root.Name != "Atualizacoes"', self.prod)
        self.assertIn("UpdateVersion.TryParse(dir.Name, out _)", self.prod)
        self.assertIn("-Setup-PerUser.exe", self.prod)
        self.assertIn("-Setup-PerUser.exe.part", self.prod)
        self.assertIn("dir.Delete(recursive: false)", self.prod)
        self.assertNotIn("Delete(recursive: true)", self.prod)

    def test_aud40_portable_to_installed_declared(self):
        self.assertIn("versão portátil (ZIP)", self.window)
        self.assertIn("a pasta portátil não é atualizada", self.window)

    def test_doc_declares_limits(self):
        self.assertIn("aud-76", self.doc)
        self.assertIn("aud-40", self.doc)
        self.assertIn("nada automático", self.doc)
        self.assertIn("não publicado", self.doc)


if __name__ == "__main__":
    unittest.main()
