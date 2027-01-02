"""SVC-01H: build provenance; all subprocesses are simulated here."""
import hashlib
import json
from pathlib import Path
import sys
import tempfile
import unittest
from unittest.mock import patch

sys.path.insert(0, str(Path(__file__).resolve().parents[1] / 'tools'))
import check_service_lab_build as c
import contexto_integridade as ci
import registrar_validacao as registrar
import validar_projeto as v


def bundle(root, copied=False):
    folder = root / (ci.SERVICE_TEST_OUTPUT if copied else ci.SERVICE_OUTPUT)
    folder.mkdir(parents=True, exist_ok=True)
    for name in ci.SERVICE_REQUIRED:
        (folder / name).write_bytes(name.encode())
    return folder


class ServiceBuildTests(unittest.TestCase):
    def setUp(self):
        temp = tempfile.TemporaryDirectory()
        self.addCleanup(temp.cleanup)
        self.root = Path(temp.name).resolve()
        for source in c.SOURCE_DIRS:
            directory = self.root / source
            directory.mkdir(parents=True)
            (directory / 'source.cs').write_text('fixture')
            (directory / 'obj').mkdir()
            (directory / 'obj' / 'stale').write_text('stale')

    def test_complete_copy_and_nested_changes(self):
        original, copy = bundle(self.root), bundle(self.root, True)
        digest = ci.service_bundle_hash(self.root)
        self.assertEqual(len(digest), 64)
        self.assertEqual(digest, ci.service_bundle_hash(self.root, True))
        for directory in (original, copy):
            (directory / 'nested').mkdir()
            (directory / 'nested' / 'extra.dll').write_bytes(b'x')
        self.assertNotEqual(digest, ci.service_bundle_hash(self.root))
        self.assertEqual(ci.service_bundle_hash(self.root), ci.service_bundle_hash(self.root, True))
        (copy / 'nested' / 'extra.dll').write_bytes(b'y')
        self.assertNotEqual(ci.service_bundle_hash(self.root), ci.service_bundle_hash(self.root, True))

    def test_missing_required_artifacts_denied(self):
        directory = bundle(self.root)
        for name in ci.SERVICE_REQUIRED:
            path = directory / name
            path.unlink()
            self.assertIsNone(ci.service_bundle_hash(self.root))
            path.write_bytes(name.encode())
        self.assertIsNone(ci.service_bundle_hash(self.root, True))

    def test_extra_stale_copy_denied(self):
        bundle(self.root)
        copy = bundle(self.root, True)
        (copy / 'stale.dll').write_bytes(b'old')
        with patch.object(c, 'compare', return_value=('10.0.404', 'a'*64)), patch.object(c, 'sdk_version', return_value='10.0.404'), patch.object(c, 'build'):
            with self.assertRaisesRegex(ValueError, 'divergent copied'):
                c.verify(self.root)

    def test_isolated_rebuilds_same_path_no_ordinary_mutation(self):
        paths = []
        ordinary = bundle(self.root)
        original = ci.service_bundle_hash(self.root)
        def build(work, project):
            paths.append(work)
            self.assertEqual(project, ci.SERVICE_PROJECT)
            for source in c.SOURCE_DIRS:
                self.assertEqual((work / source / 'source.cs').read_text(), 'fixture')
                self.assertFalse((work / source / 'obj').exists())
            bundle(work)
            (self.root / c.SOURCE_DIRS[0] / 'source.cs').write_text('changed')
        with patch.object(c, 'sdk_version', return_value='10.0.404'), patch.object(c, 'build', build):
            self.assertEqual(c.compare(self.root), ('10.0.404', original))
        self.assertEqual(len(paths), 2)
        self.assertEqual(paths[0], paths[1])
        self.assertFalse(paths[0].exists())
        self.assertTrue(ordinary.is_dir())
        self.assertEqual(ci.service_bundle_hash(self.root), original)

    def test_repro_differences_and_missing_bundle_fail(self):
        counter = 0
        def build(work, project):
            nonlocal counter
            counter += 1
            (bundle(work) / 'extra.dll').write_bytes(bytes([counter]))
        with patch.object(c, 'sdk_version', return_value='10.0.404'), patch.object(c, 'build', build):
            with self.assertRaisesRegex(ValueError, 'builds differ'):
                c.compare(self.root)
        with patch.object(c, 'sdk_version', return_value='10.0.404'), patch.object(c, 'build'):
            with self.assertRaisesRegex(ValueError, 'Incomplete isolated'):
                c.compare(self.root)

    def test_build_commands_and_sdk_guard(self):
        with patch.object(c, 'invoke', return_value='9.0.100') as invoke:
            with self.assertRaisesRegex(ValueError, 'Expected .NET 10'):
                c.sdk_version(self.root)
            invoke.assert_called_once_with(['dotnet', '--version'], self.root, 15)
        with patch.object(c, 'invoke', return_value='') as invoke:
            c.build(self.root, ci.SERVICE_PROJECT)
            invoke.assert_called_once_with(['dotnet', 'build', ci.SERVICE_PROJECT, '-c', 'Release', '--nologo', '--disable-build-servers', '--no-incremental', '-warnaserror', '-p:RestoreLockedMode=true'], self.root, 120)

    def test_verify_ordinary_builds_consumer_and_binds_copy(self):
        bundle(self.root)
        bundle(self.root, True)
        digest = ci.service_bundle_hash(self.root)
        with patch.object(c, 'compare', return_value=('10.0.404', 'a'*64)), patch.object(c, 'sdk_version', return_value='10.0.404'), patch.object(c, 'build') as build:
            self.assertEqual(c.verify(self.root), ('10.0.404', 'a'*64, digest))
            build.assert_called_once_with(self.root, c.TEST_PROJECT)
        with patch.object(c, 'compare', return_value=('10.0.404', 'a'*64)), patch.object(c, 'sdk_version', return_value='10.0.405'), patch.object(c, 'build') as build:
            with self.assertRaisesRegex(ValueError, 'SDK differs'):
                c.verify(self.root)
            build.assert_not_called()

    def test_ledger_strict(self):
        good = 'SERVICE_LAB_SDK=10.0.404\nSERVICE_LAB_REPRO_SHA256=' + 'a'*64 + '\nSERVICE_LAB_BUNDLE_SHA256=' + 'b'*64 + '\nSERVICE_LAB_BUILD_OK\n'
        self.assertEqual(v.service_build_digest(good, ''), 'b'*64)
        for bad in (good + 'extra\n', 'SERVICE_LAB_BUILD_OK', good.replace('10.0.404','9.0.100'), good.replace('a'*64, 'a'*63)):
            self.assertIsNone(v.service_build_digest(bad, ''))
        self.assertIsNone(v.service_build_digest(good, 'error'))

    def test_registrar_requires_matching_copy_for_new_reports(self):
        bundle(self.root)
        copied = bundle(self.root, True)
        digest = ci.service_bundle_hash(self.root)
        data = dict(branch='feature/lab', base_commit='a'*40)
        report = dict(schema=2, status='aprovado', **data,
                      sha256_entradas_antes=ci.fingerprint(self.root), sha256_entradas_depois=ci.fingerprint(self.root),
                      sha256_tecnico=ci.fingerprint(self.root, True),
                      etapas=[dict(id='service_lab_build', status='aprovado', codigo_saida=0)],
                      sha256_service_lab_bundle=digest)
        path = self.root / 'relatorios/desenvolvimento/validacao.json'
        path.parent.mkdir(parents=True)
        def save():
            path.write_bytes(json.dumps(report).encode())
            data['validacao_sha256'] = hashlib.sha256(path.read_bytes()).hexdigest()
        save()
        registrar.verificar_relatorio(self.root, data)
        (copied / 'SentinelCore.Core.dll').write_bytes(b'mismatch')
        with self.assertRaisesRegex(ValueError, 'ServiceLab divergente'):
            registrar.verificar_relatorio(self.root, data)
        report.pop('sha256_service_lab_bundle')
        save()
        with self.assertRaisesRegex(ValueError, 'ServiceLab divergente'):
            registrar.verificar_relatorio(self.root, data)
        report['etapas'][0]['id'] = 'desktop_read_tests'
        save()
        registrar.verificar_relatorio(self.root, data)  # historical schema 2
