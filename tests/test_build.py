"""Exercise the legacy generator without executing any generated command."""
from contextlib import redirect_stderr, redirect_stdout
import io
from pathlib import Path
import shutil
import subprocess
import sys
import tempfile
import unittest

ROOT = Path(__file__).resolve().parents[1]
sys.path.insert(0, str(ROOT / 'tools'))
import build


class BuildTests(unittest.TestCase):
    def setUp(self):
        self.temp = tempfile.TemporaryDirectory()
        self.addCleanup(self.temp.cleanup)
        self.root = Path(self.temp.name)
        shutil.copytree(ROOT / 'src', self.root / 'src')

    def cli(self, *args):
        out, err = io.StringIO(), io.StringIO()
        with redirect_stdout(out), redirect_stderr(err):
            code = build.main(list(args), self.root)
        return code, out.getvalue(), err.getvalue()

    def snapshot(self):
        return {p.name: (p.read_bytes(), p.stat().st_mtime_ns)
                for p in self.root.iterdir() if p.is_file()}

    def test_render_matches_versioned_artifacts_and_encoding(self):
        artifacts = build.render_artifacts(self.root)
        self.assertEqual(set(artifacts), {'StationCare.ps1', 'StationCare.bat', 'StationCare_Automatico.bat'})
        for name, data in artifacts.items():
            with self.subTest(name=name):
                self.assertEqual(data, (ROOT / name).read_bytes())
                self.assertNotIn(b'\n', data.replace(b'\r\n', b''))
                self.assertEqual(data.startswith(b'\xef\xbb\xbf'), name.endswith('.ps1'))

    def test_display_identity_preserves_legacy_version(self):
        artifacts = build.render_artifacts(self.root)
        motor = artifacts['StationCare.ps1'].decode('utf-8-sig')
        self.assertIn("$Global:SCNome   = 'SentinelCore'", motor)
        self.assertIn("$Global:SCVersao = '2.0.0'", motor)
        self.assertIn('<title>SentinelCore — painel legado</title>', motor)
        self.assertIn('<b>SentinelCore</b><span>Painel legado</span>', motor)
        self.assertIn('$Global:SCNome v$Global:SCVersao', motor)

    def test_launcher_branding_preserves_legacy_targets(self):
        artifacts = build.render_artifacts(self.root)
        self.assertEqual(set(artifacts), {'StationCare.ps1', 'StationCare.bat', 'StationCare_Automatico.bat'})
        interactive = artifacts['StationCare.bat'].decode('ascii')
        automatic = artifacts['StationCare_Automatico.bat'].decode('ascii')
        self.assertIn('title SentinelCore - Painel legado', interactive)
        self.assertIn('title SentinelCore - Manutencao automatica', automatic)
        self.assertIn('-File "%~dp0StationCare.ps1" %*', interactive)
        self.assertIn('-File "%~dp0StationCare.ps1" -Automatico %*', automatic)
        self.assertIn('exit /b %errorlevel%', automatic)
        self.assertIn("if ($Automatico) { Write-Host 'Modo automatico suspenso durante FND-05A.'; exit 3 }",
                      artifacts['StationCare.ps1'].decode('utf-8-sig'))

    def test_line_endings_and_repeat_render_are_stable(self):
        original = build.render_artifacts(self.root)
        for p in (self.root / 'src').iterdir():
            if p.is_file() and p.suffix in ('.html', '.ps1'):
                data = p.read_bytes().replace(b'\r\n', b'\n')
                p.write_bytes(data.replace(b'\n', b'\r\n'))
        self.assertEqual(original, build.render_artifacts(self.root))
        self.assertEqual(original, build.render_artifacts(self.root))

    def test_check_success_is_read_only(self):
        self.assertEqual(self.cli()[0], 0)
        before = self.snapshot()
        self.assertEqual(self.cli('--check'), (0, 'BUILD_CHECK_OK\n', ''))
        self.assertEqual(before, self.snapshot())

    def test_check_missing_does_not_create_outputs(self):
        code, out, err = self.cli('--check')
        self.assertEqual(code, 1)
        self.assertNotIn('BUILD_CHECK_OK', out)
        for name in build.render_artifacts(self.root):
            self.assertIn(name, err)
        self.assertEqual(self.snapshot(), {})

    def test_check_stale_outputs_preserved_then_explicit_build_repairs(self):
        self.assertEqual(self.cli()[0], 0)
        for name in build.render_artifacts(self.root):
            with self.subTest(name=name):
                (self.root / name).write_bytes(b'stale')
                before = self.snapshot()
                code, out, err = self.cli('--check')
                self.assertEqual(code, 1)
                self.assertNotIn('BUILD_CHECK_OK', out)
                self.assertIn(name, err)
                self.assertEqual(before, self.snapshot())
                self.assertEqual(self.cli()[0], 0)
                self.assertEqual(self.cli('--check')[0], 0)

    def test_invalid_lease_anchor_preserves_existing_outputs(self):
        self.assertEqual(self.cli()[0], 0)
        before = self.snapshot()
        p = self.root / 'src/01_base.ps1'
        p.write_bytes(p.read_bytes().replace(b'$scOwnedLease = $null', b'$scOwnedLease = $false', 1))
        self.assertEqual(self.cli()[0], 1)
        self.assertEqual(self.cli('--check')[0], 1)
        self.assertEqual(before, self.snapshot())

    def test_invalid_here_string_rejected_even_with_python_optimization(self):
        self.assertEqual(self.cli()[0], 0)
        before = self.snapshot()
        p = self.root / 'src/ui.html'
        with p.open('ab') as stream:
            stream.write(b"\n'@\n")
        result = subprocess.run([sys.executable, '-O', '-c',
                                 'import sys; from pathlib import Path; sys.path.insert(0, sys.argv[1]); import build; sys.exit(build.main([], Path(sys.argv[2])))',
                                 str(ROOT / 'tools'), str(self.root)], capture_output=True, timeout=30)
        self.assertEqual(result.returncode, 1)
        self.assertIn(b'here-string terminator', result.stderr)
        self.assertEqual(before, self.snapshot())


if __name__ == '__main__':
    unittest.main()
