"""DESK-70: baseline de performance honesta — contexto obrigatorio,
desconhecido explicito, orcamento de regressao sem promessa."""
import pathlib
import sys
import unittest

sys.path.insert(0, str(pathlib.Path(__file__).resolve().parents[1] / "tools"))
import baseline_performance as bp


def coleta(maquina="notebook", parede=100.0, estado="medido"):
    return {"schema": 1, "contexto": {"maquina": maquina, "base": "abc"},
            "medicoes": [{"nome": "x", "estado": estado,
                          "parede_ms": parede, "cpu_ms": 1.0,
                          "pico_ram_bytes": None, "detalhe": {}}],
            "promessa": None}


class BaselinePerformanceTests(unittest.TestCase):
    def test_medir_registra_tempo_e_detalhe(self):
        medicao = bp.medir("x", lambda: {"arquivos": 3})
        self.assertEqual(medicao["estado"], "medido")
        self.assertGreaterEqual(medicao["parede_ms"], 0)
        self.assertEqual(medicao["detalhe"], {"arquivos": 3})

    def test_falha_e_desconhecido_nunca_zero(self):
        def falha():
            raise OSError("sem acesso")
        medicao = bp.medir("x", falha)
        self.assertEqual(medicao["estado"], "nao-foi-possivel-medir")
        self.assertIsNone(medicao["parede_ms"])
        self.assertEqual(medicao["motivo"], "OSError")

    def test_coleta_traz_contexto_e_sem_promessa(self):
        atual = bp.coletar("notebook", "d6d63c2")
        self.assertEqual(atual["contexto"]["maquina"], "notebook")
        self.assertEqual(atual["contexto"]["base"], "d6d63c2")
        self.assertIn("metodo", atual["contexto"])
        self.assertIsNone(atual["promessa"])
        self.assertEqual(len(atual["medicoes"]), 3)
        for medicao in atual["medicoes"]:
            self.assertEqual(medicao["estado"], "medido", medicao)
            self.assertGreater(medicao["detalhe"]["arquivos"], 0)

    def test_dentro_do_orcamento(self):
        resultado = bp.comparar(coleta(parede=100.0), coleta(parede=120.0))
        self.assertEqual(resultado["resultado"], "dentro-do-orcamento")

    def test_regressao_acima_da_margem_e_do_piso(self):
        resultado = bp.comparar(coleta(parede=100.0), coleta(parede=200.0))
        self.assertEqual(resultado["resultado"],
                         "regressao-acima-do-orcamento")

    def test_piso_evita_ruido_em_coleta_curta(self):
        resultado = bp.comparar(coleta(parede=10.0), coleta(parede=40.0))
        self.assertEqual(resultado["resultado"], "dentro-do-orcamento")

    def test_maquina_divergente_nao_comparavel(self):
        resultado = bp.comparar(coleta(maquina="a"), coleta(maquina="b"))
        self.assertEqual(resultado["resultado"], "nao-foi-possivel-medir")

    def test_medicao_falha_nao_vira_sucesso(self):
        resultado = bp.comparar(
            coleta(), coleta(estado="nao-foi-possivel-medir", parede=None))
        self.assertEqual(resultado["resultado"], "nao-foi-possivel-medir")

    def test_sem_rede_nem_telemetria_na_ferramenta(self):
        fonte = (pathlib.Path(bp.__file__).read_text(encoding="utf-8"))
        for proibido in ("socket", "urllib", "requests", "http"):
            self.assertNotIn(proibido, fonte)


if __name__ == "__main__":
    unittest.main()
