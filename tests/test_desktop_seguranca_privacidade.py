"""DESK-69: SECURITY.md honesto (sem prometer canal privado nao
confirmado) + inventario de privacidade amarrado ao codigo: todo caminho
de dado e todo destino de rede citados existem no codigo, e nenhum
destino de producao fica fora do inventario."""
import pathlib
import re
import unittest

ROOT = pathlib.Path(__file__).resolve().parents[1]
DESKTOP = ROOT / "desktop" / "SentinelCore.Desktop"


def read(path):
    return path.read_text(encoding="utf-8-sig")


class SegurancaPrivacidadeTests(unittest.TestCase):
    @classmethod
    def setUpClass(cls):
        cls.security = read(ROOT / "SECURITY.md")
        cls.privacy = read(ROOT / "docs" / "PRIVACIDADE.md")
        cls.readme = read(ROOT / "README.md")
        cls.code = "\n".join(
            read(p) for p in sorted(DESKTOP.glob("*.cs")))

    def test_security_nao_promete_canal_privado(self):
        self.assertIn("não está confirmado como ativado", self.security)
        self.assertIn("Private\nVulnerability Reporting", self.security)
        # nenhum e-mail inventado, nenhum SLA prometido
        self.assertIsNone(re.search(r"[\w.+-]+@[\w-]+\.[\w.]+",
                                    self.security))
        self.assertIn("sem SLA", self.security)
        self.assertIn("release publicada mais recente", self.security)
        self.assertIn("Nunca anexe", self.security)

    def test_caminhos_do_inventario_existem_no_codigo(self):
        for name in (
                "historico-acoes.jsonl", "QuarentenaLimpeza",
                "QuarentenaAntivirus", "QuarentenaSistema",
                "BackupRansomware", "SentinelCore-BackupRansomware",
                "manifesto-backup.json", "assinaturas.json",
                "assinaturas-feed.json", "regras.json",
                "exclusoes-antivirus.json", "varredura-agendada.json",
                "ultima-varredura-agendada.json",
                "manutencao-agendada.json",
                "ultima-manutencao-agendada.json", "tempo-real.json",
                "tempo-real-status.json", "tempo-real-alertas.json",
                "aviso-atualizacao.json", "atualizador-ancora.txt",
                "Atualizacoes", "logs-reparos", "DesktopMockWebView2",
                "SentinelCoreScan", "SentinelCore-ManutencaoAgendada",
                "SentinelCore-VarreduraSemanal", "SentinelCore-TempoReal"):
            self.assertIn(name, self.privacy, name)
            self.assertIn(name, self.code, name)

    def test_destinos_de_rede_inventariados_e_fechados(self):
        for host in ("api.github.com", "github.com",
                     "raw.githubusercontent.com", "hashlookup.circl.lu"):
            self.assertIn(host, self.privacy, host)
            self.assertIn(host, self.code, host)
        # nenhum outro host https literal na producao desktop
        hosts = set(re.findall(r"https://([a-z0-9.-]+)", self.code))
        self.assertLessEqual(
            hosts,
            {"api.github.com", "github.com", "raw.githubusercontent.com",
             "sentinelcore.invalid"})
        # reputacao: host fixo fora do literal https (const concatenada)
        self.assertIn('"hashlookup.circl.lu"', self.code)
        for ua in ("SentinelCore-Updater/1.0", "SentinelCore-Feed/1.0",
                   "SentinelCore-Reputation/1.0"):
            self.assertIn(ua, self.privacy, ua)
            self.assertIn(ua, self.code, ua)

    def test_sem_telemetria_e_gesto_declarados(self):
        for sdk in ("sentry", "posthog", "mixpanel", "appcenter",
                    "google-analytics", "ApplicationInsights"):
            self.assertNotIn(sdk, self.code.lower(), sdk)
        self.assertIn("sem telemetria", self.privacy)
        self.assertIn("somente o SHA-256", self.privacy)
        self.assertIn("desligado por padrão", self.privacy)

    def test_limites_de_retencao_conferem(self):
        self.assertIn("MaxEvents = 1000", self.code)
        self.assertIn("1.000 eventos", self.privacy)
        self.assertIn("KeepSnapshots = 5", self.code)
        self.assertIn("5 versões completas + 1 parcial", self.privacy)
        self.assertIn("MaxAlertsStored = 50", self.code)
        self.assertIn("últimos 50", self.privacy)
        self.assertIn("MaxLogs = 20", self.code)
        self.assertIn("últimos 20 logs / 8 MiB", self.privacy)
        self.assertNotIn("Sem rotação automática", self.privacy)
        self.assertIn("Desinstalar não apaga", self.privacy)

    def test_readme_aponta_e_nao_diverge(self):
        self.assertIn("docs/PRIVACIDADE.md", self.readme)
        self.assertIn("SECURITY.md", self.readme)
        self.assertNotIn("baixado das releases oficiais", self.readme)
        self.assertIn("Teste de rede", self.readme)


if __name__ == "__main__":
    unittest.main()
