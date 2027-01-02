"""DESK-72: inventario de licencas de terceiros amarrado aos arquivos reais.

Pacote/versao/action nova sem inventario quebra aqui; componente
desconhecido no deps.json recusa o empacotamento em vez de inventar
licenca. Nenhuma licenca e afirmada alem do que o pacote declara.
"""
import ast
import hashlib
import json
from pathlib import Path
import re
import sys
import unittest
import xml.etree.ElementTree as ET

ROOT = Path(__file__).resolve().parents[1]
sys.path.insert(0, str(ROOT / 'tools'))
import package_desktop_private as p

DOC = (ROOT / 'docs/LICENCAS_TERCEIROS.md').read_text(encoding='utf-8')


def csproj_references():
    packages, frameworks, targets = {}, set(), set()
    for csproj in sorted(ROOT.glob('desktop/*/*.csproj')):
        tree = ET.parse(csproj)
        for node in tree.iter():
            tag = node.tag.rsplit('}', 1)[-1]
            if tag == 'PackageReference':
                packages.setdefault(node.get('Include'), set()).add(node.get('Version'))
            elif tag == 'FrameworkReference':
                frameworks.add(node.get('Include'))
            elif tag == 'TargetFramework' and node.text:
                targets.add(node.text.strip())
    return packages, frameworks, targets


class LicencasTerceirosTests(unittest.TestCase):
    def test_every_package_reference_is_inventoried_with_version(self):
        packages, frameworks, targets = csproj_references()
        self.assertEqual(set(packages), {'Microsoft.Web.WebView2', 'System.Management'})
        for name, versions in packages.items():
            self.assertEqual(len(versions), 1, name)
            version = next(iter(versions))
            self.assertIn(name, DOC)
            self.assertIn(version, DOC)
            known = p.KNOWN_COMPONENTS[name.lower()]
            self.assertEqual(known[0], version, name)
        for framework in frameworks:
            self.assertIn(framework, DOC)
        for target in targets:
            self.assertIn(target, DOC)

    def test_vendored_texts_match_declared_hashes(self):
        declared = {name: (int(size), digest) for name, size, digest in
                    re.findall(r'`([\w.-]+\.txt)` \| (\d+) \| `([0-9a-f]{64})`', DOC)}
        on_disk = {f.name for f in (ROOT / 'docs/licencas-terceiros').glob('*.txt')}
        self.assertEqual(set(declared), on_disk)
        for name, (size, digest) in declared.items():
            data = (ROOT / 'docs/licencas-terceiros' / name).read_bytes()
            self.assertEqual(len(data), size, name)
            self.assertEqual(hashlib.sha256(data).hexdigest(), digest, name)
        # Every vendored text is wired: redistributed ones into the
        # packager registry; the Inno Setup license (DESK-78, build
        # tool, not in the portable ZIP) into the compiler pin.
        wired = {name for _, _, texts in p.KNOWN_COMPONENTS.values() for name in texts}
        import inno_setup_pin as pin
        self.assertEqual(wired | {pin.LICENSE_FILE}, on_disk)
        self.assertNotIn(pin.LICENSE_FILE, wired)

    def test_workflow_actions_are_inventoried_by_sha(self):
        used = set()
        for workflow in (ROOT / '.github/workflows').glob('*.yml'):
            used |= set(re.findall(r'uses:\s*(\S+@[0-9a-f]{40})',
                                   workflow.read_text(encoding='utf-8')))
        self.assertTrue(used)
        for action in used:
            self.assertIn(action, DOC)

    def test_python_tools_use_only_stdlib(self):
        local = {f.stem for f in (ROOT / 'tools').glob('*.py')}
        local |= {f.stem for f in (ROOT / 'tests').glob('*.py')}
        for source in list((ROOT / 'tools').glob('*.py')) + list((ROOT / 'tests').glob('*.py')):
            tree = ast.parse(source.read_text(encoding='utf-8-sig'))
            for node in ast.walk(tree):
                if isinstance(node, ast.Import):
                    names = [a.name.split('.')[0] for a in node.names]
                elif isinstance(node, ast.ImportFrom) and node.level == 0 and node.module:
                    names = [node.module.split('.')[0]]
                else:
                    continue
                for name in names:
                    self.assertIn(name, sys.stdlib_module_names | local,
                                  '{} importa {}'.format(source.name, name))
        # DESK-75: global.json existe e fixa o SDK em 10.0 (contrato em
        # test_sdk_global_json.py); DESK-77: lockfile NuGet existe por
        # projeto em desktop/ (contrato em test_lockfile_nuget.py),
        # nunca um packages.lock.json solto na raiz.
        for absent in ('requirements.txt', 'package.json',
                       'packages.lock.json', 'Pipfile', 'pyproject.toml'):
            self.assertFalse((ROOT / absent).exists(), absent)

    def test_declared_gaps_stay_declared(self):
        for marker in ('SEC-01A', 'Evergreen', 'Inno Setup', 'EICAR-Test-File',
                       'System.CodeDom', 'global.json', 'Lacuna'):
            self.assertIn(marker, DOC)

    def test_notices_embed_full_texts_and_refuse_unknown(self):
        deps = {'libraries': {
            'Microsoft.Web.WebView2/1.0.4314.35': {'type': 'package'},
            'Microsoft.Web.WebView2.Wpf/1.0.4314.35': {'type': 'reference'},
            'System.Management/10.0.15': {'type': 'package'},
            'runtimepack.Microsoft.NETCore.App.Runtime.win-x64/10.0.16': {'type': 'runtimepack'},
            'runtimepack.Microsoft.WindowsDesktop.App.Runtime.win-x64/10.0.16': {'type': 'runtimepack'},
            'SentinelCore/1.0.0': {'type': 'project'}}}
        entries = [('SentinelCore.deps.json', json.dumps(deps).encode()),
                   ('System.CodeDom.dll', b'fixture')]
        notices = p.notices_text(entries, 'v0.1.0-rc.7').decode('utf-8')
        self.assertIn('BSD-3-Clause', notices)
        self.assertIn('Redistribution and use in source and binary forms', notices)
        self.assertIn('The MIT License (MIT)', notices)
        self.assertIn('Copyright (c) Microsoft Corporation', notices)
        self.assertIn('.NET Foundation and Contributors', notices)
        self.assertIn('system.codedom (transitivo, arquivo System.CodeDom.dll)', notices)
        self.assertNotIn('nao estao incluidos', notices)
        unknown = {'libraries': {'Pacote.Desconhecido/1.0.0': {'type': 'package'}}}
        with self.assertRaisesRegex(ValueError, 'not inventoried'):
            p.notices_text([('SentinelCore.deps.json', json.dumps(unknown).encode())])
        drifted = {'libraries': {'System.Management/99.0.0': {'type': 'package'}}}
        with self.assertRaisesRegex(ValueError, 'version not inventoried'):
            p.notices_text([('SentinelCore.deps.json', json.dumps(drifted).encode())])


if __name__ == '__main__':
    unittest.main()
