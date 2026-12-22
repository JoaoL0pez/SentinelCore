import sys
import tempfile
import unittest
from pathlib import Path
from unittest.mock import patch

sys.path.insert(0, str(Path(__file__).resolve().parents[1] / 'tools'))
import check_desktop_build as c
from contexto_integridade import DESKTOP_EXE


class DesktopReproTests(unittest.TestCase):
    def setUp(self):
        td = tempfile.TemporaryDirectory()
        self.addCleanup(td.cleanup)
        self.root = Path(td.name).resolve()
        for relative in c.SOURCE_DIRS:
            p = self.root / relative
            p.mkdir(parents=True)
            (p / 'source.cs').write_bytes(b'source')
            for name in ('bin', 'obj'):
                (p / name).mkdir()
                (p / name / 'stale').write_bytes(b'stale')

    def test_two_clean_builds_same_path_and_ordinary_output_preserved(self):
        calls = []
        def build(work):
            calls.append(work)
            for relative in c.SOURCE_DIRS:
                self.assertEqual((work / relative / 'source.cs').read_bytes(), b'source')
                self.assertFalse((work / relative / 'bin').exists())
                self.assertFalse((work / relative / 'obj').exists())
                (work / relative / 'bin').mkdir()
            # A later change of ordinary sources must not change the saved snapshot.
            (self.root / c.PROJECT / 'source.cs').write_bytes(b'changed')
            return '10.0.100', 'a' * 64
        with patch.object(c, 'build_once', build):
            self.assertEqual(c.compare(self.root), ('10.0.100', 'a' * 64))
        self.assertEqual(len(calls), 2)
        self.assertEqual(calls[0], calls[1])
        self.assertFalse(calls[0].exists())
        self.assertEqual((self.root / c.PROJECT / 'bin/stale').read_bytes(), b'stale')
        self.assertEqual((self.root / c.PROJECT / 'obj/stale').read_bytes(), b'stale')

    def test_different_hash_or_sdk_rejected(self):
        for second in (('10.0.100', 'b' * 64), ('10.0.101', 'a' * 64)):
            with self.subTest(second=second), patch.object(c, 'build_once',
                    side_effect=[('10.0.100', 'a' * 64), second]):
                with self.assertRaisesRegex(ValueError, 'Desktop builds differ'):
                    c.compare(self.root)

    def test_failed_build_not_retried_or_approved(self):
        with patch.object(c, 'build_once', side_effect=ValueError('build failed')) as build:
            with self.assertRaisesRegex(ValueError, 'build failed'):
                c.compare(self.root)
            self.assertEqual(build.call_count, 1)
            self.assertFalse(build.call_args.args[0].exists())

    def test_missing_source_rejected(self):
        with self.assertRaisesRegex(ValueError, 'Invalid source directory'):
            c.compare(self.root / 'missing')

    def test_build_renders_resource_and_hashes_complete_bundle(self):
        work = self.root / 'isolated'
        c.copy_sources(self.root, work)
        commands = []
        def invoke(command, root, timeout):
            commands.append((command, timeout))
            self.assertEqual(root, work)
            if command[-1] == '--version':
                return '10.0.100'
            self.assertIn('--disable-build-servers', command)
            self.assertEqual((root / c.PROJECT / 'obj/desktop-mock.html').read_text(), 'fixture')
            output = (root / DESKTOP_EXE).parent
            output.mkdir(parents=True)
            for name in ('SentinelCore.exe', 'SentinelCore.dll', 'SentinelCore.deps.json',
                         'SentinelCore.runtimeconfig.json', 'System.Management.dll'):
                (output / name).write_bytes(name.encode())
            return ''
        with patch.object(c, 'render_desktop', return_value='fixture'), patch.object(c, 'invoke', invoke):
            sdk, digest = c.build_once(work)
        self.assertEqual(sdk, '10.0.100')
        self.assertEqual(digest, c.desktop_bundle_hash(work))
        self.assertEqual([t for _, t in commands], [15, 120])
        ((work / DESKTOP_EXE).parent / 'extra.dll').write_bytes(b'changed')
        self.assertNotEqual(digest, c.desktop_bundle_hash(work))

    def test_build_missing_bundle_and_wrong_sdk_denied(self):
        work = self.root / 'isolated'
        c.copy_sources(self.root, work)
        with patch.object(c, 'invoke', return_value='9.0.100') as invoke:
            with self.assertRaisesRegex(ValueError, 'Expected .NET 10'):
                c.build_once(work)
            self.assertEqual(invoke.call_count, 1)
        with patch.object(c, 'invoke', return_value='10.0.100'), patch.object(c, 'render_desktop', return_value='fixture'):
            with self.assertRaisesRegex(ValueError, 'Incomplete or invalid'):
                c.build_once(work)


if __name__ == '__main__':
    unittest.main()
