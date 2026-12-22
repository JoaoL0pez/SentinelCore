import contextlib
import io
import hashlib
import json
from pathlib import Path
import subprocess
import sys
import tempfile
import unittest
from unittest.mock import patch

sys.path.insert(0, str(Path(__file__).resolve().parents[1] / "tools"))
import gerar_contexto_ia as c
from contexto_integridade import fingerprint


class ContextTests(unittest.TestCase):
    def setUp(self):
        self.temp = tempfile.TemporaryDirectory()
        self.addCleanup(self.temp.cleanup)
        self.root = Path(self.temp.name).resolve()
        self.git("init", "-q", "-b", "main")
        self.git("config", "user.email", "fixture@example.invalid")
        self.git("config", "user.name", "Fixture")
        self.write(".gitignore", "relatorios/\nlogs/\nconfig.json\n")
        self.write("src/01_base.ps1", "source")
        self.write("src/ui.html", "ui")
        self.write("StationCare.ps1", "generated")
        self.write("tools/build.py", "build")
        self.write("ROADMAP.md", "roadmap fixture")
        self.write("docs/ESTADO_ATUAL.md", "estado fixture")
        self.write("docs/ARQUITETURA.md", "architecture fixture")
        self.git("add", ".")
        self.git("commit", "-qm", "baseline")

    def git(self, *args):
        return subprocess.check_output(["git", *args], cwd=self.root, encoding="utf-8", stderr=subprocess.STDOUT).strip()

    def write(self, name, text):
        p = self.root / name
        p.parent.mkdir(parents=True, exist_ok=True)
        p.write_text(text, encoding="utf-8")

    def report(self, schema=2):
        h = fingerprint(self.root)
        r = dict(schema=schema, data_utc="2026-11-30T15:17:57+00:00", branch="main",
                 base_commit=self.git("rev-parse", "HEAD"), status="aprovado",
                 sha256_stationcare=hashlib.sha256((self.root / "StationCare.ps1").read_bytes()).hexdigest(),
                 sha256_tecnico=fingerprint(self.root, True), sha256_entradas_antes=h,
                 sha256_entradas_depois=h, homologacao_funcional="nao executada",
                 etapas=[dict(id="build", status="aprovado", codigo_saida=0, stdout="PRIVATE_STDOUT")])
        self.write(c.REPORT, json.dumps(r))

    def test_missing_report(self):
        self.assertIn("Nenhum relatorio", c.generate(self.root))

    def test_legacy_is_indeterminate(self):
        self.report(1)
        text = c.generate(self.root)
        self.assertIn("indeterminada", text)
        self.assertIn("SHA-256 igual", text)

    def test_fingerprint_match(self):
        self.report()
        self.assertIn("impressao digital igual", c.generate(self.root))

    def test_source_changes(self):
        self.report()
        self.write("src/01_base.ps1", "changed")
        self.assertIn("DIVERGENTES; revalidar", c.generate(self.root))

    def test_generated_changes(self):
        self.report()
        self.write("StationCare.ps1", "changed")
        text = c.generate(self.root)
        self.assertIn("SHA-256 DIVERGENTE", text)
        self.assertIn("DIVERGENTES; revalidar", text)

    def test_document_commit_not_technical_change(self):
        self.report()
        self.write("ROADMAP.md", "changed roadmap")
        self.git("add", "ROADMAP.md")
        self.git("commit", "-qm", "docs")
        text = c.generate(self.root)
        self.assertIn("HEAD atual igual ao da execucao: nao", text)
        self.assertIn("impressao digital igual", text)

    def test_no_private_runtime_or_stdout(self):
        self.report()
        self.write("logs/private.txt", "PRIVATE_LOG")
        self.write("config.json", "PRIVATE_CONFIG")
        text = c.generate(self.root, "completo")
        for secret in ("PRIVATE_LOG", "PRIVATE_CONFIG", "PRIVATE_STDOUT", "fixture@example.invalid"):
            self.assertNotIn(secret, text)

    def test_modes_and_task(self):
        self.assertNotIn("architecture fixture", c.generate(self.root))
        self.assertIn("architecture fixture", c.generate(self.root, "tecnico"))
        text = c.generate(self.root, "tarefa", "FND-02B")
        self.assertIn("src/01_base.ps1", text)
        self.assertNotIn("`src/ui.html`", text)
        with self.assertRaises(ValueError):
            c.generate(self.root, "tarefa", "../../private")

    def test_corrupt_report(self):
        self.write(c.REPORT, "not json")
        self.assertIn("Relatorio invalido", c.generate(self.root))

    def test_merged_branch(self):
        self.git("switch", "-qc", "feature/doc-02-validacao")
        self.write("ROADMAP.md", "new")
        self.git("add", "ROADMAP.md")
        self.git("commit", "-qm", "docs")
        self.assertNotIn("DOC-02 (merge", c.generate(self.root))
        self.git("switch", "-q", "main")
        self.git("merge", "--no-ff", "feature/doc-02-validacao", "-qm", "merge: DOC-02 automated validation")
        self.assertIn("DOC-02 (merge", c.generate(self.root))
        self.git("branch", "-d", "feature/doc-02-validacao")
        self.assertIn("DOC-02 (merge", c.generate(self.root))

    def test_doc03_actual_merge_subject(self):
        self.git("switch", "-qc", "feature/doc-03-contexto")
        self.write("ROADMAP.md", "new")
        self.git("add", "ROADMAP.md")
        self.git("commit", "-qm", "docs")
        self.git("switch", "-q", "main")
        self.git("merge", "--no-ff", "feature/doc-03-contexto", "-qm", "merge: DOC-03 AI continuity")
        self.assertIn("DOC-03 (merge", c.generate(self.root))

    def test_fnd02b_actual_merge_subjects(self):
        for id_, subject in [("FND-02B1", "native command reliability"),
                             ("FND-02B2", "cmdlet reliability"),
                             ("FND-02B3", "diagnostic collection reliability"),
                             ("FND-02B4", "execution outcomes"),
                             ("FND-03A", "backup persistence"),
                             ("FND-03B", "configuration protection"),
                             ("FND-03C", "registry identity and types"),
                             ("FND-03D", "safe restoration"),
                             ("FND-04A", "local API authentication"),
                             ("DESK-01", "desktop architecture"),
                             ("DESK-02", "desktop mock shell"),
                             ("DESK-03A", "desktop read-only snapshot"),
                             ("DESK-03B", "native diagnostic rules"),
                             ("DESK-03C", "native environment diagnosis"),
                             ("DESK-03D", "native security diagnosis"),
                             ("DESK-03E", "passive network diagnosis"),
                             ("DESK-04A", "security architecture"),
                             ("DESK-04B", "typed IPC contract"),
                             ("DESK-04C1", "simulated identity and framing"),
                             ("DESK-04C2A", "local pipe lab"),
                             ("DESK-04C2A", "Windows pipe transport"),
                             ("DESK-04C2B", "Windows peer identity lab"),
                             ("DESK-04C3", "isolation matrix lab"),
                             ("DESK-04C3", "IPC isolation matrix"),
                             ("DESK-04D", "simulated operation authorization"),
                             ("DESK-04E", "simulated operation audit")]:
            branch = "feature/" + id_.lower() + "-" + subject.split()[0].lower()
            self.git("switch", "-qc", branch)
            self.write("ROADMAP.md", id_ + " " + subject)
            self.git("add", "ROADMAP.md")
            self.git("commit", "-qm", "docs")
            self.git("switch", "-q", "main")
            self.git("merge", "--no-ff", branch, "-qm", "merge: " + id_ + " " + subject)
            self.assertIn(id_ + " (merge", c.generate(self.root))

    def test_protection_combined_merge_recognizes_checkpoint(self):
        base = self.git("rev-parse", "HEAD")
        self.git("switch", "-qc", "feature/catalog")
        self.write("docs/validacoes/PROT-04J-L-CHECKPOINT.json", json.dumps(dict(
            id="PROT-04J-L-CHECKPOINT", base_commit=base, resultados=["Homologa\u00e7\u00e3o 01/01: checked"])))
        self.git("add", "docs")
        self.git("commit", "-qm", "checkpoint")
        self.git("switch", "-q", "main")
        self.git("merge", "--no-ff", "feature/catalog", "-qm", "merge: PROT-04J/L checkpoint catalog")
        text = c.generate(self.root)
        self.assertIn("PROT-04J-L (merge", text)
        self.assertIn("1/1 criterios numerados", text)

    def test_service_checkpoint_merge_and_evidence(self):
        base = self.git("rev-parse", "HEAD")
        self.git("switch", "-qc", "feature/service")
        self.write("docs/validacoes/SVC-01B.json", json.dumps(dict(
            id="SVC-01B", base_commit=base, resultados=["Homologa\u00e7\u00e3o 01/01: checked"])))
        self.git("add", "docs")
        self.git("commit", "-qm", "checkpoint")
        self.git("switch", "-q", "main")
        self.git("merge", "--no-ff", "feature/service", "-qm", "merge: SVC-01B consolidated checkpoint")
        text = c.generate(self.root)
        self.assertIn("SVC-01B (merge", text)
        self.assertIn("1/1 criterios numerados", text)

    def test_service_protection_security_task_and_merge_ids(self):
        for id_ in ("SVC-02A", "PROT-01", "SEC-01C", "UPD-01", "UPD-02"):
            self.git("switch", "-qc", "feature/" + id_.lower())
            self.write("ROADMAP.md", id_)
            self.git("add", "ROADMAP.md")
            self.git("commit", "-qm", "candidate")
            self.git("switch", "-q", "main")
            self.git("merge", "--no-ff", "feature/" + id_.lower(), "-qm", "merge: " + id_ + " fixture")
            self.assertIn(id_ + " (merge", c.generate(self.root))
            self.assertIn("Modo: tarefa / " + id_, c.generate(self.root, "tarefa", id_))
        with self.assertRaises(ValueError):
            c.generate(self.root, "tarefa", "OTHER-01")

    def test_legacy_fnd04a_merge_subject(self):
        self.git("switch", "-qc", "feature/fnd-04a")
        self.write("ROADMAP.md", "legacy merge fixture")
        self.git("add", "ROADMAP.md")
        self.git("commit", "-qm", "docs")
        self.git("switch", "-q", "main")
        self.git("merge", "--no-ff", "feature/fnd-04a", "-qm", "merge: FND-04A local authentication")
        self.assertIn("FND-04A (merge", c.generate(self.root))

    def test_conventional_merge_and_manual_evidence(self):
        base = self.git("rev-parse", "HEAD")
        self.git("switch", "-qc", "feature/layout")
        self.write("docs/validacoes/DESK-06B1.json", json.dumps(dict(
            id="DESK-06B1", base_commit=base, resultados=[
                "Homologa\u00e7\u00e3o 01/02: PRIVATE_MANIFEST", "Homologa\u00e7\u00e3o 02/02: checked"])))
        self.git("add", "docs")
        self.git("commit", "-qm", "feat: layout")
        self.git("switch", "-q", "main")
        self.git("merge", "--no-ff", "feature/layout", "-qm", "merge: DESK-06B1 desktop layout")
        self.report()
        text = c.generate(self.root)
        self.assertIn("DESK-06B1 (merge", text)
        self.assertIn("Homologacao funcional no relatorio tecnico: nao executada", text)
        self.assertIn("2/2 criterios numerados", text)
        self.assertNotIn("PRIVATE_MANIFEST", text)
        self.write("docs/validacoes/DESK-06B1.json", "invalid local edit")
        self.assertIn("2/2 criterios numerados", c.generate(self.root))

    def test_conventional_merge_without_manifest(self):
        self.git("switch", "-qc", "feature/future")
        self.write("ROADMAP.md", "future")
        self.git("add", "ROADMAP.md")
        self.git("commit", "-qm", "docs")
        self.git("switch", "-q", "main")
        self.git("merge", "--no-ff", "feature/future", "-qm", "merge: DOC-03A context reliability")
        text = c.generate(self.root)
        self.assertIn("DOC-03A (merge", text)
        self.assertIn("nenhuma homologacao inferida", text)

    def checkpoint_merge(self, *, duplicate=False, wrong_base=False,
                         different_trees=False, invalid_canonical=False, stale=False):
        path = "docs/validacoes/PROT-06A-CHECKPOINT.json"
        if stale:
            self.write(path, "{}")
            self.git("add", "docs")
            self.git("commit", "-qm", "old manifest")
        base = self.git("rev-parse", "HEAD")
        self.git("switch", "-qc", "feature/checkpoint")
        self.write(path, json.dumps(dict(id="PROT-06A-CHECKPOINT",
                   base_commit="0" * 40 if wrong_base else base,
                   resultados=["technical fixture only"])))
        if invalid_canonical:
            self.write("docs/validacoes/PROT-06A.json", "{}")
        self.git("add", "docs")
        self.git("commit", "-qm", "feature checkpoint")
        self.git("switch", "-q", "main")
        if duplicate:
            self.git("cherry-pick", "feature/checkpoint")
            self.git("commit", "--amend", "-qm", "independent main checkpoint")
            if different_trees:
                self.write("ROADMAP.md", "different main")
                self.git("add", "ROADMAP.md")
                self.git("commit", "-qm", "unrelated change")
        self.git("merge", "--no-ff", "feature/checkpoint", "-qm",
                 "merge: PROT-06A consolidated checkpoint")
        return c.generate(self.root)

    def test_checkpoint_suffix_normal_merge(self):
        text = self.checkpoint_merge()
        self.assertIn("Fonte: docs/validacoes/PROT-06A-CHECKPOINT.json", text)
        self.assertIn("sem criterios numerados", text)

    def test_checkpoint_identical_tree_formal_merge(self):
        text = self.checkpoint_merge(duplicate=True)
        self.assertIn("Fonte: docs/validacoes/PROT-06A-CHECKPOINT.json", text)
        self.assertIn("sem criterios numerados", text)

    def test_checkpoint_reject_wrong_base(self):
        self.assertIn("nenhuma homologacao inferida",
                      self.checkpoint_merge(duplicate=True, wrong_base=True))

    def test_checkpoint_reject_different_parent_trees(self):
        self.assertIn("nenhuma homologacao inferida",
                      self.checkpoint_merge(duplicate=True, different_trees=True))

    def test_checkpoint_no_fallback_from_invalid_canonical(self):
        self.assertIn("nenhuma homologacao inferida",
                      self.checkpoint_merge(invalid_canonical=True))

    def test_checkpoint_reject_preexisting_manifest_in_common_base(self):
        self.assertIn("nenhuma homologacao inferida",
                      self.checkpoint_merge(duplicate=True, stale=True))

    def test_incomplete_manual_evidence(self):
        base = self.git("rev-parse", "HEAD")
        self.git("switch", "-qc", "feature/layout")
        self.write("docs/validacoes/DESK-06B1.json", json.dumps(dict(
            id="DESK-06B1", base_commit=base, resultados=["Homologa\u00e7\u00e3o 01/02: checked"])))
        self.git("add", "docs")
        self.git("commit", "-qm", "docs")
        self.git("switch", "-q", "main")
        self.git("merge", "--no-ff", "feature/layout", "-qm", "merge: DESK-06B1 desktop layout")
        self.assertIn("numeracao incompleta", c.generate(self.root))

    def test_desktop_task_context(self):
        self.write("docs/adr/0004-desktop-local.md", "desktop architecture fixture")
        text = c.generate(self.root, "tarefa", "DESK-01")
        self.assertIn("desktop architecture fixture", text)
        self.assertIn("src/ui.html", text)
        self.assertNotIn("Sem mapa especifico", text)

    def test_security_architecture_task_context(self):
        self.write("docs/adr/0007-fronteiras-de-confianca.md", "security architecture fixture")
        self.write("desktop/SentinelCore.Desktop/MainWindow.xaml.cs", "host fixture")
        text = c.generate(self.root, "tarefa", "DESK-04A")
        self.assertIn("security architecture fixture", text)
        self.assertIn("`desktop/SentinelCore.Desktop/MainWindow.xaml.cs`", text)
        self.assertNotIn("Sem mapa especifico", text)
        self.assertLessEqual(len(text), c.BUDGETS["tarefa"])

    def test_ipc_task_context(self):
        self.write("docs/CONTRATO_IPC.md", "ipc fixture")
        self.write("desktop/SentinelCore.Core/IpcContract.cs", "contract fixture")
        self.write("docs/adr/0007-fronteiras-de-confianca.md", "architecture fixture")
        text = c.generate(self.root, "tarefa", "DESK-04B")
        self.assertIn("ipc fixture", text)
        self.assertIn("architecture fixture", text)
        self.assertIn("`desktop/SentinelCore.Core/IpcContract.cs`", text)
        self.assertNotIn("Sem mapa especifico", text)
        self.assertLessEqual(len(text), c.BUDGETS["tarefa"])

    def test_ipc_lab_task_context(self):
        self.write("docs/IDENTIDADE_IPC_LAB.md", "lab identity fixture")
        self.write("desktop/SentinelCore.Core/IpcLabIdentity.cs", "policy fixture")
        self.write("desktop/SentinelCore.Core/IpcFrameStream.cs", "stream fixture")
        text = c.generate(self.root, "tarefa", "DESK-04C1")
        self.assertIn("lab identity fixture", text)
        self.assertIn("`desktop/SentinelCore.Core/IpcLabIdentity.cs`", text)
        self.assertIn("`desktop/SentinelCore.Core/IpcFrameStream.cs`", text)
        self.assertNotIn("Sem mapa especifico", text)
        self.assertLessEqual(len(text), c.BUDGETS["tarefa"])

    def test_windows_pipe_lab_context(self):
        self.write("docs/TRANSPORTE_IPC_LAB.md", "local pipe fixture")
        self.write("desktop/SentinelCore.ReadTests/WindowsPipeLabTests.cs", "native fixture")
        text = c.generate(self.root, "tarefa", "DESK-04C2A")
        self.assertIn("local pipe fixture", text)
        self.assertIn("`desktop/SentinelCore.ReadTests/WindowsPipeLabTests.cs`", text)
        self.assertLessEqual(len(text), c.BUDGETS["tarefa"])

    def test_windows_peer_lab_context(self):
        self.write("docs/IDENTIDADE_IPC_WINDOWS_LAB.md", "peer lab fixture")
        self.write("desktop/SentinelCore.ReadTests/WindowsPipePeerTests.cs", "peer fixture")
        text = c.generate(self.root, "tarefa", "DESK-04C2B")
        self.assertIn("peer lab fixture", text)
        self.assertIn("`desktop/SentinelCore.ReadTests/WindowsPipePeerTests.cs`", text)
        self.assertLessEqual(len(text), c.BUDGETS["tarefa"])

    def test_isolation_matrix_context(self):
        self.write("docs/MATRIZ_ISOLAMENTO_IPC.md", "isolation matrix fixture")
        self.write("desktop/SentinelCore.ReadTests/WindowsPipeIsolationTests.cs", "probe fixture")
        text = c.generate(self.root, "tarefa", "DESK-04C3")
        self.assertIn("isolation matrix fixture", text)
        self.assertIn("`desktop/SentinelCore.ReadTests/WindowsPipeIsolationTests.cs`", text)
        self.assertLessEqual(len(text), c.BUDGETS["tarefa"])

    def test_authorization_context(self):
        self.write("docs/AUTORIZACAO_OPERACOES_LAB.md", "authorization fixture")
        self.write("desktop/SentinelCore.Core/OperationAuthorizationLab.cs", "policy fixture")
        text = c.generate(self.root, "tarefa", "DESK-04D")
        self.assertIn("authorization fixture", text)
        self.assertIn("`desktop/SentinelCore.Core/OperationAuthorizationLab.cs`", text)
        self.assertLessEqual(len(text), c.BUDGETS["tarefa"])

    def test_audit_context(self):
        self.write("docs/AUDITORIA_OPERACOES_LAB.md", "audit fixture")
        self.write("desktop/SentinelCore.Core/OperationAuditLab.cs", "audit model fixture")
        text = c.generate(self.root, "tarefa", "DESK-04E")
        self.assertIn("audit fixture", text)
        self.assertIn("`desktop/SentinelCore.Core/OperationAuditLab.cs`", text)
        self.assertLessEqual(len(text), c.BUDGETS["tarefa"])

    def test_doc_truncation(self):
        self.write("ROADMAP.md", "x" * 50000)
        text = c.generate(self.root, "tecnico")
        self.assertIn("Trecho truncado", text)
        self.assertLessEqual(len(text), c.BUDGETS["tecnico"])

    def test_compact_context_prioritizes_next_action(self):
        self.report()
        self.write("docs/ESTADO_ATUAL.md", "## Baseline\n" + "historic " * 10000 + "\n## Próxima ação\n**Proxima acao:** next fixture\n")
        text = c.generate(self.root)
        self.assertIn("next fixture", text)
        self.assertIn("Etapas aprovadas: 1/1", text)
        self.assertNotIn("historic historic", text)
        self.assertNotIn("Arquivos tecnicos para consulta", text)
        self.assertNotIn("PRIVATE_STDOUT", text)
        self.assertLessEqual(len(text), c.BUDGETS["resumido"])

    def test_compact_context_retains_nonapproved_stage(self):
        self.report()
        p = self.root / c.REPORT
        r = json.loads(p.read_text(encoding="utf-8"))
        r["etapas"].append(dict(id="python_tests", status="falhou", codigo_saida=1, stderr="PRIVATE_ERROR"))
        r["status"] = "falhou"
        self.write(c.REPORT, json.dumps(r))
        text = c.generate(self.root)
        self.assertIn("Etapas aprovadas: 1/2", text)
        self.assertIn("Etapa python_tests: falhou", text)
        self.assertNotIn("PRIVATE_ERROR", text)

    def test_operational_flow_prioritized_in_all_modes(self):
        flow = (Path(__file__).resolve().parents[1] / c.FLOW).read_text(encoding="utf-8")
        self.write(c.FLOW, flow)
        self.write("docs/ESTADO_ATUAL.md", "history " * 12000 + "\n**Proxima acao:** next fixture\n")
        self.write("ROADMAP.md", "history " * 12000)
        for mode in c.BUDGETS:
            with self.subTest(mode=mode):
                text = c.generate(self.root, mode, "PROT-04I" if mode == "tarefa" else None)
                for token in (r"C:\Projetos\SentinelCore-Patches\Pendentes", r"C:\Projetos\SentinelCore-Patches\Aplicados",
                              "--ignore-space-change --check --whitespace=error", "--permitir-bypass", "Get-ExecutionPolicy -List",
                              "MachinePolicy/UserPolicy", "registrar_validacao.py --contexto", "git archive --format=zip",
                              "next fixture", "docs/VISAO_DO_PRODUTO.md", "ícones locais", "detalhes técnicos expansíveis"):
                    self.assertIn(token, text)
                self.assertIn(flow.strip(), text)
                self.assertEqual(text.count("## Proxima acao documentada"), 1)
                self.assertLess(text.index("next fixture"), text.index("## Ultima validacao tecnica"))
                self.assertLessEqual(len(text), c.BUDGETS[mode])

    def test_missing_flow_and_state_are_explicit(self):
        (self.root / "docs/ESTADO_ATUAL.md").unlink()
        text = c.generate(self.root, "completo")
        self.assertIn("Fluxo operacional ausente", text)
        self.assertIn("proxima acao nao localizada", text)

    def test_oversized_operational_flow_refused(self):
        self.write(c.FLOW, "x" * (c.FLOW_LIMIT + 1))
        with self.assertRaisesRegex(RuntimeError, "Fluxo operacional"):
            c.generate(self.root, "completo")

    def test_long_next_action_explicitly_truncated(self):
        self.write("docs/ESTADO_ATUAL.md", "**Proxima acao:** " + "a" * 2000)
        text = c.generate(self.root, "tecnico")
        self.assertIn("a" * c.ACTION_LIMIT + " [Trecho truncado; consultar ESTADO_ATUAL.md]", text)

    def test_unstable_report(self):
        self.report()
        p = self.root / c.REPORT
        r = json.loads(p.read_text(encoding="utf-8"))
        r["sha256_entradas_depois"] = "0" * 64
        self.write(c.REPORT, json.dumps(r))
        self.assertIn("indeterminada", c.generate(self.root))


class MenuTests(unittest.TestCase):
    def select(self, *answers):
        with patch("builtins.input", side_effect=answers), contextlib.redirect_stdout(io.StringIO()):
            return c.escolher_modo()

    def test_default_and_direct_choices(self):
        for choice, mode in (("", "resumido"), ("1", "resumido"), ("2", "tecnico"), ("4", "completo")):
            with self.subTest(choice=choice):
                self.assertEqual(self.select(choice), (mode, None))

    def test_invalid_choice_retries(self):
        self.assertEqual(self.select("x", "9", "2"), ("tecnico", None))

    def test_task_validates_and_normalizes(self):
        self.assertEqual(self.select("3", "../private", "fnd-02b"), ("tarefa", "FND-02B"))
        self.assertEqual(self.select("3", "desk-04c1"), ("tarefa", "DESK-04C1"))
        self.assertEqual(self.select("3", "desk-04c2a"), ("tarefa", "DESK-04C2A"))
        self.assertEqual(self.select("3", "FND-09"), ("tarefa", "FND-09"))
        self.assertEqual(self.select("3", "desk-01"), ("tarefa", "DESK-01"))

    def test_menu_cancel_preserves_output(self):
        for answers in (("0",), ("3", "0")):
            with patch.object(sys, "argv", ["tool", "--interativo"]), patch("builtins.input", side_effect=answers), patch.object(c, "generate") as gen, contextlib.redirect_stdout(io.StringIO()):
                self.assertEqual(c.main(), 0)
                gen.assert_not_called()

    def test_interruption_preserves_output(self):
        for exc in (EOFError, KeyboardInterrupt):
            with patch.object(sys, "argv", ["tool", "--interativo"]), patch("builtins.input", side_effect=exc), patch.object(c, "generate") as gen, contextlib.redirect_stdout(io.StringIO()):
                self.assertEqual(c.main(), 130)
                gen.assert_not_called()

    def test_direct_mode_remains_noninteractive(self):
        with tempfile.TemporaryDirectory() as temp, patch.object(c, "ROOT", Path(temp).resolve()), patch.object(sys, "argv", ["tool"]), patch("builtins.input") as prompt, patch.object(c, "generate", return_value="context") as gen, contextlib.redirect_stdout(io.StringIO()):
            self.assertEqual(c.main(), 0)
            prompt.assert_not_called()
            gen.assert_called_once_with(c.ROOT, "resumido", None)
            self.assertEqual((c.ROOT / c.OUT).read_text(), "context")

    def test_interactive_task_writes_selected_context(self):
        with tempfile.TemporaryDirectory() as temp, patch.object(c, "ROOT", Path(temp).resolve()), patch.object(sys, "argv", ["tool", "--interativo"]), patch("builtins.input", side_effect=["3", "FND-02B"]), patch.object(c, "generate", return_value="task context") as gen, contextlib.redirect_stdout(io.StringIO()):
            self.assertEqual(c.main(), 0)
            gen.assert_called_once_with(c.ROOT, "tarefa", "FND-02B")
            self.assertEqual((c.ROOT / c.OUT).read_text(), "task context")

    def test_conflicting_flags_rejected(self):
        for flags in (("--modo", "tecnico"), ("--tarefa", "FND-02B")):
            with patch.object(sys, "argv", ["tool", "--interativo", *flags]), patch("builtins.input") as prompt, contextlib.redirect_stderr(io.StringIO()), self.assertRaises(SystemExit) as error:
                c.main()
            self.assertEqual(error.exception.code, 2)
            prompt.assert_not_called()


if __name__ == "__main__":
    unittest.main()
