"""DESK-73/DESK-79: contrato documental do estado/roadmap.

O topo de docs/ESTADO_ATUAL.md e a secao inicial do ROADMAP.md sao o
registro vigente datado; este teste amarra os fatos que nao podem
sumir nem divergir entre os dois (e do SECURITY.md/CHANGELOG.md):
PRs #15-#19 mergeados (DESK-73 a DESK-77, com as contagens de suite
de cada bloco), DESK-78 validada em branch publicada aguardando PR
sem merge, PVR nao ativado como pendencia do mantenedor com o
caminho de ativacao, janela unica com flag desligada e homologacao
pendente, SignPath aguardando, SEC-01A sem fechamento e RC7
prerelease nao assinada como download atual.

Limite honesto: string em documento nao prova estado externo do
GitHub (merge, branch publicada, PVR, release). O teste so garante
que os registros vigentes dizem a mesma coisa, com data, e que o
historico anterior continua preservado abaixo deles; conferir o
estado externo e papel da evidencia/revisao, nao deste contrato.
"""
import pathlib
import unittest

ROOT = pathlib.Path(__file__).resolve().parents[1]

# Fatos do registro vigente DESK-79 (02/01/2027) que os dois
# documentos precisam compartilhar, para um nao atualizar sem o outro.
FATOS_COMPARTILHADOS = (
    "DESK-79",
    "02/01/2027",
    "556f95636423bcf50abb41afe698cbc61990f182",
    "PRs #4–#19",
    "PR #15",
    "DESK-73",
    "859",
    "PR #16",
    "DESK-74",
    "866",
    "PR #17",
    "DESK-75",
    "global.json",
    "872",
    "PR #18",
    "DESK-76",
    "Node 22",
    "877",
    "PR #19",
    "DESK-77",
    "lockfile NuGet",
    "884",
    "d2fbbd4a4dada7e38df681d0468d7a3ec89a222d",
    "DESK-78",
    "Inno Setup 6.7.3",
    "893",
    "desk78-inno-setup-pin",
    "d4ffa067699207aa5a90ea2c30681a9c858e2704",
    "374fbc8f1a1a6168d7c642b3b9c53217ac3d4aa0",
    "aguardando PR, sem",
    "Private Vulnerability Reporting",
    "não ativado",
    "mantenedor",
    "Settings → Security → Advanced Security → Enable",
    "não confirmado",
    "flag desligada",
    "homologação interativa",
    "SignPath aguardando",
    "nada assinado",
    "SEC-01A sem fechamento jurídico",
    "silêncio",
    "não é autorização",
    "v0.1.0-rc.7",
    "não assinada",
    "estável v0.1.0",
    "não foi lançada",
)


def read(path):
    return path.read_text(encoding="utf-8-sig")


class EstadoRoadmapTests(unittest.TestCase):
    @classmethod
    def setUpClass(cls):
        cls.estado = read(ROOT / "docs" / "ESTADO_ATUAL.md")
        cls.roadmap = read(ROOT / "ROADMAP.md")
        cls.security = read(ROOT / "SECURITY.md")
        cls.changelog = read(ROOT / "CHANGELOG.md")
        # registro vigente = topo DESK-79, nao o historico abaixo
        cls.estado_topo = cls.estado.split(
            "# Estado atual — DESK-73", 1)[0]
        cls.roadmap_topo = cls.roadmap.split(
            "## Estado e pendências — DESK-73", 1)[0]
        # entrada DESK-79 do CHANGELOG (antes da DESK-78)
        cls.changelog_desk79 = cls.changelog.split(
            "- DESK-78:", 1)[0]

    def test_pvr_nao_ativado_pendencia_do_mantenedor(self):
        for doc in (self.estado_topo, self.roadmap_topo):
            self.assertIn("Private Vulnerability Reporting", doc)
            self.assertIn("não ativado", doc)
            self.assertIn("mantenedor", doc)
            self.assertIn(
                "Settings → Security → Advanced Security → Enable", doc)
        # SECURITY.md nao pode prometer o canal que ainda nao existe,
        # e os registros vigentes nao podem dizer o contrario dele
        self.assertIn("não está confirmado como ativado", self.security)
        self.assertIn("não confirmado", self.estado_topo)
        self.assertIn("não confirmado", self.roadmap_topo)

    def test_prs_15_a_19_e_desk78_em_branch(self):
        for doc in (self.estado_topo, self.roadmap_topo):
            for fato in FATOS_COMPARTILHADOS:
                self.assertIn(fato, doc)
        # DESK-78 validada/revisada, mas nao mergeada nesta data
        self.assertIn("Windows 5/5", self.estado_topo)
        self.assertIn("Windows 5/5", self.roadmap_topo)
        self.assertIn("revisão cruzada sem bloqueador",
                      self.estado_topo)
        self.assertIn("branch publicada", self.estado_topo)
        self.assertIn("branch publicada", self.roadmap_topo)
        # proximo passo registrado nos dois: PR da DESK-78 primeiro
        self.assertIn("PR da DESK-78 primeiro", self.estado_topo)
        self.assertIn("PR da DESK-78 primeiro", self.roadmap_topo)

    def test_pendencias_vigentes_e_download(self):
        for doc in (self.estado_topo, self.roadmap_topo):
            self.assertIn("flag desligada", doc)
            self.assertIn("homologação interativa", doc)
            self.assertIn("SignPath aguardando", doc)
            self.assertIn("SEC-01A sem fechamento jurídico", doc)
            self.assertIn("v0.1.0-rc.7", doc)
            self.assertIn("não assinada", doc)
            self.assertIn("estável v0.1.0", doc)
            self.assertIn("não foi lançada", doc)
        self.assertIn("fixture elevada", self.estado_topo)
        self.assertIn("Fixture elevada", self.roadmap_topo)

    def test_changelog_desk79_consistente(self):
        entrada = self.changelog_desk79
        self.assertIn("- DESK-79:", entrada)
        for fato in ("PRs #15–#19", "DESK-78", "aguardando PR",
                     "não ativado", "flag desligada",
                     "SignPath aguardando",
                     "SEC-01A sem fechamento jurídico",
                     "v0.1.0-rc.7", "não assinada",
                     "estável v0.1.0", "não lançada"):
            self.assertIn(fato, entrada)

    def test_historico_preservado_abaixo_do_registro(self):
        # registro DESK-73 e historicos anteriores continuam no arquivo
        self.assertIn("# Estado atual — DESK-73", self.estado)
        self.assertIn("# Estado atual — DESK-64", self.estado)
        self.assertIn("## Estado e pendências — DESK-73", self.roadmap)
        self.assertIn("## Primeira beta pública", self.roadmap)
        # o registro vigente vem antes do historico nos dois arquivos
        self.assertLess(self.estado.index("DESK-79"),
                        self.estado.index("# Estado atual — DESK-73"))
        self.assertLess(
            self.roadmap.index("DESK-79"),
            self.roadmap.index("## Estado e pendências — DESK-73"))


if __name__ == "__main__":
    unittest.main()
