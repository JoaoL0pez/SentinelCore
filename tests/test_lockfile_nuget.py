"""DESK-77: lockfile NuGet por projeto e restore travado nos gates.

Fecha a lacuna declarada na DESK-72/75/76: sem lockfile, o restore
resolvia o grafo na hora, de fonte configurada na maquina, sem
trava por hash. Agora cada projeto em desktop/ tem
packages.lock.json gerado por restore real (nunca escrito a mao),
a fonte e unica (nuget.org, nuget.config na raiz) e os gates
(workflows + tools de build/pacote) restauram travados -- grafo
divergente falha com NU1004. O restore comum segue sendo o caminho
intencional de regenerar o lockfile. Limites declarados em
docs/LOCKFILE_NUGET.md: primeiro restore sem cache precisa da rede
do nuget.org, o lockfile nao trava o runtime pack (patch dentro de
10.0 flutua) e versao/licenca do Inno Setup segue lacuna.
"""
import base64
import json
import unittest
import xml.etree.ElementTree as ET
from pathlib import Path

ROOT = Path(__file__).resolve().parents[1]
PROJECTS = sorted(ROOT.glob('desktop/*/*.csproj'))
VALIDATE = (ROOT / '.github/workflows/validate-windows.yml').read_text(
    encoding='utf-8')
BUILD = (ROOT / '.github/workflows/build-windows.yml').read_text(
    encoding='utf-8')
DOC = (ROOT / 'docs/LOCKFILE_NUGET.md').read_text(encoding='utf-8')
LICENCAS = (ROOT / 'docs/LICENCAS_TERCEIROS.md').read_text(encoding='utf-8')
SDK_DOC = (ROOT / 'docs/SDK_GLOBAL_JSON.md').read_text(encoding='utf-8')
CHANGELOG = (ROOT / 'CHANGELOG.md').read_text(encoding='utf-8')
# Conjunto fechado: pacote novo exige inventario (DESK-72) e lockfile
# regenerado por restore real, nunca entrada inventada aqui.
KNOWN_PACKAGES = {'Microsoft.Web.WebView2', 'System.Management',
                  'System.CodeDom'}


def package_references(csproj):
    refs = {}
    for node in ET.parse(csproj).iter():
        if node.tag.rsplit('}', 1)[-1] == 'PackageReference':
            refs[node.get('Include')] = node.get('Version')
    return refs


class LockfileNugetTest(unittest.TestCase):
    def test_props_enable_lockfile_for_desktop_projects(self):
        props = ROOT / 'desktop/Directory.Build.props'
        root = ET.parse(props).getroot()
        values = {}
        for node in root.iter():
            tag = node.tag.rsplit('}', 1)[-1]
            if node.text and node.text.strip():
                values[tag] = node.text.strip()
        # So a ligacao do lockfile: a trava e dos gates, nao do
        # restore comum (caminho de regeneracao).
        self.assertEqual(values, {'RestorePackagesWithLockFile': 'true'})
        self.assertEqual(len(PROJECTS), 5)
        for csproj in PROJECTS:
            self.assertEqual(csproj.parent.parent.name, 'desktop')

    def test_nuget_config_pins_single_public_source(self):
        root = ET.parse(ROOT / 'nuget.config').getroot()
        sources = root.find('packageSources')
        self.assertIsNotNone(sources)
        children = [(child.tag, child.attrib) for child in sources]
        self.assertEqual(children, [
            ('clear', {}),
            ('add', {'key': 'nuget.org',
                     'value': 'https://api.nuget.org/v3/index.json',
                     'protocolVersion': '3'}),
        ])
        # Sem credencial nem outra secao de configuracao.
        self.assertEqual([child.tag for child in root], ['packageSources'])

    def test_each_project_lockfile_matches_csproj(self):
        hashes = {}
        for csproj in PROJECTS:
            with self.subTest(project=csproj.parent.name):
                lock_path = csproj.parent / 'packages.lock.json'
                self.assertTrue(lock_path.is_file(), str(lock_path))
                lock = json.loads(lock_path.read_text(encoding='utf-8'))
                self.assertEqual(lock['version'], 1)
                self.assertTrue(lock['dependencies'])
                refs = package_references(csproj)
                seen_direct = set()
                for section, entries in lock['dependencies'].items():
                    self.assertTrue(
                        section.startswith('net10.0'), section)
                    for name, entry in entries.items():
                        if entry['type'] == 'Project':
                            self.assertEqual(name, 'sentinelcore.core')
                            continue
                        self.assertIn(name, KNOWN_PACKAGES)
                        # contentHash real: SHA-512 em base64.
                        digest = base64.b64decode(
                            entry['contentHash'], validate=True)
                        self.assertEqual(len(digest), 64, name)
                        key = (name, entry['resolved'])
                        if key in hashes:
                            self.assertEqual(
                                hashes[key], entry['contentHash'],
                                'contentHash diverge entre projetos: '
                                + name)
                        hashes[key] = entry['contentHash']
                        if entry['type'] == 'Direct':
                            seen_direct.add(name)
                            self.assertIn(name, refs)
                            self.assertEqual(
                                entry['requested'],
                                '[{}, )'.format(refs[name]))
                            self.assertEqual(entry['resolved'], refs[name])
                        else:
                            self.assertEqual(entry['type'], 'Transitive')
                            self.assertEqual(name, 'System.CodeDom')
                            self.assertEqual(entry['resolved'], '10.0.15')
                # Todo PackageReference direto esta travado no lock.
                self.assertEqual(seen_direct, set(refs))
        # Lockfile e por projeto, nunca um solto na raiz.
        self.assertFalse((ROOT / 'packages.lock.json').exists())

    def test_lockfile_bytes_are_not_converted(self):
        attributes = (ROOT / '.gitattributes').read_text(encoding='utf-8')
        self.assertIn('**/packages.lock.json -text', attributes)

    def test_workflows_restore_locked_before_gates(self):
        expected = [
            'desktop/{0}/{0}.csproj'.format(csproj.parent.name)
            for csproj in PROJECTS]
        for name, workflow in (('validate', VALIDATE), ('build', BUILD)):
            with self.subTest(workflow=name):
                self.assertIn('Locked NuGet restore', workflow)
                self.assertIn(
                    'dotnet restore $project --locked-mode', workflow)
                for project in expected:
                    self.assertIn(project, workflow)
                # Trava depois de verificar o SDK, antes do gate.
                self.assertLess(workflow.index('Verify .NET 10 SDK selected'),
                                workflow.index('Locked NuGet restore'))
        self.assertLess(VALIDATE.index('Locked NuGet restore'),
                        VALIDATE.index('Consolidated validator'))
        self.assertLess(BUILD.index('Locked NuGet restore'),
                        BUILD.index('Build desktop'))

    def test_build_tools_restore_locked(self):
        for tool in ('build_desktop.py', 'check_desktop_build.py',
                     'check_service_lab_build.py',
                     'package_desktop_private.py'):
            with self.subTest(tool=tool):
                text = (ROOT / 'tools' / tool).read_text(
                    encoding='utf-8-sig')
                self.assertIn('-p:RestoreLockedMode=true', text)
        # A copia isolada leva as regras de restore junto.
        check = (ROOT / 'tools/check_desktop_build.py').read_text(
            encoding='utf-8-sig')
        self.assertIn("Path('desktop/Directory.Build.props')", check)
        self.assertIn("Path('nuget.config')", check)
        self.assertIn('SOURCE_FILES', check)

    def test_docs_declare_lock_and_remaining_limits(self):
        for marker in ('packages.lock.json', 'nuget.org', 'NU1004',
                       '--force-evaluate', 'runtime pack', 'Inno Setup',
                       'cache'):
            self.assertIn(marker, DOC)
        self.assertIn('DESK-77', LICENCAS)
        self.assertIn('packages.lock.json', LICENCAS)
        self.assertIn('DESK-77', SDK_DOC)
        self.assertNotIn('Lockfile NuGet continua ausente', SDK_DOC)
        self.assertIn('DESK-77', CHANGELOG)


if __name__ == '__main__':
    unittest.main()
