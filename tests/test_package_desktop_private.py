import hashlib
import json
from pathlib import Path
import sys
import tempfile
import unittest
from unittest.mock import patch
import zipfile

sys.path.insert(0, str(Path(__file__).resolve().parents[1] / 'tools'))
import package_desktop_private as p


class PrivatePackageTests(unittest.TestCase):
    def setUp(self):
        tmp = tempfile.TemporaryDirectory()
        self.addCleanup(tmp.cleanup)
        self.root = Path(tmp.name).resolve()
        self.published = self.root / 'publish'
        self.published.mkdir()
        for name in p.REQUIRED | {'WebView2Loader.dll'}:
            (self.published / name).write_bytes(name.encode())
        self.target = self.root / p.ARCHIVE

    def test_archive_verifies_bytes_and_excludes_symbols(self):
        (self.published / 'SentinelCore.pdb').write_bytes(b'fixture')
        report = p.create_archive(self.published, self.target)
        with zipfile.ZipFile(self.target) as archive:
            self.assertEqual(set(archive.namelist()), p.REQUIRED | {'WebView2Loader.dll'} | p.GENERATED)
            self.assertEqual(archive.read('SentinelCore.exe'), b'SentinelCore.exe')
        self.assertEqual(report['sha256'], hashlib.sha256(self.target.read_bytes()).hexdigest())

    def test_preserves_known_runtime_notices_but_not_arbitrary_text(self):
        for name in ('LICENSE.TXT', 'THIRD-PARTY-NOTICES.TXT'):
            (self.published / name).write_bytes(b'upstream notice fixture')
        p.create_archive(self.published, self.target)
        with zipfile.ZipFile(self.target) as archive:
            self.assertEqual(archive.read('LICENSE.TXT'), b'upstream notice fixture')
            self.assertIn('THIRD-PARTY-NOTICES.TXT', archive.namelist())
        (self.published / 'private.txt').write_bytes(b'fixture')
        with self.assertRaises(ValueError):
            p.inventory(self.published)

    def test_missing_runtime_refuses_archive(self):
        (self.published / 'coreclr.dll').unlink()
        with self.assertRaises(ValueError):
            p.create_archive(self.published, self.target)
        self.assertFalse(self.target.exists())

    def test_refuses_private_data_and_lab_executables(self):
        for name in ('config.json', 'SentinelCore.ServiceLab.dll', 'ReadStatus.ps1', 'unexpected.exe'):
            candidate = self.published / name
            candidate.write_bytes(b'x')
            with self.assertRaises(ValueError):
                p.inventory(self.published)
            candidate.unlink()

    def test_refuses_unsafe_names_and_budget(self):
        candidate = self.published / 'bad name.dll'
        candidate.write_bytes(b'x')
        with self.assertRaises(ValueError):
            p.inventory(self.published)
        candidate.unlink()
        with patch.object(p, 'MAX_BYTES', 1), self.assertRaises(ValueError):
            p.inventory(self.published)
        with patch.object(p, 'MAX_FILES', 1), self.assertRaises(ValueError):
            p.inventory(self.published)

    def test_no_overwrite(self):
        self.target.write_bytes(b'old')
        with self.assertRaises(FileExistsError):
            p.create_archive(self.published, self.target)
        self.assertEqual(self.target.read_bytes(), b'old')

    def test_restore_consent_before_environment_or_build(self):
        with patch.object(p, 'build_private') as build, patch.object(p.shutil, 'which') as which:
            self.assertEqual(p.main([]), 2)
            build.assert_not_called()
            which.assert_not_called()

    def test_nested_runtime_and_link_refusal(self):
        (self.published / 'WebView2Loader.dll').unlink()
        nested = self.published / 'runtimes' / 'win-x64' / 'native'
        nested.mkdir(parents=True)
        (nested / 'WebView2Loader.dll').write_bytes(b'loader')
        self.assertIn('runtimes/win-x64/native/WebView2Loader.dll', [x[0] for x in p.inventory(self.published)])
        link = nested / 'alias.dll'
        try:
            link.symlink_to(self.published / 'SentinelCore.dll')
        except (OSError, NotImplementedError):
            return  # Windows may prohibit creating links; direct rejection covered elsewhere.
        with self.assertRaises(ValueError):
            p.inventory(self.published)

    def test_private_build_uses_isolated_sources_and_verified_output(self):
        calls = []
        project = self.root / p.PROJECT
        project.mkdir(parents=True)
        (project / 'source.cs').write_text('fixture')
        (self.root / 'desktop/SentinelCore.Core').mkdir()
        def invoke(command, work, timeout):
            calls.append(command)
            self.assertNotEqual(work, self.root)
            if command[-1] == '--version':
                return '10.0.404'
            self.assertEqual(command[1], 'publish')
            self.assertIn('--self-contained', command)
            self.assertIn('win-x64', command)
            self.assertTrue((work / p.PROJECT / 'obj/desktop-mock.html').exists())
            published = Path(command[-1])
            published.mkdir()
            for name in p.REQUIRED | {'WebView2Loader.dll'}:
                (published / name).write_bytes(name.encode())
            return ''
        with patch.object(p, 'invoke', side_effect=invoke), patch.object(p, 'render_desktop', return_value='<html>fixture</html>'):
            output, report = p.build_private(self.root, 'dotnet-fixture')
        self.assertEqual(len(calls), 2)
        self.assertFalse((project / 'obj').exists())
        self.assertEqual(output.parent, self.root / 'relatorios/desenvolvimento/pacotes-privados')
        self.assertEqual(json.loads((output / 'pacote_privado.json').read_text()), report)
        self.assertEqual(p.sha256_file(output / p.ARCHIVE), report['sha256'])
        self.assertEqual(report['status'], 'private_unsigned_not_for_distribution')
        self.assertEqual(list(output.glob('*.partial')), [])

    def test_wrong_architecture_loader_and_config_refused(self):
        (self.published / 'WebView2Loader.dll').unlink()
        nested = self.published / 'runtimes/win-x86/native'
        nested.mkdir(parents=True)
        (nested / 'WebView2Loader.dll').write_bytes(b'fixture')
        with self.assertRaises(ValueError):
            p.inventory(self.published)
        (self.published / 'WebView2Loader.dll').write_bytes(b'fixture')
        (self.published / 'private.config').write_bytes(b'fixture')
        with self.assertRaises(ValueError):
            p.inventory(self.published)


class PortableHardeningTests(unittest.TestCase):
    setUp = PrivatePackageTests.setUp
    def test_manifest_closed_hashes_and_webview2_declared(self):
        report = p.create_archive(self.published, self.target)
        with zipfile.ZipFile(self.target) as archive:
            manifest = json.loads(archive.read(p.MANIFEST))
            license_text = archive.read(p.LICENSE)
            notice_text = archive.read(p.NOTICE)
            readme = archive.read(p.README).decode('utf-8')
            self.assertEqual({f['path'] for f in manifest['files']},
                             set(archive.namelist()) - {p.MANIFEST})
            for entry in manifest['files']:
                data = archive.read(entry['path'])
                self.assertEqual(entry['size'], len(data))
                self.assertEqual(entry['sha256'], hashlib.sha256(data).hexdigest())
        self.assertEqual(manifest['webview2_runtime'], p.WEBVIEW2)
        self.assertEqual(report['webview2_runtime'], p.WEBVIEW2)
        self.assertIn('WebView2', readme)
        self.assertIn('NAO baixa', readme)
        self.assertIn('nao e assinado', readme)
        self.assertEqual(report['inventory'], sorted(report['inventory']))

    def test_reproducible_bytes_despite_mtime(self):
        import os
        first = p.create_archive(self.published, self.target)
        for path in self.published.iterdir():
            os.utime(path, (123456789, 123456789))
        second_target = self.root / 'second.zip'
        second = p.create_archive(self.published, second_target)
        self.assertEqual(first['sha256'], second['sha256'])

    def test_unexpected_directory_and_generated_collision_refused(self):
        stray = self.published / 'cache'
        stray.mkdir(); (stray / 'x.dll').write_bytes(b'x')
        with self.assertRaises(ValueError):
            p.inventory(self.published)
        import shutil; shutil.rmtree(stray)
        (self.published / p.MANIFEST).write_bytes(b'{}')
        with self.assertRaises(ValueError):
            p.inventory(self.published)

    def test_omits_paired_documentation_xml_but_refuses_arbitrary_xml(self):
        # DESK-21-FIX1: publish emits package XML documentation beside its DLL
        # (e.g. Microsoft.Web.WebView2.Core.xml); omit only that closed class.
        for name in ('Microsoft.Web.WebView2.Core.xml', 'Microsoft.Web.WebView2.Wpf.xml',
                     'System.Management.xml'):
            (self.published / name).write_bytes(b'<doc>fixture</doc>')
        report = p.create_archive(self.published, self.target)
        self.assertFalse(any(name.endswith('.xml') for name in report['inventory']))
        with zipfile.ZipFile(self.target) as archive:
            self.assertFalse(any(name.endswith('.xml') for name in archive.namelist()))
        arbitrary = self.published / 'private.xml'
        arbitrary.write_bytes(b'<doc>fixture</doc>')
        with self.assertRaises(ValueError):
            p.inventory(self.published)
        arbitrary.unlink()
        nested = self.published / 'pt-BR'
        nested.mkdir()
        (nested / 'SentinelCore.xml').write_bytes(b'<doc>fixture</doc>')
        with self.assertRaises(ValueError):
            p.inventory(self.published)

    def test_deterministic_publish_and_third_party_notices(self):
        # DESK-21-FIX2: pacote21a2 showed SentinelCore.dll differing only by
        # PE timestamp/MVID/debug PDB path with the random sc-private-* temp
        # dir, and notices=[] in the package. Publish must be deterministic
        # with no debug path, and notices must be generated into the ZIP.
        deps = {'libraries': {
            'Microsoft.Web.WebView2/1.0.4314.35': {'type': 'package'},
            'System.Management/10.0.15': {'type': 'package'},
            'runtimepack.Microsoft.NETCore.App.Runtime.win-x64/10.0.16': {'type': 'runtimepack'},
            'SentinelCore/1.0.0': {'type': 'project'}}}
        (self.published / 'SentinelCore.deps.json').write_text(json.dumps(deps))
        report = p.create_archive(self.published, self.target)
        self.assertEqual(report['notices'], [p.NOTICES, p.LICENSE, p.NOTICE])
        with zipfile.ZipFile(self.target) as archive:
            notices = archive.read(p.NOTICES).decode('utf-8')
            manifest = json.loads(archive.read(p.MANIFEST))
            license_text = archive.read(p.LICENSE)
            notice_text = archive.read(p.NOTICE)
        self.assertIn('Microsoft.Web.WebView2/1.0.4314.35 (package)', notices)
        self.assertIn('System.Management/10.0.15 (package)', notices)
        self.assertIn('runtimepack.Microsoft.NETCore.App.Runtime.win-x64/10.0.16', notices)
        self.assertNotIn('SentinelCore/1.0.0', notices)
        self.assertIn('SEC-01A', notices)
        self.assertIn('nao e para distribuicao', notices)
        self.assertEqual(manifest['third_party_notices'], p.NOTICES)
        self.assertIn(p.NOTICES, {f['path'] for f in manifest['files']})
        self.assertEqual(manifest['license'], p.LICENSE)
        self.assertEqual(manifest['notice'], p.NOTICE)
        self.assertIn(b'Apache License', license_text)
        self.assertIn(b'Public distribution', notice_text)
        # Generated notices collision is refused like manifest/readme.
        (self.published / p.NOTICES).write_bytes(b'fixture')
        with self.assertRaises(ValueError):
            p.inventory(self.published)
        (self.published / p.NOTICES).unlink()
        # Deterministic publish arguments, captured via the isolated build.
        calls = []
        project = self.root / p.PROJECT
        project.mkdir(parents=True)
        (project / 'source.cs').write_text('fixture')
        (self.root / 'desktop/SentinelCore.Core').mkdir()
        def invoke(command, work, timeout):
            calls.append((command, work))
            if command[-1] == '--version':
                return '10.0.404'
            published = Path(command[-1])
            published.mkdir()
            for name in p.REQUIRED | {'WebView2Loader.dll'}:
                (published / name).write_bytes(name.encode())
            return ''
        with patch.object(p, 'invoke', side_effect=invoke), patch.object(p, 'render_desktop', return_value='<html>fixture</html>'):
            p.build_private(self.root, 'dotnet-fixture')
        publish, work = calls[1]
        for flag in ('-p:Deterministic=true', '-p:ContinuousIntegrationBuild=true',
                     '-p:DebugType=none', '-p:DebugSymbols=false'):
            self.assertIn(flag, publish)
        self.assertIn('-p:PathMap={}=/_/sentinelcore'.format(work), publish)

class VersionedBetaPackageTests(unittest.TestCase):
    setUp = PrivatePackageTests.setUp
    def test_versioned_manifest_and_readme(self):
        report=p.create_archive(self.published,self.target,'v0.1.0-beta.1')
        self.assertEqual(report['version'],'v0.1.0-beta.1')
        with zipfile.ZipFile(self.target) as z:
            m=json.loads(z.read(p.MANIFEST)); self.assertEqual(m['version'],'v0.1.0-beta.1'); self.assertEqual(m['status'],'beta_unsigned_public')
            self.assertIn('v0.1.0-beta.1',z.read(p.README).decode())
        with self.assertRaises(ValueError): p.checked_version('0.1')
