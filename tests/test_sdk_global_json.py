"""DESK-75: selecao do SDK .NET fixada em 10.0 pelo global.json.

Fecha a lacuna declarada na DESK-72 (sem global.json, o host dotnet
seleciona o SDK mais novo instalado -- foi o defeito DESK-45, em que o
runner com .NET 11 preinstalado compilou fora do 10). Com
rollForward=latestFeature a partir de 10.0.100, o host escolhe a maior
feature band 10.0.x instalada e nunca sobe para 11 nem aceita
prerelease. O patch dentro de 10.0 continua flutuando de proposito:
fixar o patch exato quebraria CI e outras estacoes a cada atualizacao
do SDK; o runtime pack acompanha o SDK e o empacotador da DESK-72
recusa componente/versao fora do inventario. Lockfile NuGet continua
ausente e declarado -- este bloco nao o inventa.
"""
import json
from pathlib import Path
import re
import unittest
import xml.etree.ElementTree as ET

ROOT = Path(__file__).resolve().parents[1]
GLOBAL = json.loads((ROOT / 'global.json').read_text(encoding='utf-8'))
VALIDATE = (ROOT / '.github/workflows/validate-windows.yml').read_text(
    encoding='utf-8')
BUILD = (ROOT / '.github/workflows/build-windows.yml').read_text(
    encoding='utf-8')
LICENCAS = (ROOT / 'docs/LICENCAS_TERCEIROS.md').read_text(encoding='utf-8')
DOC = (ROOT / 'docs/SDK_GLOBAL_JSON.md').read_text(encoding='utf-8')


def select_latest_feature(requested, installed):
    """Espelho da semantica documentada do rollForward latestFeature.

    Fixture da regra, nao prova do host: a prova real e o
    `dotnet --version` dentro do clone na validacao Windows. Retorna a
    maior versao instalada com o mesmo major.minor e >= a pedida, sem
    prerelease; None se nenhuma serve (o host falharia, nao subiria
    de major).
    """
    req = tuple(int(p) for p in requested.split('.'))
    candidates = []
    for version in installed:
        if '-' in version:  # prerelease nunca com allowPrerelease=false
            continue
        parts = tuple(int(p) for p in version.split('.'))
        if parts[:2] == req[:2] and parts >= req:
            candidates.append(parts)
    if not candidates:
        return None
    return '.'.join(str(p) for p in max(candidates))


class SdkGlobalJsonTest(unittest.TestCase):
    def test_global_json_pins_major_minor_only(self):
        self.assertEqual(set(GLOBAL), {'sdk'})
        sdk = GLOBAL['sdk']
        self.assertEqual(set(sdk), {'version', 'rollForward',
                                    'allowPrerelease'})
        self.assertEqual(sdk['version'], '10.0.100')
        self.assertEqual(sdk['rollForward'], 'latestFeature')
        self.assertIs(sdk['allowPrerelease'], False)

    def test_selection_never_leaves_10_0(self):
        # Cenario DESK-45: runner com 11 preinstalado ao lado do 10.
        self.assertEqual(
            select_latest_feature('10.0.100',
                                  ['10.0.405', '11.0.100']),
            '10.0.405')
        self.assertEqual(
            select_latest_feature('10.0.100',
                                  ['10.0.100', '10.0.405', '10.1.100']),
            '10.0.405')
        self.assertIsNone(
            select_latest_feature('10.0.100', ['11.0.100', '9.0.100']))
        self.assertIsNone(
            select_latest_feature('10.0.100', ['10.0.500-preview.1']))

    def test_projects_target_the_pinned_band(self):
        targets = set()
        for csproj in sorted(ROOT.glob('desktop/*/*.csproj')):
            for node in ET.parse(csproj).iter():
                if node.tag.rsplit('}', 1)[-1] == 'TargetFramework':
                    targets.add(node.text.strip())
        self.assertEqual(targets, {'net10.0', 'net10.0-windows'})

    def test_both_workflows_install_and_verify_sdk_10(self):
        for name, workflow in (('validate', VALIDATE), ('build', BUILD)):
            with self.subTest(workflow=name):
                self.assertIn('dotnet-version: "10.0.x"', workflow)
                self.assertIn('DOTNET_MULTILEVEL_LOOKUP: "0"', workflow)
                self.assertIn('Verify .NET 10 SDK selected', workflow)
                self.assertIn(r"if ($sdk -notmatch '^10\.\d+\.\d+$'",
                              workflow)
                self.assertNotIn('dotnet-version: "11', workflow)
                self.assertNotIn("dotnet-version: '11", workflow)

    def test_validate_verifies_before_running_validator(self):
        self.assertLess(VALIDATE.index('Verify .NET 10 SDK selected'),
                        VALIDATE.index('Consolidated validator'))

    def test_docs_declare_pin_and_remaining_limits(self):
        for marker in ('global.json', 'latestFeature', '10.0.100'):
            self.assertIn(marker, LICENCAS)
            self.assertIn(marker, DOC)
        # Limites que este bloco nao fecha, declarados nos dois docs.
        for marker in ('lockfile', 'Inno Setup'):
            self.assertIn(marker, LICENCAS)
        self.assertIn('patch', DOC)
        self.assertIn('flutua', DOC)


if __name__ == '__main__':
    unittest.main()
