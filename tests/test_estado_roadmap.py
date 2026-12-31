"""DESK-73: contrato documental do estado/roadmap.

O topo de docs/ESTADO_ATUAL.md e a secao inicial do ROADMAP.md sao o
registro vigente; este teste amarra os fatos que nao podem sumir nem
divergir entre os dois (e do SECURITY.md): PVR nao ativado como
pendencia do mantenedor com o caminho de ativacao, main com PRs
#4-#14/DESK-64-72, janela unica com flag desligada e homologacao
pendente, SignPath aguardando, SEC-01A sem fechamento e RC7
prerelease nao assinada como download atual.
"""
import pathlib
import unittest

ROOT = pathlib.Path(__file__).resolve().parents[1]


def read(path):
    return path.read_text(encoding="utf-8-sig")


class EstadoRoadmapTests(unittest.TestCase):
    @classmethod
    def setUpClass(cls):
        cls.estado = read(ROOT / "docs" / "ESTADO_ATUAL.md")
        cls.roadmap = read(ROOT / "ROADMAP.md")
        cls.security = read(ROOT / "SECURITY.md")
        # registro vigente = topo, nao o historico preservado abaixo
        cls.estado_topo = cls.estado.split(
            "# Estado atual — DESK-64", 1)[0]
        cls.roadmap_topo = cls.roadmap.split(
            "## Primeira beta pública", 1)[0]

    def test_pvr_nao_ativado_pendencia_do_mantenedor(self):
        for doc in (self.estado_topo, self.roadmap_topo):
            self.assertIn("Private Vulnerability Reporting", doc)
            self.assertIn("não ativado", doc)
            self.assertIn("mantenedor", doc)
            self.assertIn(
                "Settings → Security → Advanced Security → Enable", doc)
        # SECURITY.md nao pode prometer o canal que ainda nao existe
        self.assertIn("não está confirmado como ativado", self.security)
        self.assertIn("não confirmado", self.estado_topo)

    def test_estado_main_e_pendencias_vigentes(self):
        for doc in (self.estado_topo, self.roadmap_topo):
            self.assertIn("PRs #4–#14", doc)
            self.assertIn("DESK-72", doc)
            self.assertIn("856", doc)
            self.assertIn("flag desligada", doc)
            self.assertIn("homologação interativa", doc)
            self.assertIn("SignPath aguardando", doc)
            self.assertIn("SEC-01A sem fechamento jurídico", doc)
            self.assertIn("v0.1.0-rc.7", doc)
            self.assertIn("não assinada", doc)
        self.assertIn("DESK-64", self.estado_topo)
        self.assertIn("estável v0.1.0", self.estado_topo)
        self.assertIn("não foi lançada", self.estado_topo)
        self.assertIn("fixture elevada", self.estado_topo)

    def test_historico_preservado_abaixo_do_registro(self):
        self.assertIn("# Estado atual — DESK-64", self.estado)
        self.assertIn("## Primeira beta pública", self.roadmap)
        # o registro vigente vem antes do historico nos dois arquivos
        self.assertLess(self.estado.index("DESK-73"),
                        self.estado.index("# Estado atual — DESK-64"))
        self.assertLess(self.roadmap.index("DESK-73"),
                        self.roadmap.index("## Primeira beta pública"))


if __name__ == "__main__":
    unittest.main()
