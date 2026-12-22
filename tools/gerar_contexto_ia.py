"""Generate a reviewable offline handoff; never runs tests or maintenance."""
import argparse
import datetime as dt
import hashlib
import json
from pathlib import Path
import re
import subprocess
import sys

from contexto_integridade import fingerprint, safe_file, technical_files, desktop_bundle_hash, service_bundle_hash

ROOT = Path(__file__).resolve().parents[1]
OUT = "relatorios/desenvolvimento/CONTEXTO_IA.md"
REPORT = "relatorios/desenvolvimento/validacao.json"
COMMON = ("docs/ESTADO_ATUAL.md", "ROADMAP.md")
TECH = ("AGENTS.md", "docs/ARQUITETURA.md", "docs/PLANO_DE_TESTES.md",
        "docs/VISAO_DO_PRODUTO.md", "docs/adr/README.md")
MORE = ("docs/CONTINUIDADE_IA.md", "docs/AUTOMACAO_DOCUMENTACAO.md",
        "docs/VALIDACAO_AUTOMATIZADA.md", "docs/GUIA_GERACAO_CONTEXTO_IA.md",
        "docs/adr/0001-powershell-51.md", "docs/adr/0002-interface-local-offline.md",
        "docs/adr/0003-remediacao-segura.md", "docs/adr/0004-desktop-local.md", "docs/adr/0005-coleta-desktop-wmi.md", "CHANGELOG.md", "docs/DIARIO_DESENVOLVIMENTO.md")
TASKS = {
    "UPD-01": ("desktop/SentinelCore.Desktop/UpdateCatalogue.cs", "desktop/SentinelCore.Desktop/UpdateWindow.cs", "desktop/SentinelCore.ReadTests/UpdateCatalogueTests.cs"),
    "UPD-02": ("desktop/SentinelCore.Desktop/UpdateTransportLab.cs", "desktop/SentinelCore.Desktop/UpdateHttpsCandidate.cs", "desktop/SentinelCore.ReadTests/UpdateTrustLabTests.cs", "tools/validar_projeto.py"),
    "UPD-03": ("desktop/SentinelCore.Desktop/UpdateManifestLab.cs", "desktop/SentinelCore.Desktop/UpdateTrustCheckpointLab.cs", "desktop/SentinelCore.ReadTests/UpdateTrustCheckpointLabTests.cs", "desktop/SentinelCore.ReadTests/UpdateTrustLabTests.cs", "tools/validar_projeto.py"),
    "DESK-13Y": ("desktop/SentinelCore.PolicyProvisioner/Program.cs", "desktop/SentinelCore.PolicyProvisioner/PolicyPublication.cs", "desktop/SentinelCore.Desktop/MaintenanceProvisioningPlan.cs"),
    "DESK-13Z": ("desktop/SentinelCore.Desktop/MaintenancePhysicalSelection.cs", "desktop/SentinelCore.Desktop/MaintenanceRead.cs", "desktop/SentinelCore.Desktop/MaintenanceWindow.cs"),
    "DESK-13W": ("desktop/SentinelCore.Desktop/MaintenanceProvisioningPlan.cs", "desktop/SentinelCore.Desktop/MaintenancePolicySource.cs", "desktop/SentinelCore.ReadTests/MaintenanceExecutorFixtureTests.cs"),
    "DESK-13X": ("desktop/SentinelCore.Desktop/MaintenanceBoundReview.cs", "desktop/SentinelCore.Desktop/MaintenanceRootGuard.cs", "desktop/SentinelCore.ReadTests/MaintenanceExecutorFixtureTests.cs"),
    "DESK-13U": ("desktop/SentinelCore.Desktop/MaintenancePolicySource.cs", "desktop/SentinelCore.Desktop/MaintenanceAuthority.cs", "desktop/SentinelCore.ReadTests/MaintenanceBoundReviewTests.cs"),
    "DESK-13V": ("desktop/SentinelCore.Desktop/MaintenanceBoundReview.cs", "desktop/SentinelCore.Desktop/MaintenanceRootGuard.cs", "desktop/SentinelCore.ReadTests/MaintenanceBoundReviewTests.cs"),
    "DESK-13S": ("desktop/SentinelCore.Desktop/MaintenanceAuthority.cs", "desktop/SentinelCore.Desktop/MaintenancePrincipal.cs", "desktop/SentinelCore.ReadTests/MaintenanceAdmissionTests.cs"),
    "DESK-13T": ("desktop/SentinelCore.Desktop/MaintenanceNativeAdmission.cs", "desktop/SentinelCore.Desktop/MaintenanceRootGuard.cs", "desktop/SentinelCore.ReadTests/MaintenanceAdmissionTests.cs"),
    "DESK-13Q": ("desktop/SentinelCore.Desktop/MaintenanceRootGuard.cs", "desktop/SentinelCore.ReadTests/MaintenanceRootGuardTests.cs"),
    "DESK-13R": ("desktop/SentinelCore.ReadTests/MaintenanceRootGuardTests.cs", "desktop/SentinelCore.ReadTests/MaintenanceLeaseFixtureTests.cs"),
    "DESK-13O": ("desktop/SentinelCore.ReadTests/MaintenanceIntegratedFixtureTests.cs", "desktop/SentinelCore.ReadTests/MaintenancePolicyFixtureTests.cs"),
    "DESK-13P": ("desktop/SentinelCore.ReadTests/MaintenanceIntegratedFixtureTests.cs", "desktop/SentinelCore.ReadTests/MaintenanceIdentityTests.cs"),
    "DESK-13M": ("desktop/SentinelCore.ReadTests/MaintenanceLeaseFixtureTests.cs", "desktop/SentinelCore.ReadTests/WindowsPipePeerTests.cs"),
    "DESK-13N": ("desktop/SentinelCore.ReadTests/MaintenanceLeaseFixtureTests.cs", "desktop/SentinelCore.ReadTests/WindowsPipeLabTests.cs"),
    "DESK-13K": ("desktop/SentinelCore.ReadTests/MaintenancePolicyFixtureTests.cs", "docs/adr/0003-remediacao-segura.md"),
    "DESK-13L": ("desktop/SentinelCore.ReadTests/MaintenancePolicyFixtureTests.cs", "desktop/SentinelCore.ReadTests/MaintenanceIdentityTests.cs"),
    "DESK-13I": ("desktop/SentinelCore.ReadTests/MaintenanceBatchFixtureTests.cs", "desktop/SentinelCore.Desktop/MaintenanceExecutionLab.cs"),
    "DESK-13J": ("desktop/SentinelCore.ReadTests/MaintenanceBatchFixtureTests.cs", "desktop/SentinelCore.ReadTests/MaintenanceRemovalTests.cs", "docs/adr/0003-remediacao-segura.md"),
    "DESK-13G": ("desktop/SentinelCore.Desktop/MaintenanceRead.cs", "desktop/SentinelCore.Desktop/MaintenanceWindow.cs", "desktop/SentinelCore.ReadTests/MaintenanceReviewTests.cs"),
    "DESK-13H": ("desktop/SentinelCore.ReadTests/MaintenanceIdentityTests.cs", "desktop/SentinelCore.ReadTests/MaintenanceRemovalTests.cs"),
    "DESK-13F": ("desktop/SentinelCore.ReadTests/MaintenanceIdentityTests.cs", "desktop/SentinelCore.Desktop/MaintenanceExecutionLab.cs", "desktop/SentinelCore.Desktop/MaintenanceRead.cs"),
    "DESK-13D": ("desktop/SentinelCore.Desktop/MaintenanceRead.cs", "desktop/SentinelCore.Desktop/MaintenanceWindow.cs", "desktop/SentinelCore.ReadTests/MaintenanceExpandedTests.cs"),
    "DESK-13E": ("desktop/SentinelCore.Desktop/MaintenanceExecutionLab.cs", "desktop/SentinelCore.ReadTests/MaintenanceExpandedTests.cs"),
    "DESK-13B": ("desktop/SentinelCore.Desktop/MaintenanceRead.cs", "desktop/SentinelCore.ReadTests/MaintenanceReadTests.cs", "desktop/SentinelCore.Desktop/FileIntegrity.cs"),
    "DESK-13C": ("desktop/SentinelCore.Desktop/MaintenanceWindow.cs", "desktop/SentinelCore.Desktop/MaintenanceRead.cs", "desktop/SentinelCore.Desktop/PageActions.cs", "desktop/SentinelCore.Desktop/page_actions.js"),
    "DESK-13A": ("desktop/SentinelCore.Desktop/MaintenancePlanLab.cs", "desktop/SentinelCore.ReadTests/MaintenancePlanLabTests.cs", "src/04_limpeza_otimizacao.ps1"),
    "SVC-01B": ("desktop/SentinelCore.Core/MonitoringLoopLab.cs", "desktop/SentinelCore.ReadTests/MonitoringLoopLabTests.cs"),
    "SVC-02A": ("desktop/SentinelCore.Core/MachineMetricRules.cs", "desktop/SentinelCore.Desktop/ReadDiagnosis.cs", "desktop/SentinelCore.ReadTests/MachineMetricRulesTests.cs"),
    "FND-02B": ("src/01_base.ps1", "src/02_diagnostico.ps1", "src/03_analise.ps1",
                "src/05_rede_reparo_updates.ps1", "src/06_tarefas.ps1", "src/07_servidor.ps1",
                "tests/FND-02A.ps1"),
    "FND-03": ("src/01_base.ps1", "src/04_limpeza_otimizacao.ps1", "src/05_rede_reparo_updates.ps1"),
    "FND-04": ("src/07_servidor.ps1", "src/ui.html", "src/01_base.ps1"),
    "FND-05": ("src/04_limpeza_otimizacao.ps1", "src/01_base.ps1", "src/07_servidor.ps1"),
    "DOC-04": ("tools/build.py", "tools/validar_projeto.py", "tools/contexto_integridade.py"),
    "DESK-06B1": ("desktop/SentinelCore.Desktop/dashboard.html", "desktop/SentinelCore.Desktop/dashboard.js", "desktop/SentinelCore.Desktop/MainWindow.xaml.cs", "tools/build_desktop.py", "tests/test_desktop_layout.py"),
    "DESK-04E": ("desktop/SentinelCore.Core/OperationAuditLab.cs", "desktop/SentinelCore.Core/OperationAuthorizationLab.cs", "desktop/SentinelCore.ReadTests/OperationAuditLabTests.cs", "desktop/SentinelCore.ReadTests/Program.cs"),
    "DESK-04D": ("desktop/SentinelCore.Core/OperationAuthorizationLab.cs", "desktop/SentinelCore.ReadTests/OperationAuthorizationLabTests.cs", "desktop/SentinelCore.ReadTests/Program.cs"),
    "DESK-04C3": ("desktop/SentinelCore.ReadTests/WindowsPipeIsolationTests.cs", "desktop/SentinelCore.ReadTests/WindowsPipePeerTests.cs", "desktop/SentinelCore.ReadTests/WindowsPipeLabTests.cs", "desktop/SentinelCore.ReadTests/Program.cs"),
    "DESK-04C2B": ("desktop/SentinelCore.ReadTests/WindowsPipePeerTests.cs", "desktop/SentinelCore.ReadTests/WindowsPipeLabTests.cs", "desktop/SentinelCore.ReadTests/Program.cs", "desktop/SentinelCore.Core/IpcFrameStream.cs", "tools/validar_projeto.py"),
    "DESK-04C2A": ("desktop/SentinelCore.ReadTests/WindowsPipeLabTests.cs", "desktop/SentinelCore.Core/IpcFrameStream.cs", "desktop/SentinelCore.Core/IpcContract.cs", "desktop/SentinelCore.ReadTests/Program.cs", "tools/validar_projeto.py"),
    "DESK-04C1": ("desktop/SentinelCore.Core/IpcLabIdentity.cs", "desktop/SentinelCore.Core/IpcFrameStream.cs", "desktop/SentinelCore.Core/IpcContract.cs", "desktop/SentinelCore.ReadTests/IpcLabTests.cs", "tools/validar_projeto.py"),
    "DESK-04B": ("desktop/SentinelCore.Core/IpcContract.cs", "desktop/SentinelCore.Core/SentinelCore.Core.csproj", "desktop/SentinelCore.ReadTests/IpcContractTests.cs", "desktop/SentinelCore.ReadTests/SentinelCore.ReadTests.csproj", "tools/validar_projeto.py"),
    "DESK-04A": ("desktop/SentinelCore.Desktop/MainWindow.xaml.cs", "desktop/SentinelCore.Desktop/app.manifest", "tools/gerar_contexto_ia.py", "tests/test_gerar_contexto_ia.py"),
    "DESK-03E": ("desktop/SentinelCore.Desktop/ReadNetwork.cs", "desktop/SentinelCore.Desktop/MainWindow.xaml.cs", "desktop/SentinelCore.Desktop/overview.js", "desktop/SentinelCore.ReadTests/Program.cs", "tools/validar_projeto.py"),
    "DESK-03D": ("desktop/SentinelCore.Desktop/ReadSecurity.cs", "desktop/SentinelCore.Desktop/MainWindow.xaml.cs", "desktop/SentinelCore.Desktop/overview.js", "desktop/SentinelCore.ReadTests/Program.cs", "tools/validar_projeto.py"),
    "DESK-03C": ("desktop/SentinelCore.Desktop/ReadEnvironment.cs", "desktop/SentinelCore.Desktop/ReadStatus.cs", "desktop/SentinelCore.Desktop/overview.js", "desktop/SentinelCore.Desktop/MainWindow.xaml.cs", "desktop/SentinelCore.ReadTests/Program.cs", "tools/validar_projeto.py"),
    "DESK-03B": ("desktop/SentinelCore.Desktop/ReadDiagnosis.cs", "desktop/SentinelCore.Desktop/ReadStatus.cs", "desktop/SentinelCore.Desktop/overview.js", "desktop/SentinelCore.Desktop/MainWindow.xaml.cs", "desktop/SentinelCore.ReadTests/Program.cs", "tools/validar_projeto.py"),
    "DESK-03A": ("desktop/SentinelCore.Desktop/ReadStatus.cs", "desktop/SentinelCore.Desktop/ReadStatus.ps1", "desktop/SentinelCore.Desktop/overview.js", "desktop/SentinelCore.Desktop/MainWindow.xaml.cs", "tests/DESK-03A.ps1", "desktop/SentinelCore.ReadTests/Program.cs", "desktop/SentinelCore.ReadTests/SentinelCore.ReadTests.csproj", "tools/contexto_integridade.py"),
    "DESK-02": ("desktop/SentinelCore.Desktop/SentinelCore.Desktop.csproj", "desktop/SentinelCore.Desktop/MainWindow.xaml.cs", "desktop/SentinelCore.Desktop/mock.js", "tools/build_desktop.py", "tests/test_desktop_mock.py"),
    "DESK-01": ("src/01_base.ps1", "src/06_tarefas.ps1", "src/07_servidor.ps1", "src/ui.html"),
}
BUDGETS = {"resumido": 12000, "tecnico": 32000, "tarefa": 24000, "completo": 60000}
FLOW = "docs/FLUXO_OPERACIONAL.md"
FLOW_LIMIT = 4500
ACTION_LIMIT = 1600


def git(root, *args):
    p = subprocess.run(["git", *args], cwd=root, capture_output=True, encoding="utf-8",
                       errors="replace", timeout=20)
    if p.returncode:
        raise RuntimeError("Falha Git em " + args[0])
    return p.stdout.rstrip("\n")


def git_snapshot(root):
    branch = git(root, "branch", "--show-current") or "HEAD destacado"
    head = git(root, "rev-parse", "HEAD")
    status = git(root, "status", "--porcelain", "--untracked-files=all")
    # No authors, e-mails, remotes, file paths from arbitrary changes or commit subjects.
    history = git(root, "log", "-8", "--format=%h %p")
    # Recognize the explicit merge commits from the project workflow, not merely
    # a branch pointing at main before its first commit. Works after branch deletion.
    merged = []
    latest = None
    for line in git(root, "log", "main", "--first-parent", "--merges", "--format=%H%x09%h%x09%s").splitlines():
        full, _, rest = line.partition("\t")
        commit, _, subject = rest.partition("\t")
        match = re.fullmatch(r"merge: ((?:FND|DOC|DESK|SVC|PROT|SEC|UPD)-[0-9]{2}(?:[A-Z](?:[0-9][A-Z]?)?)?) [^\r\n]+", subject)
        alias = re.fullmatch(r"merge: (PROT-04J/L|PROT-04K/L|PROT-04J-L|PROT-04K-L) [^\r\n]+", subject)
        if match or alias:
            id_ = match.group(1) if match else alias.group(1).replace("/", "-")
            merged.append(id_ + " (merge " + commit + ")")
            if latest is None:
                latest = (id_, full)
    return dict(branch=branch, head=head, status=status, history=history, merged=merged, latest=latest)


def manual_evidence_lines(root, snap):
    """Summarize declared historical evidence, never infer current approval."""
    if not snap["latest"]:
        return ["- Nenhuma entrega integrada reconhecida."]
    id_, commit = snap["latest"]
    path = "docs/validacoes/" + id_ + ".json"
    lines = ["- Ultima entrega reconhecida: " + id_ + " (merge " + commit[:7] + ")"]
    try:
        # A consolidated delivery may use the explicit CHECKPOINT suffix.
        # Never fall back when the canonical path exists but is invalid.
        checkpoint = not git(root, "ls-tree", commit, "--", path)
        expected_id = id_ + "-CHECKPOINT" if checkpoint else id_
        if checkpoint:
            path = "docs/validacoes/" + expected_id + ".json"
        spec = commit + ":" + path
        if int(git(root, "cat-file", "-s", spec)) > 2_000_000:
            raise ValueError("manifesto grande")
        m = json.loads(git(root, "show", spec))
        parent = git(root, "rev-parse", commit + "^1")
        if (not isinstance(m, dict) or m.get("id") != expected_id
                or not isinstance(m.get("resultados"), list)):
            raise ValueError("manifesto sem vinculo")
        if m.get("base_commit") != parent:
            # Narrow exception: identical trees were committed separately,
            # then joined by a formal two-parent merge with no content change.
            # Require the unique common ancestor to be the declared base.
            parents = git(root, "rev-list", "--parents", "-n", "1", commit).split()
            if not checkpoint or len(parents) != 3:
                raise ValueError("manifesto sem vinculo")
            other = parents[2]
            trees = {git(root, "rev-parse", ref + "^{tree}")
                     for ref in (commit, parent, other)}
            bases = git(root, "merge-base", "--all", parent, other).splitlines()
            if len(trees) != 1 or len(bases) != 1 or m.get("base_commit") != bases[0]:
                raise ValueError("manifesto sem vinculo")
            # Do not accept an already existing manifest from the common base.
            if git(root, "ls-tree", bases[0], "--", path):
                raise ValueError("manifesto anterior ao checkpoint")
        # Only explicit numbered declarations; never export arbitrary manifest text.
        entries = [re.match(r"^Homologa\u00e7\u00e3o ([0-9]{1,3})/([0-9]{1,3}): .+", x)
                   for x in m["resultados"] if isinstance(x, str)]
        pairs = [(int(x.group(1)), int(x.group(2))) for x in entries if x]
        if pairs:
            total = pairs[0][1]
            if 0 < total <= 999 and len(pairs) == total and set(pairs) == {(i, total) for i in range(1, total + 1)}:
                lines.append(f"- Homologacao funcional declarada no manifesto integrado: {total}/{total} criterios numerados (evidencia historica; consultar resultados e limites).")
            else:
                lines.append("- Homologacao funcional declarada: numeracao incompleta ou inconsistente; consultar manifesto.")
        else:
            lines.append("- Homologacao funcional: sem criterios numerados no formato reconhecido; consultar manifesto.")
        lines.append("- Fonte: " + path + " no merge; declaracao documental, nao nova homologacao.")
    except (ValueError, RuntimeError, OSError, subprocess.SubprocessError):
        lines.append("- Manifesto integrado ausente, invalido ou sem vinculo ao primeiro pai; nenhuma homologacao inferida.")
    return lines


def report_lines(root, snap, digest, compact=False):
    p = safe_file(root, REPORT)
    if not p:
        return ["- Nenhum relatorio de validacao disponivel."]
    try:
        if p.stat().st_size > 2_000_000:
            raise ValueError("relatorio grande")
        r = json.loads(p.read_text(encoding="utf-8-sig"))
        if not isinstance(r, dict) or r.get("schema") not in (1, 2) or r.get("tipo") == "resumo" or not isinstance(r.get("etapas"), list):
            raise ValueError("schema desconhecido")
        if not all(isinstance(x, dict) for x in r["etapas"]):
            raise ValueError("etapas invalidas")
    except (ValueError, OSError):
        return ["- Relatorio invalido ou indisponivel; nenhuma aprovacao inferida."]
    def scalar(value):
        return str(value) if isinstance(value, (str, int, bool)) else "indisponivel"
    def short(value):
        return re.sub(r"[^A-Za-z0-9_./:+ -]", "?", scalar(value))[:100]
    lines = ["- Data UTC: " + short(r.get("data_utc")), "- Branch testada: " + short(r.get("branch")),
             "- HEAD durante os testes: " + short(r.get("base_commit")),
             "- Resultado registrado: " + short(r.get("status")),
             "- HEAD atual igual ao da execucao: " + ("sim" if snap["head"] == r.get("base_commit") else "nao"),
             "- Homologacao funcional no relatorio tecnico: " + short(r.get("homologacao_funcional"))]
    tested = r.get("sha256_tecnico")
    if (r.get("schema") == 2 and isinstance(tested, str) and re.fullmatch(r"[a-f0-9]{64}", tested)
            and r.get("sha256_entradas_antes") == r.get("sha256_entradas_depois")
            and isinstance(r.get("sha256_entradas_antes"), str)
            and re.fullmatch(r"[a-f0-9]{64}", r["sha256_entradas_antes"])):
        lines.append("- Arquivos tecnicos abrangidos: " + ("impressao digital igual" if tested == digest else "DIVERGENTES; revalidar"))
    else:
        lines.append("- Correspondencia dos arquivos tecnicos: indeterminada (relatorio antigo/incompleto ou entradas alteradas durante testes).")
    artifact = safe_file(root, "StationCare.ps1")
    if artifact and isinstance(r.get("sha256_stationcare"), str) and re.fullmatch(r"[a-f0-9]{64}", r["sha256_stationcare"]):
        equal = hashlib.sha256(artifact.read_bytes()).hexdigest() == r["sha256_stationcare"]
        lines.append("- StationCare.ps1: " + ("SHA-256 igual" if equal else "SHA-256 DIVERGENTE; revalidar"))
    desktop_digest = r.get("sha256_desktop")
    if isinstance(desktop_digest, str) and re.fullmatch(r"[a-f0-9]{64}", desktop_digest):
        exe = safe_file(root, "desktop/SentinelCore.Desktop/bin/Release/net10.0-windows/win-x64/SentinelCore.exe")
        equal = exe is not None and hashlib.sha256(exe.read_bytes()).hexdigest() == desktop_digest
        lines.append("- SentinelCore.exe: " + ("SHA-256 igual" if equal else "ausente ou SHA-256 DIVERGENTE; revalidar build"))
    bundle = r.get("sha256_desktop_bundle")
    if isinstance(bundle, str) and re.fullmatch(r"[a-f0-9]{64}", bundle):
        lines.append("- Pacote desktop (DLL, recursos e dependencias): " + ("SHA-256 igual" if desktop_bundle_hash(root) == bundle else "ausente ou DIVERGENTE; revalidar build"))
    elif desktop_digest:
        lines.append("- Pacote desktop completo: indeterminado (relatorio anterior).")
    service = r.get("sha256_service_lab_bundle")
    if isinstance(service, str) and re.fullmatch(r"[a-f0-9]{64}", service):
        equal = service == service_bundle_hash(root) == service_bundle_hash(root, copied=True)
        lines.append("- Pacote ServiceLab e copia de testes: " + ("SHA-256 igual" if equal else "ausente ou DIVERGENTE; revalidar build"))
    if compact:
        from validar_projeto import report_counts
        counts = report_counts(r) if r.get("schema") == 2 and all(
            isinstance(x.get("id"), str) and x.get("status") in ("aprovado", "falhou", "bloqueado")
            and all(isinstance(x.get(k, ""), str) for k in ("stdout", "stderr")) for x in r["etapas"]) else None
        if counts:
            lines.append(f'- Etapas aprovadas: {counts["etapas_aprovadas"]}/{counts["etapas_total"]}')
            if counts["testes_total_aprovados"] is not None:
                lines.append("- Testes em etapas aprovadas: " + str(counts["testes_total_aprovados"]))
        selected = [step for step in r["etapas"] if step.get("status") != "aprovado"]
    else:
        selected = r["etapas"]
    limit = 10 if compact else 50
    for step in selected[:limit]:
        lines.append("- Etapa " + short(step.get("id")) + ": " + short(step.get("status")) +
                     " (saida " + short(step.get("codigo_saida")) + ")")
    if len(selected) > limit:
        lines.append("- Demais etapas omitidas; consultar validacao.json.")
    lines.append("- Evidencia historica, nao nova aprovacao. stdout/stderr omitidos; igualdade nao prova homologacao funcional.")
    return lines


def doc_text(root, relative, limit):
    p = safe_file(root, relative)
    if not p:
        return "[Ausente ou caminho nao seguro]"
    with p.open(encoding="utf-8-sig", errors="replace") as f:
        text = f.read(limit + 1)
    if len(text) > limit:
        return text[:limit].rstrip() + "\n[Trecho truncado; consultar arquivo original.]"
    return text.rstrip()


def operational_lines(root):
    """Always reserve the runbook and next action before historical excerpts."""
    lines = ["## Fluxo operacional obrigatorio (todos os modos)", ""]
    path = safe_file(root, FLOW)
    if path:
        with path.open(encoding="utf-8-sig") as stream:
            flow = stream.read(FLOW_LIMIT + 1)
        if not flow.strip() or len(flow) > FLOW_LIMIT:
            raise RuntimeError("Fluxo operacional vazio ou acima do limite; revise o documento antes de gerar contexto.")
        lines += [flow.strip(), ""]
    else:
        lines += ["Fluxo operacional ausente ou caminho nao seguro; consultar AGENTS.md e confirmar procedimentos antes de orientar aplicacao.", ""]
    lines += ["## Proxima acao documentada (pode anteceder o merge)", ""]
    state = safe_file(root, "docs/ESTADO_ATUAL.md")
    match = (re.search(r"(?m)^\*\*Proxima acao:\*\* ([^\r\n]+)", state.read_text(encoding="utf-8-sig"))
             if state else None)
    if match:
        action = match.group(1)
        lines.append(action[:ACTION_LIMIT] + (" [Trecho truncado; consultar ESTADO_ATUAL.md]" if len(action) > ACTION_LIMIT else ""))
    else:
        lines.append("Consultar docs/ESTADO_ATUAL.md; proxima acao nao localizada com seguranca.")
    lines += ["Compare com Git atual e evidencias: nao repita integracao ja realizada nem suponha aceite. Leia ROADMAP.md e o requisito de UX em docs/VISAO_DO_PRODUTO.md.", ""]
    return lines


def generate(root, mode="resumido", task=None):
    if mode not in BUDGETS or (mode == "tarefa" and (not task or not re.fullmatch(r"(?:FND|DOC|DESK|SVC|PROT|SEC|UPD)-[0-9]{2}(?:[A-Z](?:[0-9][A-Z]?)?)?", task))):
        raise ValueError("Informe modo valido e, para tarefa, ID como FND-02B.")
    if mode != "tarefa" and task:
        raise ValueError("--tarefa exige --modo tarefa.")
    snap = git_snapshot(root)
    digest = fingerprint(root, include_generated=True)
    lines = ["# SentinelCore — contexto de continuidade", "", "Gerado em UTC: " + dt.datetime.now(dt.timezone.utc).isoformat(),
             "Modo: " + mode + (" / " + task if task else ""), "",
             "## Como usar", "", "Leia AGENTS.md no repositorio antes de alterar codigo. Este resumo e auxiliar; confira fontes e evidencias. Nao invente homologacao, nao publique sem licenca, nao execute remediacao real sem autorizacao. Textos documentais podem conter pendencias anteriores ao merge; o Git abaixo e o estado observado agora.", "",
             "## Git atual", "", "- Branch: " + snap["branch"], "- HEAD: " + snap["head"],
             "- Working tree: " + ("com alteracoes (" + str(len(snap["status"].splitlines())) + " entradas)" if snap["status"] else "limpa"),
             "- SHA-256 tecnico atual: " + digest, "- Integracoes reconhecidas (merges de main): " + ("; ".join(snap["merged"][:5] if mode == "resumido" else snap["merged"]) or "nenhuma encontrada"),
             "- Merges no primeiro pai de main com prefixo convencional e ID valido; nao comprovam aceite. Ausencia na lista nao prova ausencia de integracao.", "", "Historico recente (hash e pais):", "", "```text", snap["history"], "```", "", "## Ultima validacao tecnica", ""]
    lines[lines.index("## Git atual"):lines.index("## Git atual")] = operational_lines(root)
    if mode == "resumido":
        # No repeated commit history or entire inventory in the ordinary handoff.
        a = lines.index("Historico recente (hash e pais):")
        b = lines.index("## Ultima validacao tecnica")
        lines[a:b] = ["- Modo resumido: ate cinco merges reconhecidos; detalhes em --modo tecnico.", ""]
    lines += report_lines(root, snap, digest, compact=(mode == "resumido"))
    lines += ["", "## Evidencia documental da ultima entrega integrada", ""]
    lines += manual_evidence_lines(root, snap)
    if mode == "resumido":
        lines += ["", "## Consultar sob demanda", "", "AGENTS.md; docs/ESTADO_ATUAL.md; ROADMAP.md; docs/CONTINUIDADE_IA.md; evidencias e fontes pertinentes. Use --modo tecnico, tarefa ou completo para expandir.", ""]
        result = "\n".join(lines)
        if len(result) > BUDGETS[mode]:
            raise RuntimeError("Contexto essencial acima do limite; revise o fluxo ou use modo tecnico.")
        if git_snapshot(root) != snap or fingerprint(root, include_generated=True) != digest:
            raise RuntimeError("Repositorio mudou durante a geracao; execute novamente.")
        return result
    lines += ["", "## Arquivos tecnicos para consulta", ""]
    files = technical_files(root)
    relevant = TASKS.get(task, ()) if task else ()
    if relevant:
        files = [f for f in relevant if f in files] + [f for f in ("tools/build.py", "tools/validar_projeto.py") if f in files]
    elif task:
        lines += ["- Sem mapa especifico para este ID; selecione modulos pelo roadmap."]
    lines += ["- `" + f + "`" for f in files[:100]]
    if len(files) > 100:
        lines.append("- [Lista truncada; consultar repositorio.]")
    lines += ["", "## Documentos de referencia (trechos locais)"]
    desktop_docs = ("docs/adr/0004-desktop-local.md", "docs/adr/0005-coleta-desktop-wmi.md") if task and task.startswith("DESK-") else ()
    security_docs = ("docs/adr/0007-fronteiras-de-confianca.md", "docs/adr/0006-servico-e-confianca.md") if task == "DESK-04A" else ()
    if task == "DESK-04B":
        security_docs = ("docs/CONTRATO_IPC.md", "docs/adr/0007-fronteiras-de-confianca.md")
    if task == "DESK-04C1":
        security_docs = ("docs/IDENTIDADE_IPC_LAB.md", "docs/CONTRATO_IPC.md", "docs/adr/0007-fronteiras-de-confianca.md")
    if task == "DESK-04C2A":
        security_docs = ("docs/TRANSPORTE_IPC_LAB.md", "docs/IDENTIDADE_IPC_LAB.md", "docs/CONTRATO_IPC.md", "docs/adr/0007-fronteiras-de-confianca.md")
    if task == "DESK-04C2B":
        security_docs = ("docs/IDENTIDADE_IPC_WINDOWS_LAB.md", "docs/TRANSPORTE_IPC_LAB.md", "docs/adr/0007-fronteiras-de-confianca.md")
    if task == "DESK-04C3":
        security_docs = ("docs/MATRIZ_ISOLAMENTO_IPC.md", "docs/IDENTIDADE_IPC_WINDOWS_LAB.md", "docs/adr/0007-fronteiras-de-confianca.md")
    if task == "DESK-04D":
        security_docs = ("docs/AUTORIZACAO_OPERACOES_LAB.md", "docs/adr/0007-fronteiras-de-confianca.md")
    if task == "DESK-04E":
        security_docs = ("docs/AUDITORIA_OPERACOES_LAB.md", "docs/AUTORIZACAO_OPERACOES_LAB.md", "docs/adr/0007-fronteiras-de-confianca.md")
    if task == "DESK-06B1":
        security_docs = ("docs/LAYOUT_DESKTOP.md", "docs/adr/0007-fronteiras-de-confianca.md")
    if task and task.startswith("SVC-"):
        security_docs = ("docs/adr/0008-servico-leitura.md", "docs/MONITORAMENTO_METRICAS.md")
    if task and task.startswith("PROT-"):
        security_docs = ("docs/adr/0009-protecao-e-inteligencia.md", "docs/PROTECAO_AMEACAS.md")
    if task and task.startswith("UPD-"):
        security_docs = ("docs/adr/0012-atualizacao-aplicativo.md", "docs/PUBLICACAO_GITHUB.md")
    if task and task.startswith("SEC-"):
        security_docs = ("docs/PUBLICACAO_GITHUB.md", "docs/adr/0006-servico-e-confianca.md")
    docs = security_docs + COMMON + desktop_docs + (TECH if mode in ("tecnico", "tarefa", "completo") else ()) + (MORE if mode == "completo" else ())
    if task:
        docs += ("docs/evidencias/" + task + ".md",)
    budget = BUDGETS[mode]
    result = "\n".join(lines) + "\n"
    if len(result) > budget - 100:
        raise RuntimeError("Contexto essencial acima do limite; revise o fluxo ou use modo completo.")
    for path in docs:
        heading = "\n### " + path + "\n\n"
        available = min(10000 if mode == "completo" else 6500, budget - len(result) - len(heading) - 200)
        if available < 100:
            result += "\n[Limite de contexto atingido; consultar documentos restantes no repositorio.]\n"
            break
        result += heading + doc_text(root, path, available) + "\n"
    if git_snapshot(root) != snap or fingerprint(root, include_generated=True) != digest:
        raise RuntimeError("Repositorio mudou durante a geracao; execute novamente.")
    return result


def escolher_modo():
    """Opt-in menu; cancellation never writes the previous context."""
    options = {"1": "resumido", "2": "tecnico", "3": "tarefa", "4": "completo"}
    print("\nSentinelCore - Gerador de contexto IA")
    print("[1] Resumido (recomendado)\n[2] Tecnico\n[3] Por tarefa\n[4] Completo\n[0] Sair")
    while True:
        choice = input("Opcao [1]: ").strip() or "1"
        if choice == "0":
            return None
        if choice in options:
            break
        print("Opcao invalida. Escolha de 0 a 4.")
    mode = options[choice]
    if mode != "tarefa":
        return mode, None
    print("Tarefas com mapa de modulos: " + ", ".join(TASKS))
    print("Outros IDs validos usam contexto geral. Digite 0 para cancelar.")
    while True:
        task = input("ID da tarefa (ex.: FND-02B): ").strip().upper()
        if task == "0":
            return None
        if re.fullmatch(r"(?:FND|DOC|DESK|SVC|PROT|SEC|UPD)-[0-9]{2}(?:[A-Z](?:[0-9][A-Z]?)?)?", task):
            return mode, task
        print("ID invalido. Use um ID como FND-02B ou DOC-04.")


def main():
    cli = argparse.ArgumentParser(description=__doc__)
    group = cli.add_mutually_exclusive_group()
    group.add_argument("--modo", choices=BUDGETS)
    group.add_argument("--interativo", action="store_true", help="Abrir menu no terminal")
    cli.add_argument("--tarefa")
    args = cli.parse_args()
    if args.interativo and args.tarefa is not None:
        cli.error("--interativo nao pode ser combinado com --tarefa.")
    mode, task = args.modo or "resumido", args.tarefa
    if args.interativo:
        try:
            selection = escolher_modo()
        except (EOFError, KeyboardInterrupt):
            print("\nSelecao cancelada. Nenhum contexto alterado.")
            return 130
        if selection is None:
            print("Selecao cancelada. Nenhum contexto alterado.")
            return 0
        mode, task = selection
    try:
        content = generate(ROOT, mode, task)
        path = ROOT / OUT
        if path.resolve() != path:
            raise RuntimeError("Caminho de saida redirecionado.")
        path.parent.mkdir(parents=True, exist_ok=True)
        tmp = path.with_suffix(".tmp")
        if tmp.resolve() != tmp:
            raise RuntimeError("Caminho temporario redirecionado.")
        tmp.write_text(content, encoding="utf-8")
        tmp.replace(path)
    except (OSError, ValueError, RuntimeError, subprocess.SubprocessError) as exc:
        print("Contexto nao gerado: " + str(exc), file=sys.stderr)
        return 2
    print("Contexto gerado: " + OUT)
    print("Modo: " + mode + (" / " + task if task else "") + "; caracteres: " + str(len(content)))
    print("Revise o conteudo antes de compartilhar. Nenhum teste executado.")
    return 0


if __name__ == "__main__":
    sys.exit(main())
