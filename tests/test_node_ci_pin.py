"""DESK-76: Node fixado em 22 no CI.

Fecha a lacuna declarada na DESK-72/75: as fixtures JS de teste
rodavam com o Node que o runner trouxesse (o workflow de validacao
so imprimia `node --version` e o de build nem isso, embora os dois
rodem a suite Python com fixtures Node). O `.nvmrc` com `22` e a
fonte unica da major (LTS, mesma do portatil 22.14.0 da maquina de
validacao); `actions/setup-node` fixado por SHA instala nos dois
workflows e a etapa de verificacao falha antes do validador/testes
se o Node sair da major 22, no padrao fail-fast do SDK .NET
(DESK-75). O patch dentro de 22 flutua de proposito, como o Python
3.12 e o SDK `10.0.x`: fixar o patch quebraria o CI a cada
atualizacao. Lockfile NuGet e versao/licenca do Inno Setup seguem
lacunas declaradas -- este bloco nao os inventa.
"""
from pathlib import Path
import re
import unittest

ROOT = Path(__file__).resolve().parents[1]
VALIDATE = (ROOT / '.github/workflows/validate-windows.yml').read_text(
    encoding='utf-8')
BUILD = (ROOT / '.github/workflows/build-windows.yml').read_text(
    encoding='utf-8')
LICENCAS = (ROOT / 'docs/LICENCAS_TERCEIROS.md').read_text(encoding='utf-8')
SETUP_NODE = 'actions/setup-node@49933ea5288caeca8642d1e84afbd3f7d6820020'


class NodeCiPinTest(unittest.TestCase):
    def test_nvmrc_pins_major_22_only(self):
        content = (ROOT / '.nvmrc').read_text(encoding='utf-8')
        self.assertEqual(content, '22\n')

    def test_both_workflows_install_and_verify_node_22(self):
        for name, workflow in (('validate', VALIDATE), ('build', BUILD)):
            with self.subTest(workflow=name):
                self.assertIn(SETUP_NODE, workflow)
                self.assertIn('node-version-file: ".nvmrc"', workflow)
                self.assertIn('Verify Node 22 selected', workflow)
                self.assertIn(r"if ($node -notmatch '^v22\.\d+\.\d+$')",
                              workflow)
                # Nenhuma outra fonte de versao de Node compete com o
                # .nvmrc.
                self.assertNotIn('node-version:', workflow)

    def test_verify_runs_before_suite(self):
        self.assertLess(VALIDATE.index('Verify Node 22 selected'),
                        VALIDATE.index('Consolidated validator'))
        self.assertLess(BUILD.index('Verify Node 22 selected'),
                        BUILD.index('Python tests'))

    def test_no_npm_surface_appears(self):
        # Node continua so fixture de teste: sem package.json nem
        # lockfile npm, nada e instalado do registro.
        for absent in ('package.json', 'package-lock.json',
                       'yarn.lock', 'pnpm-lock.yaml'):
            self.assertFalse((ROOT / absent).exists(), absent)
        for name, workflow in (('validate', VALIDATE), ('build', BUILD)):
            with self.subTest(workflow=name):
                self.assertNotIn('npm ', workflow)
                self.assertNotIn('cache:', workflow)

    def test_docs_declare_pin_and_remaining_limits(self):
        self.assertIn('.nvmrc', LICENCAS)
        self.assertIn(SETUP_NODE, LICENCAS)
        self.assertIn('22.14.0', LICENCAS)
        self.assertNotIn('sem fixar); 22.14.0', LICENCAS)
        # Limites que este bloco nao fecha, declarados.
        for marker in ('lockfile', 'Inno Setup', 'flutua'):
            self.assertIn(marker, LICENCAS)


if __name__ == '__main__':
    unittest.main()
