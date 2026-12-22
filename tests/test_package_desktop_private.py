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
            self.assertEqual(set(archive.namelist()), p.REQUIRED | {'WebView2Loader.dll'})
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
