import io
import re
import sys
import subprocess
import json
from pathlib import Path
import tempfile
import unittest
from unittest.mock import patch

sys.path.insert(0, str(Path(__file__).resolve().parents[1] / "tools"))
import validar_projeto as v


class ValidationTests(unittest.TestCase):
    def setUp(self):
        self.tmp = tempfile.TemporaryDirectory()
        self.addCleanup(self.tmp.cleanup)
        self.root = Path(self.tmp.name)
        for file in ("StationCare.ps1", "StationCare.bat", "StationCare_Automatico.bat", "tests/FND-02A.ps1", "tests/FND-02B1.ps1", "tests/FND-02B2.ps1", "tests/FND-02B3.ps1", "tests/FND-02B4.ps1", "tests/FND-03A.ps1", "tests/FND-03B.ps1", "tests/FND-03C.ps1", "tests/FND-03D.ps1", "tests/FND-04A.ps1", "tests/DESK-03A.ps1", "tests/FND-05A.ps1", "tests/FND-05B.ps1", "tests/FND-05C.ps1", "tests/FND-06A.ps1", "tests/FND-06B.ps1", "tests/FND-06C.ps1", "tests/FND-07B.ps1", "tests/FND-08A.ps1", "tests/FND-08B.ps1", "tests/FND-08C.ps1"):
            p = self.root / file
            p.parent.mkdir(parents=True, exist_ok=True)
            p.write_text("fixture")
        self.calls = []
        self.timeouts = []
        self.overrides = {}

    def fake_run(self, root, command, *, timeout=v.TIMEOUT):
        self.calls.append(command)
        self.timeouts.append(timeout)
        if command[0] == "git":
            return 0, {"branch": "feature/doc-02", "rev-parse": "a" * 40, "status": ""}[command[1]], ""
        if command[1:] == ["tools/build.py", "--check"]:
            key, default = "build_check", (0, "BUILD_CHECK_OK\n", "")
        elif command[1] == "tools/build.py":
            key, default = "build", (0, "2520 linhas\n", "")
        elif command[1] == "tools/pscheck.py":
            key, default = "pscheck", (0, "OK: delimitadores balanceados\n", "")
        elif command[1] == "-m":
            key, default = "python", (0, "", "Ran 14 tests in 1s\n\nOK\n")
        elif "-File" in command:
            key, default = "ps_test", (0, v.PS_TESTS[command[-1]] + "\n", "")
            if command[-1] == "tests/FND-03D.ps1":
                key, default = "fnd03d", (0, self.fnd03d_output(), "")
            elif command[-1] == "tests/FND-04A.ps1":
                key, default = "fnd04a", (0, self.fnd04a_output(), "")
            elif command[-1] == "tests/DESK-03A.ps1":
                key, default = "desk03a", (0, "\n".join([f"PASS: {i:02d}/8 assertion {i}" for i in range(1,9)] + [v.PS_TESTS[command[-1]]]) + "\n", "")
            elif command[-1] == "tests/FND-05A.ps1":
                key, default = "fnd05a", (0, "\n".join([f"PASS: {i:02d}/12 assertion {i}" for i in range(1,13)] + [v.PS_TESTS[command[-1]]]) + "\n", "")
            elif command[-1] == "tests/FND-05B.ps1":
                key, default = "fnd05b", (0, "\n".join([f"PASS: {i:02d}/10 assertion {i}" for i in range(1,11)] + [v.PS_TESTS[command[-1]]]) + "\n", "")
            elif command[-1] == "tests/FND-05C.ps1":
                key, default = "fnd05c", (0, "\n".join([f"PASS: {i:02d}/12 assertion {i}" for i in range(1,13)] + [v.PS_TESTS[command[-1]]]) + "\n", "")
            elif command[-1] == "tests/FND-06A.ps1":
                key, default = "fnd06a", (0, "\n".join([f"PASS: {i:02d}/14 assertion {i}" for i in range(1,15)] + [v.PS_TESTS[command[-1]]]) + "\n", "")
            elif command[-1] == "tests/FND-06B.ps1":
                key, default = "fnd06b", (0, "\n".join([f"PASS: {i:02d}/16 assertion {i}" for i in range(1,17)] + [v.PS_TESTS[command[-1]]]) + "\n", "")
            elif command[-1] == "tests/FND-06C.ps1":
                key, default = "fnd06c", (0, "\n".join([f"PASS: {i:02d}/20 assertion {i}" for i in range(1,21)] + [v.PS_TESTS[command[-1]]]) + "\n", "")
            elif command[-1] == "tests/FND-07B.ps1":
                key, default = "fnd07b", (0, "\n".join([f"PASS: {i:02d}/14 assertion {i}" for i in range(1,15)] + [v.PS_TESTS[command[-1]]]) + "\n", "")
            elif command[-1] == "tests/FND-08A.ps1":
                key, default = "fnd08a", (0, "\n".join([f"PASS: {i:02d}/12 assertion {i}" for i in range(1,13)] + [v.PS_TESTS[command[-1]]]) + "\n", "")
            elif command[-1] == "tests/FND-08B.ps1":
                key, default = "fnd08b", (0, "\n".join([f"PASS: {i:02d}/12 assertion {i}" for i in range(1,13)] + [v.PS_TESTS[command[-1]]]) + "\n", "")
            elif command[-1] == "tests/FND-08C.ps1":
                key, default = "fnd08c", (0, "\n".join([f"PASS: {i:02d}/12 assertion {i}" for i in range(1,13)] + [v.PS_TESTS[command[-1]]]) + "\n", "")
        elif "PS51_OK" in command[-1]:
            key, default = "version", (0, "PS51_OK\n", "")
        else:
            key, default = "parser", (0, "PARSER_OK\n", "")
        return self.overrides.get(key, default)

    def execute(self, shell="powershell.exe", bypass=False):
        with patch.object(v, "run", self.fake_run):
            return v.validate(self.root, shell, bypass)

    def test_only_full_report_written_and_counts_preserved(self):
        r = self.execute()
        target = self.root.resolve() / "validacao.json"
        v.write_report(target, r)
        self.assertEqual(json.loads(target.read_bytes()), r)
        self.assertFalse(target.with_name("validacao_resumo.json").exists())
        counts = v.report_counts(r)
        self.assertEqual(counts["testes_em_etapas_aprovadas"], {"PowerShell": 325, "Python": 14, "C#": 0})
        self.assertEqual(counts["testes_total_aprovados"], 339)

    def test_full_report_preserves_failed_and_blocked_details(self):
        self.overrides["parser"] = (1, "fixture output", "fixture error")
        r = self.execute()
        target = self.root.resolve() / "validacao.json"
        v.write_report(target, r)
        steps = {s["id"]: s for s in json.loads(target.read_bytes())["etapas"]}
        self.assertEqual(steps["parser"]["stderr"], "fixture error")
        self.assertEqual(steps["parser"]["stdout"], "fixture output")
        self.assertIn("motivo", steps["tests/FND-06C.ps1"])
        self.assertEqual(v.report_counts(r)["testes_em_etapas_aprovadas"]["PowerShell"], 0)

    def test_counts_do_not_invent_count_for_ambiguous_output(self):
        r = self.execute()
        step = next(s for s in r["etapas"] if s["id"] == "python_tests")
        step["stderr"] += "Ran 99 tests in 1s\n"
        self.assertIsNone(v.report_counts(r)["testes_total_aprovados"])

    def test_historical_summary_is_not_deleted_or_overwritten(self):
        target = self.root.resolve() / "validacao.json"
        old = target.with_name("validacao_resumo.json")
        old.write_bytes(b"historical fixture")
        v.write_report(target, self.execute())
        self.assertEqual(old.read_bytes(), b"historical fixture")

    def test_success(self):
        r = self.execute()
        self.assertEqual(r["status"], "aprovado")
        self.assertEqual(r["homologacao_funcional"], "nao executada")
        self.assertEqual(len(r["sha256_stationcare"]), 64)

    def test_pscheck_false_zero(self):
        self.overrides["pscheck"] = (0, "linha 1: erro", "")
        self.assertEqual(self.execute()["status"], "falhou")

    def test_stale_artifact_blocks_regeneration_and_powershell(self):
        self.overrides["build_check"] = (1, "", "fixture mismatch")
        result = self.execute()
        self.assertEqual(result["status"], "falhou")
        self.assertEqual(result["etapas"][0]["id"], "build_reproducibility")
        self.assertEqual(result["etapas"][1]["status"], "bloqueado")
        self.assertFalse(any(c[1:] == ["tools/build.py"] for c in self.calls))
        self.assertFalse(any(c[0] == "powershell.exe" for c in self.calls))

    def test_build_check_requires_exact_marker_and_no_stderr(self):
        for out, err in (("", ""), ("BUILD_CHECK_OK", "warning"),
                         ("BUILD_CHECK_OK\nextra", "")):
            with self.subTest(out=out, err=err):
                self.overrides["build_check"] = (0, out, err)
                self.assertEqual(self.execute()["status"], "falhou")

    def test_build_must_preserve_checked_bytes(self):
        original = self.fake_run
        def mutate(root, command, *, timeout=v.TIMEOUT):
            result = original(root, command, timeout=timeout)
            if command[1:] == ["tools/build.py"]:
                (root / "StationCare.bat").write_bytes(b"different")
            return result
        with patch.object(v, "run", mutate):
            result = v.validate(self.root, "powershell.exe")
        self.assertEqual(result["status"], "falhou")
        self.assertEqual(result["etapas"][1]["status"], "falhou")
        self.assertFalse(any(c[0] == "powershell.exe" for c in self.calls))

    def test_build_failure_blocks_parser_and_ps_test(self):
        self.overrides["build"] = (1, "", "failed")
        r = self.execute()
        self.assertEqual(r["status"], "falhou")
        self.assertFalse(any(c[0] == "powershell.exe" for c in self.calls))
        self.assertIsNone(r["sha256_stationcare"])

    def test_no_powershell(self):
        self.assertEqual(self.execute(None)["status"], "bloqueado")

    def test_wrong_version(self):
        self.overrides["version"] = (1, "", "")
        self.assertEqual(self.execute()["status"], "falhou")
        self.assertFalse(any("-File" in c for c in self.calls))

    def test_parser_failure_blocks_ps_test(self):
        self.overrides["parser"] = (1, "syntax error", "")
        self.assertEqual(self.execute()["status"], "falhou")
        self.assertFalse(any("-File" in c for c in self.calls))

    def test_no_test_marker(self):
        self.overrides["ps_test"] = (0, "", "")
        self.assertEqual(self.execute()["status"], "falhou")

    def fnd03d_output(self):
        return "\n".join([f"PASS: {i:02d}/22 assertion {i}" for i in range(1, 23)]
                         + [v.PS_TESTS["tests/FND-03D.ps1"]]) + "\n"

    def test_fnd03d_missing_records_rejected(self):
        lines = self.fnd03d_output().splitlines()
        self.overrides["fnd03d"] = (0, "\n".join(lines[:12] + lines[-1:]), "")
        r = self.execute()
        self.assertEqual(r["status"], "falhou")
        self.assertEqual(next(s for s in r["etapas"] if s["id"] == "tests/FND-03D.ps1")["status"], "falhou")

    def test_fnd03d_duplicate_names_rejected(self):
        output = self.fnd03d_output().replace("22/22 assertion 22", "22/22 assertion 21")
        self.assertFalse(v.fnd03d_tests_ok(output, ""))

    def test_fnd03d_wrong_number_rejected(self):
        output = self.fnd03d_output().replace("22/22 assertion 22", "21/22 assertion 22")
        self.assertFalse(v.fnd03d_tests_ok(output, ""))

    def test_fnd03d_stderr_rejected(self):
        self.assertFalse(v.fnd03d_tests_ok(self.fnd03d_output(), "unexpected error"))

    def fnd04a_output(self):
        return "\n".join([f"PASS: {i:02d}/25 assertion {i}" for i in range(1, 26)]
                         + [v.PS_TESTS["tests/FND-04A.ps1"]]) + "\n"

    def test_fnd04a_incomplete_ledger_rejected(self):
        self.overrides["fnd04a"] = (0, v.PS_TESTS["tests/FND-04A.ps1"], "")
        self.assertEqual(self.execute()["status"], "falhou")

    def test_fnd05a_incomplete_ledger_rejected(self):
        self.overrides["fnd05a"] = (0, v.PS_TESTS["tests/FND-05A.ps1"], "")
        self.assertEqual(self.execute()["status"], "falhou")

    def test_fnd05b_incomplete_ledger_rejected(self):
        self.overrides["fnd05b"] = (0, v.PS_TESTS["tests/FND-05B.ps1"], "")
        self.assertEqual(self.execute()["status"], "falhou")

    def test_fnd05c_incomplete_ledger_rejected(self):
        self.overrides["fnd05c"] = (0, v.PS_TESTS["tests/FND-05C.ps1"], "")
        self.assertEqual(self.execute()["status"], "falhou")

    def test_fnd06a_incomplete_ledger_rejected(self):
        self.overrides["fnd06a"] = (0, v.PS_TESTS["tests/FND-06A.ps1"], "")
        self.assertEqual(self.execute()["status"], "falhou")

    def test_fnd06b_incomplete_ledger_rejected(self):
        self.overrides["fnd06b"] = (0, v.PS_TESTS["tests/FND-06B.ps1"], "")
        self.assertEqual(self.execute()["status"], "falhou")

    def test_fnd06c_incomplete_ledger_rejected(self):
        self.overrides["fnd06c"] = (0, v.PS_TESTS["tests/FND-06C.ps1"], "")
        self.assertEqual(self.execute()["status"], "falhou")

    def test_fnd07b_incomplete_ledger_rejected(self):
        self.overrides["fnd07b"] = (0, v.PS_TESTS["tests/FND-07B.ps1"], "")
        self.assertEqual(self.execute()["status"], "falhou")

    def test_fnd08a_incomplete_ledger_rejected(self):
        self.overrides["fnd08a"] = (0, v.PS_TESTS["tests/FND-08A.ps1"], "")
        self.assertEqual(self.execute()["status"], "falhou")

    def test_fnd08b_incomplete_ledger_rejected(self):
        self.overrides["fnd08b"] = (0, v.PS_TESTS["tests/FND-08B.ps1"], "")
        self.assertEqual(self.execute()["status"], "falhou")

    def test_fnd08c_incomplete_ledger_rejected(self):
        self.overrides["fnd08c"] = (0, v.PS_TESTS["tests/FND-08C.ps1"], "")
        self.assertEqual(self.execute()["status"], "falhou")

    def test_execution_id_wiring(self):
        root = Path(__file__).resolve().parents[1]
        server = (root / "src/07_servidor.ps1").read_text(encoding="utf-8-sig")
        task = (root / "src/06_tarefas.ps1").read_text(encoding="utf-8-sig")
        self.assertIn("$E.ExecucaoId = [guid]::NewGuid().ToString('D')", server)
        self.assertIn("execucao_id = $E.ExecucaoId", server)
        self.assertIn("Add-Historico $E $status", task)
        self.assertIn("execucao_id = $E.ExecucaoId", task)

    def test_penalty_group_producers(self):
        root = Path(__file__).resolve().parents[1]
        diag = (root / "src/02_diagnostico.ps1").read_text(encoding="utf-8-sig")
        analysis = (root / "src/03_analise.ps1").read_text(encoding="utf-8-sig")
        for key in ("CPU-001", "RAM-001", "UPTIME-001", "REBOOT-001", "PNP-001", "STARTUP-001", "DISK-SYSTEM-FREE-001"):
            self.assertIn("'" + key + "'", diag)
            self.assertIn("-regraScore '" + key + "'", analysis)
        self.assertIn("Get-SCPenalidadesDiag $Global:SC.Relatorio $Global:SC.Achados", diag)

    def test_terminal_publication_contract(self):
        root = Path(__file__).resolve().parents[1]
        task = (root / "src/06_tarefas.ps1").read_text(encoding="utf-8-sig")
        server = (root / "src/07_servidor.ps1").read_text(encoding="utf-8-sig")
        ui = (root / "src/ui.html").read_text(encoding="utf-8-sig")
        worker = task.split("function Executar-Tarefa", 1)[1]
        self.assertNotIn("Add-Historico", worker)
        self.assertNotIn("Pct = 100", worker)
        finalizer = server.split("function Finalizar-Job", 1)[1].split("function Iniciar-Tarefa", 1)[0]
        self.assertLess(finalizer.index("EndInvoke"), finalizer.index("Complete-SCTaskState"))
        self.assertIn("statusExecucao = $(if (-not $E.Rodando)", server)
        self.assertIn("cancelamentoSolicitado", server)
        self.assertIn("e.statusExecucao === 'cancelado'", ui)
        self.assertIn("Math.min(99, Number.isFinite(e.pct)", ui)
        self.assertNotIn("e.rodando ? Math.max(3, e.pct) : 100", ui)

    def test_risk_ack_catalog_and_gate(self):
        import re
        root = Path(__file__).resolve().parents[1]
        server = (root / "src/07_servidor.ps1").read_text(encoding="utf-8-sig")
        ui = (root / "src/ui.html").read_text(encoding="utf-8-sig")
        policy = server.split("function Get-SCTaskRiskDecision", 1)[1].split("function Finalizar-Job", 1)[0]
        tasks = re.findall(r"'([a-z-]+)'", policy.split("# Rede is always guarded:", 1)[1].split("if (Test-SCRiskConfirmation", 1)[0])
        self.assertCountEqual(tasks, ["corrigir", "otimizar", "inicializacao-alterar", "rede", "reparo", "atualizacoes-buscar", "atualizacoes-instalar", "desfazer"])
        catalog = ui.split("const RISCO_LEGADO = Object.freeze({", 1)[1].split("});", 1)[0]
        self.assertCountEqual(re.findall(r"(?m)^  '?([a-z-]+)'?:", catalog), tasks + ["cancelar-reinicio"])
        route = server.split("'^/api/executar$'", 1)[1].split("'^/api/cancelar$'", 1)[0]
        self.assertLess(route.index("Get-SCTaskRiskDecision $corpo"), route.index("Iniciar-Tarefa"))
        self.assertIn("if (!pedido.confirmacaoRisco) return false;", ui)
        self.assertIn("return {operacao, aceito:true};", ui)
        self.assertIn("if (!await confirmar('Confirmar risco da operação'", ui)
        self.assertNotIn("Reinício cancelado.", ui)

    def test_legacy_cancel_contract(self):
        root = Path(__file__).resolve().parents[1]
        server = (root / "src/07_servidor.ps1").read_text(encoding="utf-8-sig")
        ui = (root / "src/ui.html").read_text(encoding="utf-8-sig")
        self.assertNotIn("BeginStop", server)
        self.assertIn("Get-SCCancelDecision $Global:Estado $Script:Job $corpo", server)
        self.assertIn("{id, forcar:false}", ui)
        self.assertIn("e.cancelavel === true", ui)
        self.assertNotIn("Forçar parada", ui)

    def test_cleanup_lab_not_dispatched(self):
        root = Path(__file__).resolve().parents[1]
        model = (root / "src/04_limpeza_otimizacao.ps1").read_text(encoding="utf-8-sig").split("function Invoke-SCLimpezaLaboratorio", 1)[1].split("# 4. OTIMIZA", 1)[0]
        for forbidden in ("Get-Service", "Stop-Service", "Start-Service", "Set-Service", "Remove-Item", "Invoke-Expression", "Start-Process"):
            self.assertNotIn(forbidden, model)
        for name in ("06_tarefas.ps1", "07_servidor.ps1", "ui.html"):
            self.assertNotIn("Invoke-SCLimpezaLaboratorio", (root / "src" / name).read_text(encoding="utf-8-sig"))
        self.assertIn("Limpeza real bloqueada", (root / "src/04_limpeza_otimizacao.ps1").read_text(encoding="utf-8-sig"))

    def test_legacy_instance_scope_order(self):
        root = Path(__file__).resolve().parents[1]
        generated = (root / "StationCare.ps1").read_text(encoding="utf-8-sig")
        acquire = generated.index("$scOwnedLease = New-SCInstanceLease 'Global\\SentinelCore.Legacy.Server.v1'")
        self.assertLess(generated.index("if ($Automatico)"), acquire)
        self.assertLess(acquire, generated.index("$Global:SCConfigFile ="))
        self.assertLess(acquire, generated.index("$Script:Motor = [runspacefactory]::CreateRunspace()"))
        self.assertIn("Test-SCParentLease $SCMutexPai $SCMutexPaiPid", generated[:acquire])
        self.assertIn("SetVariable('SCMutexPai', $scOwnedLease)", generated[acquire:])
        final = generated.rsplit("} finally {", 1)[-1]
        self.assertIn("if (Close-SCServerResources $listener $Script:Job $Script:Motor) { Close-SCInstanceLease $scOwnedLease }", final)
        self.assertIn("throw 'Encerramento do motor nao confirmado.'", final)
        self.assertTrue(final.rstrip().endswith("exit 0"))

    def test_python_suite_and_desktop_repro_get_extended_timeout(self):
        self.desktop_project()
        with patch.object(v.shutil, "which", return_value="dotnet"):
            self.execute()
        python_calls = 0
        for command, timeout in zip(self.calls, self.timeouts):
            if command[1:3] == ["-m", "unittest"]:
                self.assertEqual(timeout, 300)
                python_calls += 1
            elif command[1:] == ["tools/check_desktop_build.py"]:
                self.assertEqual(timeout, 300)
            else:
                self.assertEqual(timeout, 120)
        self.assertEqual(python_calls, 1)
        self.assertTrue(any(c[1:] == ["tools/build_desktop.py"] for c in self.calls))

    def test_timeout_is_failure_and_reports_effective_limit(self):
        for limit in (120, 300):
            with self.subTest(limit=limit), patch.object(v.subprocess, "run",
                    side_effect=subprocess.TimeoutExpired(["fixture"], limit)) as mocked:
                step = v.record(self.root, "fixture", ["fixture"], timeout=limit)
                self.assertEqual(mocked.call_args.kwargs["timeout"], limit)
                self.assertEqual(step["status"], "falhou")
                self.assertIsNone(step["codigo_saida"])
                self.assertEqual(step["stderr"], f"Timeout ({limit} s)")

    def test_zero_python_tests(self):
        self.overrides["python"] = (0, "", "Ran 0 tests in 0s\nOK\n")
        self.assertEqual(self.execute()["status"], "falhou")

    def test_bypass_only_test_process(self):
        self.execute(bypass=True)
        self.assertEqual(sum("Bypass" in c for c in self.calls), len(v.PS_TESTS))
        self.assertTrue(any("Bypass" in c and "-File" in c for c in self.calls))

    def test_input_mutation_blocks_approval(self):
        original = self.fake_run
        def mutate(root, command, *, timeout=v.TIMEOUT):
            result = original(root, command, timeout=timeout)
            if command[1] == "-m":
                (root / "tests/FND-02A.ps1").write_text("changed")
            return result
        with patch.object(v, "run", mutate):
            r = v.validate(self.root, "powershell.exe")
        self.assertEqual(r["status"], "bloqueado")
        self.assertIn("technical_context", [x["id"] for x in r["etapas"]])

    def test_generated_mutation_blocks_approval(self):
        original = self.fake_run
        def mutate(root, command, *, timeout=v.TIMEOUT):
            result = original(root, command, timeout=timeout)
            if command[1] == "-m":
                (root / "StationCare.ps1").write_text("changed")
            return result
        with patch.object(v, "run", mutate):
            r = v.validate(self.root, "powershell.exe")
        self.assertEqual(r["status"], "bloqueado")
        self.assertIn("artifact_context", [x["id"] for x in r["etapas"]])

    def desktop_project(self):
        p = self.root / "desktop/SentinelCore.Desktop/SentinelCore.Desktop.csproj"
        p.parent.mkdir(parents=True)
        p.write_text("fixture")
        t = self.root / "desktop/SentinelCore.ReadTests/SentinelCore.ReadTests.csproj"
        t.parent.mkdir(parents=True)
        t.write_text("fixture")

    def test_desktop_sdk_missing_blocks_approval(self):
        self.desktop_project()
        with patch.object(v.shutil, "which", return_value=None):
            result = self.execute()
        self.assertEqual(result["status"], "bloqueado")
        self.assertIsNone(result["sha256_desktop"])

    def test_desktop_false_marker_without_exe_fails(self):
        self.desktop_project()
        original = self.fake_run
        def fake(root, command, *, timeout=v.TIMEOUT):
            if command[1] == "tools/build_desktop.py":
                return 0, "DESKTOP_BUILD_OK\n", ""
            return original(root, command, timeout=timeout)
        with patch.object(v.shutil, "which", return_value="dotnet"), patch.object(v, "run", fake):
            result = v.validate(self.root, "powershell.exe")
        self.assertEqual(result["status"], "falhou")
        self.assertIsNone(result["sha256_desktop"])

    def test_desktop_build_reports_artifact_hash(self):
        self.check_desktop_validation()

    def test_desktop_repro_failure_fails_validation(self):
        self.check_desktop_validation(repro=(0, "DESKTOP_REPRO_OK\n", ""))

    def test_desktop_bundle_mutation_blocks_approval(self):
        self.check_desktop_validation(mutate=True)

    def test_desktop_repro_ledger_rejects_incomplete_or_wrong_evidence(self):
        good = "DESKTOP_REPRO_SDK=10.0.100\nDESKTOP_REPRO_SHA256=" + "a" * 64 + "\nDESKTOP_REPRO_OK\n"
        self.assertTrue(v.desktop_repro_ok(good, ""))
        for bad in ("DESKTOP_REPRO_OK", good.replace("10.0.100", "9.0.100"),
                    good.replace("a" * 64, "a" * 63), good + "extra\n"):
            self.assertFalse(v.desktop_repro_ok(bad, ""))
        self.assertFalse(v.desktop_repro_ok(good, "error"))

    def check_desktop_validation(self, repro=None, mutate=False):
        self.desktop_project()
        original = self.fake_run
        def fake(root, command, *, timeout=v.TIMEOUT):
            if command[1] == "tools/build_desktop.py":
                exe = root / v.DESKTOP_EXE
                exe.parent.mkdir(parents=True)
                exe.write_bytes(b"fixture")
                for name in ("SentinelCore.dll", "SentinelCore.deps.json", "SentinelCore.runtimeconfig.json", "System.Management.dll"):
                    (exe.parent / name).write_bytes(b"fixture")
                return 0, "DESKTOP_BUILD_OK\n", ""
            if command[1:] == ["tools/check_desktop_build.py"]:
                self.assertEqual(timeout, 300)
                return repro or (0, "DESKTOP_REPRO_SDK=10.0.100\nDESKTOP_REPRO_SHA256=" + "a" * 64 + "\nDESKTOP_REPRO_OK\n", "")
            if command[:2] == ["dotnet", "run"]:
                if mutate:
                    (root / v.DESKTOP_EXE).write_bytes(b"changed")
                return 0, self.native_output(), ""
            return original(root, command, timeout=timeout)
        with patch.object(v.shutil, "which", return_value="dotnet"), patch.object(v, "run", fake):
            result = v.validate(self.root, "powershell.exe")
        self.assertEqual(result["status"], "falhou" if repro else "bloqueado" if mutate else "aprovado")
        steps = {s["id"]: s for s in result["etapas"]}
        self.assertEqual(steps["desktop_reproducibility"]["status"], "falhou" if repro else "aprovado")
        self.assertEqual(steps["desktop_read_tests"]["status"], "aprovado")
        if mutate:
            self.assertEqual(steps["desktop_artifact_context"]["status"], "bloqueado")
        self.assertEqual(len(result["sha256_desktop"]), 64)
        self.assertEqual(len(result["sha256_desktop_bundle"]), 64)

    def test_service_build_binds_artifacts_before_native_run(self):
        self.check_service_validation()

    def test_service_build_failure_blocks_native_run(self):
        self.check_service_validation(bad=True)

    def test_service_bundle_mutation_blocks_approval(self):
        self.check_service_validation(mutate=True)

    def check_service_validation(self, bad=False, mutate=False):
        from contexto_integridade import SERVICE_PROJECT, SERVICE_REQUIRED, SERVICE_OUTPUT, SERVICE_TEST_OUTPUT
        self.desktop_project()
        project = self.root / SERVICE_PROJECT
        project.parent.mkdir(parents=True)
        project.write_text("fixture")
        original = self.fake_run
        invoked = []
        def fake(root, command, *, timeout=v.TIMEOUT):
            if command[1] == "tools/build_desktop.py":
                exe = root / v.DESKTOP_EXE
                exe.parent.mkdir(parents=True)
                for name in ("SentinelCore.exe", "SentinelCore.dll", "SentinelCore.deps.json", "SentinelCore.runtimeconfig.json", "System.Management.dll"):
                    (exe.parent / name).write_bytes(b"fixture")
                return 0, "DESKTOP_BUILD_OK\n", ""
            if command[1:] == ["tools/check_desktop_build.py"]:
                return 0, "DESKTOP_REPRO_SDK=10.0.100\nDESKTOP_REPRO_SHA256=" + "a" * 64 + "\nDESKTOP_REPRO_OK\n", ""
            if command[1:] == ["tools/check_service_lab_build.py"]:
                self.assertEqual(timeout, v.SERVICE_BUILD_TIMEOUT)
                invoked.append("build")
                for output in (SERVICE_OUTPUT, SERVICE_TEST_OUTPUT):
                    directory = root / output
                    directory.mkdir(parents=True)
                    for name in SERVICE_REQUIRED:
                        (directory / name).write_bytes(name.encode())
                digest = v.service_bundle_hash(root)
                if bad:
                    (root / SERVICE_TEST_OUTPUT / "SentinelCore.Core.dll").write_bytes(b"different")
                return 0, "SERVICE_LAB_SDK=10.0.404\nSERVICE_LAB_REPRO_SHA256=" + "a"*64 + "\nSERVICE_LAB_BUNDLE_SHA256=" + digest + "\nSERVICE_LAB_BUILD_OK\n", ""
            if command[:2] == ["dotnet", "run"]:
                invoked.append("run")
                self.assertIn("--no-build", command)
                if mutate:
                    (root / SERVICE_TEST_OUTPUT / "SentinelCore.Core.dll").write_bytes(b"changed")
                return 0, self.native_output(), ""
            return original(root, command, timeout=timeout)
        with patch.object(v.shutil, "which", return_value="dotnet"), patch.object(v, "run", fake):
            result = v.validate(self.root, "powershell.exe")
        steps = {s["id"]: s for s in result["etapas"]}
        self.assertEqual(invoked, ["build"] if bad else ["build", "run"])
        self.assertEqual(result["status"], "falhou" if bad else "bloqueado" if mutate else "aprovado")
        self.assertEqual(steps["service_lab_build"]["status"], "falhou" if bad else "aprovado")
        self.assertEqual(steps["desktop_read_tests"]["status"], "bloqueado" if bad else "aprovado")
        self.assertEqual(result["sha256_service_lab_bundle"], None if bad else v.service_bundle_hash(self.root))
        if mutate:
            self.assertEqual(steps["service_lab_artifact_context"]["status"], "bloqueado")

    def native_output(self):
        return "\n".join([f"PASS: {i:02d}/10 assertion {i}" for i in range(1,11)] +
                         ["DESK-03A native: 10 tests passed."] +
                         [f"PASS: {i:02d}/10 rule {i}" for i in range(1,11)] +
                         ["DESK-03B rules: 10 tests passed."] +
                         [f"PASS: {i:02d}/10 environment {i}" for i in range(1,11)] +
                         ["DESK-03C environment: 10 tests passed."] +
                         [f"PASS: {i:02d}/10 security {i}" for i in range(1,11)] +
                         ["DESK-03D security: 10 tests passed."] +
                         [f"PASS: {i:02d}/10 network {i}" for i in range(1,11)] +
                         ["DESK-03E network: 10 tests passed."] +
                         [f"PASS: {i:02d}/10 ipc {i}" for i in range(1,11)] +
                         ["DESK-04B IPC: 10 tests passed."] +
                         [f"PASS: {i:02d}/10 lab {i}" for i in range(1,11)] +
                         ["DESK-04C1 lab: 10 tests passed."] +
                         [f"PASS: {i:02d}/10 pipe {i}" for i in range(1,11)] +
                         ["DESK-04C2A pipe: 10 tests passed."] +
                         [f"PASS: {i:02d}/8 peer {i}" for i in range(1,9)] +
                         ["DESK-04C2B peers: 8 tests passed.",
                          "PASS: 01/3 probe target constrained to disposable pipe and explicit private IPv4",
                          "PASS: 02/3 actual distinct same-logon claimant rejected before application decoding",
                          "PASS: 03/3 actual server differs from separate live expected process and is denied",
                          "DESK-04C3 isolation: 3 tests passed."] +
                         [
                          'PASS: 01/12 deny without grant and complete evidence',
                          'PASS: 02/12 closed catalog and valid fixture identity',
                          'PASS: 03/12 administrator alone is not authorization',
                          'PASS: 04/12 separate requester and authorizer simulated spooler',
                          'PASS: 05/12 defender update is simulation only',
                          'PASS: 06/12 duplicate grant and replay denied',
                          'PASS: 07/12 request binding and burn on mismatch',
                          'PASS: 08/12 revalidate authorizer and current policy',
                          'PASS: 09/12 expiration boundary and clock rollback denied',
                          'PASS: 10/12 revocation and cancellation fail closed',
                          'PASS: 11/12 one concurrent consume wins',
                          'PASS: 12/12 bounded ledger never evicts replay evidence',
                          "DESK-04D authorization: 12 tests passed."] +
                         [
                          'PASS: 01/10 denial without authorization recorded',
                          'PASS: 02/10 correlated grant and simulated result',
                          'PASS: 03/10 replay denial retained',
                          'PASS: 04/10 invalid identifiers and operation minimized',
                          'PASS: 05/10 revocation and later denial recorded',
                          'PASS: 06/10 expiry and cancellation denied in audit',
                          'PASS: 07/10 disconnect seals outstanding grants',
                          'PASS: 08/10 snapshot detached and sequential',
                          'PASS: 09/10 concurrent consume one result and ordered records',
                          'PASS: 10/10 audit capacity fails closed without eviction',
                          "DESK-04E audit: 10 tests passed."] +
                         [
                          'PASS: 01/10 typed identity and known workgroup',
                          'PASS: 02/10 multiple processors and physical modules',
                          'PASS: 03/10 fixed volumes sorted and zero free valid',
                          'PASS: 04/10 six fixed local projections',
                          'PASS: 05/10 isolated permission failure',
                          'PASS: 06/10 missing sources unknown',
                          'PASS: 07/10 invalid values rejected independently',
                          'PASS: 08/10 ambiguous singleton and row limits',
                          'PASS: 09/10 duplicate volumes unknown and empty distinct',
                          'PASS: 10/10 cancellation before collection',
                          "DESK-05B1 hardware: 10 tests passed."] +
                         [
                          'PASS: 01/10 typed metadata and date',
                          'PASS: 02/10 fixed machine and current user scopes',
                          'PASS: 03/10 32 bit view and known empty',
                          'PASS: 04/10 hidden and malformed metadata',
                          'PASS: 05/10 isolated source denial',
                          'PASS: 06/10 partial source preserves valid entries',
                          'PASS: 07/10 bounded entries and explicit truncation',
                          'PASS: 08/10 sorted entries preserve distinct records',
                          'PASS: 09/10 unavailable distinct from empty and JSON',
                          'PASS: 10/10 cancel before registry reads',
                          "DESK-05B2 software: 10 tests passed."] +
                         [
                          'PASS: 01/10 typed event metadata',
                          'PASS: 02/10 fixed channels and UTC query window',
                          'PASS: 03/10 hints bound to channel provider and id',
                          'PASS: 04/10 invalid metadata and window rejected',
                          'PASS: 05/10 isolated event source denial',
                          'PASS: 06/10 partial scan preserves valid events',
                          'PASS: 07/10 bounded events and explicit truncation',
                          'PASS: 08/10 newest first and distinct channels',
                          'PASS: 09/10 empty distinct from unavailable and JSON',
                          'PASS: 10/10 cancel before event reads',
                          "DESK-05C1 events: 10 tests passed.",
                          'PASS: 01/10 typed startup metadata',
                          'PASS: 02/10 fixed local registry sources',
                          'PASS: 03/10 32 bit system scope',
                          'PASS: 04/10 conservative approval metadata',
                          'PASS: 05/10 isolated source denial',
                          'PASS: 06/10 partial scan rejects invalid and duplicate names',
                          'PASS: 07/10 bounded entries and explicit truncation',
                          'PASS: 08/10 sorted distinct source records',
                          'PASS: 09/10 empty distinct from unavailable and JSON',
                          'PASS: 10/10 cancel before startup reads',
                          "DESK-05C2 startup: 10 tests passed.",
                          'PASS: 01/10 typed adapter configuration',
                          'PASS: 02/10 unknown distinct from empty and false',
                          'PASS: 03/10 invalid fields rejected independently',
                          'PASS: 04/10 bounded adapters and addresses',
                          'PASS: 05/10 empty distinct from unavailable and JSON',
                          'PASS: 06/10 single configured IPv4 gateway only',
                          'PASS: 07/10 ambiguous or incomplete gateway denied',
                          'PASS: 08/10 explicit bounded DNS hostname',
                          'PASS: 09/10 bounded probes and separate execution errors',
                          'PASS: 10/10 cancel before local reads or probes',
                          "DESK-05C3 network details: 10 tests passed.",
                          'PASS: 01/10 versioned report and fixed rule catalog',
                          'PASS: 02/10 known zero and missing rules remain distinct',
                          'PASS: 03/10 unavailable collections never zero or healthy',
                          'PASS: 04/10 aggregate inventory and partial coverage',
                          'PASS: 05/10 known empty distinct from denied source',
                          'PASS: 06/10 duplicate rule evidence rejected',
                          'PASS: 07/10 private raw metadata never exported',
                          'PASS: 08/10 JSON roundtrip and inert encoded HTML',
                          'PASS: 09/10 explicit export creates only requested files',
                          'PASS: 10/10 existing files preserved and wrong extension denied',
                          "DESK-05D reports: 10 tests passed.",
                          'PASS: 01/10 no automatic simulation',
                          'PASS: 02/10 fictional approval and correlated audit',
                          'PASS: 03/10 second catalog operation and detached snapshot',
                          'PASS: 04/10 missing fictional approval denied',
                          'PASS: 05/10 fictional policy denial',
                          'PASS: 06/10 fictional expiry denies consumption',
                          'PASS: 07/10 fictional revocation denies consumption',
                          'PASS: 08/10 replay denied after simulated first use',
                          'PASS: 09/10 invalid catalog and scenario rejected',
                          'PASS: 10/10 bounded audit and close seal the instance',
                          "DESK-05E operations simulation: 10 tests passed.",
                          'PASS: 01/10 fixed local provider and sample',
                          'PASS: 02/10 typed flags preserve false',
                          'PASS: 03/10 local versions and zero age',
                          'PASS: 04/10 explicit offset and invalid dates',
                          'PASS: 05/10 passive mode not inferred as failure',
                          'PASS: 06/10 distinct supported modes',
                          'PASS: 07/10 invalid and missing fields independently unknown',
                          'PASS: 08/10 missing ambiguous and denied source unknown',
                          'PASS: 09/10 minimized typed JSON',
                          'PASS: 10/10 cancellation before provider read',
                          "FND-07A Defender: 10 tests passed.",
                          'PASS: 01/10 bounded configuration',
                          'PASS: 02/10 pre cancelled does not collect',
                          'PASS: 03/10 complete sample preserves zero and UTC',
                          'PASS: 04/10 invalid metrics remain unknown',
                          'PASS: 05/10 empty sample is unavailable',
                          'PASS: 06/10 failure clears reading and recovers',
                          'PASS: 07/10 backoff capped and reset after success',
                          'PASS: 08/10 stop interrupts waiting',
                          'PASS: 09/10 stop cancels active sample without data',
                          'PASS: 10/10 deadline discards late data and forbids overlap',
                          "SVC-01B monitoring lab: 10 tests passed.",
                          'PASS: 01/08 fixed machine rule ids',
                          'PASS: 02/08 known zero and complete coverage',
                          'PASS: 03/08 all CPU and RAM percentage boundaries',
                          'PASS: 04/08 all disk percentage boundaries',
                          'PASS: 05/08 invalid and missing metrics unknown',
                          'PASS: 06/08 partial preserves adverse severity',
                          'PASS: 07/08 desktop projection parity over metric combinations',
                          'PASS: 08/08 minimized typed assessment roundtrip',
                          "SVC-02A machine metric rules: 8 tests passed.",
                          'PASS: 01/08 fixed sources required',
                          'PASS: 02/08 ordered source reads preserve zero',
                          'PASS: 03/08 source failure and invalid value isolated',
                          'PASS: 04/08 all unknown and foreign cancellation isolated',
                          'PASS: 05/08 pre cancellation avoids all sources',
                          'PASS: 06/08 cancel discards sample before remaining sources',
                          'PASS: 07/08 overlapping collection denied',
                          'PASS: 08/08 next cycle admitted after completion',
                          'SVC-02B machine collector lab: 8 tests passed.',
                          'PASS: 01/10 bounded retention configuration',
                          'PASS: 02/10 complete sample projected with zero',
                          'PASS: 03/10 partial retains known severity',
                          'PASS: 04/10 contradictory evidence denied without mutation',
                          'PASS: 05/10 capacity evicts oldest and failure has no assessment',
                          'PASS: 06/10 snapshots detached',
                          'PASS: 07/10 replay overlap and future sample denied',
                          'PASS: 08/10 clock rollback denied',
                          'PASS: 09/10 expiry boundary and replay watermark retained',
                          'PASS: 10/10 new sequence after expiry and minimized projection',
                          'SVC-05A monitoring history lab: 10 tests passed.',
                          'PASS: 01/06 default policy matches architecture',
                          'PASS: 02/06 invalid interval and timeout rejected',
                          'PASS: 03/06 invalid backoff rejected',
                          'PASS: 04/06 degraded outcomes back off with cap',
                          'PASS: 05/06 complete cycle resets delay',
                          'PASS: 06/06 cancelled unknown and invalid delay denied',
                          'SVC-06A monitoring policy: 6 tests passed.',
                          'PASS: 01/08 one terminal record before each wait',
                          'PASS: 02/08 session retention preserves newest records',
                          'PASS: 03/08 partial retains adverse assessment',
                          'PASS: 04/08 stop preserves final correlated record',
                          'PASS: 05/08 session cannot restart sequence',
                          'PASS: 06/08 pre cancellation produces no record',
                          'PASS: 07/08 active cancellation recorded without stale data',
                          'PASS: 08/08 history rejection stops the session explicitly',
                          'SVC-02C monitoring session lab: 8 tests passed.',
                          'PASS: 01/08 archive roundtrip recomputes assessment',
                          'PASS: 02/08 archive does not trust derived state',
                          'PASS: 03/08 archive rejects unknown schema',
                          'PASS: 04/08 archive rejects duplicate sequence',
                          'PASS: 05/08 archive rejects invalid metrics',
                          'PASS: 06/08 archive rejects expired and future records',
                          'PASS: 07/08 archive enforces count and byte bounds',
                          'PASS: 08/08 invalid archive never mutates original history',
                          'SVC-05B monitoring archive lab: 8 tests passed.',
                          'PASS: 01/06 settings roundtrip and defaults',
                          'PASS: 02/06 settings reject unknown schema',
                          'PASS: 03/06 settings enforce policy and retention limits',
                          'PASS: 04/06 settings deny duplicate and additional fields',
                          'PASS: 05/06 settings deny missing and wrong types',
                          'PASS: 06/06 settings require bounded canonical data',
                          'SVC-06B monitoring settings lab: 6 tests passed.',
                          'PASS: 01/10 checkpoint preserves retained sequence',
                          'PASS: 02/10 checkpoint recomputes assessment',
                          'PASS: 03/10 restored sequence rejects replay',
                          'PASS: 04/10 expired checkpoint retains sequence watermark',
                          'PASS: 05/10 empty retained checkpoint preserves last sequence',
                          'PASS: 06/10 checkpoint rejects rollback and policy mismatch',
                          'PASS: 07/10 checkpoint rejects inconsistent sequence',
                          'PASS: 08/10 checkpoint rejects invalid sample and schema',
                          'PASS: 09/10 checkpoint rejects malformed oversized and export data',
                          'PASS: 10/10 fresh checkpoint and detached recovery',
                          'SVC-05C monitoring checkpoint lab: 10 tests passed.',
                          'PASS: 01/06 checkpoint requires stopped session',
                          'PASS: 02/06 recovery does not publish stale live state',
                          'PASS: 03/06 recovered session resumes next sequence',
                          'PASS: 04/06 recovery is detached and rejects corrupt bytes',
                          'PASS: 05/06 rejected history cannot publish checkpoint',
                          'PASS: 06/06 sequence overflow stops before another collection',
                          'SVC-02D monitoring recovery lab: 6 tests passed.',
                          'PASS: 01/06 product bounds preserve valid default',
                          'PASS: 02/06 injected policy accepts exact boundaries',
                          'PASS: 03/06 policy denies excessive collection and timeout',
                          'PASS: 04/06 policy denies excess backoff and retention',
                          'PASS: 05/06 policy denies invalid proposed settings',
                          'PASS: 06/06 invalid policy fails closed without clamping',
                          'SVC-06C monitoring policy limits: 6 tests passed.',
                          'PASS: 01/06 fixed local machine queries',
                          'PASS: 02/06 known zero and free disk semantics',
                          'PASS: 03/06 isolated denied and invalid sources',
                          'PASS: 04/06 invalid volume skips query',
                          'PASS: 05/06 pre cancellation avoids query',
                          'PASS: 06/06 cancelled active query forbids overlap',
                          'SVC-02E machine provider: 6 tests passed.',
                          'PASS: 01/06 policy rejection precedes binding',
                          'PASS: 02/06 binding does not collect',
                          'PASS: 03/06 bound provider denies direct and second session',
                          'PASS: 04/06 bound provider records complete sample',
                          'PASS: 05/06 fresh provider resumes validated sequence',
                          'PASS: 06/06 invalid recovery fails closed without direct fallback',
                          'SVC-02F provider composition lab: 6 tests passed.',
                          'PASS: 01/08 empty store is explicit',
                          'PASS: 02/08 first publication establishes generation',
                          'PASS: 03/08 input and read buffers detached',
                          'PASS: 04/08 invalid candidate preserves current',
                          'PASS: 05/08 stale generation denied',
                          'PASS: 06/08 replacement retains previous generation',
                          'PASS: 07/08 sequence and watermark rollback denied',
                          'PASS: 08/08 concurrent publishers one winner',
                          'SVC-05E checkpoint publication lab: 8 tests passed.',
                          'PASS: 01/08 trusted fixture signature',
                          'PASS: 02/08 untrusted signer rejected',
                          'PASS: 03/08 metadata alteration rejected',
                          'PASS: 04/08 signature alteration rejected',
                          'PASS: 05/08 missing and truncated signature rejected',
                          'PASS: 06/08 metadata bounds enforced',
                          'PASS: 07/08 signature cannot be reused for another version',
                          'PASS: 08/08 unexpected signature padding rejected',
                          'PROT-03B signature primitive lab: 8 tests passed.',
                          'PASS: 01/08 minimized roundtrip preserves zero and null',
                          'PASS: 02/08 bounded records and bytes',
                          'PASS: 03/08 reject unknown schemas',
                          'PASS: 04/08 reject duplicate unknown and missing fields',
                          'PASS: 05/08 reject inconsistent sample and duration',
                          'PASS: 06/08 reject inconsistent counts and origin',
                          'PASS: 07/08 reject malformed and wrong typed JSON',
                          'PASS: 08/08 detached archive and retention boundary',
                          'DESK-08E portable archive: 8 tests passed.',
                          'PASS: 01/14 empty anchor requires both slots absent',
                          'PASS: 02/14 first generation requires absent predecessor',
                          'PASS: 03/14 consecutive anchored generations accepted',
                          'PASS: 04/14 missing or replaced predecessor blocked',
                          'PASS: 05/14 rollback and missing current require manual review',
                          'PASS: 06/14 corrupt current never becomes recovery candidate',
                          'PASS: 07/14 denied or unknown evidence blocks recovery',
                          'PASS: 08/14 authority and ambiguity fail closed',
                          'PASS: 09/14 policy and clock mismatch rejected',
                          'PASS: 10/14 sequence monotonic even after retention expiry',
                          'PASS: 11/14 first publication observations distinguished',
                          'PASS: 12/14 replacement observations distinguished',
                          'PASS: 13/14 interrupted or ambiguous publication never confirmed',
                          'PASS: 14/14 intended lineage mismatch never confirmed',
                          'SVC-05G/H storage recovery lab: 14 tests passed.'] +
                         [f'PASS: {i:02d}/08 {label}' for i, label in enumerate(('return value preserved', 'exceptions preserved', 'closed catalogue and duplicates denied', 'overlap and premature completion denied', 'ordered durations and outcomes', 'skipped distinct from zero', 'cycle residual and timeout preserved', 'minimized detached terminal observation'), 1)] +
                         ['DESK-08H collector timing: 8 tests passed.'] +
                         [f'PASS: {i:02d}/06 {label}' for i, label in enumerate(('security values unchanged', 'three ordered provider timings', 'failure and unknown remain distinct', 'pre cancellation avoids all provider calls', 'nested timings not double counted', 'failed or inconsistent nested evidence omitted'), 1)] +
                         ['DESK-08J security timing: 6 tests passed.'] +
                         [f'PASS: {i:02d}/08 {label}' for i, label in enumerate(('ordered archive roundtrip', 'new cycle prepended without changing previous bytes', 'retention keeps newest twenty', 'duplicate cycle rejected', 'clock reversal rejected', 'unordered or duplicate archive rejected', 'malformed and invalid data rejected', 'changed archive bytes rejected'), 1)] +
                         ['DESK-10A portable auto history: 8 tests passed.'] +
                         [f'PASS: {i:02d}/08 {label}' for i, label in enumerate(('invalid policy rejected before collection', 'construction has no collection or checkpoint', 'pre cancelled lifetime stops without reading', 'host cannot restart', 'accepted observation hidden during next collection', 'concurrent run and checkpoint denied', 'stop waits for active source and exports only after termination', 'fault blocks checkpoint and hides observation'), 1)] +
                         ['SVC-01C host lifecycle lab: 8 tests passed.'] +
                         [f'PASS: {i:02d}/06 {label}' for i, label in enumerate(('distinct child produces two cycles and stops cleanly', 'stop after first observation preserves terminal evidence', 'invalid start rejected before observation', 'missing bootstrap rejected before observation', 'invalid stop never confirms terminal checkpoint', 'parent disconnect stops child without success'), 1)] +
                         ['SVC-01D/E process lifecycle lab: 6 tests passed.'] +
                         [f'PASS: {i:02d}/08 {label}' for i, label in enumerate(('distinct interactive and session zero fixture peers', 'wrong service account session or sid denied', 'exact enabled service sid required', 'interactive authorization and non elevated token required', 'wrong peer and reused process binding denied', 'missing trust evidence denies exchange', 'only correlated simulated read responses', 'invalid frames and cancellation never dispatch'), 1)] +
                         ['SVC-03A/B service read identity lab: 8 tests passed.'] +
                         [f'PASS: {i:02d}/12 {label}' for i, label in enumerate(('exclusive host ownership before collection', 'denial precedes stream read and consumes channel', 'created host has no current reading', 'correlated status observes accepted fixture sample', 'capabilities never carry monitoring observation', 'truncation and cancellation cannot confirm response', 'terminal publication occurs once and hides live data', 'recovery uses own detached store and no stale observation', 'recovered host resumes next sequence', 'second publication preserves previous generation', 'no new sample preserves generations', 'fault and clock rollback block recovery without fallback'), 1)] +
                         ['SVC-03C/05I/01F service composition lab: 12 tests passed.'] +
                         [f'PASS: {i:02d}/07 {label}' for i, label in enumerate(('dedicated executable defaults to refusal', 'unknown mode refused', 'additional arguments refused', 'single bound session returns one complete record', 'partial record preserves known values', 'pre cancelled probe does not read', 'active cancellation publishes no result or later query'), 1)] +
                         ['SVC-01G/02H dedicated service lab: 7 tests passed.'] +
                         [f'PASS: {i:02d}/08 {label}' for i, label in enumerate(('fresh fixture has no checkpoint', 'first publication reopens exact bytes', 'second generation preserves predecessor', 'third generation replaces only older slot', 'stale and invalid candidates preserve committed bytes', 'old anchor and reversed clock deny recovery', 'interrupted staging blocks without deletion', 'corrupt current never promotes predecessor'), 1)] +
                         ['SVC-05J physical checkpoint fixture: 8 tests passed.'] +
                         [f'PASS: {i:02d}/08 {label}' for i, label in enumerate(('explicit denial recorded without health', 'deferred read remains unknown and WSC stays fresh', 'expiry retries and accepts only fresh protection', 'success never cached', 'other failures never postpone retry', 'cancelled denial does not establish cooldown', 'clock reversal and fresh session permit new reads', 'schema three admits only BitLocker denial and deferral'), 1)] +
                         ['DESK-12C/D BitLocker backoff: 8 tests passed.'] +
                         [f'PASS: {i:02d}/08 {label}' for i, label in enumerate(('known SHA-256 and optional reference', 'empty file distinct from failure', 'reference mismatch and malformed input', 'local path lexical restrictions', 'directory and offline attributes refused', 'size and stream position bounded', 'short read and changed size refused', 'cancellation prevents digest publication'), 1)] +
                         ['PROT-04C/D file integrity: 8 tests passed.'] +
                         [f'PASS: {i:02d}/08 {label}' for i, label in enumerate(('opt in required before provider', 'only exe and dll extensions admitted', 'zero means local policy acceptance only', 'no signature distinct from bad digest', 'explicit rejection distinct from unknown trust', 'unknown and positive nonzero codes not accepted', 'cancellation prevents provider and publication', 'description preserves limitations'), 1)] +
                         ['PROT-04E/F file signature: 8 tests passed.'] +
                         [f'PASS: {i:02d}/06 {label}' for i, label in enumerate(('accepted provider details retained', 'nonzero code never exposes signer', 'missing data and trust limitations explicit', 'display text bounded and controls removed', 'ephemeral certificate metadata and hash', 'oversize and cancelled details not published'), 1)] +
                         ['PROT-04G/H signer details: 6 tests passed.'] +
                         [f'PASS: {i:02d}/08 {label}' for i, label in enumerate(('literal local executable hint only', 'reject ambiguous or unsupported hint', 'bounded projection preserves entries without target', 'case insensitive metadata search', 'coverage and source limits preserved', 'ordinary inventory excludes path hint', 'catalog cancellation before source', 'simple signature states preserve uncertainty'), 1)] +
                         ['PROT-04I/J/K/L catalog foundation: 8 tests passed.'] +
                         [f'PASS: {i:02d}/04 {label}' for i, label in enumerate(('explicit icon resources and indices', 'deny ambiguous icon resources', 'icon root boundaries', 'icon hint never becomes executable identity'), 1)] +
                         ['PROT-04J/L local icons: 4 tests passed.'] +
                         [f'PASS: {i:02d}/10 {label}' for i, label in enumerate(('exact local installation filename only', 'location rejects ambiguous or unsafe syntax', 'location probe gated by roots and preserves inventory', 'conflicting candidates fail closed', 'candidate probe budget and cancellation', 'large stream hash and bounded buffer', 'progress is monotonic and bounded', 'oversized stream rejected before read', 'cancellation suppresses digest during progress', 'large signature request is explicitly not evaluated'), 1)] +
                         ['PROT-04K/L bounded resolution and hash: 10 tests passed.'] +
                         [f'PASS: {i:02d}/08 {label}' for i, label in enumerate(('empty selection reserves nothing', 'catalog order and selected coverage', 'duplicate lexical target skipped', 'missing and remote targets excluded', 'aggregate worst case reservation and limit', 'only selected candidates require confirmation', 'invalid selection fails closed', 'cancel before planning'), 1)] +
                         ['PROT-04M-A batch planning: 8 tests passed.'] +
                         [f'PASS: {i:02d}/08 {label}' for i, label in enumerate(('confirmation required before reading', 'invalid reservations and duplicate targets denied', 'sequential confirmed paths and excluded coverage', 'failure isolated without hash', 'pre cancelled targets not started', 'cancel during read preserves only earlier hashes', 'invalid result suppressed', 'progress reports actual completed targets'), 1)] +
                         ['PROT-04M-B batch execution: 8 tests passed.'] +
                         [f'PASS: {i:02d}/12 {label}' for i, label in enumerate(('numeric version and prerelease ordering', 'noncanonical and unsupported tags denied', 'stable and beta channel selection', 'highest candidate independent of order', 'equal and older versions never selected', 'incomplete catalogue and unknown installed state', 'conflicting flags and duplicate versions denied', 'malformed and duplicate fields denied', 'byte and entry limits enforced', 'bounded plain notes without control characters', 'cancel before evaluation', 'offline fixture scenarios distinct'), 1)] +
                         ['UPD-01A/B release catalogue: 12 tests passed.'] +
                         [f'PASS: {i:02d}/12 {label}' for i, label in enumerate(('consent before fixture transport', 'fixed sequential origin and terminal page', 'highest release across pages', 'empty complete catalogue', 'page ceiling never implies completeness', 'cross page duplicate denied', 'redirect and HTTP errors denied', 'non JSON and malformed responses denied', 'page and byte budgets enforced', 'fifty entry coverage boundary', 'fixture transport failure unavailable', 'caller cancellation suppresses observation'), 1)] +
                         ['UPD-02 transport lab: 12 tests passed.'] +
                         [f'PASS: {i:02d}/12 {label}' for i, label in enumerate(('trusted signed exact manifest and package', 'wrong signer and trust anchor denied', 'altered manifest and signature denied', 'closed schema and duplicates denied', 'product origin platform and artifact bound', 'version channel and downgrade bound', 'generation watermark required', 'expiry future issue and lifetime denied', 'package digest and length bound', 'package budget and digest syntax denied', 'manifest and key encoding bounds', 'cancelled verification cannot succeed'), 1)] +
                         ['UPD-03 manifest lab: 12 tests passed.'] +
                         [f'PASS: {i:02d}/08 {label}' for i, label in enumerate(('native handler defaults retain platform trust', 'no consent no HTTP request', 'fixed GET requests and bounded catalogue composition', 'redirect response never followed', 'media and unsupported encoding rejected', 'oversize and inconsistent length rejected', 'transport and rate failures unavailable', 'cancelled response cannot publish observation'), 1)] +
                         ['UPD-02B HTTPS candidate: 8 tests passed.'] +
                         [f'PASS: {i:02d}/12 {label}' for i, label in enumerate(('selected metadata counts and logical bytes', 'selection never implies all scopes', 'known empty distinct from unavailable', 'missing scope preserves known estimate', 'links and unknown metadata limit coverage', 'incomplete and unavailable scans distinct', 'duplicate and unknown scopes denied', 'invalid metadata never counted', 'entry and byte budgets enforced', 'optimization reuses metric rules without invented cause', 'power policy and unknown remain explicit', 'cancelled plan cannot publish estimate'), 1)] +
                         ['DESK-13A maintenance plan lab: 12 tests passed.'] +
                         [f'PASS: {i:02d}/10 {label}' for i, label in enumerate(('checkpoint canonical roundtrip with external anchor', 'altered bytes and wrong digest denied', 'external generation and key floor enforced', 'clock reversal and non UTC denied', 'noncanonical and oversized checkpoint denied', 'successor requires signed manifest and exact payload', 'failed verification retains old checkpoint', 'higher generation cannot replay or downgrade version', 'successor denies key substitution and reversed clock', 'cancelled verification never advances checkpoint'), 1)] +
                         ['UPD-03B trust checkpoint lab: 10 tests passed.'] +
                         [f'PASS: {i:02d}/12 {label}' for i, label in enumerate(('fixed known folder lexical boundary', 'only explicitly allowed extensions', 'both timestamps required and recent excluded', 'protected names and attributes excluded', 'nested directories not scanned', 'remote or missing root unavailable', 'physical empty fixture known zero', 'physical fixture counts only eligible metadata', 'physical subdirectory never traversed', 'entry budget and fixture preservation', 'pre cancellation before scan', 'advice uses completed sample and unknown policy'), 1)] +
                         ['DESK-13B/C maintenance read: 12 tests passed.'] +
                         [f'PASS: {i:02d}/14 {label}' for i, label in enumerate(('default stays flat', 'one level adds only direct child files', 'two levels and deeper coverage partial', 'evidence and hidden directories preserved and excluded', 'shared traversal budget preserves fixture', 'invalid depth refused', 'expanded pre cancellation', 'duplicate ineligible and oversized plans denied', 'review detached and bound to selection', 'refusal consumes review', 'expiry wrong review and clock reversal denied', 'revalidation and simulated bytes only', 'failure missing and denied evidence distinct from success', 'ambiguous evidence and cancellation deny rehearsal'), 1)] +
                         ['DESK-13D/E expanded maintenance: 14 tests passed.'] +
                         [f'PASS: {i:02d}/10 {label}' for i, label in enumerate(('stable handle metadata and root identity', 'distinct files with equal logical size', 'nested parent identity bound', 'age and extension still enforced', 'missing and unlisted slots denied', 'hardlink aliases denied', 'single link fixture returns to original observation', 'metadata change invalidates review', 'replacement detected and fixture restored', 'pre cancellation and fixture preservation'), 1)] +
                         ['DESK-13F physical identity fixture: 10 tests passed.'] +
                         [f'PASS: {i:02d}/07 {label}' for i, label in enumerate(('closed removal slots preserve unrelated fixture', 'different identity denied', 'changed metadata denied', 'exclusive handle unavailable while file held', 'cancel before disposition preserves fixture', 'same handle disposition and absence verified', 'recreated fixture is not authorized by old review'), 1)] +
                         ['DESK-13H handle removal fixture: 7 tests passed.'] +
                         [f'PASS: {i:02d}/06 {label}' for i, label in enumerate(('flat review contains eligible leaf metadata only', 'expanded review distinguishes same names by row and depth', 'review and estimate share observation', 'review cap does not truncate aggregate', 'unavailable scope publishes no review rows', 'cancelled review preserves evidence'), 1)] +
                         ['DESK-13G maintenance review: 6 tests passed.'] +
                         [f'PASS: {i:02d}/10 {label}' for i, label in enumerate(('closed selection denies empty duplicate and unrelated slots', 'refusal burns physical batch review', 'wrong review never reaches disposition', 'expired and reversed clock deny batch', 'pre cancellation consumes review without removal', 'detached selection confirms only reviewed slot once', 'changed target skipped and confirmed bytes counted separately', 'held target blocked while independent slot completes', 'two confirmed slots retain order and logical sum', 'indeterminate and cancelled stop rule and zero unconfirmed bytes'), 1)] +
                         ['DESK-13I/J composed fixture batch: 10 tests passed.'] +
                         [f'PASS: {i:02d}/12 {label}' for i, label in enumerate(('unknown policy and windows scope denied', 'elevation and noninteractive identity denied', 'changed logon burns review', 'closed slots deny traversal aliases and duplicate identity', 'count and aggregate byte limits deny plans', 'exclusive in process admission and one pass', 'identity rechecked before each target and lease released', 'expiry during batch seals review', 'clock reversal denied during batch', 'cooperative elapsed budget enforced', 'cancelled lease cannot resume', 'physical root substitution denied and both fixtures preserved'), 1)] +
                         ['DESK-13K/L maintenance policy fixture: 12 tests passed.'] +
                         [f'PASS: {i:02d}/10 {label}' for i, label in enumerate(('real interactive non elevated process token', 'fresh token evidence matches review', 'wrong user logon and session evidence rejected', 'invalid fixture bootstrap refused', 'distinct process denied while reservation held', 'independent fixture reservation admitted', 'reservation retained across observations', 'fresh process admitted after release', 'live child token matches and parent sees held reservation', 'fresh reservation after owned child termination'), 1)] +
                         ['DESK-13M/N maintenance identity lease fixture: 10 tests passed.'] +
                         [f'PASS: {i:02d}/10 {label}' for i, label in enumerate(('unknown policy and invalid selection refused', 'refusal burns integrated review', 'revoked fixture policy denies and consumes review', 'occupied reservation burns review and releases normally', 'reservation held through verification and unselected slot preserved', 'two verified slots and ordered logical accounting', 'changed snapshot stops remaining targets', 'locked slot stops remaining targets', 'cancellation preserves prior confirmation and prevents replay', 'simulated missing confirmation stops batch without retry'), 1)] +
                         ['DESK-13O/P integrated maintenance fixture: 10 tests passed.'] +
                         [f'PASS: {i:02d}/12 {label}' for i, label in enumerate(('fixed current user root only', 'redirected and nonlocal roots denied', 'windows overlap and aliases denied', 'real known root metadata verified', 'physical fixture root rechecked', 'distinct physical roots have distinct reservation keys', 'missing and nonlocal directories refused', 'cancelled root observation refused', 'same root independent observations share reservation', 'distinct child refused while scope held', 'independent physical scope admitted', 'scope released and fixtures preserved'), 1)] +
                         ['DESK-13Q/R maintenance root and scope fixture: 12 tests passed.'] +
                         [f'PASS: {i:02d}/12 {label}' for i, label in enumerate(('native own token matches homologated evidence', 'missing production authority denies without fallback', 'signed authority bound to current user scope', 'consent and explicit policy denial take precedence', 'wrong or missing user denied', 'generation floor and expiry enforced', 'wrong anchor altered bytes and noncanonical policy denied', 'native preflight denies missing policy refusal and wrong session', 'native shared scope refuses second reservation', 'independent physical scope admitted without file mutation', 'cancelled observation does not silently release reservation', 'released scope admitted and fixture preserved'), 1)] +
                         ['DESK-13S/T maintenance authority and admission: 12 tests passed.'] +
                         [f'PASS: {i:02d}/12 {label}' for i, label in enumerate(('trusted owner and read only users accepted', 'untrusted owner write and absent dacl denied', 'canonical envelope bound without production enrollment', 'stale malformed and oversized envelopes denied', 'signed revocation denies and changes observation', 'physical leaf evidence distinguishes equal length files', 'closed bounded selection rejects aliases and missing targets', 'refusal consumes physical review', 'selection and current policy bound to one admission', 'distinct process blocked and revoked review sealed', 'distinct process admitted after release', 'changed metadata seals review and preserves all fixtures'), 1)] +
                         ['DESK-13U/V protected source and bound review: 12 tests passed.'] +
                         [f'PASS: {i:02d}/12 {label}' for i, label in enumerate(('explicit initial provisioning plan without enrollment', 'successor bound to exact predecessor', 'generation and floor regressions refused', 'wrong authority user and corrupt predecessor refused', 'detached revocation plan retains signed denial', 'refusal seals executor without mutation', 'revocation at exclusive handle blocks entire batch', 'changed snapshot stops remaining targets', 'exclusive handle contention preserves fixtures', 'pre cancellation burns review without removal', 'cancellation preserves confirmed bytes and prevents replay', 'same handle disposition confirms two selected slots only'), 1)] +
                         ['DESK-13W/X provisioning plan and executor fixture: 12 tests passed.'] +
                         [f'PASS: {i:02d}/10 {label}' for i, label in enumerate(('preview does not write policy', 'unknown is not confirmed absence', 'changed predecessor blocks publication', 'initial publication requires exact readback', 'revocation confirmed and rollback refused', 'unconfirmed publication never retries', 'cancelled publication does not write', 'flat row binds observed physical identity', 'mixed scope missing and duplicate evidence refused', 'changed metadata refuses confirmation without removal'), 1)] +
                         ['DESK-13Y/Z publication and visual selection: 10 tests passed.'] +
                         [f'PASS: {i:02d}/13 {label}' for i, label in enumerate(('production entry denied without provisioned authority', 'closed selection rejects empty aliases duplicates and missing targets', 'refusal consumes the session without observation', 'bound observation completes with progress and preserves fixtures', 'completed session cannot be replayed', 'revoked fresh policy refuses before admission', 'pre cancellation stops without mutation', 'confirmation binds session selection principal scope and expiry', 'mid cancellation preserves confirmed observed bytes', 'progress callback failure blocks preserving observed bytes', 'dispose is idempotent and refuses later use', 'mid block preserves confirmed observed bytes', 'fixture disposition removes only the selected disposable slots'), 1)] +
                         ['DESK-14A cleanup session composition: 13 tests passed.'] +
                         [f'PASS: {i:02d}/12 {label}' for i, label in enumerate(('initial selection empty and nothing pre-marked or prepared', 'production unavailable without confirmation panel or fallback', 'confirmed subset only completes with distinct per-target bytes', 'refusal means do not execute and preserves fixtures', 'reprepare and reconfirm after refusal uses a new session', 'confirmation timeout expires without execution', 'confirmation never cloned or reissued with fresh validity', 'selection change invalidates preparation and confirmation', 'windows scope duplicates and visible limits rejected before session', 'refresh exception structured as blocked preserving observed bytes', 'cancellation structured preserving observed bytes', 'dispose during run seals flow without deadlock or exception'), 1)] +
                         ['DESK-14B cleanup confirmation flow: 12 tests passed.'] +
                         [f'PASS: {i:02d}/08 {label}' for i, label in enumerate(('foreign confirmation with distinct selection size refused', 'selection digest divergence refused', 'principal divergence refused', 'windows scope never widens current user confirmation', 'expired presentation consumes session without observation', 'reused confirmation refused after single use', 'validity above ceiling clamped to two minutes', 'bound confirmation observes exact distinct byte total'), 1)] +
                         ['DESK-14B confirmation binding: 8 tests passed.'] +
                         [f'PASS: {i:02d}/12 {label}' for i, label in enumerate(('progress monotonic per target with observed bytes only', 'completed result reconciles count and bytes exactly', 'cancel during preserves observed and reconciles partial', 'indeterminate blocked stops without retry and preserves bytes', 'cancel before start deterministic with nothing observed', 'cancel after completion does not rewrite completed result', 'partial headline never completion and never freed bytes', 'production unavailable summary promises no freed bytes', 'defect distinguished from ordinary block without retry', 'dispose during run deterministic end state reconciles', 'per-target outcomes exact with distinct bytes and labels', 'reconciliation invariant holds for blocked pending mix'), 1)] +
                         ['DESK-14C progress cancellation results: 12 tests passed.'] +
                         [f'PASS: {i:02d}/10 {label}' for i, label in enumerate(('initial selection empty no recommendation', 'user enabled eligible to disable', 'user disabled eligible to re-enable', 'unknown state ineligible explicit reason', 'machine entries ineligible explicit reason', 'partial user source ineligible', 'counts before by source and state', 'valid selection accepted', 'duplicates and ineligible selection rejected', 'selection limits 1 to 32 enforced'), 1)] +
                         ['DESK-15A startup plan: 10 tests passed.'] +
                         [f'PASS: {i:02d}/17 {label}' for i, label in enumerate(('production hkcu only fake entry refused no write', 'exact identity and HKCU Run proof required', 'confirmation binds session digest principal scope and expiry', 'disable applies canonical bytes and reconciles', 'undo restores original bytes exactly', 'absence original undo deletes created value', 're-enable uses same closure apply and undo', 'divergence before apply blocks without write', 'cancellation preserves applied and reconciles', 'indeterminate readback blocks without retry', 'one-shot apply and one-shot undo refuse replay', 'empty machine and duplicate selection rejected', 'concurrent dispose idempotent and refuses later use', 'dispose in progress callback stops without further callback', 'concurrent apply and undo refused while operation running', 'dispose during running apply deterministic no callback after dispose', 'undo divergence blocks without write'), 1)] +
                         ['DESK-15B startup session fixture: 17 tests passed.'] +
                         [f'PASS: {i:02d}/18 {label}' for i, label in enumerate(('initial selection empty nothing pre-marked or prepared', 'production prepared hkcu real no execution in test', 'machine alias duplicate and unknown selection rejected', 'prepare and confirmation panel bound to two minutes', 'confirm gesture issues bound confirmation once', 'confirmed subset only completes with monotonic progress', 'counts before after honest entries only no performance promise', 'own undo restores bytes and counts', 'refusal means do not execute and preserves fixture', 'confirmation timeout expires without execution', 'selection change invalidates preparation and confirmation', 'cancellation partial reconciles counts and keeps undo', 'dispose idempotent seals flow deterministically', 'confirmation summary shows action and state per item', 'undo requires confirmed panel and refusal keeps undo', 'confirmed undo panel executes own undo once', 'selection change warns undo lost explicitly', 'dispose during execution deterministic reconciles no undo'), 1)] +
                         ['DESK-15C/D startup selective flow: 18 tests passed.'] +
                         [f'PASS: {i:02d}/16 {label}' for i, label in enumerate(('repair initial selection empty no recommendation', 'closed catalog three items counts reconciled', 'spooler running eligible restart', 'audio stopped eligible start not restart', 'explorer irreversible honest no exact undo', 'spooler and audio collateral warnings present', 'transitional unexpected scope ineligible explicit reasons', 'case alias duplicate and missing ineligible', 'expired snapshot ineligible session timeout', 'unconsulted source ineligible', 'exact identity selection limits 1 to 3 enforced', 'explorer stopped start shell semantics', 'disabled service never eligible stopped or running', 'unknown unexpected incompatible startup types ineligible', 'closed eligible startup types preserved', 'explorer disabled startup type incompatible ineligible'), 1)] +
                         ['DESK-16A repair plan: 16 tests passed.'] +
                         [f'PASS: {i:02d}/15 {label}' for i, label in enumerate(('repair production closed catalog unknown refused', 'fixture scope and complete explorer identity required', 'dependencies and explorer identity in confirmation summary', 'unknown dependencies declared absence in confirmation', 'confirmation binds session digest principal scope expiry consumed', 'start stopped service verified undo stops it back', 'restart running service undo exact state no extra restart', 'explorer restart shell new process undo no exact honest', 'divergence before apply blocks without action', 'cancellation preserves applied and reconciles', 'indeterminate readback blocks without retry', 'one-shot apply and one-shot undo refuse replay', 'undo divergence blocks without action', 'dispose in progress callback deterministic no further callback', 'concurrent operation refused dispose during apply deterministic'), 1)] +
                         ['DESK-16B repair session fixture: 15 tests passed.'] +
                         [f'PASS: {i:02d}/17 {label}' for i, label in enumerate(('repair flow initial selection empty nothing pre-marked', 'central cards closed catalog opens flow others unavailable with reason', 'repair production prepared real catalog no execution in test', 'ineligible alias duplicate and outside catalog selection rejected with reason', 'repair prepare and confirmation panel bound to two minutes', 'confirmation summary action state warnings dependencies per item', 'repair confirm gesture issues bound confirmation once', 'confirmed subset only completes with monotonic progress', 'result before after honest state only no resolved claim', 'repair undo requires confirmed panel and refusal keeps undo', 'confirmed undo panel restores service state exactly once', 'explorer only applied offers no exact undo honestly', 'repair refusal means do not execute and preserves fixture', 'repair confirmation timeout expires without execution', 'repair cancellation partial reconciles and keeps undo', 'repair selection change warns undo lost explicitly', 'repair dispose during execution deterministic reconciles no undo'), 1)] +
                         ['DESK-16C repair selective flow: 17 tests passed.'] +
                         [f'PASS: {i:02d}/19 {label}' for i, label in enumerate(('inspection complete coverage twelve stable findings ok', 'stable ids source collection time and reason on every finding', 'declaration read only complementary no clean verdict', 'declared age thresholds attention above limit', 'age exactly at declared threshold still ok', 'unknown age never ok', 'defender flags off attention in normal mode', 'passive mode unknown context flags not evaluated', 'edr block mode unknown context not ok not failure', 'unknown mode unknown never healthy', 'wsc bad suspended and bitlocker off attention', 'wsc unknown unexpected bitlocker denied explicit', 'uac configured inactive attention', 'no sources consulted unavailable coverage never ok', 'partial coverage unconsulted sources unavailable', 'stale snapshot unknown counts reconciled', 'passive sec005 unknown never ok coverage partial', 'any unknown finding coverage never complete', 'known attention only still complete coverage'), 1)] +
                         ['DESK-17A security inspection model: 19 tests passed.'] +
                         [f'PASS: {i:02d}/20 {label}' for i, label in enumerate(('history minimized projection name severity state action', 'fixed documented source no personal path user process fields', 'empty consulted history is window fact not clean verdict', 'closed thirty day window boundary kept older excluded', 'limit fifty explicit truncation newest first', 'third party passive defender unavailable never no threats', 'unknown defender mode unavailable honest', 'denied source unavailable elevation never requested', 'missing source unavailable not empty history', 'invalid row partial explicit valid row kept', 'missing catalog identity partial name severity unknown not invented', 'duplicate catalog identity divergent partial first kept not last wins', 'path like threat name dropped minimized', 'closed state enum ambiguous action never guessed', 'cancellation before query cooperative', 'integral widths accepted valid family slash name kept not path', 'incomplete catalog identity partial declared name severity not invented', 'future row excluded unknown fields partial never consulted', 'slash path name dropped strict family format bang suffix kept', 'duplicate detection row partial single item not inflated'), 1)] +
                         ['DESK-17B defender detection history: 20 tests passed.'] +
                         [f'PASS: {i:02d}/25 {label}' for i, label in enumerate(('inspection explicit gesture only nothing collected on open', 'explicit run progress per source complete coverage', 'summary read only complementary coverage volatile guidance', 'no alerts never absence of threats verdict', 'alerts carry reason source time windows security guidance', 'forbidden texts absent no verdict score or threat action', 'empty history window fact not clean verdict', 'history item described past defender action no action offered', 'history unavailable honest never no detections', 'source failure partial unknown never ok', 'passive mode passed to history unknown context', 'cancellation publishes no partial result', 'volatile result cleared on close dispose idempotent', 'truncated history partial explicit limit', 'effective coverage includes dependent history never complete when unavailable', 'confirmation scope sources limits defender only history informed gesture', 'unconfirmed expired wrong scope confirmation collects nothing', 'active history detection alerts summary coverage never complete unknown action', 'inconsistent history snapshot downgraded partial never shown as fact', 'history accepted only with normal mode sampled same inspection', 'known active abandoned history alerts coverage never complete', 'inconsistent path identity history items hidden count alert single', 'confirmation one shot bound instance replay cross flow collect nothing', 'empty partial history declared source window limit coverage no threat conclusion', 'clear during run publishes nothing result expires stale empty coverage partial'), 1)] +
                         ['DESK-17C security inspection flow: 25 tests passed.'] +
                         [f'PASS: {i:02d}/14 {label}' for i, label in enumerate(('fixture nova versao completa sem autorizar acao', 'sem nova versao apenas cobertura completa', 'parcial indisponivel mesmo com candidata', 'versao publica nao atribuida sem consultar fonte', 'versao instalada desconhecida indisponivel', 'sem confirmacao fonte nao consultada', 'confirmacao forjada outra instancia ou canal nao consulta', 'confirmacao expirada e replay nao consultam', 'catalogo duplicado ambiguo indisponivel', 'falha de fonte indisponivel honesto', 'coleta expirada nunca sem nova versao', 'canal estavel ignora beta e beta considera', 'clear durante coleta nao publica resultado', 'retencao volatil cinco minutos e dispose deterministico'), 1)] +
                         ['DESK-18A update check flow: 14 tests passed.'] +
                         [f'PASS: {i:02d}/12 {label}' for i, label in enumerate(('fixture uri fixa oficial paginacao terminal vazia completa', 'sem pagina terminal vazia cobertura parcial nunca completa', 'limites agregados entradas e bytes indisponivel', 'rate limit simulado indisponivel motivo fechado', 'redirect status midia compressao recusados sem seguir', 'tamanho declarado divergente e utf8 invalido recusados', 'snapshot instavel entre paginas indisponivel sem cobertura', 'prazo dez segundos excedido indisponivel', 'cancelamento cooperativo propaga sem publicar', 'fluxo com fonte fixture declarada nova versao completa', 'fluxo parcial rate limit nunca sem nova versao', 'pagina acima do tamanho e json invalido recusados'), 1)] +
                         ['DESK-18B update fixture source: 12 tests passed.'] +
                         [f'PASS: {i:02d}/10 {label}' for i, label in enumerate(('initial unknown public version unassigned no source', 'scope consent channel validity one shot retention', 'no download install button captions', 'new version described discovery authorizes nothing', 'no new version complete fact no updated claim', 'partial unavailable unknown never no new version', 'stale result discarded no conclusion', 'future result discarded hidden', 'null result unknown no conclusion', 'result source channel collection volatile declared'), 1)] +
                         ['DESK-18C update check ui: 10 tests passed.'] +
                         [f'PASS: {i:02d}/15 {label}' for i, label in enumerate(('collector production live catalog closed honest', 'fixture complete collection maps catalog eligible with details', 'stopped proven absence canonical path start semantics disabled refused', 'unknown state or startup type never eligible', 'transitional known states complete fact never eligible', 'duplicate and case alias exact identity never eligible', 'unconsulted sources discard raw rows never eligible', 'explorer other user session or noncanonical path unknown never eligible', 'explorer incomplete absence and duplicate never eligible', 'stale or future collection expired never eligible', 'wrong scope failure cancellation collect nothing unavailable', 'unknown dependencies ineligible declared excess rows source invalid', 'explorer missing start instance future start ambiguity never eligible', 'explorer absent incomplete canonical path never eligible', 'duplicate dependencies unknown never eligible'), 1)] +
                         ['DESK-21C repair state collector fixture: 15 tests passed.'] +
                         [f'PASS: {i:02d}/08 {label}' for i, label in enumerate(('eligible old temp moved to quarantine nothing deleted', 'recent and non temp files untouched', 'quarantine manifest preserved for undo', 'undo restores exact files', 'recent temp skipped on recheck', 'size divergence skipped never moved', 'path traversal selection refused', 'undo traversal session refused'), 1)] +
                         ['DESK-24 safe cleanup quarantine: 8 tests passed.'] +
                         [f'PASS: {i:02d}/09 {label}' for i, label in enumerate(('startup production hkcu scope only', 'repair production closed catalog spooler audio explorer', 'elevated helper rejects outside catalog and action', 'service action direct rejects unknown service', 'repair store unknown identity never observed', 'explorer canonical path and current user identity', 'repair cards honest uac others unavailable', 'startup principal current user bound', 'dependent names scm format guard catalog still closed'), 1)] +
                         ['DESK-25 real startup repair boundaries: 9 tests passed.'] +
                         [f'PASS: {i:02d}/08 {label}' for i, label in enumerate(('newer official release selected', 'equal and older never selected no downgrade', 'draft ignored highest published wins', 'foreign download url refused', 'malformed asset digest refused', 'sha256sums parsed exact asset only', 'installed version manifest or beta build never dev', 'empty malformed unknown installed unavailable'), 1)] +
                         ['DESK-26 real github updater boundaries: 8 tests passed.'] +
                         [f'PASS: {i:02d}/10 {label}' for i, label in enumerate(('closed cache categories scanned old files only', 'recent executable and unlisted names never candidates', 'cache selection moved to quarantine nothing deleted', 'recent executable and personal files untouched', 'cache quarantine manifest per category preserved', 'cache undo restores exact category files', 'cache traversal selection refused', 'unknown cache category refused', 'cache size divergence skipped never moved', 'cache undo traversal session refused'), 1)] +
                         ['DESK-27 expanded cache cleanup quarantine: 10 tests passed.'] +
                         [f'PASS: {i:02d}/10 {label}' for i, label in enumerate(('benign chosen file hashed no findings not clean verdict', 'mz executable disguised as document high risk', 'double extension document executable flagged', 'script download execute pattern suspected', 'financial bait name executable flagged', 'missing file unavailable never clean', 'flagged file quarantined reversible manifest preserved', 'quarantine undo restores exact file', 'hash divergence never quarantined', 'quarantine undo traversal session refused'), 1)] +
                         ['DESK-28 antivirus scan quarantine: 10 tests passed.'] +
                         [f'PASS: {i:02d}/10 {label}' for i, label in enumerate(('folder scan recursive risk extensions flagged counted', 'unlisted extension skipped truncation declared false', 'missing folder unavailable never clean', 'local signatures loaded invalid entries dropped', 'local signature hash match high risk', 'malformed signature file falls back embedded only', 'absent signature file embedded only', 'folder scan bounded truncation explicit partial', 'folder scan cancellation cooperative', 'folder flagged quarantine reversible reuse'), 1)] +
                         ['DESK-29 antivirus folder signatures: 10 tests passed.'] +
                         [f'PASS: {i:02d}/08 {label}' for i, label in enumerate(('flagged downloads file raises alert only', 'benign downloads file raises no alert', 'partial download never scanned or alerted', 'subfolder file outside watched top level', 'file outside downloads root never eligible', 'unlisted extension never eligible', 'missing file unavailable raises no alert', 'watcher starts only on existing downloads folder'), 1)] +
                         ['DESK-30 downloads monitor alert consent: 8 tests passed.'] +
                         [f'PASS: {i:02d}/08 {label}' for i, label in enumerate(('explorer protected never eligible', 'defender protected never eligible', 'system pid refused', 'own process refused', 'other session refused', 'chosen user process eligible identity', 'without consent nothing terminated or moved', 'consent state explicit'), 1)] +
                         ['DESK-31 active process consented quarantine: 8 tests passed.'] +
                         [f'PASS: {i:02d}/10 {label}' for i, label in enumerate(('yara like minimum strings matched case insensitive', 'yara like below minimum never flagged', 'yara like extension scope enforced', 'local rules loaded invalid entries dropped', 'malformed rules fall back embedded only', 'scheduled next run weekly day computed', 'scheduled task arguments fixed weekly flag only', 'scheduled config round trips local only', 'scheduled scan report only flagged file untouched', 'scheduled report local names flagged only'), 1)] +
                         ['DESK-32 antivirus yara rules scheduled scan: 10 tests passed.'] +
                         [f'PASS: {i:02d}/10 {label}' for i, label in enumerate(('snapshot versioned copies chosen folder originals untouched', 'snapshot manifest hashes verify', 'second snapshot versioned latest resolved', 'backup inside protected folder refused', 'restore without consent nothing changed', 'changed and deleted files detected against snapshot', 'ransom note and locked extension suspicious', 'consented restore recovers snapshot files', 'replaced file preserved before restore overwrite', 'retention keeps bounded own snapshots only'), 1)] +
                         ['DESK-33 ransomware versioned backup restore: 10 tests passed.'] +
                         [f'PASS: {i:02d}/10 {label}' for i, label in enumerate(('official https no signals never safe verdict', 'brand impersonation subdomain high risk', 'credentials in url real host after at sign', 'private ip http flagged', 'shortener hidden destination suspected', 'executable download link high risk', 'non web scheme never openable', 'punycode homograph suspected', 'bare official host analyzed as https', 'malformed url unavailable never openable'), 1)] +
                         ['DESK-34 safe url local analysis: 10 tests passed.'] +
                         [f'PASS: {i:02d}/08 {label}' for i, label in enumerate(('credentials url never openable', 'private 172 range complete boundary', 'link local and cgnat never openable', 'ipv6 loopback and unique local never openable', 'malformed signatures json warning not silent', 'malformed rules json warning not silent', 'invalid signature entries counted warning', 'config warnings shown in scan findings'), 1)] +
                         ['DESK-35 review fixes url json: 8 tests passed.'] +
                         [f'PASS: {i:02d}/10 {label}' for i, label in enumerate(('aligned authenticated email no signals never safe verdict', 'reply to divergent domain high risk', 'display name brand impersonation flagged', 'spf dmarc fail high risk', 'urgency password bait high risk', 'embedded phishing link analyzed locally', 'eml double extension attachment never extracted', 'macro attachment high risk', 'html attachment credential page flagged', 'non eml and empty unavailable never safe'), 1)] +
                         ['DESK-36 email attachment local analysis: 10 tests passed.'] +
                         [f'PASS: {i:02d}/10 {label}' for i, label in enumerate(('system scan chosen roots recursive flagged counted', 'system scan skipped entries bytes declared', 'missing system roots unavailable never clean', 'empty system roots unavailable never clean', 'own quarantine backup excluded never rescanned', 'system file limit truncation explicit partial', 'system entry limit truncation explicit partial', 'system byte limit truncation explicit partial', 'system scan progress reported final counts', 'system scan cancellation cooperative'), 1)] +
                         ['DESK-37 antivirus system scan bounded: 10 tests passed.'] +
                         [f'PASS: {i:02d}/10 {label}' for i, label in enumerate(('flagged realtime file alert only never moved', 'benign realtime file raises no alert', 'partial download never realtime eligible', 'own data excluded from realtime watch', 'recycle system folders excluded realtime', 'file outside watched roots never eligible', 'bounded queue dedupe saturation drop declared', 'logon task arguments fixed limited flag only', 'realtime config off by default round trips', 'alert record bounded oldest falls off'), 1)] +
                         ['DESK-38 realtime system monitor optional: 10 tests passed.'] +
                         [f'PASS: {i:02d}/10 {label}' for i, label in enumerate(('valid feed parsed version and signatures', 'invalid entry or schema rejects whole feed', 'oversized empty and bad version feed refused', 'newer feed stored atomically status visible', 'older feed downgrade refused previous kept', 'same version feed already updated kept', 'invalid feed update keeps previous no temp left', 'merge dedupes hash keeping strongest severity', 'feed signature matches scan flagged once', 'official feed url fixed absent status honest'), 1)] +
                         ['DESK-39 signature feed gesture update local: 10 tests passed.'] +
                         [f'PASS: {i:02d}/10 {label}' for i, label in enumerate(('valid sha256 lookup url fixed circl host only hash', 'invalid hash never builds lookup url', 'known file response conhecido never safe verdict', 'known malicious response high risk despite trust', 'not found response desconhecido never clean or malicious', 'hash mismatch response unavailable never presumed', 'malformed oversized response unavailable', 'error status response unavailable', 'file name source sanitized bounded', 'describe declares only hash sent file never sent'), 1)] +
                         ['DESK-40 network reputation hash only gesture: 10 tests passed.'] +
                         [f'PASS: {i:02d}/08 {label}' for i, label in enumerate(('notice off by default never checks on open', 'enabled checks only with known installed version', 'at most one check per day clock back never checks', 'newer candidate shows notice once', 'equal older missing malformed never shows', 'dismissed version never repeats newer still shows', 'prefs round trip invalid or oversized falls back off', 'prefs saved atomically local absent means off'), 1)] +
                         ['DESK-50 optional update notice popup: 8 tests passed.']) + "\n"

    def test_desk14b_ledgers(self):
        output = self.native_output()
        previous = "\n".join(output.splitlines()[:772]) + "\n"
        self.assertTrue(v.native_read_tests_ok(previous, "", allow_previous=True))
        self.assertFalse(v.native_read_tests_ok(previous, ""))
        self.assertTrue(v.native_read_tests_ok(output, ""))
        self.assertFalse(v.native_read_tests_ok(output.replace("refusal means do not execute", "other"), ""))
        self.assertFalse(v.native_read_tests_ok(output.replace("principal divergence refused", "other"), ""))
        self.assertFalse(v.native_read_tests_ok("\n".join(output.splitlines()[:-1]), "", allow_previous=True))
        r = self.execute()
        r["etapas"].append(dict(id="desktop_read_tests", status="aprovado", codigo_saida=0, stdout=previous, stderr=""))
        self.assertEqual(v.report_counts(r)["testes_em_etapas_aprovadas"]["C#"], 696)

    def test_desk14b_fixture_boundary(self):
        root = Path(__file__).resolve().parents[1]
        desktop = root / "desktop" / "SentinelCore.Desktop"
        for name in ("MaintenanceWindow.cs", "MaintenanceCleanupFlow.cs", "PageActions.cs"):
            text = (desktop / name).read_text(encoding="utf-8-sig")
            self.assertNotIn("ExecuteFixture", text, name)
            self.assertNotIn("SENTINELCORE_EXECUTOR_FIXTURE", text, name)
        for csproj in (root / "desktop").rglob("*.csproj"):
            if "ReadTests" in csproj.name:
                continue
            self.assertNotIn("SENTINELCORE_EXECUTOR_FIXTURE", csproj.read_text(encoding="utf-8-sig"), str(csproj))
        flow = (desktop / "MaintenanceCleanupFlow.cs").read_text(encoding="utf-8-sig")
        self.assertNotIn(".Prepare(", flow)
        self.assertIn("TryOpenProduction", flow)

    def test_desk14b_confirmation_opacity_and_initial_selection(self):
        root = Path(__file__).resolve().parents[1]
        desktop = root / "desktop" / "SentinelCore.Desktop"
        for name in ("MaintenanceWindow.cs", "PageActions.cs", "dashboard.html", "dashboard.js"):
            text = (desktop / name).read_text(encoding="utf-8-sig")
            self.assertNotIn("SelectionDigest", text, name)
            self.assertNotIn("SessionId", text, name)
        window = (desktop / "MaintenanceWindow.cs").read_text(encoding="utf-8-sig")
        self.assertNotIn("IsSelected = true", window)
        self.assertNotIn("Preparar limpeza da seleção", window)
        self.assertNotIn("Confirmar limpeza destes itens", window)
        self.assertIn("Nenhum arquivo foi excluído", window)

    def test_desk14b_ram_elevated_report_compatibility(self):
        root = Path(__file__).resolve().parents[1]
        report = (root / "desktop" / "SentinelCore.Desktop" / "ReadReport.cs").read_text(encoding="utf-8-sig")
        self.assertIn('"elevado"', report)
        rules = (root / "desktop" / "SentinelCore.Core" / "MachineMetricRules.cs").read_text(encoding="utf-8-sig")
        self.assertIn("75", rules)
        self.assertIn("85", rules)

    def test_desk14c_ledgers(self):
        output = self.native_output()
        previous = "\n".join(output.splitlines()[:794]) + "\n"
        self.assertTrue(v.native_read_tests_ok(previous, "", allow_previous=True))
        self.assertFalse(v.native_read_tests_ok(previous, ""))
        self.assertTrue(v.native_read_tests_ok(output, ""))
        self.assertFalse(v.native_read_tests_ok(output.replace("partial headline never completion", "other"), ""))
        r = self.execute()
        r["etapas"].append(dict(id="desktop_read_tests", status="aprovado", codigo_saida=0, stdout=previous, stderr=""))
        self.assertEqual(v.report_counts(r)["testes_em_etapas_aprovadas"]["C#"], 716)

    def test_desk14c_no_freed_bytes_promise_and_boundary(self):
        root = Path(__file__).resolve().parents[1]
        desktop = root / "desktop" / "SentinelCore.Desktop"
        for name in ("MaintenanceCleanupProgress.cs", "MaintenanceCleanupFlow.cs", "MaintenanceWindow.cs"):
            text = (desktop / name).read_text(encoding="utf-8-sig")
            self.assertNotIn("liberados", text, name)
            self.assertNotIn("ExecuteFixture", text, name)
        progress = (desktop / "MaintenanceCleanupProgress.cs").read_text(encoding="utf-8-sig")
        self.assertIn("Reconciles", progress)
        self.assertIn("parcial", progress)
        window = (desktop / "MaintenanceWindow.cs").read_text(encoding="utf-8-sig")
        self.assertNotIn("ProgressBar", window)
        self.assertNotIn("Deactivated", window)
        self.assertIn("pendingClose", window)

    def test_desk15a_ledgers(self):
        output = self.native_output()
        previous = "\n".join(output.splitlines()[:807]) + "\n"
        self.assertTrue(v.native_read_tests_ok(previous, "", allow_previous=True))
        self.assertFalse(v.native_read_tests_ok(previous, ""))
        self.assertTrue(v.native_read_tests_ok(output, ""))
        self.assertFalse(v.native_read_tests_ok(output.replace("machine entries ineligible", "other"), ""))

    def test_desk15a_read_only_no_recommendation(self):
        root = Path(__file__).resolve().parents[1]
        plan = (root / "desktop" / "SentinelCore.Desktop" / "StartupPlan.cs").read_text(encoding="utf-8-sig")
        for forbidden in ("SetValue", "DeleteValue", "RegistryKey", "writable"):
            self.assertNotIn(forbidden, plan)
        self.assertIn("origem-maquina", plan)
        self.assertIn("estado-desconhecido", plan)
        lab = (root / "desktop" / "SentinelCore.Desktop" / "MaintenancePlanLab.cs").read_text(encoding="utf-8-sig")
        self.assertIn("nenhuma entrada é recomendada", lab)

    def test_desk15b_ledgers(self):
        output = self.native_output()
        previous = "\n".join(output.splitlines()[:818]) + "\n"
        self.assertTrue(v.native_read_tests_ok(previous, "", allow_previous=True))
        self.assertFalse(v.native_read_tests_ok(previous, ""))
        self.assertTrue(v.native_read_tests_ok(output, ""))
        self.assertFalse(v.native_read_tests_ok(output.replace("absence original undo", "other"), ""))

    def test_desk15b_fixture_boundary_no_real_write(self):
        root = Path(__file__).resolve().parents[1]
        desktop = root / "desktop" / "SentinelCore.Desktop"
        session = (desktop / "StartupSession.cs").read_text(encoding="utf-8-sig")
        for forbidden in ("SetValue", "DeleteValue", "RegistryKey", "writable"):
            self.assertNotIn(forbidden, session)
        self.assertIn("TryOpenProduction", session)
        self.assertIn("StartupRegistryStore", session)
        production = (desktop / "StartupProduction.cs").read_text(encoding="utf-8-sig")
        self.assertIn("Registry.CurrentUser", production)
        self.assertNotIn("Registry.LocalMachine", production)
        for name in ("MaintenanceWindow.cs", "PageActions.cs"):
            text = (desktop / name).read_text(encoding="utf-8-sig")
            self.assertNotIn("ApplyFixture", text, name)
            self.assertNotIn("StartupSession", text, name)

    def test_desk15c_ledgers(self):
        output = self.native_output()
        previous = "\n".join(output.splitlines()[:836]) + "\n"
        self.assertTrue(v.native_read_tests_ok(previous, "", allow_previous=True))
        self.assertFalse(v.native_read_tests_ok(previous, ""))
        self.assertTrue(v.native_read_tests_ok(output, ""))
        self.assertFalse(v.native_read_tests_ok(output.replace("counts before after honest", "other"), ""))

    def test_desk15c_ui_boundary_no_real_write(self):
        root = Path(__file__).resolve().parents[1]
        desktop = root / "desktop" / "SentinelCore.Desktop"
        flow = (desktop / "StartupFlow.cs").read_text(encoding="utf-8-sig")
        for forbidden in ("SetValue", "DeleteValue", "RegistryKey", "writable"):
            self.assertNotIn(forbidden, flow)
        self.assertIn("TryOpenProduction(plan, selection)", flow)
        self.assertIn("sem medicao de tempo", flow)
        window = (desktop / "StartupWindow.cs").read_text(encoding="utf-8-sig")
        for forbidden in ("ApplyFixture", "UndoFixture", "StartupSession", "IsSelected = true",
                          "SelectionDigest", "SessionId"):
            self.assertNotIn(forbidden, window)
        self.assertIn("nenhuma entrada é recomendada", window)
        self.assertIn("indisponível nesta versão", window)
        self.assertIn("Deactivated", window)

    def test_desk15d_homologation_boundary(self):
        root = Path(__file__).resolve().parents[1]
        flow = (root / "desktop" / "SentinelCore.Desktop" / "StartupFlow.cs").read_text(encoding="utf-8-sig")
        for token in ("ConfirmationSummaryLines", "UndoSummaryLines", "RequestUndoConfirmation",
                      "RefuseUndo", "UndoLostWarning"):
            self.assertIn(token, flow)
        window = (root / "desktop" / "SentinelCore.Desktop" / "StartupWindow.cs").read_text(encoding="utf-8-sig")
        self.assertIn("estado atual e ação por item", window)
        self.assertIn("Confirmar Desfazer destes itens", window)
        self.assertIn("o Desfazer não está mais disponível", window)
        evidence = (root / "docs" / "evidencias" / "DESK-15D.md").read_text(encoding="utf-8-sig")
        self.assertIn("fluxo com fixtures e produção recusada", evidence)
        self.assertIn("homologação visual", evidence)
        self.assertIn("não executada", evidence)

    def test_desk16a_ledgers(self):
        output = self.native_output()
        previous = "\n".join(output.splitlines()[:855]) + "\n"
        self.assertTrue(v.native_read_tests_ok(previous, "", allow_previous=True))
        self.assertFalse(v.native_read_tests_ok(previous, ""))
        self.assertTrue(v.native_read_tests_ok(output, ""))
        self.assertFalse(v.native_read_tests_ok(output.replace("explorer irreversible honest", "other"), ""))

    def test_desk16a_read_only_no_execution(self):
        root = Path(__file__).resolve().parents[1]
        plan = (root / "desktop" / "SentinelCore.Desktop" / "RepairPlan.cs").read_text(encoding="utf-8-sig")
        for forbidden in ("ServiceController", "Process.Start", "Process.Kill", "RegistryKey",
                          "SetValue", "DeleteValue", "writable", "sc.exe", "net start", "net stop"):
            self.assertNotIn(forbidden, plan)
        for token in ("servico:Spooler", "servico:Audiosrv", "processo:explorer.exe",
                      "snapshot-expirado", "estado-transitorio", "escopo-divergente",
                      "Irreversivel", "nao ha Desfazer exato", "iniciar-shell",
                      "tipo-inicializacao-desabilitado", "tipo-inicializacao-desconhecido",
                      "tipo-inicializacao-inesperado", "tipo-inicializacao-incompativel",
                      "automatico-atrasado"):
            self.assertIn(token, plan)

    def test_desk16a01_disabled_service_never_eligible(self):
        root = Path(__file__).resolve().parents[1]
        plan = (root / "desktop" / "SentinelCore.Desktop" / "RepairPlan.cs").read_text(encoding="utf-8-sig")
        self.assertIn("EligibleServiceStartupTypes", plan)
        self.assertNotIn('"desabilitado"]', plan.split("EligibleServiceStartupTypes")[1].split("];")[0])
        evidence = (root / "docs" / "evidencias" / "DESK-16A-01.md").read_text(encoding="utf-8-sig")
        for token in ("desabilitado", "Identidade Explorer completa",
                      "Dependências no snapshot", "Base candidata não formalizada"):
            self.assertIn(token, evidence)

    def test_desk16b_fixture_boundary(self):
        root = Path(__file__).resolve().parents[1]
        session = (root / "desktop" / "SentinelCore.Desktop" / "RepairSession.cs").read_text(encoding="utf-8-sig")
        for forbidden in ("ServiceController", "Process.Start", "Process.Kill", "RegistryKey",
                          "sc.exe", "net start", "net stop", "taskkill"):
            self.assertNotIn(forbidden, session)
        for token in ("TryOpenProduction", "ConfirmationSummary",
                      "dependencias nao observadas", "NoExactUndo", "WaitForOperationEnd",
                      "RepairProductionStore"):
            self.assertIn(token, session)
        evidence = (root / "docs" / "evidencias" / "DESK-16B.md").read_text(encoding="utf-8-sig")
        for token in ("Identidade Explorer completa", "Dependências",
                      "Base candidata não formalizada", "produção recusada"):
            self.assertIn(token, evidence)

    def test_desk16c_ui_boundary(self):
        root = Path(__file__).resolve().parents[1]
        flow = (root / "desktop" / "SentinelCore.Desktop" / "RepairFlow.cs").read_text(encoding="utf-8-sig")
        window = (root / "desktop" / "SentinelCore.Desktop" / "RepairWindow.cs").read_text(encoding="utf-8-sig")
        for forbidden in ("ServiceController", "Process.Start", "Process.Kill", "RegistryKey",
                          "sc.exe", "net start", "net stop", "taskkill"):
            self.assertNotIn(forbidden, flow)
            self.assertNotIn(forbidden, window)
        for token in ("CreateProduction", "ConfirmationSummaryLines",
                      "UndoSummaryLines", "UndoLostWarning", "Cards", "UAC"):
            self.assertIn(token, flow)
        for token in ("nao-observado", "RepairFlow.CreateProduction", "não tem Desfazer exato"):
            self.assertIn(token, window)
        evidence = (root / "docs" / "evidencias" / "DESK-16C.md").read_text(encoding="utf-8-sig")
        for token in ("Central de Soluções Rápidas", "produção recusada",
                      "Base candidata não formalizada", "sem coletor"):
            self.assertIn(token, evidence)


    def test_desk16d_homologation_boundary(self):
        root = Path(__file__).resolve().parents[1]
        evidence = (root / "docs" / "evidencias" / "DESK-16D.md").read_text(encoding="utf-8-sig")
        for token in ("fluxo com fixtures, produção recusada e sem coletor de estado",
                      "Coletor somente leitura", "pré-requisito",
                      "homologação visual", "não executada", "nao-observado",
                      "Nunca declarar"):
            self.assertIn(token, evidence)
        doc = (root / "docs" / "DESK-16.md").read_text(encoding="utf-8-sig")
        self.assertIn("16D — Homologação integrada limitada", doc)
        self.assertIn("sem coletor de estado", doc)

    def test_desk17a_ledgers(self):
        output = self.native_output()
        total = len(output.splitlines())
        previous = "\n".join(output.splitlines()[:total - 307]) + "\n"
        self.assertTrue(v.native_read_tests_ok(previous, "", allow_previous=True))
        self.assertFalse(v.native_read_tests_ok(previous, ""))
        self.assertTrue(v.native_read_tests_ok(output, ""))
        self.assertFalse(v.native_read_tests_ok(output.replace("passive sec005 unknown", "other"), ""))

    def test_desk17a_read_only_no_write_boundary(self):
        root = Path(__file__).resolve().parents[1]
        model = (root / "desktop" / "SentinelCore.Desktop" / "SecurityInspection.cs").read_text(encoding="utf-8-sig")
        for forbidden in ("RegistryKey", "SetValue", "DeleteValue", "Process.Start",
                          "HttpClient", "WebRequest", "File.Write", "File.Delete",
                          "ManagementObjectSearcher", "MpCmdRun", "Start-MpScan",
                          "Remove-MpThreat", "quarentena", "score", "limpo", "protegido"):
            self.assertNotIn(forbidden, model)
        for token in ("SEC-001", "SEC-012", "SignatureAttentionDays = 7",
                      "QuickScanAttentionDays = 14", "FullScanAttentionDays = 30",
                      "modo-passivo-contexto-nao-confirmado", "nao-avaliado-modo-passivo",
                      "idade-desconhecida", "snapshot-expirado", "fonte-nao-consultada",
                      "completa", "parcial", "indisponivel", "somente leitura",
                      "nao substitui"):
            self.assertIn(token, model)
        evidence = (root / "docs" / "evidencias" / "DESK-17A.md").read_text(encoding="utf-8-sig")
        for token in ("somente leitura", "Limiares declarados", "Passivo legítimo",
                      "Desconhecido nunca", "Sem score", "Base candidata não formalizada"):
            self.assertIn(token, evidence)

    def test_desk17a01_coverage_and_passive_honest(self):
        root = Path(__file__).resolve().parents[1]
        model = (root / "desktop" / "SentinelCore.Desktop" / "SecurityInspection.cs").read_text(encoding="utf-8-sig")
        self.assertIn('"modo-passivo-contexto-nao-confirmado"', model)
        self.assertNotIn("modo-passivo-contexto-legitimo", model)
        self.assertIn("counts.Desconhecido == 0 && counts.Indisponivel == 0", model)
        evidence = (root / "docs" / "evidencias" / "DESK-17A-01.md").read_text(encoding="utf-8-sig")
        for token in ("Cobertura completa", "desconhecido", "SEC-005", "passivo"):
            self.assertIn(token, evidence)

    def test_desk17b_history_read_only_minimized_boundary(self):
        root = Path(__file__).resolve().parents[1]
        collector = (root / "desktop" / "SentinelCore.Desktop" / "ReadDefenderHistory.cs").read_text(encoding="utf-8-sig")
        for forbidden in ("Resources", "DomainUser", "ProcessName", "RegistryKey",
                          "SetValue", "DeleteValue", "Process.Start", "HttpClient",
                          "WebRequest", "File.Write", "File.Delete", "MpCmdRun",
                          "Start-MpScan", "Remove-MpThreat", "InvokeMethod"):
            # campos pessoais so podem aparecer no comentario de minimizacao
            if forbidden in ("Resources", "DomainUser", "ProcessName"):
                self.assertNotIn(forbidden, collector.split("internal static class")[1])
            else:
                self.assertNotIn(forbidden, collector)
        for token in ("MSFT_MpThreatDetection", "MSFT_MpThreat", "WindowDays = 30",
                      "Limit = 50", "defender-passivo-antivirus-terceiros",
                      "acesso-negado-elevacao-nao-solicitada", "limite-de-itens",
                      "consultada", "parcial", "indisponivel", "somente leitura"):
            self.assertIn(token, collector)
        evidence = (root / "docs" / "evidencias" / "DESK-17B.md").read_text(encoding="utf-8-sig")
        for token in ("Fonte documentada", "MSFT_MpThreatDetection", "minimizada",
                      "terceiros", "elevação", "somente leitura",
                      "Base candidata não formalizada"):
            self.assertIn(token, evidence)

    def test_desk17c_ledgers(self):
        output = self.native_output()
        total = len(output.splitlines())
        previous = "\n".join(output.splitlines()[:total - 266]) + "\n"
        self.assertTrue(v.native_read_tests_ok(previous, "", allow_previous=True))
        self.assertFalse(v.native_read_tests_ok(previous, ""))
        self.assertTrue(v.native_read_tests_ok(output, ""))
        self.assertFalse(v.native_read_tests_ok(output.replace("explicit gesture only", "other"), ""))

    def test_desk17c_ui_honest_read_only_boundary(self):
        root = Path(__file__).resolve().parents[1]
        flow = (root / "desktop" / "SentinelCore.Desktop" / "SecurityInspectionFlow.cs").read_text(encoding="utf-8-sig")
        window = (root / "desktop" / "SentinelCore.Desktop" / "SecurityInspectionWindow.cs").read_text(encoding="utf-8-sig")
        for forbidden in ("RegistryKey", "SetValue", "DeleteValue", "Process.Start",
                          "HttpClient", "WebRequest", "File.Write", "File.Delete",
                          "MpCmdRun", "Start-MpScan", "Remove-MpThreat",
                          "limpo", "protegido", "score", "sem malware",
                          "Remover", "Quarentenar", "quarentenar", "Corrigir agora"):
            self.assertNotIn(forbidden, flow)
            self.assertNotIn(forbidden, window)
        # "remover" so aparece como chave interna do enum do historico
        # 17B, traduzida para linguagem passada; nunca texto exibido.
        self.assertEqual(flow.count('"remover"'), 1)
        self.assertIn('"remover" => "exclusao anterior"', flow)
        for token in ("SecurityInspectionFlow", "SecurityInspectionPresentation",
                      "SOMENTE LEITURA", "complementar ao Defender", "Seguranca do Windows",
                      "nada foi salvo", "nao comprova ausencia de ameacas",
                      "nenhuma acao sobre eles e oferecida", "Clear()", "Dispose()"):
            self.assertIn(token, flow)
        for token in ("Fazer vistoria (somente leitura)", "Cancelar vistoria",
                      "Alertas", "Histórico de detecções do Defender",
                      "Detalhes técnicos", "flow.Clear()", "flow.Dispose()"):
            self.assertIn(token, window)
        evidence = (root / "docs" / "evidencias" / "DESK-17C.md").read_text(encoding="utf-8-sig")
        for token in ("somente leitura", "volátil", "Segurança do Windows",
                      "Textos proibidos", "Base candidata não formalizada"):
            self.assertIn(token, evidence)

    def test_desk17c01_blockers_identity_coverage_confirmation(self):
        root = Path(__file__).resolve().parents[1]
        desktop = root / "desktop" / "SentinelCore.Desktop"
        history = (desktop / "ReadDefenderHistory.cs").read_text(encoding="utf-8-sig")
        flow = (desktop / "SecurityInspectionFlow.cs").read_text(encoding="utf-8-sig")
        window = (desktop / "SecurityInspectionWindow.cs").read_text(encoding="utf-8-sig")
        for token in ("Identidade ambigua no catalogo", "ultimo-vence silencioso",
                      "sem identidade no catalogo", "identified"):
            self.assertIn(token, history)
        for token in ("EffectiveCoverage", "ConfirmationLines",
                      "historico de deteccoes do Defender",
                      "antivirus principal nao e identificado",
                      "Cobertura da vistoria: {EffectiveCoverage(result)}"):
            self.assertIn(token, flow)
        self.assertIn("ConfirmationLines()", window)
        self.assertIn("apenas do Defender", window)
        self.assertNotIn("histórico do Defender ou do antivírus principal", window)
        evidence = (root / "docs" / "evidencias" / "DESK-17C-01.md").read_text(encoding="utf-8-sig")
        for token in ("identidade/fonte", "dependências/cobertura",
                      "confirmação/textos", "Base candidata não formalizada"):
            self.assertIn(token, evidence)

    def test_desk17c02_blockers_closed_identity_coverage_confirmation(self):
        root = Path(__file__).resolve().parents[1]
        desktop = root / "desktop" / "SentinelCore.Desktop"
        history = (desktop / "ReadDefenderHistory.cs").read_text(encoding="utf-8-sig")
        flow = (desktop / "SecurityInspectionFlow.cs").read_text(encoding="utf-8-sig")
        window = (desktop / "SecurityInspectionWindow.cs").read_text(encoding="utf-8-sig")
        for token in ("IsAsciiLetter", "identidade-ameaca-incompleta-ou-ambigua",
                      "Integral(", "when > now"):
            self.assertIn(token, history)
        for token in ("SecurityInspectionConfirmation", "CreateConfirmation",
                      "HistoryConsistent", "HistoryAlertCount",
                      "modo-defender-nao-normal-historico-nao-aceito",
                      "historico-inconsistente-nao-exibido",
                      "ate 50 itens", "descarta o resultado exibido"):
            self.assertIn(token, flow)
        for token in ("Confirmar escopo da vistoria", "Confirmar e fazer vistoria",
                      "Voltar sem fazer vistoria", "CreateConfirmation()"):
            self.assertIn(token, window)
        evidence = (root / "docs" / "evidencias" / "DESK-17C-02.md").read_text(encoding="utf-8-sig")
        for token in ("identidade/fonte", "cobertura efetiva",
                      "confirmação/textos", "Base candidata não formalizada"):
            self.assertIn(token, evidence)

    def test_desk17c03_residual_identity_coverage_confirmation(self):
        root = Path(__file__).resolve().parents[1]
        desktop = root / "desktop" / "SentinelCore.Desktop"
        history = (desktop / "ReadDefenderHistory.cs").read_text(encoding="utf-8-sig")
        flow = (desktop / "SecurityInspectionFlow.cs").read_text(encoding="utf-8-sig")
        window = (desktop / "SecurityInspectionWindow.cs").read_text(encoding="utf-8-sig")
        for token in ("IsValidThreatName", "C:/Users", "seenDetections",
                      "duplicada exata"):
            self.assertIn(token, history)
        for token in ("HistoryPartialReasons", "HistoryUnavailableReasons",
                      "HistoryAlertCount(result) == 0", "abandonada",
                      "pendingConfirmation", "uso unico",
                      "vale uma unica vez e expira em 2 minutos"):
            self.assertIn(token, flow)
        for token in ("pendingConfirmation = flow.CreateConfirmation()",
                      "InvalidateConfirmation()", "expirada"):
            self.assertIn(token, window)
        evidence = (root / "docs" / "evidencias" / "DESK-17C-03.md").read_text(encoding="utf-8-sig")
        for token in ("identidade/fonte", "cobertura/alertas",
                      "confirmação/textos", "Base candidata não formalizada"):
            self.assertIn(token, evidence)

    def test_desk17c04_empty_history_no_threat_conclusion(self):
        root = Path(__file__).resolve().parents[1]
        flow = (root / "desktop" / "SentinelCore.Desktop" / "SecurityInspectionFlow.cs").read_text(encoding="utf-8-sig")
        for token in ("limite de {ReadDefenderHistory.Limit} itens mais recentes",
                      "Resultado vazio nesta coleta {history.FonteEstado}: 0 itens retornados",
                      "Resultado vazio por fonte indisponivel: 0 itens descritos",
                      "Nenhuma conclusao sobre ameacas e extraida deste resultado"):
            self.assertIn(token, flow)
        for token in ("Nenhuma deteccao registrada", "sem ameacas",
                      "nao significa ausencia de deteccoes"):
            self.assertNotIn(token, flow)
        evidence = (root / "docs" / "evidencias" / "DESK-17C-04.md").read_text(encoding="utf-8-sig")
        for token in ("histórico vazio", "janela/fonte/limite",
                      "Base candidata não formalizada"):
            self.assertIn(token, evidence)

    def test_desk17c05_volatile_retention_fresh_coverage(self):
        root = Path(__file__).resolve().parents[1]
        flow = (root / "desktop" / "SentinelCore.Desktop" / "SecurityInspectionFlow.cs").read_text(encoding="utf-8-sig")
        window = (root / "desktop" / "SentinelCore.Desktop" / "SecurityInspectionWindow.cs").read_text(encoding="utf-8-sig")
        for token in ("ResultRetention = TimeSpan.FromMinutes(5)", "generation++",
                      "generation != runGeneration", "temporario por ate 5 minutos"):
            self.assertIn(token, flow)
        for token in ("ClearDisplayedResult", "retentionTimer", "flow.Clear(); flow.Dispose()"):
            self.assertIn(token, window)
        evidence = (root / "docs" / "evidencias" / "DESK-17C-05.md").read_text(encoding="utf-8-sig")
        for token in ("Retenção volátil", "histórico vazio", "Base candidata não formalizada"):
            self.assertIn(token, evidence)

    def test_desk17d_limited_homologation_declaration(self):
        root = Path(__file__).resolve().parents[1]
        evidence = (root / "docs" / "evidencias" / "DESK-17D.md").read_text(encoding="utf-8-sig")
        for token in ("vistoria somente", "nenhuma detecção", "remoção ou quarentena",
                      "retenção", "5 minutos", "só para a cópia volátil do resultado",
                      "registros **na fonte**", "não os apaga, expira nem controla",
                      "não é garantia de retenção da", "não", "executada",
                      "Base", "não validada no Windows"):
            self.assertIn(token, evidence)
        desk = (root / "docs" / "DESK-17.md").read_text(encoding="utf-8-sig")
        self.assertIn("17D — Homologação integrada limitada", desk)

    def test_desk18a_update_check_readonly_boundary(self):
        root = Path(__file__).resolve().parents[1]
        flow = (root / "desktop" / "SentinelCore.Desktop" / "UpdateCheckFlow.cs").read_text(encoding="utf-8-sig")
        for token in ("UpdateCheckSourceKind { Fixture }", "PublicVersion = null",
                      "versao-publica-nao-atribuida", "cobertura-parcial",
                      "ConfirmationValidity = TimeSpan.FromMinutes(2)",
                      "ResultRetention = TimeSpan.FromMinutes(5)",
                      "Descoberta nao autoriza", "sem rede"):
            self.assertIn(token, flow)
        for forbidden in ("HttpClient", "Process.Start", "File.Write", "Download",
                          "baixar agora", "instalar agora", "voce esta atualizado"):
            self.assertNotIn(forbidden, flow)
        evidence = (root / "docs" / "evidencias" / "DESK-18A.md").read_text(encoding="utf-8-sig")
        for token in ("somente leitura", "fixture", "nenhum download",
                      "Base candidata não formalizada", "não validada no Windows"):
            self.assertIn(token, evidence)

    def test_desk18b_fixture_source_https_unreachable_boundary(self):
        root = Path(__file__).resolve().parents[1]
        desktop = root / "desktop" / "SentinelCore.Desktop"
        source = (desktop / "UpdateFixtureSource.cs").read_text(encoding="utf-8-sig")
        for token in ("UpdateCheckSourceKind.Fixture", "api.github.com/repos/",
                      "SnapshotUnstable", "RateLimited", "Deadline",
                      "NENHUMA rede", "nao conectado"):
            self.assertIn(token, source)
        for forbidden in ("HttpClient", "SocketsHttpHandler", "Process.Start",
                          "File.Write", "DownloadFile", "baixar agora",
                          "instalar agora"):
            self.assertNotIn(forbidden, source)
        # Adaptador HTTPS de laboratorio inalcançavel: nenhum arquivo
        # de runtime o referencia; so o proprio arquivo e os testes.
        for path in desktop.glob("*.cs"):
            if path.name == "UpdateHttpsCandidate.cs":
                continue
            self.assertNotIn("UpdateHttpsCandidate",
                             path.read_text(encoding="utf-8-sig"), path.name)
        evidence = (root / "docs" / "evidencias" / "DESK-18B.md").read_text(encoding="utf-8-sig")
        for token in ("somente fixture", "rede real", "inalcançável",
                      "Nenhum download", "Base candidata não formalizada",
                      "não validada no Windows"):
            self.assertIn(token, evidence)

    def test_desk18c_honest_ui_no_download_install_boundary(self):
        root = Path(__file__).resolve().parents[1]
        desktop = root / "desktop" / "SentinelCore.Desktop"
        window = (desktop / "UpdateWindow.cs").read_text(encoding="utf-8-sig")
        ui = (desktop / "UpdateCheckUi.cs").read_text(encoding="utf-8-sig")
        for token in ("CreateConfirmation", "ConfirmationValidity",
                      "ResultRetention", "flow.Clear()", "flow.Dispose()",
                      "ChannelChanged", "pendingClose"):
            self.assertIn(token, window)
        for token in ("ButtonCaptions", "desconhecida", "uso unico",
                      "expirado e descartado", "nao autoriza"):
            self.assertIn(token, ui)
        for forbidden in ("HttpClient", "Process.Start", "DownloadFile",
                          "UpdateHttpsCandidate", "Baixar agora",
                          "Instalar agora", "Atualizar agora"):
            self.assertNotIn(forbidden, window)
            self.assertNotIn(forbidden, ui)
        evidence = (root / "docs" / "evidencias" / "DESK-18C.md").read_text(encoding="utf-8-sig")
        for token in ("somente leitura", "Sem botão", "volátil",
                      "Base candidata não formalizada", "não validada no Windows"):
            self.assertIn(token, evidence)

    def test_desk18d_limited_homologation_declaration(self):
        root = Path(__file__).resolve().parents[1]
        evidence = (root / "docs" / "evidencias" / "DESK-18D.md").read_text(encoding="utf-8-sig")
        for token in ("verificação de", "versão somente leitura com fixtures",
                      "nenhum", "download, instalação ou rede de produção",
                      "não", "executada", "Base", "validada no Windows",
                      "desconhecido nunca"):
            self.assertIn(token, evidence)
        desk = (root / "docs" / "DESK-18.md").read_text(encoding="utf-8-sig")
        self.assertIn("18D — Homologação integrada limitada", desk)

    def test_desk19d_limited_homologation_declaration(self):
        root = Path(__file__).resolve().parents[1]
        evidence = (root / "docs" / "evidencias" / "DESK-19D.md").read_text(encoding="utf-8-sig")
        for token in ("gerados e testados", "localmente, não",
                      "assinados e não publicados", "não",
                      "executada", "Base", "validada no Windows",
                      "Homologação visual não executada",
                      "pacote privado de teste"):
            self.assertIn(token, evidence)
        desk = (root / "docs" / "DESK-19.md").read_text(encoding="utf-8-sig")
        self.assertIn("19D — Homologação integrada limitada", desk)

    def test_desk20_fix1_windows_compile_corrections(self):
        root = Path(__file__).resolve().parents[1]
        desk = root / "desktop" / "SentinelCore.Desktop"
        history = (desk / "ReadDefenderHistory.cs").read_text(encoding="utf-8-sig")
        self.assertIn('(string? Name, string Severity) found = (null, "desconhecida");', history)
        self.assertNotIn("out var found", history)
        for name in ("RepairFlow.cs", "StartupFlow.cs"):
            flow = (desk / name).read_text(encoding="utf-8-sig")
            self.assertIn("int lastApplied = 0;", flow)
        for name in ("RepairSession.cs", "StartupSession.cs"):
            session = (desk / name).read_text(encoding="utf-8-sig")
            self.assertIn("private bool undoUsed;", session)
        evidence = (root / "docs" / "evidencias" / "DESK-20-FIX1.md").read_text(encoding="utf-8-sig")
        for token in ("CS0165", "CS0219", "CS0169", "nenhum comportamento alterado",
                      "Não executado"):
            self.assertIn(token, evidence)

    def test_desk20_fix2_readtests_compile_and_console_encoding(self):
        root = Path(__file__).resolve().parents[1]
        tests = (root / "desktop" / "SentinelCore.ReadTests"
                 / "StartupSessionTests.cs").read_text(encoding="utf-8-sig")
        # CS0549/CS0509/CS0115: BlockingStore derives from FixtureStore and
        # overrides WriteApproval, so the base cannot be sealed.
        self.assertIn("private class FixtureStore : IStartupApprovalFixtureStore", tests)
        self.assertNotIn("sealed class FixtureStore", tests)
        self.assertIn("private sealed class BlockingStore : FixtureStore", tests)
        self.assertIn("public virtual void WriteApproval", tests)
        self.assertIn("public override void WriteApproval", tests)
        # Validator console output must survive a cp1252 console carrying
        # U+FFFD from captured subprocess output (errors="replace").
        buffer = io.BytesIO()
        stream = io.TextIOWrapper(buffer, encoding="cp1252")
        v.safe_print("FALHA compilação \ufffd erro", file=stream)
        stream.flush()
        # TextIOWrapper translates \n to \r\n on Windows; content is the proof.
        self.assertEqual(buffer.getvalue().replace(b"\r\n", b"\n"),
                         b"FALHA compila\xe7\xe3o ? erro\n")
        validator = (root / "tools" / "validar_projeto.py").read_text(encoding="utf-8-sig")
        self.assertIn("def safe_print(", validator)
        evidence = (root / "docs" / "evidencias" / "DESK-20-FIX2.md").read_text(encoding="utf-8-sig")
        for token in ("CS0549", "CS0509", "CS0115", "UnicodeEncodeError",
                      "cp1252", "Nenhum comportamento alterado", "Não executado"):
            self.assertIn(token, evidence)

    def test_desk20_fix3_readtests_compile_sources_and_types(self):
        root = Path(__file__).resolve().parents[1]
        desk = root / "desktop"
        csproj = (desk / "SentinelCore.ReadTests"
                  / "SentinelCore.ReadTests.csproj").read_text(encoding="utf-8-sig")
        # CS0103/CS0246: updater test types live in Desktop sources that
        # must be linked into ReadTests like the other pure sources.
        for name in ("UpdateCheckFlow.cs", "UpdateFixtureSource.cs",
                     "UpdateCheckUi.cs"):
            self.assertIn(f'Compile Include="../SentinelCore.Desktop/{name}"', csproj)
        repair = (desk / "SentinelCore.ReadTests"
                  / "RepairPlanTests.cs").read_text(encoding="utf-8-sig")
        # CS8752: single-argument Snap(new(...)) targets the params array;
        # explicit element type everywhere removes the ambiguity.
        self.assertNotIn('new("servico:', repair)
        self.assertNotIn('new("processo:', repair)
        self.assertIn('new RepairObservation("servico:Spooler"', repair)
        startup = (desk / "SentinelCore.ReadTests"
                   / "StartupSessionTests.cs").read_text(encoding="utf-8-sig")
        # CS1503 (FIX4): PrepareFixture takes the principal as a string
        # (user SID); MaintenancePrincipal does not convert to it.
        self.assertIn('private const string Principal = "S-1-5-21-1";', startup)
        self.assertNotIn("MaintenancePrincipal Principal", startup)
        evidence = (root / "docs" / "evidencias" / "DESK-20-FIX3.md").read_text(encoding="utf-8-sig")
        for token in ("CS0103", "CS0246", "CS8752", "CS1503", "CRLF",
                      "Nenhum comportamento alterado", "Não executado"):
            self.assertIn(token, evidence)

    def test_desk20_fix4_startup_principal_string_contract(self):
        root = Path(__file__).resolve().parents[1]
        desk = root / "desktop"
        session = (desk / "SentinelCore.Desktop"
                   / "StartupSession.cs").read_text(encoding="utf-8-sig")
        # Real contract: fixture principal is a string, production refused.
        self.assertIn("string principal, IStartupApprovalFixtureStore store", session)
        tests = (desk / "SentinelCore.ReadTests"
                 / "StartupSessionTests.cs").read_text(encoding="utf-8-sig")
        self.assertIn('private const string Principal = "S-1-5-21-1";', tests)
        self.assertNotIn("MaintenancePrincipal Principal", tests)
        # All 18 PrepareFixture call sites pass the string fixture.
        self.assertEqual(tests.count("PrepareFixture(plan,"), 18)
        flow = (desk / "SentinelCore.ReadTests"
                / "StartupFlowTests.cs").read_text(encoding="utf-8-sig")
        self.assertIn('private const string Principal = "S-1-5-21-1";', flow)
        evidence = (root / "docs" / "evidencias" / "DESK-20-FIX4.md").read_text(encoding="utf-8-sig")
        for token in ("CS1503", "18 erros", "string principal",
                      "Nenhum comportamento alterado", "Não executado"):
            self.assertIn(token, evidence)

    def test_desk20_fix5_truncated_history_fixture_coherent(self):
        root = Path(__file__).resolve().parents[1]
        desk = root / "desktop"
        # Coherence rule stays strict: truncated partial history must
        # carry exactly the collector limit, never fewer items.
        flow = (desk / "SentinelCore.Desktop"
                / "SecurityInspectionFlow.cs").read_text(encoding="utf-8-sig")
        self.assertIn("history.Itens.Length == ReadDefenderHistory.Limit", flow)
        tests = (desk / "SentinelCore.ReadTests"
                 / "SecurityInspectionFlowTests.cs").read_text(encoding="utf-8-sig")
        # Fixture: 50 deterministic distinct ordered items, no 1-item
        # truncated snapshot left behind.
        self.assertIn("Enumerable.Range(0, ReadDefenderHistory.Limit)", tests)
        self.assertIn("Trojan:Win32/Exemplo{i:00}", tests)
        self.assertIn('History("parcial", truncatedItems, "limite-de-itens", truncado: true)',
                      tests)
        self.assertNotIn('History("parcial", [item], "limite-de-itens"', tests)
        evidence = (root / "docs" / "evidencias" / "DESK-20-FIX5.md").read_text(encoding="utf-8-sig")
        for token in ("truncated history partial explicit limit", "50 itens",
                      "Nenhum comportamento alterado", "Não executado"):
            self.assertIn(token, evidence)

    def test_desk20_fix6_active_unknown_action_partial_fixture(self):
        root = Path(__file__).resolve().parents[1]
        desk = root / "desktop"
        # Collector contract stays strict: unknown action marks the
        # source partial, and consulted requires fully known items.
        collector = (desk / "SentinelCore.Desktop"
                     / "ReadDefenderHistory.cs").read_text(encoding="utf-8-sig")
        self.assertIn('acao == "desconhecida"', collector)
        self.assertIn('"linhas-invalidas-ou-catalogo-parcial"', collector)
        flow = (desk / "SentinelCore.Desktop"
                / "SecurityInspectionFlow.cs").read_text(encoding="utf-8-sig")
        self.assertIn("history.Itens.All(HistoryItemKnown)", flow)
        tests = (desk / "SentinelCore.ReadTests"
                 / "SecurityInspectionFlowTests.cs").read_text(encoding="utf-8-sig")
        # Fixture declares the partial source the collector produces;
        # no impossible consulted snapshot with unknown action remains.
        self.assertIn('History("parcial", [activeItem],', tests)
        self.assertIn('"linhas-invalidas-ou-catalogo-parcial")', tests)
        self.assertNotIn("History(itens: [activeItem])", tests)
        self.assertIn('activeSummary.Contains("2 alerta(s) de historico")', tests)
        evidence = (root / "docs" / "evidencias" / "DESK-20-FIX6.md").read_text(encoding="utf-8-sig")
        for token in ("active history detection", "acao desconhecida",
                      "2 alerta(s) de historico",
                      "Nenhum comportamento alterado", "Não executado"):
            self.assertIn(token, evidence)

    def test_desk20_fix7_no_terminal_page_unstable_fixture(self):
        root = Path(__file__).resolve().parents[1]
        desk = root / "desktop"
        # Strict rule stays: a short page followed by a non-empty page
        # is an unstable snapshot, detected before the page ceiling.
        source = (desk / "SentinelCore.Desktop"
                  / "UpdateFixtureSource.cs").read_text(encoding="utf-8-sig")
        self.assertIn("if (shortPage && rows.GetArrayLength() != 0)", source)
        self.assertIn("return Incomplete(UpdateCheckReasons.SnapshotUnstable);",
                      source)
        tests = (desk / "SentinelCore.ReadTests"
                 / "UpdateFixtureSourceTests.cs").read_text(encoding="utf-8-sig")
        # Fixture 25+24+1 without terminal page expects the unstable
        # reason and never complete coverage; the unreachable
        # PaginationInvalid expectation is gone from this case.
        self.assertIn("Page(Rows(25)), Page(Rows(24, 25)), Page(Rows(1, 49))",
                      tests)
        self.assertIn(
            "overPages is { Complete: false, Reason: UpdateCheckReasons.SnapshotUnstable }",
            tests)
        self.assertNotIn(
            "overPages is { Complete: false, Reason: UpdateCheckReasons.PaginationInvalid }",
            tests)
        evidence = (root / "docs" / "evidencias" / "DESK-20-FIX7.md").read_text(encoding="utf-8-sig")
        for token in ("sem pagina terminal vazia", "snapshot instavel",
                      "Nenhum comportamento alterado", "Não executado"):
            self.assertIn(token, evidence)

    def test_desk20_fix8_16b_ledger_denominator_matches_real_output(self):
        root = Path(__file__).resolve().parents[1]
        # Real C# output (validacao-desk20fix7.json): 15 cases printed
        # as PASS: i/15 with the 15-tests summary; the ledger expected
        # i/18 and failed the step despite all 921 C# cases passing.
        cs = (root / "desktop" / "SentinelCore.ReadTests"
              / "RepairSessionTests.cs").read_text(encoding="utf-8-sig")
        self.assertIn('Console.WriteLine($"PASS: {++n:00}/15 {label}");', cs)
        self.assertIn(
            '"DESK-16B repair session fixture: 15 tests passed."', cs)
        validator = (root / "tools" / "validar_projeto.py").read_text(
            encoding="utf-8-sig")
        self.assertIn(
            "[f\"PASS: {i:02d}/15 {label}\" for i, label in "
            "enumerate(labels, 1)] + "
            "['DESK-16B repair session fixture: 15 tests passed.']",
            validator)
        self.assertNotIn(
            "/18 {label}\" for i, label in enumerate(labels, 1)] + "
            "['DESK-16B", validator)
        output = self.native_output()
        self.assertIn(
            "PASS: 15/15 concurrent operation refused dispose during "
            "apply deterministic\n"
            "DESK-16B repair session fixture: 15 tests passed.", output)
        self.assertTrue(v.native_read_tests_ok(output, ""))
        self.assertFalse(v.native_read_tests_ok(
            output.replace("PASS: 01/15 repair production closed",
                           "PASS: 01/18 repair production closed"), ""))
        evidence = (root / "docs" / "evidencias" / "DESK-20-FIX8.md").read_text(encoding="utf-8-sig")
        for token in ("denominador 18", "PASS: i/15", "921 casos C#",
                      "Nenhum comportamento alterado", "Não executado"):
            self.assertIn(token, evidence)

    def test_desk20a_rights_audit_no_license_no_publication(self):
        root = Path(__file__).resolve().parents[1]
        evidence = (root / "docs" / "evidencias" / "DESK-20A.md").read_text(encoding="utf-8-sig")
        for token in ("SEC-01A", "Apache-2.0", "GPL-3.0", "gate do mantenedor",
                      "LICENSE/NOTICE criados", "não publicar fonte nem binário",
                      "Sem proveniência registrada", "não verificada"):
            self.assertIn(token, evidence)
        # DESK-22-LICENCA later added Apache-2.0 with SEC-01A reservation.
        self.assertIn("Apache License", (root / "LICENSE").read_text(encoding="utf-8"))
        self.assertIn("remains blocked", (root / "NOTICE").read_text(encoding="utf-8"))

    def test_desk20b_rel01_audit_boundaries(self):
        root = Path(__file__).resolve().parents[1]
        evidence = (root / "docs" / "evidencias" / "DESK-20B.md").read_text(encoding="utf-8-sig")
        for token in ("REL-01", "nenhuma tela está homologada",
                      "fora do pacote público da beta",
                      "não é o histórico canônico",
                      "varredura definitiva continua pendente na base canônica",
                      "revogação/rotação **não se aplica**",
                      "Microsoft.Web.WebView2 1.0.4314.35",
                      "System.CodeDom 10.0.15",
                      "telemetria ausente",
                      "SmartScreen", "Não executado"):
            self.assertIn(token, evidence)
        # SBOM honesty: no pinned SDK/lockfile or third-party notices claimed.
        for absent in ("global.json", "packages.lock.json", "nuget.config",
                       "THIRD-PARTY-NOTICES.txt"):
            self.assertFalse((root / absent).exists(), absent)
        # No secret-format literals may be recorded in the audit evidence.
        for pattern in (r"ghp_[A-Za-z0-9]{20,}", r"AKIA[0-9A-Z]{16}",
                        r"-----BEGIN [A-Z ]*PRIVATE KEY-----",
                        r"[A-Za-z0-9._%+-]+@[A-Za-z0-9.-]+\.[A-Za-z]{2,}"):
            self.assertIsNone(re.search(pattern, evidence), pattern)

    def test_desk20c_repo_package_preparation_no_publication(self):
        root = Path(__file__).resolve().parents[1]
        evidence = (root / "docs" / "evidencias" / "DESK-20C.md").read_text(encoding="utf-8-sig")
        for token in ("sem publicar", "SEC-01A", "preparada, não aplicada",
                      "Versão pública ainda não atribuída",
                      "A. Beta não assinada", "B. Certificado OV",
                      "C. Certificado EV", "A escolha é do mantenedor",
                      "não** que o", "Não executado"):
            self.assertIn(token, evidence)
        readme = (root / "docs" / "README_BETA_RASCUNHO.md").read_text(encoding="utf-8-sig")
        for token in ("não publicar", "Não é antivírus", "WebView2",
                      "SmartScreen", "Não desative o SmartScreen",
                      "sem telemetria"):
            self.assertIn(token, readme)
        # Draft only: root README untouched, no license/notices/contributing
        # or security policy published by this preparation step.
        for absent in ("CONTRIBUTING.md", "SECURITY.md"):
            self.assertFalse((root / absent).exists(), absent)

    def test_desk20d_limited_release_declaration_conditional(self):
        root = Path(__file__).resolve().parents[1]
        evidence = (root / "docs" / "evidencias" / "DESK-20D.md").read_text(encoding="utf-8-sig")
        for token in ("SEC-01A", "Checklist beta open source",
                      "Jornada em Windows limpo sem SDK",
                      "**não executada**",
                      "beta\npública de diagnóstico e vistoria somente leitura",
                      "somente após** validação Windows",
                      "auditoria e preparação de release documentais candidatas, não",
                      "sem prometer recolher cópias já distribuídas",
                      "Previsão Windows: 1.962 testes"):
            self.assertIn(token, evidence)
        # Conditional declaration only: nothing published/licensed/signed.
        for absent in ("CONTRIBUTING.md", "SECURITY.md"):
            self.assertFalse((root / absent).exists(), absent)

    def test_desk15b01_concurrent_dispose_deterministic(self):
        root = Path(__file__).resolve().parents[1]
        session = (root / "desktop" / "SentinelCore.Desktop" / "StartupSession.cs").read_text(encoding="utf-8-sig")
        for token in ("TryBeginOperation", "EndOperation", "WaitForOperationEnd", "IsDisposed",
                      "operationRunning", "SnapshotOutcomes"):
            self.assertIn(token, session)
        self.assertIn("Unavailable", session)

    def test_publication_selection_ledger(self):
        output = self.native_output()
        previous = "\n".join(output.splitlines()[:747]) + "\n"
        self.assertTrue(v.native_read_tests_ok(previous, "", allow_previous=True))
        self.assertFalse(v.native_read_tests_ok(previous, ""))
        self.assertTrue(v.native_read_tests_ok(output, ""))
        self.assertFalse(v.native_read_tests_ok(output.replace("changed predecessor blocks publication", "other"), ""))
        r = self.execute()
        r["etapas"].append(dict(id="desktop_read_tests", status="aprovado", codigo_saida=0, stdout=previous, stderr=""))
        self.assertEqual(v.report_counts(r)["testes_em_etapas_aprovadas"]["C#"], 673)

    def test_executor_fixture_ledger(self):
        output = self.native_output()
        lines = output.splitlines()
        previous = "\n".join(lines[:734]) + "\n"
        self.assertTrue(v.native_read_tests_ok(previous, "", allow_previous=True))
        self.assertFalse(v.native_read_tests_ok(previous, ""))
        self.assertTrue(v.native_read_tests_ok(output, ""))
        self.assertFalse(v.native_read_tests_ok(output.replace("revocation at exclusive handle blocks entire batch", "other"), ""))
        self.assertFalse(v.native_read_tests_ok("\n".join(lines[:-1]), "", allow_previous=True))
        r = self.execute()
        r["etapas"].append(dict(id="desktop_read_tests", status="aprovado", codigo_saida=0, stdout=previous, stderr=""))
        self.assertEqual(v.report_counts(r)["testes_em_etapas_aprovadas"]["C#"], 661)

    def test_bound_review_ledger(self):
        output = self.native_output()
        previous = "\n".join(output.splitlines()[:721]) + "\n"
        self.assertTrue(v.native_read_tests_ok(previous, "", allow_previous=True))
        self.assertFalse(v.native_read_tests_ok(previous, ""))
        self.assertTrue(v.native_read_tests_ok(output, ""))
        self.assertFalse(v.native_read_tests_ok(output.replace("distinct process blocked and revoked review sealed", "other"), ""))
        self.assertFalse(v.native_read_tests_ok("\n".join(output.splitlines()[:-1]), "", allow_previous=True))

    def test_maintenance_admission_ledger(self):
        output = self.native_output()
        previous = "\n".join(output.splitlines()[:708]) + "\n"
        self.assertTrue(v.native_read_tests_ok(previous, "", allow_previous=True))
        self.assertFalse(v.native_read_tests_ok(previous, ""))
        self.assertTrue(v.native_read_tests_ok(output, ""))
        self.assertFalse(v.native_read_tests_ok(output.replace("missing production authority denies without fallback", "other"), ""))
        self.assertFalse(v.native_read_tests_ok("\n".join(output.splitlines()[:-1]), "", allow_previous=True))

    def test_maintenance_scope_ledger(self):
        output = self.native_output()
        previous = "\n".join(output.splitlines()[:695]) + "\n"
        self.assertTrue(v.native_read_tests_ok(previous, "", allow_previous=True))
        self.assertFalse(v.native_read_tests_ok(previous, ""))
        self.assertTrue(v.native_read_tests_ok(output, ""))
        self.assertFalse(v.native_read_tests_ok(output.replace("same root independent observations share reservation", "other"), ""))
        self.assertTrue(v.native_read_tests_ok(output.replace("real known root metadata verified", "real known root unavailable without mutation"), ""))
        self.assertFalse(v.native_read_tests_ok(output.replace("real known root metadata verified", "unknown label"), ""))
        self.assertFalse(v.native_read_tests_ok("\n".join(output.splitlines()[:-1]), "", allow_previous=True))

    def test_maintenance_review_removal_ledger(self):
        output = self.native_output()
        previous = "\n".join(output.splitlines()[:634]) + "\n"
        self.assertTrue(v.native_read_tests_ok(previous, "", allow_previous=True))
        self.assertFalse(v.native_read_tests_ok(previous, ""))
        self.assertTrue(v.native_read_tests_ok(output, ""))
        self.assertFalse(v.native_read_tests_ok(output.replace("same handle disposition and absence verified", "other"), ""))
        self.assertFalse(v.native_read_tests_ok(output.replace("review cap does not truncate aggregate", "other"), ""))
        self.assertFalse(v.native_read_tests_ok("\n".join(output.splitlines()[:642]), "", allow_previous=True))

    def test_physical_identity_ledger(self):
        output = self.native_output()
        previous = "\n".join(output.splitlines()[:623]) + "\n"
        self.assertTrue(v.native_read_tests_ok(previous, "", allow_previous=True))
        self.assertFalse(v.native_read_tests_ok(previous, ""))
        self.assertTrue(v.native_read_tests_ok(output, ""))
        self.assertFalse(v.native_read_tests_ok(output.replace("hardlink aliases denied", "other"), ""))
        self.assertFalse(v.native_read_tests_ok("\n".join(output.splitlines()[:-1]), "", allow_previous=True))

    def test_expanded_maintenance_ledger(self):
        output = self.native_output()
        previous = "\n".join(output.splitlines()[:608]) + "\n"
        self.assertTrue(v.native_read_tests_ok(previous, "", allow_previous=True))
        self.assertFalse(v.native_read_tests_ok(previous, ""))
        self.assertTrue(v.native_read_tests_ok(output, ""))
        self.assertFalse(v.native_read_tests_ok(output.replace("default stays flat", "other"), ""))

    def test_maintenance_read_ledger_required_for_current_execution(self):
        output = self.native_output()
        previous = "\n".join(output.splitlines()[:595]) + "\n"
        self.assertTrue(v.native_read_tests_ok(previous, "", allow_previous=True))
        self.assertFalse(v.native_read_tests_ok(previous, ""))
        self.assertFalse(v.native_read_tests_ok(output.replace("physical subdirectory never traversed", "other"), ""))

    def test_file_integrity_ledger_requires_complete_group(self):
        output = self.native_output()
        previous = "\n".join(output.splitlines()[:455])
        self.assertTrue(v.native_read_tests_ok(previous, "", allow_previous=True))
        self.assertFalse(v.native_read_tests_ok(previous, ""))
        self.assertTrue(v.native_read_tests_ok(output, ""))
        self.assertFalse(v.native_read_tests_ok(output.replace("short read and changed size refused", "other"), ""))

    def test_file_signature_ledger_requires_complete_group(self):
        output = self.native_output()
        previous = "\n".join(output.splitlines()[:464])
        self.assertTrue(v.native_read_tests_ok(previous, "", allow_previous=True))
        self.assertFalse(v.native_read_tests_ok(previous, ""))
        self.assertTrue(v.native_read_tests_ok(output, ""))
        self.assertFalse(v.native_read_tests_ok(output.replace("only exe and dll extensions admitted", "other"), ""))

    def test_signer_details_ledger_requires_complete_group(self):
        output = self.native_output()
        previous = "\n".join(output.splitlines()[:473])
        self.assertTrue(v.native_read_tests_ok(previous, "", allow_previous=True))
        self.assertFalse(v.native_read_tests_ok(previous, ""))
        self.assertFalse(v.native_read_tests_ok(output.replace("ephemeral certificate metadata and hash", "other"), ""))
        self.assertFalse(v.native_read_tests_ok("\n".join(output.splitlines()[:-1]), "", allow_previous=True))

    def test_catalog_ledger_requires_complete_group(self):
        output = self.native_output()
        previous = "\n".join(output.splitlines()[:480])
        self.assertTrue(v.native_read_tests_ok(previous, "", allow_previous=True))
        self.assertFalse(v.native_read_tests_ok(previous, ""))
        self.assertTrue(v.native_read_tests_ok(output, ""))
        self.assertFalse(v.native_read_tests_ok(output.replace("ordinary inventory excludes path hint", "other"), ""))

    def test_local_icons_ledger_requires_complete_group(self):
        output = self.native_output()
        previous = "\n".join(output.splitlines()[:489])
        self.assertTrue(v.native_read_tests_ok(previous, "", allow_previous=True))
        self.assertFalse(v.native_read_tests_ok(previous, ""))
        self.assertTrue(v.native_read_tests_ok(output, ""))
        self.assertFalse(v.native_read_tests_ok(output.replace("icon root boundaries", "other"), ""))
        self.assertFalse(v.native_read_tests_ok("\n".join(output.splitlines()[:-1]), "", allow_previous=True))

    def test_resolution_hash_ledger_requires_complete_group(self):
        output = self.native_output()
        previous = "\n".join(output.splitlines()[:494])
        self.assertTrue(v.native_read_tests_ok(previous, "", allow_previous=True))
        self.assertFalse(v.native_read_tests_ok(previous, ""))
        self.assertTrue(v.native_read_tests_ok(output, ""))
        self.assertFalse(v.native_read_tests_ok(output.replace("large stream hash and bounded buffer", "other"), ""))
        self.assertFalse(v.native_read_tests_ok("\n".join(output.splitlines()[:-1]), "", allow_previous=True))

    def test_batch_planning_ledger_requires_complete_group(self):
        output = self.native_output()
        previous = "\n".join(output.splitlines()[:505])
        self.assertTrue(v.native_read_tests_ok(previous, "", allow_previous=True))
        self.assertFalse(v.native_read_tests_ok(previous, ""))
        self.assertTrue(v.native_read_tests_ok(output, ""))
        self.assertFalse(v.native_read_tests_ok(output.replace("duplicate lexical target skipped", "other"), ""))

    def test_batch_execution_ledger_requires_complete_group(self):
        output = self.native_output()
        previous = "\n".join(output.splitlines()[:514])
        self.assertTrue(v.native_read_tests_ok(previous, "", allow_previous=True))
        self.assertFalse(v.native_read_tests_ok(previous, ""))
        self.assertTrue(v.native_read_tests_ok(output, ""))
        self.assertFalse(v.native_read_tests_ok(output.replace("invalid result suppressed", "other"), ""))

    def test_update_catalogue_ledger_requires_complete_group(self):
        output = self.native_output()
        previous = "\n".join(output.splitlines()[:523])
        self.assertTrue(v.native_read_tests_ok(previous, "", allow_previous=True))
        self.assertFalse(v.native_read_tests_ok(previous, ""))
        self.assertTrue(v.native_read_tests_ok(output, ""))
        self.assertFalse(v.native_read_tests_ok(output.replace("byte and entry limits enforced", "other"), ""))
        self.assertFalse(v.native_read_tests_ok("\n".join(output.splitlines()[:-1]), "", allow_previous=True))

    def test_update_trust_ledger_requires_complete_groups(self):
        output = self.native_output()
        for n in (536, 549, 562):
            previous = "\n".join(output.splitlines()[:n])
            self.assertTrue(v.native_read_tests_ok(previous, "", allow_previous=True))
            self.assertFalse(v.native_read_tests_ok(previous, ""))
        self.assertTrue(v.native_read_tests_ok(output, ""))
        self.assertFalse(v.native_read_tests_ok(output.replace("generation watermark required", "other"), ""))

    def test_maintenance_and_checkpoint_ledgers(self):
        output = self.native_output()
        for n in (571, 584):
            previous = "\n".join(output.splitlines()[:n])
            self.assertTrue(v.native_read_tests_ok(previous, "", allow_previous=True))
            self.assertFalse(v.native_read_tests_ok(previous, ""))
        self.assertTrue(v.native_read_tests_ok(output, ""))
        self.assertFalse(v.native_read_tests_ok(output.replace("higher generation cannot replay or downgrade version", "other"), ""))
        self.assertFalse(v.native_read_tests_ok(output.replace("invalid metadata never counted", "other"), ""))
        self.assertFalse(v.native_read_tests_ok("\n".join(output.splitlines()[:-1]), "", allow_previous=True))

    def test_composed_cleanup_ledger(self):
        output = self.native_output()
        previous = "\n".join(output.splitlines()[:649])
        self.assertTrue(v.native_read_tests_ok(previous, "", allow_previous=True))
        self.assertFalse(v.native_read_tests_ok(previous, ""))
        self.assertFalse(v.native_read_tests_ok(output.replace("refusal burns physical batch review", "other"), ""))
        self.assertFalse(v.native_read_tests_ok("\n".join(output.splitlines()[:-1]), "", allow_previous=True))
        self.assertTrue(v.native_read_tests_ok(output, ""))

    def test_policy_fixture_ledger(self):
        output = self.native_output()
        previous = "\n".join(output.splitlines()[:660])
        self.assertTrue(v.native_read_tests_ok(previous, "", allow_previous=True))
        self.assertFalse(v.native_read_tests_ok(previous, ""))
        self.assertFalse(v.native_read_tests_ok(output.replace("expiry during batch seals review", "other"), ""))
        self.assertFalse(v.native_read_tests_ok("\n".join(output.splitlines()[:-1]), "", allow_previous=True))
        self.assertTrue(v.native_read_tests_ok(output, ""))

    def test_maintenance_identity_lease_ledger(self):
        output = self.native_output()
        previous = "\n".join(output.splitlines()[:673])
        self.assertTrue(v.native_read_tests_ok(previous, "", allow_previous=True))
        self.assertFalse(v.native_read_tests_ok(previous, ""))
        self.assertFalse(v.native_read_tests_ok(output.replace("distinct process denied while reservation held", "other"), ""))
        self.assertFalse(v.native_read_tests_ok("\n".join(output.splitlines()[:-1]), "", allow_previous=True))
        self.assertTrue(v.native_read_tests_ok(output, ""))

    def test_integrated_maintenance_ledger(self):
        output = self.native_output()
        previous = "\n".join(output.splitlines()[:684])
        self.assertTrue(v.native_read_tests_ok(previous, "", allow_previous=True))
        self.assertFalse(v.native_read_tests_ok(previous, ""))
        self.assertFalse(v.native_read_tests_ok(output.replace("locked slot stops remaining targets", "other"), ""))
        self.assertFalse(v.native_read_tests_ok("\n".join(output.splitlines()[:-1]), "", allow_previous=True))
        self.assertTrue(v.native_read_tests_ok(output, ""))

    def test_report_counts_native_ledger(self):
        r = self.execute()
        r["etapas"].append(dict(id="desktop_read_tests", status="aprovado", codigo_saida=0,
                                 stdout=self.native_output(), stderr=""))
        self.assertEqual(v.report_counts(r)["testes_em_etapas_aprovadas"]["C#"], 1103)
        r["etapas"][-1]["stdout"] = "\n".join(self.native_output().splitlines()[:333])
        self.assertEqual(v.report_counts(r)["testes_em_etapas_aprovadas"]["C#"], 299)
        r["etapas"][-1]["stdout"] = "\n".join(self.native_output().splitlines()[:317])
        self.assertEqual(v.report_counts(r)["testes_em_etapas_aprovadas"]["C#"], 285)
        r["etapas"][-1]["stdout"] = "\n".join(self.native_output().splitlines()[:310])
        self.assertEqual(v.report_counts(r)["testes_em_etapas_aprovadas"]["C#"], 279)
        r["etapas"][-1]["stdout"] = "\n".join(self.native_output().splitlines()[:285])
        self.assertEqual(v.report_counts(r)["testes_em_etapas_aprovadas"]["C#"], 257)
        r["etapas"][-1]["stdout"] = "\n".join(self.native_output().splitlines()[:260])
        self.assertEqual(v.report_counts(r)["testes_em_etapas_aprovadas"]["C#"], 235)
        r["etapas"][-1]["stdout"] = "\n".join(self.native_output().splitlines()[:233])
        self.assertEqual(v.report_counts(r)["testes_em_etapas_aprovadas"]["C#"], 211)
        r["etapas"][-1]["stdout"] = "\n".join(self.native_output().splitlines()[:224])
        self.assertEqual(v.report_counts(r)["testes_em_etapas_aprovadas"]["C#"], 203)
        r["etapas"][-1]["stdout"] = "\n".join(self.native_output().splitlines()[:213])
        self.assertEqual(v.report_counts(r)["testes_em_etapas_aprovadas"]["C#"], 193)
        r["etapas"][-1]["stdout"] = "\n".join(self.native_output().splitlines()[:202])
        self.assertEqual(v.report_counts(r)["testes_em_etapas_aprovadas"]["C#"], 183)

    def test_native_test_ledger(self):
        self.assertTrue(v.native_read_tests_ok(self.native_output(), ""))
        self.assertFalse(v.native_read_tests_ok("DESK-03A native: 10 tests passed.", ""))
        self.assertFalse(v.native_read_tests_ok("\n".join(self.native_output().splitlines()[:22]), ""))
        self.assertFalse(v.native_read_tests_ok(self.native_output(), "unexpected"))
        self.assertFalse(v.native_read_tests_ok("\n".join(self.native_output().splitlines()[:11]), ""))
        self.assertFalse(v.native_read_tests_ok(self.native_output().replace("PASS: 02/10 rule 2", "PASS: 01/10 rule 1"), ""))
        self.assertFalse(v.native_read_tests_ok("ReadStatus.cs(58,26): warning CS8619: nullable mismatch\n" + self.native_output(), ""))

    def test_ipc_ledger_rejects_missing_or_duplicate_records(self):
        output = self.native_output()
        self.assertFalse(v.native_read_tests_ok("\n".join(output.splitlines()[:55]), ""))
        self.assertFalse(v.native_read_tests_ok(output.replace("PASS: 02/10 ipc 2", "PASS: 02/10 ipc 1"), ""))
        self.assertFalse(v.native_read_tests_ok(output.replace("DESK-04B IPC: 10 tests passed.", ""), ""))

    def test_ipc_lab_ledger_rejects_missing_or_duplicate_records(self):
        output = self.native_output()
        self.assertFalse(v.native_read_tests_ok("\n".join(output.splitlines()[:66]), ""))
        self.assertFalse(v.native_read_tests_ok(output.replace("PASS: 02/10 lab 2", "PASS: 01/10 lab 1"), ""))
        self.assertFalse(v.native_read_tests_ok(output.replace("DESK-04C1 lab: 10 tests passed.", ""), ""))

    def test_windows_pipe_ledger_rejects_missing_or_duplicate_records(self):
        output = self.native_output()
        self.assertFalse(v.native_read_tests_ok("\n".join(output.splitlines()[:77]), ""))
        self.assertFalse(v.native_read_tests_ok(output.replace("PASS: 02/10 pipe 2", "PASS: 02/10 pipe 1"), ""))
        self.assertFalse(v.native_read_tests_ok(output.replace("DESK-04C2A pipe: 10 tests passed.", ""), ""))

    def test_peer_ledger_requires_all_eight_distinct_checks(self):
        output = self.native_output()
        self.assertFalse(v.native_read_tests_ok("\n".join(output.splitlines()[:88]), ""))
        self.assertFalse(v.native_read_tests_ok(output.replace("PASS: 02/8 peer 2", "PASS: 02/8 peer 1"), ""))
        self.assertFalse(v.native_read_tests_ok(output.replace("DESK-04C2B peers: 8 tests passed.", ""), ""))

    def test_isolation_ledger_rejects_missing_or_substituted_check(self):
        output = self.native_output()
        self.assertFalse(v.native_read_tests_ok("\n".join(output.splitlines()[:97]), ""))
        self.assertFalse(v.native_read_tests_ok(output.replace("actual distinct same-logon claimant rejected before application decoding", "other check"), ""))
        self.assertFalse(v.native_read_tests_ok(output.replace("DESK-04C3 isolation: 3 tests passed.", ""), ""))

    def test_authorization_ledger_requires_exact_checks(self):
        output = self.native_output()
        self.assertFalse(v.native_read_tests_ok("\n".join(output.splitlines()[:101]), ""))
        self.assertFalse(v.native_read_tests_ok(output.replace("administrator alone is not authorization", "other"), ""))
        self.assertFalse(v.native_read_tests_ok(output.replace("PASS: 12/12", "PASS: 11/12"), ""))

    def test_audit_ledger_requires_exact_checks(self):
        output = self.native_output()
        self.assertFalse(v.native_read_tests_ok("\n".join(output.splitlines()[:114]), ""))
        self.assertFalse(v.native_read_tests_ok(output.replace("audit capacity fails closed without eviction", "other"), ""))
        self.assertFalse(v.native_read_tests_ok(output.replace("DESK-04E audit: 10 tests passed.", ""), ""))

    def test_hardware_ledger_requires_exact_checks(self):
        output = self.native_output()
        self.assertTrue(v.native_read_tests_ok(output, ""))
        lines = output.splitlines()
        invalid = {
            "old ledger": "\n".join(lines[:125]),
            "missing check": output.replace("PASS: 05/10 isolated permission failure\n", ""),
            "duplicate": output.replace("PASS: 05/10 isolated permission failure", "PASS: 04/10 six fixed local projections"),
            "wrong label": output.replace("missing sources unknown", "other check"),
            "missing summary": output.replace("DESK-05B1 hardware: 10 tests passed.", ""),
            "extra line": output + "unexpected\n",
        }
        for reason, bad in invalid.items():
            with self.subTest(reason=reason):
                self.assertFalse(v.native_read_tests_ok(bad, ""))
        self.assertFalse(v.native_read_tests_ok(output, "unexpected"))

    def test_software_ledger_requires_exact_checks(self):
        output = self.native_output()
        self.assertTrue(v.native_read_tests_ok(output, ""))
        for invalid in ("\n".join(output.splitlines()[:136]),
                        output.replace("PASS: 05/10 isolated source denial\n", ""),
                        output.replace("PASS: 05/10 isolated source denial", "PASS: 04/10 hidden and malformed metadata"),
                        output.replace("typed metadata and date", "unexpected check"),
                        output.replace("DESK-05B2 software: 10 tests passed.", ""), output+"extra\n"):
            self.assertFalse(v.native_read_tests_ok(invalid, ""))
        self.assertFalse(v.native_read_tests_ok(output, "unexpected"))

    def test_event_ledger_requires_exact_checks(self):
        output = self.native_output()
        self.assertTrue(v.native_read_tests_ok(output, ""))
        for invalid in ("\n".join(output.splitlines()[:147]),
                        output.replace("PASS: 05/10 isolated event source denial\n", ""),
                        output.replace("PASS: 05/10 isolated event source denial", "PASS: 04/10 invalid metadata and window rejected"),
                        output.replace("fixed channels and UTC query window", "unexpected check"),
                        output.replace("DESK-05C1 events: 10 tests passed.", ""), output+"extra\n"):
            self.assertFalse(v.native_read_tests_ok(invalid, ""))
        self.assertFalse(v.native_read_tests_ok(output, "unexpected"))

    def test_startup_ledger_requires_exact_checks(self):
        output = self.native_output()
        self.assertTrue(v.native_read_tests_ok(output, ""))
        for invalid in ("\n".join(output.splitlines()[:158]),
                        output.replace("PASS: 05/10 isolated source denial\n", ""),
                        output.replace("PASS: 05/10 isolated source denial", "PASS: 04/10 conservative approval metadata"),
                        output.replace("fixed local registry sources", "unexpected check"),
                        output.replace("DESK-05C2 startup: 10 tests passed.", ""), output+"extra\n"):
            self.assertFalse(v.native_read_tests_ok(invalid, ""))
        self.assertFalse(v.native_read_tests_ok(output, "unexpected"))

    def test_network_details_ledger_requires_exact_checks(self):
        output = self.native_output()
        self.assertTrue(v.native_read_tests_ok(output, ""))
        for invalid in ("\n".join(output.splitlines()[:169]),
                        output.replace("PASS: 07/10 ambiguous or incomplete gateway denied\n", ""),
                        output.replace("PASS: 07/10 ambiguous or incomplete gateway denied", "PASS: 06/10 single configured IPv4 gateway only"),
                        output.replace("explicit bounded DNS hostname", "unexpected check"),
                        output.replace("DESK-05C3 network details: 10 tests passed.", ""), output+"extra\n"):
            self.assertFalse(v.native_read_tests_ok(invalid, ""))
        self.assertFalse(v.native_read_tests_ok(output, "unexpected"))

    def test_report_ledger_requires_exact_checks(self):
        output = self.native_output()
        self.assertTrue(v.native_read_tests_ok(output, ""))
        for invalid in ("\n".join(output.splitlines()[:180]),
                        output.replace("PASS: 07/10 private raw metadata never exported\n", ""),
                        output.replace("PASS: 07/10 private raw metadata never exported", "PASS: 06/10 duplicate rule evidence rejected"),
                        output.replace("JSON roundtrip and inert encoded HTML", "unexpected check"),
                        output.replace("DESK-05D reports: 10 tests passed.", ""), output+"extra\n"):
            self.assertFalse(v.native_read_tests_ok(invalid, ""))
        self.assertFalse(v.native_read_tests_ok(output, "unexpected"))

    def test_operations_ledger_requires_exact_checks(self):
        output = self.native_output()
        self.assertTrue(v.native_read_tests_ok(output, ""))
        for invalid in ("\n".join(output.splitlines()[:191]),
                        output.replace("PASS: 08/10 replay denied after simulated first use\n", ""),
                        output.replace("PASS: 08/10 replay denied after simulated first use", "PASS: 07/10 fictional revocation denies consumption"),
                        output.replace("fictional policy denial", "unexpected check"),
                        output.replace("DESK-05E operations simulation: 10 tests passed.", ""), output+"extra\n"):
            self.assertFalse(v.native_read_tests_ok(invalid, ""))
        self.assertFalse(v.native_read_tests_ok(output, "unexpected"))

    def test_defender_ledger_requires_exact_checks(self):
        output = self.native_output()
        self.assertTrue(v.native_read_tests_ok(output, ""))
        for invalid in ("\n".join(output.splitlines()[:202]),
                        output.replace("PASS: 02/10 typed flags preserve false", "PASS: 01/10 fixed local provider and sample"),
                        output.replace("FND-07A Defender: 10 tests passed.", "")):
            self.assertFalse(v.native_read_tests_ok(invalid, ""))

    def test_monitoring_ledger_requires_current_checks(self):
        output = self.native_output()
        previous = "\n".join(output.splitlines()[:213])
        self.assertFalse(v.native_read_tests_ok(previous, ""))
        self.assertTrue(v.native_read_tests_ok(previous, "", allow_previous=True))
        for invalid in (output.replace("bounded configuration", "unexpected"),
                        output.replace("SVC-01B monitoring lab: 10 tests passed.", ""), output+"extra\n"):
            self.assertFalse(v.native_read_tests_ok(invalid, ""))

    def test_machine_metric_ledger_requires_current_checks(self):
        output = self.native_output()
        previous = "\n".join(output.splitlines()[:224])
        self.assertFalse(v.native_read_tests_ok(previous, ""))
        self.assertTrue(v.native_read_tests_ok(previous, "", allow_previous=True))
        for invalid in (output.replace("fixed machine rule ids", "unexpected"),
                        output.replace("SVC-02A machine metric rules: 8 tests passed.", ""), output+"extra\n"):
            self.assertFalse(v.native_read_tests_ok(invalid, ""))

    def test_monitoring_contract_ledgers_require_all_current_groups(self):
        output = self.native_output()
        previous = "\n".join(output.splitlines()[:233])
        self.assertFalse(v.native_read_tests_ok(previous, ""))
        self.assertTrue(v.native_read_tests_ok(previous, "", allow_previous=True))
        for label in ("fixed sources required", "clock rollback denied", "complete cycle resets delay"):
            self.assertFalse(v.native_read_tests_ok(output.replace(label, "unexpected"), ""))
        for end in (242, 253):
            truncated = "\n".join(output.splitlines()[:end])
            self.assertFalse(v.native_read_tests_ok(truncated, "", allow_previous=True))

    def test_monitoring_integration_requires_all_groups(self):
        output = self.native_output()
        previous = "\n".join(output.splitlines()[:260])
        self.assertTrue(v.native_read_tests_ok(previous, "", allow_previous=True))
        self.assertFalse(v.native_read_tests_ok(previous, ""))
        for label in ("one terminal record before each wait", "archive rejects duplicate sequence", "settings require bounded canonical data"):
            self.assertFalse(v.native_read_tests_ok(output.replace(label, "unexpected"), ""))

    def test_monitoring_recovery_requires_all_groups(self):
        output = self.native_output()
        previous = "\n".join(output.splitlines()[:285])
        self.assertTrue(v.native_read_tests_ok(previous, "", allow_previous=True))
        self.assertFalse(v.native_read_tests_ok(previous, ""))
        for label in ("expired checkpoint retains sequence watermark", "recovered session resumes next sequence", "invalid policy fails closed without clamping"):
            self.assertFalse(v.native_read_tests_ok(output.replace(label, "unexpected"), ""))
        for end in (296, 303):
            self.assertFalse(v.native_read_tests_ok("\n".join(output.splitlines()[:end]), "", allow_previous=True))

    def test_provider_publication_requires_both_groups(self):
        output = self.native_output()
        previous = "\n".join(output.splitlines()[:317])
        self.assertTrue(v.native_read_tests_ok(previous, "", allow_previous=True))
        self.assertFalse(v.native_read_tests_ok(previous, ""))
        self.assertFalse(v.native_read_tests_ok("\n".join(output.splitlines()[:324]), "", allow_previous=True))
        for label in ("bound provider denies direct and second session", "concurrent publishers one winner"):
            self.assertFalse(v.native_read_tests_ok(output.replace(label, "unexpected"), ""))

    def test_signature_ledger_requires_complete_new_group(self):
        output = self.native_output()
        previous = "\n".join(output.splitlines()[:333])
        self.assertFalse(v.native_read_tests_ok(previous, ""))
        self.assertTrue(v.native_read_tests_ok(previous, "", allow_previous=True))
        self.assertFalse(v.native_read_tests_ok("\n".join(output.splitlines()[:340]), "", allow_previous=True))
        self.assertFalse(v.native_read_tests_ok(output.replace("untrusted signer rejected", "unexpected"), ""))

    def test_no_bypass_default(self):
        self.execute()
        self.assertFalse(any("Bypass" in c for c in self.calls))



    def test_process_lifecycle_ledger_requires_new_group(self):
        output = self.native_output()
        previous = "\n".join(output.splitlines()[:400])
        self.assertFalse(v.native_read_tests_ok(previous, ""))
        self.assertTrue(v.native_read_tests_ok(previous, "", allow_previous=True))
        self.assertFalse(v.native_read_tests_ok(output.replace("parent disconnect stops child without success", "other"), ""))
        self.assertFalse(v.native_read_tests_ok(output + "extra\n", ""))

    def test_service_identity_ledger_requires_new_group(self):
        output = self.native_output()
        previous = "\n".join(output.splitlines()[:407])
        self.assertFalse(v.native_read_tests_ok(previous, ""))
        self.assertTrue(v.native_read_tests_ok(previous, "", allow_previous=True))
        self.assertFalse(v.native_read_tests_ok(output.replace("exact enabled service sid required", "other"), ""))
        self.assertFalse(v.native_read_tests_ok(output + "extra\n", ""))

    def test_service_composition_requires_exact_ledger(self):
        output = self.native_output()
        previous = "\n".join(output.splitlines()[:416])
        self.assertFalse(v.native_read_tests_ok(previous, ""))
        self.assertTrue(v.native_read_tests_ok(previous, "", allow_previous=True))
        self.assertFalse(v.native_read_tests_ok(output.replace("second publication preserves previous generation", "other"), ""))
        self.assertFalse(v.native_read_tests_ok("\n".join(output.splitlines()[:-1]), ""))
        r = self.execute()
        r["etapas"].append(dict(id="desktop_read_tests", status="aprovado", codigo_saida=0,
                                 stdout=previous, stderr=""))
        self.assertEqual(v.report_counts(r)["testes_em_etapas_aprovadas"]["C#"], 373)

    def test_dedicated_service_ledger_requires_exact_group(self):
        output = self.native_output()
        previous = "\n".join(output.splitlines()[:429])
        self.assertTrue(v.native_read_tests_ok(previous, "", allow_previous=True))
        self.assertFalse(v.native_read_tests_ok(previous, ""))
        self.assertFalse(v.native_read_tests_ok(output.replace("unknown mode refused", "other"), ""))
        self.assertFalse(v.native_read_tests_ok("\n".join(output.splitlines()[:-1]), ""))
        r = self.execute()
        r["etapas"].append(dict(id="desktop_read_tests", status="aprovado", codigo_saida=0,
                                 stdout=previous, stderr=""))
        self.assertEqual(v.report_counts(r)["testes_em_etapas_aprovadas"]["C#"], 385)

    def test_physical_checkpoint_ledger_requires_exact_group(self):
        output = self.native_output()
        previous = "\n".join(output.splitlines()[:437])
        self.assertTrue(v.native_read_tests_ok(previous, "", allow_previous=True))
        self.assertFalse(v.native_read_tests_ok(previous, ""))
        self.assertTrue(v.native_read_tests_ok(output, ""))
        self.assertFalse(v.native_read_tests_ok(output.replace("third generation replaces only older slot", "other"), ""))
        self.assertFalse(v.native_read_tests_ok("\n".join(output.splitlines()[:-1]), ""))
        r = self.execute()
        r["etapas"].append(dict(id="desktop_read_tests", status="aprovado", codigo_saida=0,
                                 stdout=previous, stderr=""))
        self.assertEqual(v.report_counts(r)["testes_em_etapas_aprovadas"]["C#"], 392)

    def test_bitlocker_backoff_requires_exact_new_group(self):
        output = self.native_output()
        previous = "\n".join(output.splitlines()[:446])
        self.assertTrue(v.native_read_tests_ok(previous, "", allow_previous=True))
        self.assertFalse(v.native_read_tests_ok(previous, ""))
        self.assertFalse(v.native_read_tests_ok(output.replace("success never cached", "other"), ""))
        self.assertFalse(v.native_read_tests_ok("\n".join(output.splitlines()[:-1]), "", allow_previous=True))
        r = self.execute()
        r["etapas"].append(dict(id="desktop_read_tests", status="aprovado", codigo_saida=0, stdout=previous, stderr=""))
        self.assertEqual(v.report_counts(r)["testes_em_etapas_aprovadas"]["C#"], 400)

    def test_storage_recovery_ledger_requires_new_group(self):
        output = self.native_output()
        previous = "\n".join(output.splitlines()[:351])
        self.assertFalse(v.native_read_tests_ok(previous, ""))
        self.assertTrue(v.native_read_tests_ok(previous, "", allow_previous=True))
        self.assertFalse(v.native_read_tests_ok(output.replace("sequence monotonic even after retention expiry", "other"), ""))
        self.assertFalse(v.native_read_tests_ok("\n".join(output.splitlines()[:-1]), ""))

    def test_storage_recovery_report_counts_previous_and_current(self):
        r = self.execute()
        r["etapas"].append(dict(id="desktop_read_tests", status="aprovado", codigo_saida=0,
                                 stdout=self.native_output(), stderr=""))
        self.assertEqual(v.report_counts(r)["testes_em_etapas_aprovadas"]["C#"], 1103)
        r["etapas"][-1]["stdout"] = "\n".join(self.native_output().splitlines()[:351])
        self.assertEqual(v.report_counts(r)["testes_em_etapas_aprovadas"]["C#"], 315)

    def test_timing_ledger_requires_new_group(self):
        output = self.native_output()
        previous = "\n".join(output.splitlines()[:366])
        self.assertFalse(v.native_read_tests_ok(previous, ""))
        self.assertTrue(v.native_read_tests_ok(previous, "", allow_previous=True))
        self.assertFalse(v.native_read_tests_ok(output.replace("skipped distinct from zero", "other"), ""))
        self.assertFalse(v.native_read_tests_ok("\n".join(output.splitlines()[:-1]), ""))

    def test_security_timing_ledger_requires_new_group(self):
        output = self.native_output()
        previous = "\n".join(output.splitlines()[:375])
        self.assertFalse(v.native_read_tests_ok(previous, ""))
        self.assertTrue(v.native_read_tests_ok(previous, "", allow_previous=True))
        self.assertFalse(v.native_read_tests_ok(output.replace("nested timings not double counted", "other"), ""))
        self.assertFalse(v.native_read_tests_ok("\n".join(output.splitlines()[:-1]), ""))

    def test_auto_history_ledger_requires_new_group(self):
        output = self.native_output()
        previous = "\n".join(output.splitlines()[:382])
        self.assertFalse(v.native_read_tests_ok(previous, ""))
        self.assertTrue(v.native_read_tests_ok(previous, "", allow_previous=True))
        self.assertFalse(v.native_read_tests_ok(output.replace("duplicate cycle rejected", "other"), ""))
        self.assertFalse(v.native_read_tests_ok("\n".join(output.splitlines()[:-1]), ""))

    def test_host_lifecycle_requires_complete_new_ledger(self):
        output = self.native_output()
        previous = "\n".join(output.splitlines()[:391])
        self.assertFalse(v.native_read_tests_ok(previous, ""))
        self.assertTrue(v.native_read_tests_ok(previous, "", allow_previous=True))
        self.assertFalse(v.native_read_tests_ok(output.replace("host cannot restart", "other"), ""))
        self.assertFalse(v.native_read_tests_ok("\n".join(output.splitlines()[:-1]), ""))

    def test_desk21c_repair_collector_fixture_boundary(self):
        root = Path(__file__).resolve().parents[1]
        desktop = root / "desktop" / "SentinelCore.Desktop"
        collector = (desktop / "RepairStateCollector.cs").read_text(encoding="utf-8-sig")
        window = (desktop / "RepairWindow.cs").read_text(encoding="utf-8-sig")
        for token in ("fixture:coleta-reparos-somente-leitura",
                      "RepairProductionSource", "CollectProduction",
                      "desconhecido", "nao-observado", "ProcessStartedAt",
                      "InstanceId", "ExpectedExplorerPath",
                      "dependencias-nao-observadas"):
            self.assertIn(token, collector)
        self.assertIn("RepairStateCollector.CollectProduction(now).Plan", window)
        for forbidden in ("ServiceController", "ManagementObject", "Process.",
                          "Registry", "StartService", "StopService",
                          "RestartService", "runas", "Verb", "HttpClient"):
            self.assertNotIn(forbidden, collector)
        evidence = (root / "docs" / "evidencias" / "DESK-21C.md").read_text(encoding="utf-8-sig")
        for token in ("somente leitura", "fixture-first", "Unavailable",
                      "Desconhecido nunca", "Sem elevação",
                      "não validada no Windows"):
            self.assertIn(token, evidence)

if __name__ == "__main__":
    unittest.main()
