"""DESK-78: pin de versao/licenca do Inno Setup, fail-closed.

Fecha a lacuna da DESK-72/75/76/77: so a edicao oficial 6.7.3 pode
compilar o SentinelCore.iss, provada por hash/tamanho dos arquivos
que participam da compilacao, VERSIONINFO real (FileVersion 0.0.0.0
declarado) e Authenticode do publicador. ISCC ausente/divergente
recusa deterministicamente e nada e baixado. Gerar o .iss, compilar
e publicar seguem gates separados. Limites em docs/INNO_SETUP_PIN.md.
"""
import hashlib
import json
from pathlib import Path
import re
import sys
import tempfile
import unittest
from unittest.mock import patch

ROOT = Path(__file__).resolve().parents[1]
sys.path.insert(0, str(ROOT / 'tools'))
import inno_setup_pin as pin
import installer_user as installer

DOC = (ROOT / 'docs/INNO_SETUP_PIN.md').read_text(encoding='utf-8')
LICENCAS = (ROOT / 'docs/LICENCAS_TERCEIROS.md').read_text(encoding='utf-8')
CHANGELOG = (ROOT / 'CHANGELOG.md').read_text(encoding='utf-8')

GOOD_METADATA = dict(pin.EXPECTED_VERSIONINFO,
                     SignatureStatus='Valid',
                     SignerSubject=pin.EXPECTED_SIGNER_SUBJECT,
                     SignerThumbprint=pin.EXPECTED_SIGNER_THUMBPRINT)


def fixture_install(root):
    """Instalacao fixture com pin proprio (hashes reais dos bytes)."""
    files = {}
    for name in pin.PINNED_FILES:
        data = ('fixture-' + name).encode()
        (root / name).write_bytes(data)
        files[name] = (len(data), hashlib.sha256(data).hexdigest())
    return files


class InnoSetupPinContractTests(unittest.TestCase):
    def test_pin_is_closed_and_matches_docs_and_license(self):
        self.assertEqual(pin.VERSION, '6.7.3')
        self.assertEqual(set(pin.PINNED_FILES), {
            'ISCC.exe', 'ISCmplr.dll', 'Setup.e32',
            'SetupCustomStyle.e32', 'SetupLdr.e32', 'islzma.dll',
            'islzma32.exe', 'islzma64.exe', 'Default.isl',
            'license.txt'})
        for name, (size, digest) in pin.PINNED_FILES.items():
            self.assertIn('`{}` | {} | `{}`'.format(name, size, digest),
                          DOC, name)
        self.assertEqual(pin.EXPECTED_VERSIONINFO['FileVersion'], '0.0.0.0')
        self.assertEqual(pin.EXPECTED_VERSIONINFO['ProductVersion'],
                         '0.0.0.0')
        for marker in (pin.EXPECTED_SIGNER_SUBJECT,
                       pin.EXPECTED_SIGNER_THUMBPRINT, 'jrsoftware.org',
                       'JRSoftware.InnoSetup', 'Default.isl',
                       'BrazilianPortuguese.isl', 'ISPP',
                       'Gerar o `.iss` ≠ compilar ≠ publicar',
                       'Nada é baixado'):
            self.assertIn(marker, DOC, marker)
        license_path = (ROOT / 'docs/licencas-terceiros' /
                        pin.LICENSE_FILE)
        data = license_path.read_bytes()
        self.assertEqual(len(data), pin.LICENSE_SIZE)
        self.assertEqual(hashlib.sha256(data).hexdigest(),
                         pin.LICENSE_SHA256)
        self.assertEqual(pin.PINNED_FILES['license.txt'],
                         (pin.LICENSE_SIZE, pin.LICENSE_SHA256))
        # Bytes exatos da edicao: CRLF e sem newline final.
        self.assertIn(b'\r\n', data)
        self.assertNotIn(b'\n', data.replace(b'\r\n', b''))
        self.assertFalse(data.endswith(b'\n'))
        self.assertIn(b'Inno Setup License', data)
        self.assertIn(b'Jordan Russell', data)

    def test_inventory_and_changelog_close_the_gap(self):
        self.assertIn('6.7.3 oficial pinada (DESK-78)', LICENCAS)
        self.assertNotIn('não fixada em lugar nenhum', LICENCAS)
        self.assertIn(pin.LICENSE_FILE, LICENCAS)
        self.assertIn(pin.LICENSE_SHA256, LICENCAS)
        self.assertIn('DESK-78', CHANGELOG)
        self.assertIn('docs/INNO_SETUP_PIN.md', CHANGELOG)
        for path in ('docs/SDK_GLOBAL_JSON.md', 'docs/LOCKFILE_NUGET.md',
                     'docs/PIPELINE_UNICO.md'):
            self.assertIn('DESK-78', (ROOT / path).read_text(
                encoding='utf-8'), path)

    def test_declaration_and_script_compatibility(self):
        declaration = pin.declaration()
        self.assertEqual(declaration['version'], '6.7.3')
        self.assertEqual(declaration['iscc_sha256'],
                         pin.PINNED_FILES['ISCC.exe'][1])
        manifest = installer.installer_manifest(
            [('SentinelCore.exe', b'fixture')])
        self.assertEqual(manifest['inno_setup'], declaration)
        script = installer.render_script(manifest)
        self.assertIn('Inno Setup 6.7.3', script)
        self.assertIn('WizardStyle=modern', script)
        self.assertIn('Compression=lzma2', script)
        self.assertIn('PrivilegesRequired=lowest', script)
        sections = re.findall(r'^\[(\w+)\]', script, re.M)
        self.assertEqual(sections, ['Setup', 'Tasks', 'Files', 'Icons'])
        self.assertNotIn('Languages', sections)
        self.assertNotRegex(script, r'(?m)^#')
        self.assertNotIn('.isl', script.split('[Setup]')[1])

    def test_no_download_or_compile_in_pin_tool(self):
        source = Path(pin.__file__).read_text(encoding='utf-8').lower()
        for forbidden in ('urllib', 'requests', 'invoke-webrequest',
                          'winget install', 'start-process',
                          'http.client', 'socket'):
            self.assertNotIn(forbidden, source, forbidden)
        # Sem a flag explicita, nada roda.
        self.assertEqual(pin.main([]), 2)
        self.assertEqual(pin.main(['--iscc', 'x']), 2)


class InnoSetupVerifyTests(unittest.TestCase):
    def setUp(self):
        tmp = tempfile.TemporaryDirectory()
        self.addCleanup(tmp.cleanup)
        self.root = Path(tmp.name).resolve()
        self.files = fixture_install(self.root)
        patcher = patch.object(pin, 'PINNED_FILES', self.files)
        patcher.start()
        self.addCleanup(patcher.stop)
        self.iscc = self.root / 'ISCC.exe'

    def verify(self, **kwargs):
        kwargs.setdefault('metadata_reader', lambda path: GOOD_METADATA)
        return pin.verify(str(self.iscc), environ={}, **kwargs)

    def test_fixture_install_verifies(self):
        report = self.verify()
        self.assertEqual(report['version'], '6.7.3')
        self.assertEqual(set(report['files']), set(self.files))

    def test_absent_iscc_refused_without_download(self):
        with self.assertRaisesRegex(ValueError, 'nao encontrado'):
            pin.verify(str(self.root / 'nada' / 'ISCC.exe'), environ={},
                       metadata_reader=lambda path: GOOD_METADATA)
        with self.assertRaisesRegex(ValueError, 'nao encontrado'):
            pin.verify(environ={}, metadata_reader=lambda p: GOOD_METADATA)
        # Explicito ausente nao cai para instalacao valida existente.
        with self.assertRaisesRegex(ValueError, 'nao encontrado'):
            pin.verify(str(self.root / 'nada' / 'ISCC.exe'),
                       environ={'LOCALAPPDATA': str(self.root)},
                       metadata_reader=lambda p: GOOD_METADATA)

    def test_divergent_or_missing_file_refused(self):
        (self.root / 'Setup.e32').write_bytes(b'adulterado')
        with self.assertRaisesRegex(ValueError, 'divergencia do pin'):
            self.verify()
        fixture_install(self.root)
        (self.root / 'Default.isl').unlink()
        with self.assertRaisesRegex(ValueError, 'ausente'):
            self.verify()

    def test_divergent_metadata_or_signature_refused(self):
        for field, bad in (('FileVersion', '6.7.3'),
                           ('CompanyName', 'Outro'),
                           ('SignatureStatus', 'NotSigned'),
                           ('SignerSubject', 'CN=Outro'),
                           ('SignerThumbprint', '00')):
            metadata = dict(GOOD_METADATA, **{field: bad})
            with self.assertRaises(ValueError, msg=field):
                self.verify(metadata_reader=lambda p, m=metadata: m)

    def test_candidate_order_closed_and_no_fallthrough(self):
        environ = {'LOCALAPPDATA': r'C:\Users\x\AppData\Local',
                   'ProgramFiles(x86)': r'C:\Program Files (x86)',
                   'ProgramFiles': r'C:\Program Files',
                   'PATH': r'C:\qualquer'}
        candidates = [str(c) for c in pin.candidate_paths(
            r'D:\explicito\ISCC.exe', environ)]
        self.assertEqual(candidates[0], r'D:\explicito\ISCC.exe')
        self.assertTrue(any('Programs' in c for c in candidates))
        self.assertFalse(any('qualquer' in c for c in candidates))
        # Candidato explicito divergente nao cai para o proximo valido.
        bad = self.root / 'bad'
        bad.mkdir()
        fixture_install(bad)
        (bad / 'ISCC.exe').write_bytes(b'outro compilador')
        with patch.dict('os.environ', {}, clear=True):
            with self.assertRaisesRegex(ValueError, 'divergencia'):
                pin.verify(str(bad / 'ISCC.exe'),
                           environ={'LOCALAPPDATA': str(self.root.parent)},
                           metadata_reader=lambda p: GOOD_METADATA)


if __name__ == '__main__':
    unittest.main()
