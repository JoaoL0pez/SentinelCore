"""DESK-59: linguagem simples e ação principal por seção (feedback do Dev)."""
import unittest
from pathlib import Path

ROOT = Path(__file__).resolve().parents[1]
DESKTOP = ROOT / 'desktop' / 'SentinelCore.Desktop'


class UxSimplesTests(unittest.TestCase):
    @classmethod
    def setUpClass(cls):
        cls.html = (DESKTOP / 'dashboard.html').read_text(encoding='utf-8')
        cls.js = (DESKTOP / 'dashboard.js').read_text(encoding='utf-8')

    def test_sem_jargao_na_tela_principal(self):
        for jargao in ('somente leitura', 'Somente leitura', 'estado agregado',
                       'não atesta', 'Presença confirmada', 'Sem alerta',
                       'Configuração local', 'Elevado (sem alerta)'):
            self.assertNotIn(jargao, self.html)
            self.assertNotIn(jargao, self.js)

    def test_rede_e_antivirus_diretos(self):
        self.assertIn("'Conectado'", self.js)
        self.assertIn("'Sem conexão'", self.js)
        self.assertIn("'Protegido'", self.js)
        self.assertIn("'Atenção necessária'", self.js)
        self.assertIn('VelocidadeMbps', self.js)
        self.assertIn('IP ', self.js)

    def test_acao_principal_em_cada_secao(self):
        for acao in ('>Verificar agora</button>', '>Limpar</button>',
                     '>Otimizar</button>', '>Reparar</button>',
                     '>Verificar arquivos</button>'):
            self.assertIn(acao, self.html)
        self.assertGreaterEqual(self.html.count('page-action primary'), 3)

    def test_velocidade_de_rede_no_contrato(self):
        fonte = (DESKTOP / 'ReadNetworkDetails.cs').read_text(encoding='utf-8')
        self.assertIn('VelocidadeMbps', fonte)
        self.assertIn('adapter.Speed', fonte)


if __name__ == '__main__':
    unittest.main()
