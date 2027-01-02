import hashlib
import json
from pathlib import Path
import sys
import tempfile
import unittest
from unittest.mock import patch
import zipfile

sys.path.insert(0, str(Path(__file__).resolve().parents[1] / 'tools'))
import installer_user as i
import package_desktop_private as p


class PerUserInstallerTests(unittest.TestCase):
    def setUp(self):
        tmp = tempfile.TemporaryDirectory()
        self.addCleanup(tmp.cleanup)
        self.root = Path(tmp.name).resolve()
        published = self.root / 'publish'
        published.mkdir()
        for name in p.REQUIRED | {'WebView2Loader.dll'}:
            (published / name).write_bytes(name.encode())
        nested = published / 'runtimes/win-x64/native'
        nested.mkdir(parents=True)
        (nested / 'native.dll').write_bytes(b'native fixture')
        self.zip_path = self.root / p.ARCHIVE
        p.create_archive(published, self.zip_path)
        self.output = self.root / 'instalador'

    def test_generates_closed_manifest_and_per_user_script(self):
        report = i.generate(self.zip_path, self.output)
        manifest = json.loads((self.output / i.INSTALLER_MANIFEST).read_text())
        script = (self.output / i.SCRIPT).read_text()
        readme = (self.output / i.INSTALLER_README).read_text()
        self.assertEqual(manifest['scope'], 'per_user_no_admin')
        self.assertEqual(manifest['destination'], i.DESTINATION)
        self.assertEqual(manifest['uninstall_entry'], i.UNINSTALL_KEY)
        self.assertTrue(all(value is False for value in manifest['forbidden'].values()))
        self.assertEqual(set(manifest['forbidden']), set(i.FORBIDDEN))
        payload = {str(path.relative_to(self.output / 'payload')).replace('\\', '/')
                   for path in (self.output / 'payload').rglob('*') if path.is_file()}
        self.assertEqual(payload, {f['path'] for f in manifest['files']})
        for entry in manifest['files']:
            data = (self.output / 'payload').joinpath(*entry['path'].split('/')).read_bytes()
            self.assertEqual(entry['size'], len(data))
            self.assertEqual(entry['sha256'], hashlib.sha256(data).hexdigest())
        self.assertIn('PrivilegesRequired=lowest', script)
        self.assertIn(r'DefaultDirName={localappdata}\Programs\SentinelCore', script)
        self.assertIn('DisableDirPage=yes', script)
        self.assertIn('Flags: unchecked', script)
        self.assertIn(r'{autoprograms}\SentinelCore', script)
        self.assertIn('Tasks: desktopicon', script)
        self.assertEqual(script.count('Source: "payload\\'), len(manifest['files']))
        self.assertIn('runtimes\\win-x64\\native', script)
        self.assertIn('WebView2', readme)
        self.assertIn('NAO baixa', readme)
        self.assertEqual(report['files'], len(manifest['files']))

    def test_script_has_no_elevation_service_task_or_signing(self):
        i.generate(self.zip_path, self.output)
        script = (self.output / i.SCRIPT).read_text().lower()
        for forbidden in ('privilegesrequired=admin', '[run]', '[registry]',
                          'schtasks', 'sc.exe', 'runas', 'signtool',
                          '{commonpf}', '{commonappdata}', 'hklm', 'path'):
            self.assertNotIn(forbidden, script)
        # DESK-78: o script declara o pin do compilador no cabecalho,
        # mas gerar nunca executa/baixa compilador algum.
        self.assertIn('inno setup 6.7.3', script)
        source = Path(i.__file__).read_text().lower()
        for forbidden in ('subprocess', 'signtool', 'urllib', 'requests'):
            self.assertNotIn(forbidden, source)

    def test_deterministic_generation(self):
        first = i.generate(self.zip_path, self.output)
        second_output = self.root / 'instalador-2'
        second = i.generate(self.zip_path, second_output)
        self.assertEqual(first, second)
        for name in (i.INSTALLER_MANIFEST, i.SCRIPT, i.INSTALLER_README):
            self.assertEqual((self.output / name).read_bytes(),
                             (second_output / name).read_bytes())

    def test_tampered_or_unclosed_zip_refused(self):
        tampered = self.root / 'tampered.zip'
        with zipfile.ZipFile(self.zip_path) as source, \
                zipfile.ZipFile(tampered, 'w') as target:
            for name in source.namelist():
                data = source.read(name)
                target.writestr(name, b'x' if name == 'SentinelCore.exe' else data)
        with self.assertRaises(ValueError):
            i.generate(tampered, self.output)
        self.assertFalse(self.output.exists())
        extra = self.root / 'extra.zip'
        with zipfile.ZipFile(self.zip_path) as source, \
                zipfile.ZipFile(extra, 'w') as target:
            for name in source.namelist():
                target.writestr(name, source.read(name))
            target.writestr('extra.dll', b'x')
        with self.assertRaises(ValueError):
            i.generate(extra, self.output)
        self.assertFalse(self.output.exists())

    def test_no_overwrite_and_consent_gate(self):
        self.output.mkdir()
        with self.assertRaises(FileExistsError):
            i.generate(self.zip_path, self.output)
        with patch.object(i, 'generate') as generate:
            self.assertEqual(i.main([]), 2)
            self.assertEqual(i.main(['--zip', str(self.zip_path),
                                     '--saida', str(self.root / 'x')]), 2)
            generate.assert_not_called()

class VersionedBetaInstallerTests(unittest.TestCase):
    setUp = PerUserInstallerTests.setUp
    def test_versioned_installer(self):
        z=self.root/'beta.zip'; p.create_archive(self.root/'publish',z,'v0.1.0-beta.1')
        report=i.generate(z,self.output,'v0.1.0-beta.1')
        m=json.loads((self.output/i.INSTALLER_MANIFEST).read_text()); script=(self.output/i.SCRIPT).read_text()
        self.assertEqual(report['version'],'v0.1.0-beta.1'); self.assertEqual(m['version'],'v0.1.0-beta.1'); self.assertEqual(m['status'],'beta_unsigned_public')
        self.assertIn('AppVersion=v0.1.0-beta.1',script); self.assertIn('SentinelCore-v0.1.0-beta.1-Setup-PerUser',script)
