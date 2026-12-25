import importlib.util
import hashlib
import sys
import json
from pathlib import Path
import tempfile
import subprocess
import unittest

ROOT = Path(__file__).resolve().parent.parent
sys.path.insert(0, str(ROOT/'tools'))
from contexto_integridade import fingerprint
spec = importlib.util.spec_from_file_location('registrar', ROOT/'tools/registrar_validacao.py')
mod = importlib.util.module_from_spec(spec)
spec.loader.exec_module(mod)


class RegistroTests(unittest.TestCase):
    def setUp(self):
        self.tmp = tempfile.TemporaryDirectory()
        self.addCleanup(self.tmp.cleanup)
        self.root = Path(self.tmp.name)
        (self.root/'docs/evidencias').mkdir(parents=True)
        self.write('ROADMAP.md', '| FND-02 | P0 | tarefa | criterio | Pendente |\n| FND-03 | P0 | outro | criterio | Pendente |\n')
        self.write('docs/ESTADO_ATUAL.md', '# Estado\n\n## Baseline\nantigo\n\n## Evidencias\npreservar\n\n## Próxima ação\nantiga\n')
        self.write('docs/DIARIO_DESENVOLVIMENTO.md', '# Diario\n\nregistro anterior\n')
        self.write('docs/evidencias/FND-02A.md', '# Evidencias\n\nregistro original\n')
        self.data = json.loads((ROOT/'docs/validacoes/FND-02A.json').read_text(encoding='utf-8'))

    def write(self, name, text):
        (self.root/name).write_text(text, encoding='utf-8')

    def test_preview_preserves_files(self):
        old, new = mod.prepare(self.root, self.data)
        self.assertEqual(len(new), 4)
        self.assertEqual(old['ROADMAP.md'], mod.read(self.root/'ROADMAP.md'))
        self.assertIn('| FND-03 | P0 | outro | criterio | Pendente |', new['ROADMAP.md'])
        self.assertIn('## Evidencias\npreservar', new['docs/ESTADO_ATUAL.md'])
        self.assertIn('registro original', new['docs/evidencias/FND-02A.md'])
        self.assertIn('registro anterior', new['docs/DIARIO_DESENVOLVIMENTO.md'])

    def test_idempotence(self):
        _, new = mod.prepare(self.root, self.data)
        for name, text in new.items():
            self.write(name, text)
        old, new = mod.prepare(self.root, self.data)
        self.assertEqual(old, new)

    def test_append_and_changelog_idempotent_preserve_history(self):
        del self.data['baseline']
        self.data['baseline_acrescimo'] = 'Nova evidencia.'
        self.data.update(changelog_pendente='- FND-02A: pendente.', changelog_final='- FND-02A: aprovado.')
        self.write('CHANGELOG.md', '# Historico\n\n## Não lançado\n\n- FND-02A: pendente.\n\n## Versao antiga\n- preservado\n')
        old, new = mod.prepare(self.root, self.data)
        self.assertEqual(len(new), 5)
        self.assertIn('antigo\n\nNova evidencia.', new['docs/ESTADO_ATUAL.md'])
        self.assertIn('- preservado', new['CHANGELOG.md'])
        self.assertIn(self.data['changelog_final'], new['CHANGELOG.md'])
        self.assertFalse(any(line.endswith('  ') for line in new['docs/evidencias/FND-02A.md'].splitlines()))
        for n, text in new.items():
            self.write(n, text)
        old, new = mod.prepare(self.root, self.data)
        self.assertEqual(old, new)

    def test_conflicting_baseline_rejected(self):
        self.data['baseline_acrescimo'] = 'Nova evidencia.'
        with self.assertRaises(ValueError):
            mod.prepare(self.root, self.data)

    def test_divergent_changelog_rejected(self):
        self.data.update(changelog_pendente='- FND-02A: pendente.', changelog_final='- FND-02A: aprovado.')
        self.write('CHANGELOG.md', '## Não lançado\n- FND-02A: diferente.\n')
        with self.assertRaisesRegex(ValueError, 'divergente'):
            mod.prepare(self.root, self.data)
        self.assertIn('diferente', mod.read(self.root/'CHANGELOG.md'))

    def test_report_hash_and_current_technical_scope(self):
        path = self.root / 'relatorios/desenvolvimento/validacao.json'
        path.parent.mkdir(parents=True)
        self.data.update(branch='feature/test', base_commit='a'*40)
        report = dict(schema=2, status='aprovado', branch=self.data['branch'], base_commit=self.data['base_commit'],
                      sha256_entradas_antes=fingerprint(self.root), sha256_entradas_depois=fingerprint(self.root),
                      sha256_tecnico=fingerprint(self.root, True), etapas=[dict(status='aprovado', codigo_saida=0)])
        raw = json.dumps(report).encode('utf-8')
        path.write_bytes(raw)
        self.data['validacao_sha256'] = hashlib.sha256(raw).hexdigest()
        mod.verificar_relatorio(self.root, self.data)
        path.write_bytes(raw+b' ')
        with self.assertRaisesRegex(ValueError, 'SHA-256'):
            mod.verificar_relatorio(self.root, self.data)
        path.write_bytes(raw)
        (self.root/'desktop').mkdir()
        self.write('desktop/App.cs', 'changed')
        with self.assertRaisesRegex(ValueError, 'divergente da base'):
            mod.verificar_relatorio(self.root, self.data)

    def test_invalid_id(self):
        self.data['id'] = '../secret'
        with self.assertRaises(ValueError):
            mod.prepare(self.root, self.data)

    def test_missing_roadmap_row(self):
        self.data['roadmap_id'] = 'FND-99'
        with self.assertRaises(ValueError):
            mod.prepare(self.root, self.data)

    def test_missing_section(self):
        self.write('docs/ESTADO_ATUAL.md', '# Estado\n')
        with self.assertRaises(ValueError):
            mod.prepare(self.root, self.data)

    def test_manual_diary_duplicate(self):
        self.write('docs/DIARIO_DESENVOLVIMENTO.md', '# Diario\n\n## FND-02A — Classificação dos resultados\nRegistro manual\n')
        with self.assertRaisesRegex(ValueError, 'Registro manual'):
            mod.prepare(self.root, self.data)

    def test_manual_evidence_duplicate(self):
        self.write('docs/evidencias/FND-02A.md', '# Evidencias\n\n## Homologação local — 30/11/2026\nRegistro manual\n')
        with self.assertRaisesRegex(ValueError, 'homologacao manual'):
            mod.prepare(self.root, self.data)


class GitContextTests(unittest.TestCase):
    def setUp(self):
        self.tmp = tempfile.TemporaryDirectory()
        self.addCleanup(self.tmp.cleanup)
        self.root = Path(self.tmp.name)
        self.git('init', '-b', 'main')
        self.git('config', 'user.name', 'Test')
        self.git('config', 'user.email', 'test@example.invalid')
        self.git('config', 'commit.gpgsign', 'false')
        self.git('commit', '--allow-empty', '-m', 'base')
        self.base = self.git('rev-parse', 'HEAD')
        self.git('switch', '-c', 'feature/test')
        self.data = {'modo': 'ativo', 'branch': 'feature/test', 'base_commit': self.base}

    def git(self, *args):
        return subprocess.check_output(['git', '-C', str(self.root), *args], stderr=subprocess.STDOUT, text=True).strip()

    def test_active_matching_context(self):
        self.assertTrue(mod.verificar_contexto(self.root, self.data))

    def test_wrong_branch(self):
        self.data['branch'] = 'feature/other'
        with self.assertRaisesRegex(ValueError, 'branch'):
            mod.verificar_contexto(self.root, self.data)

    def test_stale_head(self):
        self.git('commit', '--allow-empty', '-m', 'next')
        with self.assertRaisesRegex(ValueError, 'base_commit'):
            mod.verificar_contexto(self.root, self.data)

    def test_main_rejected(self):
        self.git('switch', 'main')
        self.data['branch'] = 'main'
        with self.assertRaisesRegex(ValueError, 'branch de desenvolvimento'):
            mod.verificar_contexto(self.root, self.data)

    def test_legacy_rejected(self):
        del self.data['modo']
        with self.assertRaisesRegex(ValueError, 'sem modo'):
            mod.verificar_contexto(self.root, self.data)

    def test_historical_merge(self):
        self.git('commit', '--allow-empty', '-m', 'feature')
        feature = self.git('rev-parse', 'HEAD')
        self.git('switch', 'main')
        self.git('merge', '--no-ff', 'feature/test', '-m', 'merge')
        data = {'modo': 'historico', 'commit_implementacao': feature,
                'commit_integracao': self.git('rev-parse', 'HEAD')}
        self.assertFalse(mod.verificar_contexto(self.root, data))
        self.assertEqual('', self.git('status', '--short'))

    def test_historical_unmerged_rejected(self):
        self.git('commit', '--allow-empty', '-m', 'feature')
        feature = self.git('rev-parse', 'HEAD')
        with self.assertRaises(ValueError):
            mod.verificar_contexto(self.root, {'modo': 'historico', 'commit_implementacao': feature,
                                               'commit_integracao': feature})


if __name__ == '__main__':
    unittest.main()
