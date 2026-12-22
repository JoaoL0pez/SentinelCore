"""SVC-08B/C: offline transfer with synthetic bytes, no executable launched."""
import json
from pathlib import Path
import sys
import tempfile
import unittest
from unittest.mock import patch
import warnings
import zipfile

sys.path.insert(0, str(Path(__file__).resolve().parents[1] / 'tools'))
import service_lab_transfer as t
import contexto_integridade as ci


class TransferTests(unittest.TestCase):
    def setUp(self):
        temp = tempfile.TemporaryDirectory()
        self.addCleanup(temp.cleanup)
        self.root = Path(temp.name).resolve()
        self.entries = {n: n.encode() for n in ci.SERVICE_REQUIRED}
        self.entries.update({'nested/Z.dll': b'z', 'nested/a.dll': b'a'})
        for sub in (ci.SERVICE_OUTPUT, ci.SERVICE_TEST_OUTPUT):
            for name, data in self.entries.items():
                p = self.root / sub / name
                p.parent.mkdir(parents=True, exist_ok=True)
                p.write_bytes(data)
        self.digest = t.bundle_digest(self.entries)
        self.report = self.root / t.REPORT
        self.report.parent.mkdir(parents=True)
        self.output = self.root / t.OUTPUT
        self.data = dict(schema=2, status='aprovado', branch='feature/lab', base_commit='a'*40,
                         git_antes='M tools/fixture.py', git_depois='M tools/fixture.py',
                         sha256_entradas_antes=ci.fingerprint(self.root), sha256_entradas_depois=ci.fingerprint(self.root),
                         sha256_tecnico=ci.fingerprint(self.root, True), sha256_service_lab_bundle=self.digest,
                         etapas=[dict(id=s, status='aprovado', codigo_saida=0, stdout='', stderr='') for s in t.STAGES])
        self.data['etapas'][-2]['stdout'] = ('SERVICE_LAB_SDK=10.0.404\nSERVICE_LAB_REPRO_SHA256=' + 'b'*64 +
            '\nSERVICE_LAB_BUNDLE_SHA256=' + self.digest + '\nSERVICE_LAB_BUILD_OK\n')
        self.data['etapas'][-5]['stderr'] = 'Ran 517 tests in 1s\nOK\n'
        self.save()
        self.git = patch.object(t, 'git_value', side_effect=lambda root, *args: {
            'branch': 'feature/lab', 'rev-parse': 'a'*40, 'status': 'M tools/fixture.py'}[args[0]])
        self.git.start(); self.addCleanup(self.git.stop)
        native = patch.object(t, 'native_read_tests_ok', return_value=True)
        native.start(); self.addCleanup(native.stop)

    def save(self):
        self.report.write_bytes(json.dumps(self.data).encode())
        self.report_hash = t.sha(self.report.read_bytes())

    def archive(self, entries=None, manifest=None, extra=(), compression=zipfile.ZIP_STORED):
        if entries is None:
            entries = self.entries
        if manifest is None:
            manifest = dict(schema=1, purpose='private-service-lab-transfer', report_sha256=self.report_hash,
                            bundle_sha256=self.digest)
        with zipfile.ZipFile(self.output, 'w', compression=compression) as z:
            z.writestr(t.MANIFEST, json.dumps(manifest))
            for name, data in entries.items():
                z.writestr('bundle/' + name, data)
            for name, data in extra:
                z.writestr(name, data)

    def verify(self):
        return t.verify_archive(self.output, self.digest, self.report_hash)

    def test_export_roundtrip_matches_report_and_copy(self):
        self.assertEqual(ci.service_bundle_hash(self.root), self.digest)
        self.assertEqual(t.export(self.root, self.report_hash), (self.output, self.digest, len(self.entries)))
        self.assertEqual(self.verify(), len(self.entries))
        with zipfile.ZipFile(self.output) as z:
            self.assertNotIn('validacao.json', z.namelist())
            self.assertEqual(set(z.namelist()), {t.MANIFEST, *('bundle/'+n for n in self.entries)})

    def test_existing_output_untouched(self):
        self.output.write_bytes(b'existing')
        with self.assertRaises(FileExistsError):
            t.export(self.root, self.report_hash)
        self.assertEqual(self.output.read_bytes(), b'existing')

    def test_report_hash_required(self):
        with self.assertRaises(ValueError):
            t.export(self.root, 'f'*64)
        self.assertFalse(self.output.exists())

    def test_incomplete_duplicate_or_failed_ledger(self):
        stages = self.data['etapas'][:]
        for bad in (stages[:-1], stages + [stages[-1]], [dict(stages[0], codigo_saida=1)] + stages[1:]):
            self.data['etapas'] = bad
            self.save()
            with self.assertRaises(ValueError):
                t.export(self.root, self.report_hash)
        self.assertFalse(self.output.exists())

    def test_source_or_git_change_denies(self):
        for key, value in (('sha256_tecnico', 'f'*64), ('branch', 'wrong'), ('git_depois', 'wrong')):
            original = self.data[key]
            self.data[key] = value; self.save()
            with self.assertRaises(ValueError):
                t.export(self.root, self.report_hash)
            self.data[key] = original
        self.assertFalse(self.output.exists())

    def test_copy_and_original_changes_denied(self):
        for folder in (ci.SERVICE_OUTPUT, ci.SERVICE_TEST_OUTPUT):
            p = self.root / folder / 'SentinelCore.Core.dll'
            raw = p.read_bytes(); p.write_bytes(b'wrong')
            with self.assertRaises(ValueError):
                t.export(self.root, self.report_hash)
            p.write_bytes(raw)
        self.assertFalse(self.output.exists())

    def test_modified_payload_or_missing_dependency(self):
        entries = dict(self.entries, **{'SentinelCore.Core.dll': b'tampered'})
        self.archive(entries)
        with self.assertRaises(ValueError): self.verify()
        entries.pop('System.Management.dll')
        self.archive(entries)
        with self.assertRaises(ValueError): self.verify()

    def test_wrong_external_hashes_and_manifest(self):
        self.archive()
        for bundle, report in (('f'*64, self.report_hash), (self.digest, 'f'*64)):
            with self.assertRaises(ValueError): t.verify_archive(self.output, bundle, report)
        self.archive(manifest=dict(schema=1))
        with self.assertRaises(ValueError): self.verify()

    def test_unsafe_paths_and_case_collisions(self):
        for name in ('../evil.dll', '/absolute', 'C:/file', 'nested\\x.dll', 'NUL.txt', 'nested/Z.DLL',
                     'Nested/other.dll', 'nested', 'nested/Z.dll/child'):
            self.archive(dict(self.entries, **{name: b'x'}))
            with self.subTest(name=name), self.assertRaises(ValueError): self.verify()

    def test_duplicate_and_unexpected_zip_entries(self):
        with warnings.catch_warnings():
            warnings.simplefilter('ignore', UserWarning)
            self.archive(extra=[('bundle/nested/a.dll', b'duplicate')])
        with self.assertRaises(ValueError): self.verify()
        self.archive(extra=[('unrelated.txt', b'bad')])
        with self.assertRaises(ValueError): self.verify()

    def test_compression_and_size_bounds(self):
        self.archive(compression=zipfile.ZIP_DEFLATED)
        with self.assertRaises(ValueError): self.verify()
        self.archive()
        with patch.object(t, 'MAX_BYTES', 1), self.assertRaises(ValueError): self.verify()
        with patch.object(t, 'MAX_FILES', 1), self.assertRaises(ValueError): self.verify()

    def test_failed_postcheck_removes_only_created_archive(self):
        with patch.object(t, 'local_context', side_effect=[self.digest, ValueError('changed')]):
            with self.assertRaises(ValueError): t.export(self.root, self.report_hash)
        self.assertFalse(self.output.exists())
        self.assertTrue(self.report.is_file())
        self.assertEqual(ci.service_bundle_hash(self.root), self.digest)

    def extracted(self):
        root = self.root / 'extracted'
        root.mkdir()
        (root / t.MANIFEST).write_text(json.dumps(dict(schema=1, purpose='private-service-lab-transfer',
            report_sha256=self.report_hash, bundle_sha256=self.digest)))
        for name, data in self.entries.items():
            p = root / 'bundle' / name
            p.parent.mkdir(parents=True, exist_ok=True)
            p.write_bytes(data)
        return root

    def test_extracted_bytes_match_external_evidence(self):
        root = self.extracted()
        self.assertEqual(t.verify_extracted(root, self.digest, self.report_hash), len(self.entries))
        (root / 'bundle' / 'nested' / 'Z.dll').write_bytes(b'changed')
        with self.assertRaises(ValueError): t.verify_extracted(root, self.digest, self.report_hash)

    def test_extracted_extra_content_denied(self):
        root = self.extracted()
        (root / 'extra').write_bytes(b'x')
        with self.assertRaises(ValueError): t.verify_extracted(root, self.digest, self.report_hash)

    def test_duplicate_manifest_fields_denied(self):
        root = self.extracted()
        p = root / t.MANIFEST
        p.write_text(p.read_text()[:-1] + ', "schema": 1}')
        with self.assertRaises(ValueError): t.verify_extracted(root, self.digest, self.report_hash)
