import hashlib
import json
from pathlib import Path
import sys
import tempfile
import unittest
from unittest.mock import patch

sys.path.insert(0, str(Path(__file__).resolve().parents[1] / 'tools'))
import install_lifecycle as life
import installer_user as i
import package_desktop_private as p


def manifest(version, files):
    return {
        'schema': 1, 'status': 'candidate_unsigned_not_published',
        'scope': 'per_user_no_admin', 'destination': i.DESTINATION,
        'uninstall_entry': i.UNINSTALL_KEY, 'version': version,
        'webview2_runtime': p.WEBVIEW2,
        'forbidden': {name: False for name in i.FORBIDDEN},
        'files': [{'path': name, 'size': len(data),
                   'sha256': hashlib.sha256(data).hexdigest()}
                  for name, data in sorted(files.items())],
    }


class LifecycleTests(unittest.TestCase):
    def setUp(self):
        tmp = tempfile.TemporaryDirectory()
        self.addCleanup(tmp.cleanup)
        self.root = Path(tmp.name).resolve()
        self.files = {'SentinelCore.exe': b'exe', 'lib.dll': b'lib',
                      'runtimes/win-x64/native/native.dll': b'native'}
        self.manifest = manifest('v2.1.0-beta.1', self.files)
        self.manifest_path = self.root / 'MANIFESTO-INSTALADOR.json'
        self.manifest_path.write_text(json.dumps(self.manifest))
        self.install = self.root / 'install'
        for name, data in self.files.items():
            target = self.install.joinpath(*name.split('/'))
            target.parent.mkdir(parents=True, exist_ok=True)
            target.write_bytes(data)
        (self.install / life.FIXTURE_MARKER).write_text('fixture')

    def test_uninstall_removes_only_intact_manifest_preserves_data(self):
        (self.install / 'lib.dll').write_bytes(b'modificado pelo usuario')
        data = self.install / 'dados' / 'config.json'
        data.parent.mkdir()
        data.write_text('{"tema":"escuro"}')
        (self.install / 'runtimes/win-x64/native/native.dll').unlink()
        plan = life.apply_uninstall_fixture(self.install, self.manifest)
        self.assertEqual(plan['remove_only_manifest'], ['SentinelCore.exe'])
        self.assertEqual({e['path'] for e in plan['preserved']},
                         {'lib.dll', 'dados/config.json'})
        self.assertEqual(plan['missing'], ['runtimes/win-x64/native/native.dll'])
        self.assertFalse(plan['complete'])
        self.assertFalse((self.install / 'SentinelCore.exe').exists())
        self.assertEqual((self.install / 'lib.dll').read_bytes(),
                         b'modificado pelo usuario')
        self.assertTrue(data.exists())

    def test_uninstall_complete_and_marker_required(self):
        plan = life.apply_uninstall_fixture(self.install, self.manifest)
        self.assertTrue(plan['complete'])
        self.assertEqual([str(x.relative_to(self.install))
                          for x in self.install.rglob('*') if x.is_file()],
                         [life.FIXTURE_MARKER])
        (self.install / life.FIXTURE_MARKER).unlink()
        with self.assertRaises(ValueError):
            life.apply_uninstall_fixture(self.install, self.manifest)

    def test_update_forward_only_no_silent_downgrade(self):
        newer = manifest('v2.1.0', {**self.files, 'novo.dll': b'novo'})
        del newer['files'][1]  # lib.dll removido so via manifesto
        plan = life.plan_update(self.manifest, newer)
        self.assertEqual(plan['decision'], 'atualizar')
        self.assertEqual(plan['add'], ['novo.dll'])
        self.assertEqual(plan['remove_only_manifest'], ['lib.dll'])
        older = manifest('v2.0.0', self.files)
        refused = life.plan_update(newer, older)
        self.assertEqual((refused['decision'], refused['reason']),
                         ('recusado', 'downgrade-nunca-silencioso'))
        beta_older = manifest('v2.1.0-beta.2', self.files)
        self.assertEqual(life.plan_update(newer, beta_older)['decision'], 'recusado')
        same = life.plan_update(self.manifest, manifest('v2.1.0-beta.1', self.files))
        self.assertEqual(same['decision'], 'sem-acao')
        unknown = life.plan_update(self.manifest, manifest(None, self.files))
        self.assertEqual(unknown['reason'], 'versao-desconhecida-ou-nao-atribuida')

    def test_manifest_closed_and_version_format(self):
        loaded = life.load_manifest(self.manifest_path)
        self.assertEqual(loaded['version'], 'v2.1.0-beta.1')
        bad = manifest('2.1', self.files)
        self.manifest_path.write_text(json.dumps(bad))
        with self.assertRaises(ValueError):
            life.load_manifest(self.manifest_path)
        self.assertIsNone(life.parse_version('v2.1.0-beta.0'))
        self.assertLess(life.parse_version('v2.1.0-beta.9'),
                        life.parse_version('v2.1.0'))

    def test_installer_manifest_declares_lifecycle_and_cli_gate(self):
        entries = [(name, data) for name, data in sorted(self.files.items())]
        declared = i.installer_manifest(entries)
        self.assertIsNone(declared['version'])
        self.assertEqual(declared['lifecycle']['user_data'], 'preserved')
        self.assertIn('downgrade refused', i.render_script(declared))
        with patch.object(life, 'apply_uninstall_fixture') as apply:
            self.assertEqual(life.main([]), 2)
            self.assertEqual(life.main(['--manifesto', str(self.manifest_path)]), 2)
            apply.assert_not_called()
        source = Path(life.__file__).read_text().lower()
        for forbidden in ('subprocess', 'urllib', 'requests', 'shutil.rmtree'):
            self.assertNotIn(forbidden, source)
