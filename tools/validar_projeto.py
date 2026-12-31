"""Run local technical checks only; no runtime maintenance or Git writes."""
import argparse
import datetime as dt
import hashlib
import json
from pathlib import Path
import re
import shutil
import subprocess
import sys
from contexto_integridade import fingerprint, desktop_bundle_hash, service_bundle_hash, SERVICE_PROJECT

ROOT = Path(__file__).resolve().parent.parent
TIMEOUT = 120
PYTHON_TEST_TIMEOUT = 900
DESKTOP_REPRO_TIMEOUT = 300
SERVICE_BUILD_TIMEOUT = 420
DESKTOP_EXE = "desktop/SentinelCore.Desktop/bin/Release/net10.0-windows/win-x64/SentinelCore.exe"


def run(root, command, *, timeout=TIMEOUT):
    try:
        p = subprocess.Popen(command, cwd=root, stdout=subprocess.PIPE,
                             stderr=subprocess.PIPE, text=True,
                             encoding="utf-8", errors="replace")
    except OSError as exc:
        return None, "", str(exc)
    try:
        out, err = p.communicate(timeout=timeout)
        return p.returncode, out, err
    except subprocess.TimeoutExpired:
        # Kill the whole tree: a grandchild (node/git/dotnet child) holding
        # the stdout pipe would otherwise block communicate() indefinitely
        # after the direct child dies, hanging the validator past timeout.
        if sys.platform == "win32":
            subprocess.run(["taskkill", "/pid", str(p.pid), "/t", "/f"],
                           capture_output=True, timeout=30)
        else:
            p.kill()
        try:
            p.communicate(timeout=30)
        except subprocess.TimeoutExpired:
            p.kill()
        return None, "", f"Timeout ({timeout} s)"


def record(root, name, command, verify=lambda out, err: True, *, timeout=TIMEOUT):
    code, out, err = run(root, command, timeout=timeout)
    status = "aprovado" if code == 0 and verify(out, err) else "falhou"
    return dict(id=name, status=status, codigo_saida=code, stdout=out, stderr=err)


def windows_elevated():
    """True only on Windows with an elevated (administrator) token."""
    if sys.platform != "win32":
        return False
    try:
        import ctypes
        return bool(ctypes.windll.shell32.IsUserAnAdmin())
    except Exception:
        return False


ELEVATED_SKIP_SUITES = (
    # (summary_passed, summary_skipped, count, optional_skip)
    # The three pipe suites require a non-elevated interactive token and
    # must skip when elevated. The lease fixture may either skip declared
    # or run and pass its exact 10 checks; both are exact, neither is a
    # partial skip. Anything else fails.
    ("DESK-04C2A pipe: 10 tests passed.", "DESK-04C2A pipe: 10 tests skipped (elevated token).", 10, False),
    ("DESK-04C2B peers: 8 tests passed.", "DESK-04C2B peers: 8 tests skipped (elevated token).", 8, False),
    ("DESK-04C3 isolation: 3 tests passed.", "DESK-04C3 isolation: 3 tests skipped (elevated token).", 3, False),
    ("DESK-13M/N maintenance identity lease fixture: 10 tests passed.",
     "DESK-13M/N maintenance identity lease fixture: 10 tests skipped (elevated token).", 10, True),
    # Integrated/root-guard/admission fixtures require the same
    # non-elevated interactive maintenance token; mandatory skips when
    # elevated (Validate #5 aborted mid-suite without them).
    ("DESK-13O/P integrated maintenance fixture: 10 tests passed.",
     "DESK-13O/P integrated maintenance fixture: 10 tests skipped (elevated token).", 10, False),
    ("DESK-13Q/R maintenance root and scope fixture: 12 tests passed.",
     "DESK-13Q/R maintenance root and scope fixture: 12 tests skipped (elevated token).", 12, False),
    ("DESK-13S/T maintenance authority and admission: 12 tests passed.",
     "DESK-13S/T maintenance authority and admission: 12 tests skipped (elevated token).", 12, False),
    ("DESK-13U/V protected source and bound review: 12 tests passed.",
     "DESK-13U/V protected source and bound review: 12 tests skipped (elevated token).", 12, False),
    ("DESK-13W/X provisioning plan and executor fixture: 12 tests passed.",
     "DESK-13W/X provisioning plan and executor fixture: 12 tests skipped (elevated token).", 12, False),
    ("DESK-13Y/Z publication and visual selection: 10 tests passed.",
     "DESK-13Y/Z publication and visual selection: 10 tests skipped (elevated token).", 10, False),
    ("DESK-14A cleanup session composition: 13 tests passed.",
     "DESK-14A cleanup session composition: 13 tests skipped (elevated token).", 13, False),
    ("DESK-14B cleanup confirmation flow: 12 tests passed.",
     "DESK-14B cleanup confirmation flow: 12 tests skipped (elevated token).", 12, False),
    ("DESK-14B confirmation binding: 8 tests passed.",
     "DESK-14B confirmation binding: 8 tests skipped (elevated token).", 8, False),
    ("DESK-14C progress cancellation results: 12 tests passed.",
     "DESK-14C progress cancellation results: 12 tests skipped (elevated token).", 12, False),
)
ELEVATED_SKIP_TOTALS = (134, 144)
# Suites whose PASS lines use an unpadded total (isolation /3, not /03);
# SKIP lines always pad, normalization restores the exact PASS form.
ELEVATED_PASS_UNPADDED = {"DESK-04C2B peers: 8 tests passed.",
                          "DESK-04C3 isolation: 3 tests passed."}


def normalize_elevated_skips(lines):
    """Verify declared elevated-token skips exactly, then map them to the
    passed form so every positional assertion below runs unchanged.

    Suites are located by their exact summary, not by fixed line numbers,
    so unrelated output shifts cannot misalign the check. Each skipped
    test must appear immediately before its summary as SKIP with exact
    numbering and a distinct name. Any other SKIP line, a partial skip,
    or a missing mandatory suite returns None (failure). Non-elevated
    output has no SKIP lines and is returned unchanged."""
    if not any(line.startswith("SKIP:") or "tests skipped (elevated token)" in line
               for line in lines):
        return lines, 0
    lines = list(lines)
    skipped = 0
    for passed, summary, count, optional in ELEVATED_SKIP_SUITES:
        if summary not in lines:
            if optional and passed in lines:
                continue
            return None, 0
        start = lines.index(summary) - count
        if start < 0:
            return None, 0
        block = lines[start:start + count + 1]
        if len(block) != count + 1 or block[-1] != summary:
            return None, 0
        names = []
        for i, line in enumerate(block[:-1], 1):
            prefix = f"SKIP: {i:02d}/{count:02d} "
            suffix = " (elevated token; requires non-elevated)"
            if not line.startswith(prefix) or not line.endswith(suffix):
                return None, 0
            names.append(line[len(prefix):-len(suffix)])
        if len(set(names)) != count or not all(names):
            return None, 0
        total = str(count) if passed in ELEVATED_PASS_UNPADDED else f"{count:02d}"
        lines[start:start + count + 1] = (
            [f"PASS: {i:02d}/{total} {name}" for i, name in enumerate(names, 1)]
            + [passed])
        skipped += count
    if any(line.startswith("SKIP:") or "tests skipped" in line for line in lines):
        return None, 0
    return lines, skipped


def record_read_tests(root, command):
    # No schtasks relaunch: /RL LIMITED did not produce a usable
    # non-elevated token on the CI runner and hung the step. When elevated,
    # ReadTests itself skips only the non-elevated-token suites, declared
    # and counted; everything else, including DESK-62, runs for real.
    elevated = windows_elevated()
    code, out, err = run(root, command)
    lines = [line.strip() for line in out.splitlines() if line.strip()]
    normalized, skipped = normalize_elevated_skips(lines)
    if normalized is None:
        # Report the declared SKIP count actually seen, for diagnosis;
        # approval still requires the exact normalized form below.
        skipped = sum(1 for line in lines if line.startswith("SKIP:"))
    ok = code == 0 and native_read_tests_ok(out, err)
    if elevated and skipped not in ELEVATED_SKIP_TOTALS:
        ok = False
    if not elevated and skipped:
        ok = False
    status = "aprovado" if ok else "falhou"
    return dict(id="desktop_read_tests", status=status, codigo_saida=code,
                stdout=out, stderr=err, token_elevado=elevated,
                testes_pulados_token_elevado=skipped)


def blocked(name, reason):
    return dict(id=name, status="bloqueado", motivo=reason)


def safe_print(text="", *, file=None):
    """Print captured output without crashing on a legacy console encoding.

    Captured subprocess output is decoded with errors="replace", so it can
    contain U+FFFD; a cp1252 Windows console cannot encode that character
    and print() would raise UnicodeEncodeError after the report was already
    written, masking the validation exit code. Unencodable characters are
    shown as "?" on the console only; the JSON report keeps the full text.
    """
    stream = file if file is not None else sys.stdout
    encoding = getattr(stream, "encoding", None) or "utf-8"
    try:
        safe = str(text).encode(encoding, errors="replace").decode(encoding, errors="replace")
    except (LookupError, UnicodeError):
        safe = str(text).encode("utf-8", errors="replace").decode("utf-8", errors="replace")
    print(safe, file=stream)


def python_tests_ok(out, err):
    text = out + "\n" + err
    return bool(re.search(r"(?m)^Ran [1-9][0-9]* tests? in ", text) and
                re.search(r"(?m)^OK\s*$", text))


def desktop_repro_ok(out, err):
    lines = out.splitlines()
    return (not err.strip() and len(lines) == 3
            and re.fullmatch(r"DESKTOP_REPRO_SDK=10\.\d+\.\d+(?:[-+][0-9A-Za-z.+-]+)?", lines[0]) is not None
            and re.fullmatch(r"DESKTOP_REPRO_SHA256=[0-9a-f]{64}", lines[1]) is not None
            and lines[2] == "DESKTOP_REPRO_OK")


def service_build_digest(out, err):
    lines = out.splitlines()
    if (err.strip() or len(lines) != 4
            or not re.fullmatch(r"SERVICE_LAB_SDK=10\.\d+\.\d+(?:[-+][0-9A-Za-z.+-]+)?", lines[0])
            or not re.fullmatch(r"SERVICE_LAB_REPRO_SHA256=[0-9a-f]{64}", lines[1])
            or not re.fullmatch(r"SERVICE_LAB_BUNDLE_SHA256=[0-9a-f]{64}", lines[2])
            or lines[3] != "SERVICE_LAB_BUILD_OK"):
        return None
    return lines[2].split("=", 1)[1]


def native_read_tests_ok(out, err, allow_previous=False):
    lines = [line.strip() for line in out.splitlines() if line.strip()]
    lines, _skipped = normalize_elevated_skips(lines)
    if lines is None:
        return False
    if err.strip() or len(lines) not in ((202, 213, 224, 233, 260, 285, 310, 317, 333, 342, 351, 366, 375, 382, 391, 400, 407, 416, 429, 437, 446, 455, 464, 473, 480, 489, 494, 505, 514, 523, 536, 549, 562, 571, 584, 595, 608, 623, 634, 649, 660, 673, 684, 695, 708, 721, 734, 747, 758, 772, 785, 794, 807, 818, 831, 835, 836, 850, 855, 868, 872, 888, 906, 923, 926, 942, 945, 947, 959, 966, 971, 972, 973, 988, 1001, 1012, 1025, 1028, 1037, 1046, 1047, 1056, 1067, 1078, 1089, 1098, 1107, 1118, 1129, 1140, 1149, 1160, 1171, 1182, 1193, 1204, 1213, 1226, 1252, 1269, 1278, 1282, 1286, 1291, 1309, 1322, 1335, 1348, 1359, 1370) if allow_previous else (1370,)):
        return False
    for start, summary in ((0, "DESK-03A native: 10 tests passed."),
                           (11, "DESK-03B rules: 10 tests passed."),
                           (22, "DESK-03C environment: 10 tests passed."),
                           (33, "DESK-03D security: 10 tests passed."),
                           (44, "DESK-03E network: 10 tests passed."),
                           (55, "DESK-04B IPC: 10 tests passed."),
                           (66, "DESK-04C1 lab: 10 tests passed."),
                           (77, "DESK-04C2A pipe: 10 tests passed.")):
        if lines[start+10] != summary:
            return False
        names = []
        for i, line in enumerate(lines[start:start+10], 1):
            prefix = f"PASS: {i:02d}/10 "
            if not line.startswith(prefix) or not line[len(prefix):].strip():
                return False
            names.append(line[len(prefix):])
        if len(set(names)) != 10:
            return False
    peer_lines = lines[88:96]
    if lines[96] != "DESK-04C2B peers: 8 tests passed.":
        return False
    names = []
    for i, line in enumerate(peer_lines, 1):
        prefix = f"PASS: {i:02d}/8 "
        if not line.startswith(prefix) or not line[len(prefix):].strip():
            return False
        names.append(line[len(prefix):].strip())
    if len(set(names)) != 8 or lines[100] != "DESK-04C3 isolation: 3 tests passed.":
        return False
    expected = ("probe target constrained to disposable pipe and explicit private IPv4",
                "actual distinct same-logon claimant rejected before application decoding",
                "actual server differs from separate live expected process and is denied")
    if lines[97:100] != [f"PASS: {i:02d}/3 {label}" for i, label in enumerate(expected, 1)]:
        return False
    authorization = (
        'deny without grant and complete evidence',
        'closed catalog and valid fixture identity',
        'administrator alone is not authorization',
        'separate requester and authorizer simulated spooler',
        'defender update is simulation only',
        'duplicate grant and replay denied',
        'request binding and burn on mismatch',
        'revalidate authorizer and current policy',
        'expiration boundary and clock rollback denied',
        'revocation and cancellation fail closed',
        'one concurrent consume wins',
        'bounded ledger never evicts replay evidence',
    )
    if (lines[101:113] != [f"PASS: {i:02d}/12 {label}" for i, label in enumerate(authorization, 1)]
            or lines[113] != "DESK-04D authorization: 12 tests passed."):
        return False
    audit = (
        'denial without authorization recorded',
        'correlated grant and simulated result',
        'replay denial retained',
        'invalid identifiers and operation minimized',
        'revocation and later denial recorded',
        'expiry and cancellation denied in audit',
        'disconnect seals outstanding grants',
        'snapshot detached and sequential',
        'concurrent consume one result and ordered records',
        'audit capacity fails closed without eviction',
    )
    if (lines[114:124] != [f"PASS: {i:02d}/10 {label}" for i, label in enumerate(audit, 1)]
            or lines[124] != "DESK-04E audit: 10 tests passed."):
        return False
    hardware = (
        'typed identity and known workgroup',
        'multiple processors and physical modules',
        'fixed volumes sorted and zero free valid',
        'six fixed local projections',
        'isolated permission failure',
        'missing sources unknown',
        'invalid values rejected independently',
        'ambiguous singleton and row limits',
        'duplicate volumes unknown and empty distinct',
        'cancellation before collection',
    )
    if (lines[125:135] != [f"PASS: {i:02d}/10 {label}" for i, label in enumerate(hardware, 1)]
            or lines[135] != "DESK-05B1 hardware: 10 tests passed."):
        return False
    software = (
        'typed metadata and date',
        'fixed machine and current user scopes',
        '32 bit view and known empty',
        'hidden and malformed metadata',
        'isolated source denial',
        'partial source preserves valid entries',
        'bounded entries and explicit truncation',
        'sorted entries preserve distinct records',
        'unavailable distinct from empty and JSON',
        'cancel before registry reads',
    )
    if (lines[136:146] != [f"PASS: {i:02d}/10 {label}" for i, label in enumerate(software, 1)]
            or lines[146] != "DESK-05B2 software: 10 tests passed."):
        return False
    events = (
        'typed event metadata',
        'fixed channels and UTC query window',
        'hints bound to channel provider and id',
        'invalid metadata and window rejected',
        'isolated event source denial',
        'partial scan preserves valid events',
        'bounded events and explicit truncation',
        'newest first and distinct channels',
        'empty distinct from unavailable and JSON',
        'cancel before event reads',
    )
    if (lines[147:157] != [f"PASS: {i:02d}/10 {label}" for i, label in enumerate(events, 1)]
            or lines[157] != "DESK-05C1 events: 10 tests passed."):
        return False
    startup = (
        'typed startup metadata',
        'fixed local registry sources',
        '32 bit system scope',
        'conservative approval metadata',
        'isolated source denial',
        'partial scan rejects invalid and duplicate names',
        'bounded entries and explicit truncation',
        'sorted distinct source records',
        'empty distinct from unavailable and JSON',
        'cancel before startup reads',
    )
    if (lines[158:168] != [f"PASS: {i:02d}/10 {label}" for i, label in enumerate(startup, 1)]
            or lines[168] != "DESK-05C2 startup: 10 tests passed."):
        return False
    details = (
        'typed adapter configuration',
        'unknown distinct from empty and false',
        'invalid fields rejected independently',
        'bounded adapters and addresses',
        'empty distinct from unavailable and JSON',
        'single configured IPv4 gateway only',
        'ambiguous or incomplete gateway denied',
        'explicit bounded DNS hostname',
        'bounded probes and separate execution errors',
        'cancel before local reads or probes',
    )
    if not (lines[169:179] == [f"PASS: {i:02d}/10 {label}" for i, label in enumerate(details, 1)]
            and lines[179] == "DESK-05C3 network details: 10 tests passed."):
        return False
    reports = (
        'versioned report and fixed rule catalog',
        'known zero and missing rules remain distinct',
        'unavailable collections never zero or healthy',
        'aggregate inventory and partial coverage',
        'known empty distinct from denied source',
        'duplicate rule evidence rejected',
        'private raw metadata never exported',
        'JSON roundtrip and inert encoded HTML',
        'explicit export creates only requested files',
        'existing files preserved and wrong extension denied',
    )
    if not (lines[180:190] == [f"PASS: {i:02d}/10 {label}" for i, label in enumerate(reports, 1)]
            and lines[190] == "DESK-05D reports: 10 tests passed."):
        return False
    operations = (
        'no automatic simulation',
        'fictional approval and correlated audit',
        'second catalog operation and detached snapshot',
        'missing fictional approval denied',
        'fictional policy denial',
        'fictional expiry denies consumption',
        'fictional revocation denies consumption',
        'replay denied after simulated first use',
        'invalid catalog and scenario rejected',
        'bounded audit and close seal the instance',
    )
    if not (lines[191:201] == [f"PASS: {i:02d}/10 {label}" for i, label in enumerate(operations, 1)]
            and lines[201] == "DESK-05E operations simulation: 10 tests passed."):
        return False
    if len(lines) == 202:
        return True  # historical ledger; never accepted by the current execution gate
    defender = (
        'fixed local provider and sample',
        'typed flags preserve false',
        'local versions and zero age',
        'explicit offset and invalid dates',
        'passive mode not inferred as failure',
        'distinct supported modes',
        'invalid and missing fields independently unknown',
        'missing ambiguous and denied source unknown',
        'minimized typed JSON',
        'cancellation before provider read',
    )
    if not (lines[202:212] == [f"PASS: {i:02d}/10 {label}" for i, label in enumerate(defender, 1)]
            and lines[212] == "FND-07A Defender: 10 tests passed."):
        return False
    if len(lines) == 213:
        return True  # historical only
    monitoring = (
        'bounded configuration',
        'pre cancelled does not collect',
        'complete sample preserves zero and UTC',
        'invalid metrics remain unknown',
        'empty sample is unavailable',
        'failure clears reading and recovers',
        'backoff capped and reset after success',
        'stop interrupts waiting',
        'stop cancels active sample without data',
        'deadline discards late data and forbids overlap',
    )
    if not (lines[213:223] == [f"PASS: {i:02d}/10 {label}" for i, label in enumerate(monitoring, 1)]
            and lines[223] == "SVC-01B monitoring lab: 10 tests passed."):
        return False
    if len(lines) == 224:
        return True  # historical only
    metric_rules = (
        'fixed machine rule ids',
        'known zero and complete coverage',
        'all CPU and RAM percentage boundaries',
        'all disk percentage boundaries',
        'invalid and missing metrics unknown',
        'partial preserves adverse severity',
        'desktop projection parity over metric combinations',
        'minimized typed assessment roundtrip',
    )
    if not (lines[224:232] == [f"PASS: {i:02d}/08 {label}" for i, label in enumerate(metric_rules, 1)]
            and lines[232] == "SVC-02A machine metric rules: 8 tests passed."):
        return False
    if len(lines) == 233:
        return True  # historical only

    groups = (
        ('SVC-02B machine collector lab', (
            'fixed sources required',
            'ordered source reads preserve zero',
            'source failure and invalid value isolated',
            'all unknown and foreign cancellation isolated',
            'pre cancellation avoids all sources',
            'cancel discards sample before remaining sources',
            'overlapping collection denied',
            'next cycle admitted after completion',
        )),
        ('SVC-05A monitoring history lab', (
            'bounded retention configuration',
            'complete sample projected with zero',
            'partial retains known severity',
            'contradictory evidence denied without mutation',
            'capacity evicts oldest and failure has no assessment',
            'snapshots detached',
            'replay overlap and future sample denied',
            'clock rollback denied',
            'expiry boundary and replay watermark retained',
            'new sequence after expiry and minimized projection',
        )),
        ('SVC-06A monitoring policy', (
            'default policy matches architecture',
            'invalid interval and timeout rejected',
            'invalid backoff rejected',
            'degraded outcomes back off with cap',
            'complete cycle resets delay',
            'cancelled unknown and invalid delay denied',
        )),
    )
    offset = 233
    for marker, labels in groups:
        count = len(labels)
        if lines[offset:offset+count] != [f"PASS: {i:02d}/{count:02d} {label}" for i, label in enumerate(labels, 1)] or lines[offset+count] != f"{marker}: {count} tests passed.":
            return False
        offset += count + 1
    if offset == len(lines):
        return True  # historical only (length checked above)
    groups = (
        ('SVC-02C monitoring session lab', (
            'one terminal record before each wait',
            'session retention preserves newest records',
            'partial retains adverse assessment',
            'stop preserves final correlated record',
            'session cannot restart sequence',
            'pre cancellation produces no record',
            'active cancellation recorded without stale data',
            'history rejection stops the session explicitly',
        )),
        ('SVC-05B monitoring archive lab', (
            'archive roundtrip recomputes assessment',
            'archive does not trust derived state',
            'archive rejects unknown schema',
            'archive rejects duplicate sequence',
            'archive rejects invalid metrics',
            'archive rejects expired and future records',
            'archive enforces count and byte bounds',
            'invalid archive never mutates original history',
        )),
        ('SVC-06B monitoring settings lab', (
            'settings roundtrip and defaults',
            'settings reject unknown schema',
            'settings enforce policy and retention limits',
            'settings deny duplicate and additional fields',
            'settings deny missing and wrong types',
            'settings require bounded canonical data',
        )),
    )
    for marker, labels in groups:
        count = len(labels)
        if lines[offset:offset+count] != [f"PASS: {i:02d}/{count:02d} {label}" for i, label in enumerate(labels, 1)] or lines[offset+count] != f"{marker}: {count} tests passed.":
            return False
        offset += count + 1
    if offset == len(lines):
        return True  # historical only (length checked above)
    groups = (
        ('SVC-05C monitoring checkpoint lab', (
            'checkpoint preserves retained sequence',
            'checkpoint recomputes assessment',
            'restored sequence rejects replay',
            'expired checkpoint retains sequence watermark',
            'empty retained checkpoint preserves last sequence',
            'checkpoint rejects rollback and policy mismatch',
            'checkpoint rejects inconsistent sequence',
            'checkpoint rejects invalid sample and schema',
            'checkpoint rejects malformed oversized and export data',
            'fresh checkpoint and detached recovery',
        )),
        ('SVC-02D monitoring recovery lab', (
            'checkpoint requires stopped session',
            'recovery does not publish stale live state',
            'recovered session resumes next sequence',
            'recovery is detached and rejects corrupt bytes',
            'rejected history cannot publish checkpoint',
            'sequence overflow stops before another collection',
        )),
        ('SVC-06C monitoring policy limits', (
            'product bounds preserve valid default',
            'injected policy accepts exact boundaries',
            'policy denies excessive collection and timeout',
            'policy denies excess backoff and retention',
            'policy denies invalid proposed settings',
            'invalid policy fails closed without clamping',
        )),
    )
    for marker, labels in groups:
        count = len(labels)
        if lines[offset:offset+count] != [f"PASS: {i:02d}/{count:02d} {label}" for i, label in enumerate(labels, 1)] or lines[offset+count] != f"{marker}: {count} tests passed.":
            return False
        offset += count + 1
    if offset == len(lines):
        return True  # historical only
    labels = ('fixed local machine queries', 'known zero and free disk semantics', 'isolated denied and invalid sources', 'invalid volume skips query', 'pre cancellation avoids query', 'cancelled active query forbids overlap')
    count = len(labels)
    if lines[offset:offset+count+1] != [f"PASS: {i:02d}/{count:02d} {label}" for i, label in enumerate(labels, 1)] + ["SVC-02E machine provider: 6 tests passed."]:
        return False
    offset += count+1
    if offset == len(lines):
        return True  # historical only
    groups = (('SVC-02F provider composition lab', ('policy rejection precedes binding', 'binding does not collect', 'bound provider denies direct and second session', 'bound provider records complete sample', 'fresh provider resumes validated sequence', 'invalid recovery fails closed without direct fallback')), ('SVC-05E checkpoint publication lab', ('empty store is explicit', 'first publication establishes generation', 'input and read buffers detached', 'invalid candidate preserves current', 'stale generation denied', 'replacement retains previous generation', 'sequence and watermark rollback denied', 'concurrent publishers one winner')))
    for marker, labels in groups:
        count = len(labels)
        if lines[offset:offset+count+1] != [f"PASS: {i:02d}/{count:02d} {label}" for i, label in enumerate(labels, 1)] + [f"{marker}: {count} tests passed."]:
            return False
        offset += count+1
    if offset == len(lines):
        return allow_previous
    labels = ('trusted fixture signature', 'untrusted signer rejected', 'metadata alteration rejected', 'signature alteration rejected', 'missing and truncated signature rejected', 'metadata bounds enforced', 'signature cannot be reused for another version', 'unexpected signature padding rejected')
    count = len(labels)
    if lines[offset:offset+count+1] != [f"PASS: {i:02d}/{count:02d} {label}" for i, label in enumerate(labels, 1)] + ["PROT-03B signature primitive lab: 8 tests passed."]:
        return False
    offset += count+1
    if offset == len(lines):
        return allow_previous
    labels = ('minimized roundtrip preserves zero and null', 'bounded records and bytes', 'reject unknown schemas', 'reject duplicate unknown and missing fields', 'reject inconsistent sample and duration', 'reject inconsistent counts and origin', 'reject malformed and wrong typed JSON', 'detached archive and retention boundary')
    count = len(labels)
    if lines[offset:offset+count+1] != [f"PASS: {i:02d}/{count:02d} {label}" for i, label in enumerate(labels, 1)] + ["DESK-08E portable archive: 8 tests passed."]:
        return False
    offset += count+1
    if offset == len(lines):
        return allow_previous
    labels = ('empty anchor requires both slots absent', 'first generation requires absent predecessor', 'consecutive anchored generations accepted', 'missing or replaced predecessor blocked', 'rollback and missing current require manual review', 'corrupt current never becomes recovery candidate', 'denied or unknown evidence blocks recovery', 'authority and ambiguity fail closed', 'policy and clock mismatch rejected', 'sequence monotonic even after retention expiry', 'first publication observations distinguished', 'replacement observations distinguished', 'interrupted or ambiguous publication never confirmed', 'intended lineage mismatch never confirmed')
    count = len(labels)
    if lines[offset:offset+count+1] != [f"PASS: {i:02d}/{count:02d} {label}" for i, label in enumerate(labels, 1)] + ["SVC-05G/H storage recovery lab: 14 tests passed."]:
        return False
    offset += count+1
    if offset == len(lines):
        return allow_previous
    labels = ('return value preserved', 'exceptions preserved', 'closed catalogue and duplicates denied', 'overlap and premature completion denied', 'ordered durations and outcomes', 'skipped distinct from zero', 'cycle residual and timeout preserved', 'minimized detached terminal observation')
    count = len(labels)
    if lines[offset:offset+count+1] != [f"PASS: {i:02d}/{count:02d} {label}" for i, label in enumerate(labels, 1)] + ["DESK-08H collector timing: 8 tests passed."]:
        return False
    offset += count+1
    if offset == len(lines):
        return allow_previous
    labels = ('security values unchanged', 'three ordered provider timings', 'failure and unknown remain distinct', 'pre cancellation avoids all provider calls', 'nested timings not double counted', 'failed or inconsistent nested evidence omitted')
    if lines[offset:offset+7] != [f"PASS: {i:02d}/06 {label}" for i, label in enumerate(labels, 1)] + ["DESK-08J security timing: 6 tests passed."]:
        return False
    offset += 7
    if offset == len(lines):
        return allow_previous
    labels = ('ordered archive roundtrip', 'new cycle prepended without changing previous bytes', 'retention keeps newest twenty', 'duplicate cycle rejected', 'clock reversal rejected', 'unordered or duplicate archive rejected', 'malformed and invalid data rejected', 'changed archive bytes rejected')
    if lines[offset:offset+9] != [f"PASS: {i:02d}/08 {label}" for i, label in enumerate(labels, 1)] + ["DESK-10A portable auto history: 8 tests passed."]:
        return False
    offset += 9
    if offset == len(lines):
        return allow_previous
    labels = ('invalid policy rejected before collection', 'construction has no collection or checkpoint', 'pre cancelled lifetime stops without reading', 'host cannot restart', 'accepted observation hidden during next collection', 'concurrent run and checkpoint denied', 'stop waits for active source and exports only after termination', 'fault blocks checkpoint and hides observation')
    if lines[offset:offset+9] != [f"PASS: {i:02d}/08 {label}" for i, label in enumerate(labels, 1)] + ["SVC-01C host lifecycle lab: 8 tests passed."]:
        return False
    offset += 9
    if offset == len(lines):
        return allow_previous
    labels = ('distinct child produces two cycles and stops cleanly', 'stop after first observation preserves terminal evidence', 'invalid start rejected before observation', 'missing bootstrap rejected before observation', 'invalid stop never confirms terminal checkpoint', 'parent disconnect stops child without success')
    if lines[offset:offset+7] != [f"PASS: {i:02d}/06 {label}" for i, label in enumerate(labels, 1)] + ["SVC-01D/E process lifecycle lab: 6 tests passed."]:
        return False
    offset += 7
    if offset == len(lines):
        return allow_previous
    labels = ('distinct interactive and session zero fixture peers', 'wrong service account session or sid denied', 'exact enabled service sid required', 'interactive authorization and non elevated token required', 'wrong peer and reused process binding denied', 'missing trust evidence denies exchange', 'only correlated simulated read responses', 'invalid frames and cancellation never dispatch')
    if lines[offset:offset+9] != [f"PASS: {i:02d}/08 {label}" for i, label in enumerate(labels, 1)] + ["SVC-03A/B service read identity lab: 8 tests passed."]:
        return False
    offset += 9
    if offset == len(lines):
        return allow_previous
    labels = ('exclusive host ownership before collection', 'denial precedes stream read and consumes channel', 'created host has no current reading', 'correlated status observes accepted fixture sample', 'capabilities never carry monitoring observation', 'truncation and cancellation cannot confirm response', 'terminal publication occurs once and hides live data', 'recovery uses own detached store and no stale observation', 'recovered host resumes next sequence', 'second publication preserves previous generation', 'no new sample preserves generations', 'fault and clock rollback block recovery without fallback')
    if lines[offset:offset+13] != [f"PASS: {i:02d}/12 {label}" for i, label in enumerate(labels, 1)] + ["SVC-03C/05I/01F service composition lab: 12 tests passed."]:
        return False
    offset += 13
    if offset == len(lines):
        return allow_previous
    labels = ('dedicated executable defaults to refusal', 'unknown mode refused', 'additional arguments refused', 'single bound session returns one complete record', 'partial record preserves known values', 'pre cancelled probe does not read', 'active cancellation publishes no result or later query')
    if lines[offset:offset+8] != [f"PASS: {i:02d}/07 {label}" for i, label in enumerate(labels, 1)] + ['SVC-01G/02H dedicated service lab: 7 tests passed.']:
        return False
    offset += 8
    if offset == len(lines):
        return allow_previous
    labels = ('fresh fixture has no checkpoint', 'first publication reopens exact bytes', 'second generation preserves predecessor', 'third generation replaces only older slot', 'stale and invalid candidates preserve committed bytes', 'old anchor and reversed clock deny recovery', 'interrupted staging blocks without deletion', 'corrupt current never promotes predecessor')
    if lines[offset:offset+9] != [f"PASS: {i:02d}/08 {label}" for i, label in enumerate(labels, 1)] + ['SVC-05J physical checkpoint fixture: 8 tests passed.']:
        return False
    offset += 9
    if offset == len(lines):
        return allow_previous
    labels = ('explicit denial recorded without health', 'deferred read remains unknown and WSC stays fresh', 'expiry retries and accepts only fresh protection', 'success never cached', 'other failures never postpone retry', 'cancelled denial does not establish cooldown', 'clock reversal and fresh session permit new reads', 'schema three admits only BitLocker denial and deferral')
    if lines[offset:offset+9] != [f"PASS: {i:02d}/08 {label}" for i, label in enumerate(labels, 1)] + ['DESK-12C/D BitLocker backoff: 8 tests passed.']:
        return False
    offset += 9
    if offset == len(lines):
        return allow_previous
    labels = ('known SHA-256 and optional reference', 'empty file distinct from failure', 'reference mismatch and malformed input', 'local path lexical restrictions', 'directory and offline attributes refused', 'size and stream position bounded', 'short read and changed size refused', 'cancellation prevents digest publication')
    if lines[offset:offset+9] != [f"PASS: {i:02d}/08 {label}" for i, label in enumerate(labels, 1)] + ['PROT-04C/D file integrity: 8 tests passed.']:
        return False
    offset += 9
    if offset == len(lines):
        return allow_previous
    labels = ('opt in required before provider', 'only exe and dll extensions admitted', 'zero means local policy acceptance only', 'no signature distinct from bad digest', 'explicit rejection distinct from unknown trust', 'unknown and positive nonzero codes not accepted', 'cancellation prevents provider and publication', 'description preserves limitations')
    if lines[offset:offset+9] != [f"PASS: {i:02d}/08 {label}" for i, label in enumerate(labels, 1)] + ['PROT-04E/F file signature: 8 tests passed.']:
        return False
    offset += 9
    if offset == len(lines):
        return allow_previous
    labels = ('accepted provider details retained', 'nonzero code never exposes signer', 'missing data and trust limitations explicit', 'display text bounded and controls removed', 'ephemeral certificate metadata and hash', 'oversize and cancelled details not published')
    if lines[offset:offset+7] != [f"PASS: {i:02d}/06 {label}" for i, label in enumerate(labels, 1)] + ['PROT-04G/H signer details: 6 tests passed.']:
        return False
    offset += 7
    if offset == len(lines):
        return allow_previous
    labels = ('literal local executable hint only', 'reject ambiguous or unsupported hint', 'bounded projection preserves entries without target', 'case insensitive metadata search', 'coverage and source limits preserved', 'ordinary inventory excludes path hint', 'catalog cancellation before source', 'simple signature states preserve uncertainty')
    if lines[offset:offset+9] != [f"PASS: {i:02d}/08 {label}" for i, label in enumerate(labels, 1)] + ['PROT-04I/J/K/L catalog foundation: 8 tests passed.']:
        return False
    offset += 9
    if offset == len(lines):
        return allow_previous
    labels = ('explicit icon resources and indices', 'deny ambiguous icon resources', 'icon root boundaries', 'icon hint never becomes executable identity')
    if lines[offset:offset+5] != [f"PASS: {i:02d}/04 {label}" for i, label in enumerate(labels, 1)] + ['PROT-04J/L local icons: 4 tests passed.']:
        return False
    offset += 5
    if offset == len(lines):
        return allow_previous
    labels = ('exact local installation filename only', 'location rejects ambiguous or unsafe syntax', 'location probe gated by roots and preserves inventory', 'conflicting candidates fail closed', 'candidate probe budget and cancellation', 'large stream hash and bounded buffer', 'progress is monotonic and bounded', 'oversized stream rejected before read', 'cancellation suppresses digest during progress', 'large signature request is explicitly not evaluated')
    if lines[offset:offset+11] != [f"PASS: {i:02d}/10 {label}" for i, label in enumerate(labels, 1)] + ['PROT-04K/L bounded resolution and hash: 10 tests passed.']:
        return False
    offset += 11
    if offset == len(lines):
        return allow_previous
    labels = ('empty selection reserves nothing', 'catalog order and selected coverage', 'duplicate lexical target skipped', 'missing and remote targets excluded', 'aggregate worst case reservation and limit', 'only selected candidates require confirmation', 'invalid selection fails closed', 'cancel before planning')
    if lines[offset:offset+9] != [f"PASS: {i:02d}/08 {label}" for i, label in enumerate(labels, 1)] + ['PROT-04M-A batch planning: 8 tests passed.']:
        return False
    offset += 9
    if offset == len(lines):
        return allow_previous
    labels = ('confirmation required before reading', 'invalid reservations and duplicate targets denied', 'sequential confirmed paths and excluded coverage', 'failure isolated without hash', 'pre cancelled targets not started', 'cancel during read preserves only earlier hashes', 'invalid result suppressed', 'progress reports actual completed targets')
    if lines[offset:offset+9] != [f"PASS: {i:02d}/08 {label}" for i, label in enumerate(labels, 1)] + ['PROT-04M-B batch execution: 8 tests passed.']:
        return False
    offset += 9
    if offset == len(lines):
        return allow_previous
    labels = ('numeric version and prerelease ordering', 'noncanonical and unsupported tags denied', 'stable and beta channel selection', 'highest candidate independent of order', 'equal and older versions never selected', 'incomplete catalogue and unknown installed state', 'conflicting flags and duplicate versions denied', 'malformed and duplicate fields denied', 'byte and entry limits enforced', 'bounded plain notes without control characters', 'cancel before evaluation', 'offline fixture scenarios distinct')
    if lines[offset:offset+13] != [f"PASS: {i:02d}/12 {label}" for i, label in enumerate(labels, 1)] + ['UPD-01A/B release catalogue: 12 tests passed.']:
        return False
    offset += 13
    if offset == len(lines):
        return allow_previous
    labels = ('consent before fixture transport', 'fixed sequential origin and terminal page', 'highest release across pages', 'empty complete catalogue', 'page ceiling never implies completeness', 'cross page duplicate denied', 'redirect and HTTP errors denied', 'non JSON and malformed responses denied', 'page and byte budgets enforced', 'fifty entry coverage boundary', 'fixture transport failure unavailable', 'caller cancellation suppresses observation')
    if lines[offset:offset+13] != [f"PASS: {i:02d}/12 {label}" for i, label in enumerate(labels, 1)] + ['UPD-02 transport lab: 12 tests passed.']:
        return False
    offset += 13
    if offset == len(lines):
        return allow_previous
    labels = ('trusted signed exact manifest and package', 'wrong signer and trust anchor denied', 'altered manifest and signature denied', 'closed schema and duplicates denied', 'product origin platform and artifact bound', 'version channel and downgrade bound', 'generation watermark required', 'expiry future issue and lifetime denied', 'package digest and length bound', 'package budget and digest syntax denied', 'manifest and key encoding bounds', 'cancelled verification cannot succeed')
    if lines[offset:offset+13] != [f"PASS: {i:02d}/12 {label}" for i, label in enumerate(labels, 1)] + ['UPD-03 manifest lab: 12 tests passed.']:
        return False
    offset += 13
    if offset == len(lines):
        return allow_previous
    labels = ('native handler defaults retain platform trust', 'no consent no HTTP request', 'fixed GET requests and bounded catalogue composition', 'redirect response never followed', 'media and unsupported encoding rejected', 'oversize and inconsistent length rejected', 'transport and rate failures unavailable', 'cancelled response cannot publish observation')
    if lines[offset:offset+9] != [f"PASS: {i:02d}/08 {label}" for i, label in enumerate(labels, 1)] + ['UPD-02B HTTPS candidate: 8 tests passed.']:
        return False
    offset += 9
    if offset == len(lines):
        return allow_previous
    labels = ('selected metadata counts and logical bytes', 'selection never implies all scopes', 'known empty distinct from unavailable', 'missing scope preserves known estimate', 'links and unknown metadata limit coverage', 'incomplete and unavailable scans distinct', 'duplicate and unknown scopes denied', 'invalid metadata never counted', 'entry and byte budgets enforced', 'optimization reuses metric rules without invented cause', 'power policy and unknown remain explicit', 'cancelled plan cannot publish estimate')
    if lines[offset:offset+13] != [f"PASS: {i:02d}/12 {label}" for i, label in enumerate(labels, 1)] + ['DESK-13A maintenance plan lab: 12 tests passed.']:
        return False
    offset += 13
    if offset == len(lines):
        return allow_previous
    labels = ('checkpoint canonical roundtrip with external anchor', 'altered bytes and wrong digest denied', 'external generation and key floor enforced', 'clock reversal and non UTC denied', 'noncanonical and oversized checkpoint denied', 'successor requires signed manifest and exact payload', 'failed verification retains old checkpoint', 'higher generation cannot replay or downgrade version', 'successor denies key substitution and reversed clock', 'cancelled verification never advances checkpoint')
    if lines[offset:offset+11] != [f"PASS: {i:02d}/10 {label}" for i, label in enumerate(labels, 1)] + ['UPD-03B trust checkpoint lab: 10 tests passed.']:
        return False
    offset += 11
    if offset == len(lines):
        return allow_previous
    labels = ('fixed known folder lexical boundary', 'only explicitly allowed extensions', 'both timestamps required and recent excluded', 'protected names and attributes excluded', 'nested directories not scanned', 'remote or missing root unavailable', 'physical empty fixture known zero', 'physical fixture counts only eligible metadata', 'physical subdirectory never traversed', 'entry budget and fixture preservation', 'pre cancellation before scan', 'advice uses completed sample and unknown policy')
    if lines[offset:offset+13] != [f"PASS: {i:02d}/12 {label}" for i, label in enumerate(labels, 1)] + ['DESK-13B/C maintenance read: 12 tests passed.']:
        return False
    offset += 13
    if offset == len(lines):
        return allow_previous
    labels = ('default stays flat', 'one level adds only direct child files', 'two levels and deeper coverage partial', 'evidence and hidden directories preserved and excluded', 'shared traversal budget preserves fixture', 'invalid depth refused', 'expanded pre cancellation', 'duplicate ineligible and oversized plans denied', 'review detached and bound to selection', 'refusal consumes review', 'expiry wrong review and clock reversal denied', 'revalidation and simulated bytes only', 'failure missing and denied evidence distinct from success', 'ambiguous evidence and cancellation deny rehearsal')
    if lines[offset:offset+15] != [f"PASS: {i:02d}/14 {label}" for i, label in enumerate(labels, 1)] + ['DESK-13D/E expanded maintenance: 14 tests passed.']:
        return False
    offset += 15
    if offset == len(lines):
        return allow_previous
    labels = ('stable handle metadata and root identity', 'distinct files with equal logical size', 'nested parent identity bound', 'age and extension still enforced', 'missing and unlisted slots denied', 'hardlink aliases denied', 'single link fixture returns to original observation', 'metadata change invalidates review', 'replacement detected and fixture restored', 'pre cancellation and fixture preservation')
    if lines[offset:offset+11] != [f"PASS: {i:02d}/10 {label}" for i, label in enumerate(labels, 1)] + ['DESK-13F physical identity fixture: 10 tests passed.']:
        return False
    offset += 11
    if offset == len(lines):
        return allow_previous
    labels = ('closed removal slots preserve unrelated fixture', 'different identity denied', 'changed metadata denied', 'exclusive handle unavailable while file held', 'cancel before disposition preserves fixture', 'same handle disposition and absence verified', 'recreated fixture is not authorized by old review')
    if lines[offset:offset+8] != [f"PASS: {i:02d}/07 {label}" for i, label in enumerate(labels, 1)] + ['DESK-13H handle removal fixture: 7 tests passed.']:
        return False
    offset += 8
    labels = ('flat review contains eligible leaf metadata only', 'expanded review distinguishes same names by row and depth', 'review and estimate share observation', 'review cap does not truncate aggregate', 'unavailable scope publishes no review rows', 'cancelled review preserves evidence')
    if lines[offset:offset+7] != [f"PASS: {i:02d}/06 {label}" for i, label in enumerate(labels, 1)] + ['DESK-13G maintenance review: 6 tests passed.']:
        return False
    offset += 7
    if offset == len(lines):
        return allow_previous
    labels = ('closed selection denies empty duplicate and unrelated slots', 'refusal burns physical batch review', 'wrong review never reaches disposition', 'expired and reversed clock deny batch', 'pre cancellation consumes review without removal', 'detached selection confirms only reviewed slot once', 'changed target skipped and confirmed bytes counted separately', 'held target blocked while independent slot completes', 'two confirmed slots retain order and logical sum', 'indeterminate and cancelled stop rule and zero unconfirmed bytes')
    if lines[offset:offset+11] != [f"PASS: {i:02d}/10 {label}" for i, label in enumerate(labels, 1)] + ['DESK-13I/J composed fixture batch: 10 tests passed.']:
        return False
    offset += 11
    if offset == len(lines):
        return allow_previous
    labels = ('unknown policy and windows scope denied', 'elevation and noninteractive identity denied', 'changed logon burns review', 'closed slots deny traversal aliases and duplicate identity', 'count and aggregate byte limits deny plans', 'exclusive in process admission and one pass', 'identity rechecked before each target and lease released', 'expiry during batch seals review', 'clock reversal denied during batch', 'cooperative elapsed budget enforced', 'cancelled lease cannot resume', 'physical root substitution denied and both fixtures preserved')
    if lines[offset:offset+13] != [f"PASS: {i:02d}/12 {label}" for i, label in enumerate(labels, 1)] + ['DESK-13K/L maintenance policy fixture: 12 tests passed.']:
        return False
    offset += 13
    if offset == len(lines):
        return allow_previous
    labels = ('real interactive non elevated process token', 'fresh token evidence matches review', 'wrong user logon and session evidence rejected', 'invalid fixture bootstrap refused', 'distinct process denied while reservation held', 'independent fixture reservation admitted', 'reservation retained across observations', 'fresh process admitted after release', 'live child token matches and parent sees held reservation', 'fresh reservation after owned child termination')
    if lines[offset:offset+11] != [f"PASS: {i:02d}/10 {label}" for i, label in enumerate(labels, 1)] + ['DESK-13M/N maintenance identity lease fixture: 10 tests passed.']:
        return False
    offset += 11
    if offset == len(lines):
        return allow_previous
    labels = ('unknown policy and invalid selection refused', 'refusal burns integrated review', 'revoked fixture policy denies and consumes review', 'occupied reservation burns review and releases normally', 'reservation held through verification and unselected slot preserved', 'two verified slots and ordered logical accounting', 'changed snapshot stops remaining targets', 'locked slot stops remaining targets', 'cancellation preserves prior confirmation and prevents replay', 'simulated missing confirmation stops batch without retry')
    if lines[offset:offset+11] != [f"PASS: {i:02d}/10 {label}" for i, label in enumerate(labels, 1)] + ['DESK-13O/P integrated maintenance fixture: 10 tests passed.']:
        return False
    offset += 11
    if offset == len(lines):
        return allow_previous
    labels = ('fixed current user root only', 'redirected and nonlocal roots denied', 'windows overlap and aliases denied', 'real known root metadata verified', 'physical fixture root rechecked', 'distinct physical roots have distinct reservation keys', 'missing and nonlocal directories refused', 'cancelled root observation refused', 'same root independent observations share reservation', 'distinct child refused while scope held', 'independent physical scope admitted', 'scope released and fixtures preserved')
    expected = [f"PASS: {i:02d}/12 {label}" for i, label in enumerate(labels, 1)] + ['DESK-13Q/R maintenance root and scope fixture: 12 tests passed.']
    actual = lines[offset:offset+13]
    if actual != expected:
        expected[3] = 'PASS: 04/12 real known root unavailable without mutation'
        if actual != expected:
            return False
    offset += 13
    if offset == len(lines):
        return allow_previous
    labels = ('native own token matches homologated evidence', 'missing production authority denies without fallback', 'signed authority bound to current user scope', 'consent and explicit policy denial take precedence', 'wrong or missing user denied', 'generation floor and expiry enforced', 'wrong anchor altered bytes and noncanonical policy denied', 'native preflight denies missing policy refusal and wrong session', 'native shared scope refuses second reservation', 'independent physical scope admitted without file mutation', 'cancelled observation does not silently release reservation', 'released scope admitted and fixture preserved')
    expected = [f"PASS: {i:02d}/12 {label}" for i, label in enumerate(labels, 1)] + ['DESK-13S/T maintenance authority and admission: 12 tests passed.']
    if lines[offset:offset+13] != expected:
        return False
    offset += 13
    if offset == len(lines):
        return allow_previous
    labels = ('trusted owner and read only users accepted', 'untrusted owner write and absent dacl denied', 'canonical envelope bound without production enrollment', 'stale malformed and oversized envelopes denied', 'signed revocation denies and changes observation', 'physical leaf evidence distinguishes equal length files', 'closed bounded selection rejects aliases and missing targets', 'refusal consumes physical review', 'selection and current policy bound to one admission', 'distinct process blocked and revoked review sealed', 'distinct process admitted after release', 'changed metadata seals review and preserves all fixtures')
    if lines[offset:offset+13] != [f"PASS: {i:02d}/12 {label}" for i, label in enumerate(labels, 1)] + ['DESK-13U/V protected source and bound review: 12 tests passed.']:
        return False
    offset += 13
    if offset == len(lines):
        return allow_previous
    labels = ('explicit initial provisioning plan without enrollment', 'successor bound to exact predecessor', 'generation and floor regressions refused', 'wrong authority user and corrupt predecessor refused', 'detached revocation plan retains signed denial', 'refusal seals executor without mutation', 'revocation at exclusive handle blocks entire batch', 'changed snapshot stops remaining targets', 'exclusive handle contention preserves fixtures', 'pre cancellation burns review without removal', 'cancellation preserves confirmed bytes and prevents replay', 'same handle disposition confirms two selected slots only')
    if lines[offset:offset+13] != [f"PASS: {i:02d}/12 {label}" for i, label in enumerate(labels, 1)] + ['DESK-13W/X provisioning plan and executor fixture: 12 tests passed.']:
        return False
    offset += 13
    if offset == len(lines):
        return allow_previous
    labels = ('preview does not write policy', 'unknown is not confirmed absence', 'changed predecessor blocks publication', 'initial publication requires exact readback', 'revocation confirmed and rollback refused', 'unconfirmed publication never retries', 'cancelled publication does not write', 'flat row binds observed physical identity', 'mixed scope missing and duplicate evidence refused', 'changed metadata refuses confirmation without removal')
    if lines[offset:offset+11] != [f"PASS: {i:02d}/10 {label}" for i, label in enumerate(labels, 1)] + ['DESK-13Y/Z publication and visual selection: 10 tests passed.']:
        return False
    offset += 11
    if offset == len(lines):
        return allow_previous
    labels = ('production entry denied without provisioned authority', 'closed selection rejects empty aliases duplicates and missing targets', 'refusal consumes the session without observation', 'bound observation completes with progress and preserves fixtures', 'completed session cannot be replayed', 'revoked fresh policy refuses before admission', 'pre cancellation stops without mutation', 'confirmation binds session selection principal scope and expiry', 'mid cancellation preserves confirmed observed bytes', 'progress callback failure blocks preserving observed bytes', 'dispose is idempotent and refuses later use', 'mid block preserves confirmed observed bytes', 'fixture disposition removes only the selected disposable slots')
    if lines[offset:offset+14] != [f"PASS: {i:02d}/13 {label}" for i, label in enumerate(labels, 1)] + ['DESK-14A cleanup session composition: 13 tests passed.']:
        return False
    offset += 14
    if offset == len(lines):
        return allow_previous
    labels = ('initial selection empty and nothing pre-marked or prepared', 'production unavailable without confirmation panel or fallback', 'confirmed subset only completes with distinct per-target bytes', 'refusal means do not execute and preserves fixtures', 'reprepare and reconfirm after refusal uses a new session', 'confirmation timeout expires without execution', 'confirmation never cloned or reissued with fresh validity', 'selection change invalidates preparation and confirmation', 'windows scope duplicates and visible limits rejected before session', 'refresh exception structured as blocked preserving observed bytes', 'cancellation structured preserving observed bytes', 'dispose during run seals flow without deadlock or exception')
    if lines[offset:offset+13] != [f"PASS: {i:02d}/12 {label}" for i, label in enumerate(labels, 1)] + ['DESK-14B cleanup confirmation flow: 12 tests passed.']:
        return False
    offset += 13
    if offset == len(lines):
        return allow_previous
    labels = ('foreign confirmation with distinct selection size refused', 'selection digest divergence refused', 'principal divergence refused', 'windows scope never widens current user confirmation', 'expired presentation consumes session without observation', 'reused confirmation refused after single use', 'validity above ceiling clamped to two minutes', 'bound confirmation observes exact distinct byte total')
    if lines[offset:offset+9] != [f"PASS: {i:02d}/08 {label}" for i, label in enumerate(labels, 1)] + ['DESK-14B confirmation binding: 8 tests passed.']:
        return False
    offset += 9
    if offset == len(lines):
        return allow_previous
    labels = ('progress monotonic per target with observed bytes only', 'completed result reconciles count and bytes exactly', 'cancel during preserves observed and reconciles partial', 'indeterminate blocked stops without retry and preserves bytes', 'cancel before start deterministic with nothing observed', 'cancel after completion does not rewrite completed result', 'partial headline never completion and never freed bytes', 'production unavailable summary promises no freed bytes', 'defect distinguished from ordinary block without retry', 'dispose during run deterministic end state reconciles', 'per-target outcomes exact with distinct bytes and labels', 'reconciliation invariant holds for blocked pending mix')
    if lines[offset:offset+13] != [f"PASS: {i:02d}/12 {label}" for i, label in enumerate(labels, 1)] + ['DESK-14C progress cancellation results: 12 tests passed.']:
        return False
    offset += 13
    if offset == len(lines):
        return allow_previous
    labels = ('initial selection empty no recommendation', 'user enabled eligible to disable', 'user disabled eligible to re-enable', 'unknown state ineligible explicit reason', 'machine entries ineligible explicit reason', 'partial user source ineligible', 'counts before by source and state', 'valid selection accepted', 'duplicates and ineligible selection rejected', 'selection limits 1 to 32 enforced')
    if lines[offset:offset+11] != [f"PASS: {i:02d}/10 {label}" for i, label in enumerate(labels, 1)] + ['DESK-15A startup plan: 10 tests passed.']:
        return False
    offset += 11
    if offset == len(lines):
        return allow_previous
    labels = ('production hkcu only fake entry refused no write', 'exact identity and HKCU Run proof required', 'confirmation binds session digest principal scope and expiry', 'disable applies canonical bytes and reconciles', 'undo restores original bytes exactly', 'absence original undo deletes created value', 're-enable uses same closure apply and undo', 'divergence before apply blocks without write', 'cancellation preserves applied and reconciles', 'indeterminate readback blocks without retry', 'one-shot apply and one-shot undo refuse replay', 'empty machine and duplicate selection rejected', 'concurrent dispose idempotent and refuses later use', 'dispose in progress callback stops without further callback', 'concurrent apply and undo refused while operation running', 'dispose during running apply deterministic no callback after dispose', 'undo divergence blocks without write')
    if lines[offset:offset+18] != [f"PASS: {i:02d}/17 {label}" for i, label in enumerate(labels, 1)] + ['DESK-15B startup session fixture: 17 tests passed.']:
        return False
    offset += 18
    if offset == len(lines):
        return allow_previous
    labels = ('initial selection empty nothing pre-marked or prepared', 'production prepared hkcu real no execution in test', 'machine alias duplicate and unknown selection rejected', 'prepare and confirmation panel bound to two minutes', 'confirm gesture issues bound confirmation once', 'confirmed subset only completes with monotonic progress', 'counts before after honest entries only no performance promise', 'own undo restores bytes and counts', 'refusal means do not execute and preserves fixture', 'confirmation timeout expires without execution', 'selection change invalidates preparation and confirmation', 'cancellation partial reconciles counts and keeps undo', 'dispose idempotent seals flow deterministically', 'confirmation summary shows action and state per item', 'undo requires confirmed panel and refusal keeps undo', 'confirmed undo panel executes own undo once', 'selection change warns undo lost explicitly', 'dispose during execution deterministic reconciles no undo')
    if lines[offset:offset+19] != [f"PASS: {i:02d}/18 {label}" for i, label in enumerate(labels, 1)] + ['DESK-15C/D startup selective flow: 18 tests passed.']:
        return False
    offset += 19
    if offset == len(lines):
        return allow_previous
    labels = ('repair initial selection empty no recommendation', 'closed catalog three items counts reconciled', 'spooler running eligible restart', 'audio stopped eligible start not restart', 'explorer irreversible honest no exact undo', 'spooler and audio collateral warnings present', 'transitional unexpected scope ineligible explicit reasons', 'case alias duplicate and missing ineligible', 'expired snapshot ineligible session timeout', 'unconsulted source ineligible', 'exact identity selection limits 1 to 3 enforced', 'explorer stopped start shell semantics', 'disabled service never eligible stopped or running', 'unknown unexpected incompatible startup types ineligible', 'closed eligible startup types preserved', 'explorer disabled startup type incompatible ineligible')
    if lines[offset:offset+17] != [f"PASS: {i:02d}/16 {label}" for i, label in enumerate(labels, 1)] + ['DESK-16A repair plan: 16 tests passed.']:
        return False
    offset += 17
    if offset == len(lines):
        return allow_previous
    labels = ('repair production closed catalog unknown refused', 'fixture scope and complete explorer identity required', 'dependencies and explorer identity in confirmation summary', 'unknown dependencies declared absence in confirmation', 'confirmation binds session digest principal scope expiry consumed', 'start stopped service verified undo stops it back', 'restart running service undo exact state no extra restart', 'explorer restart shell new process undo no exact honest', 'divergence before apply blocks without action', 'cancellation preserves applied and reconciles', 'indeterminate readback blocks without retry', 'one-shot apply and one-shot undo refuse replay', 'undo divergence blocks without action', 'dispose in progress callback deterministic no further callback', 'concurrent operation refused dispose during apply deterministic')
    if lines[offset:offset+16] != [f"PASS: {i:02d}/15 {label}" for i, label in enumerate(labels, 1)] + ['DESK-16B repair session fixture: 15 tests passed.']:
        return False
    offset += 16
    if offset == len(lines):
        return allow_previous
    labels = ('repair flow initial selection empty nothing pre-marked', 'central cards closed catalog opens flow others unavailable with reason', 'repair production prepared real catalog no execution in test', 'ineligible alias duplicate and outside catalog selection rejected with reason', 'repair prepare and confirmation panel bound to two minutes', 'confirmation summary action state warnings dependencies per item', 'repair confirm gesture issues bound confirmation once', 'confirmed subset only completes with monotonic progress', 'result before after honest state only no resolved claim', 'repair undo requires confirmed panel and refusal keeps undo', 'confirmed undo panel restores service state exactly once', 'explorer only applied offers no exact undo honestly', 'repair refusal means do not execute and preserves fixture', 'repair confirmation timeout expires without execution', 'repair cancellation partial reconciles and keeps undo', 'repair selection change warns undo lost explicitly', 'repair dispose during execution deterministic reconciles no undo')
    if lines[offset:offset+18] != [f"PASS: {i:02d}/17 {label}" for i, label in enumerate(labels, 1)] + ['DESK-16C repair selective flow: 17 tests passed.']:
        return False
    offset += 18
    if offset == len(lines):
        return allow_previous
    labels = ('inspection complete coverage twelve stable findings ok', 'stable ids source collection time and reason on every finding', 'declaration read only complementary no clean verdict', 'declared age thresholds attention above limit', 'age exactly at declared threshold still ok', 'unknown age never ok', 'defender flags off attention in normal mode', 'passive mode unknown context flags not evaluated', 'edr block mode unknown context not ok not failure', 'unknown mode unknown never healthy', 'wsc bad suspended and bitlocker off attention', 'wsc unknown unexpected bitlocker denied explicit', 'uac configured inactive attention', 'no sources consulted unavailable coverage never ok', 'partial coverage unconsulted sources unavailable', 'stale snapshot unknown counts reconciled', 'passive sec005 unknown never ok coverage partial', 'any unknown finding coverage never complete', 'known attention only still complete coverage')
    if lines[offset:offset+20] != [f"PASS: {i:02d}/19 {label}" for i, label in enumerate(labels, 1)] + ['DESK-17A security inspection model: 19 tests passed.']:
        return False
    offset += 20
    if offset == len(lines):
        return allow_previous
    labels = ('history minimized projection name severity state action', 'fixed documented source no personal path user process fields', 'empty consulted history is window fact not clean verdict', 'closed thirty day window boundary kept older excluded', 'limit fifty explicit truncation newest first', 'third party passive defender unavailable never no threats', 'unknown defender mode unavailable honest', 'denied source unavailable elevation never requested', 'missing source unavailable not empty history', 'invalid row partial explicit valid row kept', 'missing catalog identity partial name severity unknown not invented', 'duplicate catalog identity divergent partial first kept not last wins', 'path like threat name dropped minimized', 'closed state enum ambiguous action never guessed', 'cancellation before query cooperative', 'integral widths accepted valid family slash name kept not path', 'incomplete catalog identity partial declared name severity not invented', 'future row excluded unknown fields partial never consulted', 'slash path name dropped strict family format bang suffix kept', 'duplicate detection row partial single item not inflated')
    if lines[offset:offset+21] != [f"PASS: {i:02d}/20 {label}" for i, label in enumerate(labels, 1)] + ['DESK-17B defender detection history: 20 tests passed.']:
        return False
    offset += 21
    if offset == len(lines):
        return allow_previous
    labels = ('inspection explicit gesture only nothing collected on open', 'explicit run progress per source complete coverage', 'summary read only complementary coverage volatile guidance', 'no alerts never absence of threats verdict', 'alerts carry reason source time windows security guidance', 'forbidden texts absent no verdict score or threat action', 'empty history window fact not clean verdict', 'history item described past defender action no action offered', 'history unavailable honest never no detections', 'source failure partial unknown never ok', 'passive mode passed to history unknown context', 'cancellation publishes no partial result', 'volatile result cleared on close dispose idempotent', 'truncated history partial explicit limit', 'effective coverage includes dependent history never complete when unavailable', 'confirmation scope sources limits defender only history informed gesture', 'unconfirmed expired wrong scope confirmation collects nothing', 'active history detection alerts summary coverage never complete unknown action', 'inconsistent history snapshot downgraded partial never shown as fact', 'history accepted only with normal mode sampled same inspection', 'known active abandoned history alerts coverage never complete', 'inconsistent path identity history items hidden count alert single', 'confirmation one shot bound instance replay cross flow collect nothing', 'empty partial history declared source window limit coverage no threat conclusion', 'clear during run publishes nothing result expires stale empty coverage partial')
    if lines[offset:offset+26] != [f"PASS: {i:02d}/25 {label}" for i, label in enumerate(labels, 1)] + ['DESK-17C security inspection flow: 25 tests passed.']:
        return False
    offset += 26
    if offset == len(lines):
        return allow_previous
    labels = ('fixture nova versao completa sem autorizar acao', 'sem nova versao apenas cobertura completa', 'parcial indisponivel mesmo com candidata', 'versao publica nao atribuida sem consultar fonte', 'versao instalada desconhecida indisponivel', 'sem confirmacao fonte nao consultada', 'confirmacao forjada outra instancia ou canal nao consulta', 'confirmacao expirada e replay nao consultam', 'catalogo duplicado ambiguo indisponivel', 'falha de fonte indisponivel honesto', 'coleta expirada nunca sem nova versao', 'canal estavel ignora beta e beta considera', 'clear durante coleta nao publica resultado', 'retencao volatil cinco minutos e dispose deterministico')
    if lines[offset:offset+15] != [f"PASS: {i:02d}/14 {label}" for i, label in enumerate(labels, 1)] + ['DESK-18A update check flow: 14 tests passed.']:
        return False
    offset += 15
    if offset == len(lines):
        return allow_previous
    labels = ('fixture uri fixa oficial paginacao terminal vazia completa', 'sem pagina terminal vazia cobertura parcial nunca completa', 'limites agregados entradas e bytes indisponivel', 'rate limit simulado indisponivel motivo fechado', 'redirect status midia compressao recusados sem seguir', 'tamanho declarado divergente e utf8 invalido recusados', 'snapshot instavel entre paginas indisponivel sem cobertura', 'prazo dez segundos excedido indisponivel', 'cancelamento cooperativo propaga sem publicar', 'fluxo com fonte fixture declarada nova versao completa', 'fluxo parcial rate limit nunca sem nova versao', 'pagina acima do tamanho e json invalido recusados')
    if lines[offset:offset+13] != [f"PASS: {i:02d}/12 {label}" for i, label in enumerate(labels, 1)] + ['DESK-18B update fixture source: 12 tests passed.']:
        return False
    offset += 13
    if offset == len(lines):
        return allow_previous
    labels = ('initial unknown public version unassigned no source', 'scope consent channel validity one shot retention', 'no download install button captions', 'new version described discovery authorizes nothing', 'no new version complete fact no updated claim', 'partial unavailable unknown never no new version', 'stale result discarded no conclusion', 'future result discarded hidden', 'null result unknown no conclusion', 'result source channel collection volatile declared')
    if lines[offset:offset+11] != [f"PASS: {i:02d}/10 {label}" for i, label in enumerate(labels, 1)] + ['DESK-18C update check ui: 10 tests passed.']:
        return False
    offset += 11
    if offset == len(lines):
        return allow_previous
    labels = ('collector production live catalog closed honest', 'fixture complete collection maps catalog eligible with details', 'stopped proven absence canonical path start semantics disabled refused', 'unknown state or startup type never eligible', 'transitional known states complete fact never eligible', 'duplicate and case alias exact identity never eligible', 'unconsulted sources discard raw rows never eligible', 'explorer other user session or noncanonical path unknown never eligible', 'explorer incomplete absence and duplicate never eligible', 'stale or future collection expired never eligible', 'wrong scope failure cancellation collect nothing unavailable', 'unknown dependencies ineligible declared excess rows source invalid', 'explorer missing start instance future start ambiguity never eligible', 'explorer absent incomplete canonical path never eligible', 'duplicate dependencies unknown never eligible')
    if lines[offset:offset+16] != [f"PASS: {i:02d}/15 {label}" for i, label in enumerate(labels, 1)] + ['DESK-21C repair state collector fixture: 15 tests passed.']:
        return False
    offset += 16
    if offset == len(lines):
        return allow_previous
    labels = ('eligible old temp moved to quarantine nothing deleted', 'recent and non temp files untouched', 'quarantine manifest preserved for undo', 'undo restores exact files', 'recent temp skipped on recheck', 'size divergence skipped never moved', 'path traversal selection refused', 'undo traversal session refused')
    if lines[offset:offset+9] != [f"PASS: {i:02d}/08 {label}" for i, label in enumerate(labels, 1)] + ['DESK-24 safe cleanup quarantine: 8 tests passed.']:
        return False
    offset += 9
    if offset == len(lines):
        return allow_previous
    labels = ('startup production hkcu scope only', 'repair production closed catalog spooler audio explorer', 'elevated helper rejects outside catalog and action', 'service action direct rejects unknown service', 'repair store unknown identity never observed', 'explorer canonical path and current user identity', 'repair cards honest uac others unavailable', 'startup principal current user bound', 'dependent names scm format guard catalog still closed')
    if lines[offset:offset+10] != [f"PASS: {i:02d}/09 {label}" for i, label in enumerate(labels, 1)] + ['DESK-25 real startup repair boundaries: 9 tests passed.']:
        return False
    offset += 10
    if offset == len(lines):
        return allow_previous
    labels = ('newer official release selected', 'equal and older never selected no downgrade', 'draft ignored highest published wins', 'foreign download url refused', 'malformed asset digest refused', 'sha256sums parsed exact asset only', 'installed version manifest or beta build never dev', 'stable channel never offered prerelease', 'rc upgrades to stable or newer rc', 'anchor floor blocks replay invalid anchor refuses', 'stable informational accepted dev build rejected', 'reverify before execute tamper refused and deleted', 'empty malformed unknown installed unavailable')
    if lines[offset:offset+14] != [f"PASS: {i:02d}/13 {label}" for i, label in enumerate(labels, 1)] + ['DESK-26 real github updater boundaries: 13 tests passed.']:
        return False
    offset += 14
    if offset == len(lines):
        return allow_previous
    labels = ('closed cache categories scanned old files only', 'recent executable and unlisted names never candidates', 'cache selection moved to quarantine nothing deleted', 'recent executable and personal files untouched', 'cache quarantine manifest per category preserved', 'cache undo restores exact category files', 'cache traversal selection refused', 'unknown cache category refused', 'cache size divergence skipped never moved', 'cache undo traversal session refused')
    if lines[offset:offset+11] != [f"PASS: {i:02d}/10 {label}" for i, label in enumerate(labels, 1)] + ['DESK-27 expanded cache cleanup quarantine: 10 tests passed.']:
        return False
    offset += 11
    if offset == len(lines):
        return allow_previous
    labels = ('benign chosen file hashed no findings not clean verdict', 'mz executable disguised as document high risk', 'double extension document executable flagged', 'script download execute pattern suspected', 'financial bait name executable flagged', 'missing file unavailable never clean', 'flagged file quarantined reversible manifest preserved', 'quarantine undo restores exact file', 'hash divergence never quarantined', 'quarantine undo traversal session refused')
    if lines[offset:offset+11] != [f"PASS: {i:02d}/10 {label}" for i, label in enumerate(labels, 1)] + ['DESK-28 antivirus scan quarantine: 10 tests passed.']:
        return False
    offset += 11
    if offset == len(lines):
        return allow_previous
    labels = ('folder scan recursive risk extensions flagged counted', 'unlisted extension skipped truncation declared false', 'missing folder unavailable never clean', 'local signatures loaded invalid entries dropped', 'local signature hash match high risk', 'malformed signature file falls back embedded only', 'absent signature file embedded only', 'folder scan bounded truncation explicit partial', 'folder scan cancellation cooperative', 'folder flagged quarantine reversible reuse')
    if lines[offset:offset+11] != [f"PASS: {i:02d}/10 {label}" for i, label in enumerate(labels, 1)] + ['DESK-29 antivirus folder signatures: 10 tests passed.']:
        return False
    offset += 11
    if offset == len(lines):
        return allow_previous
    labels = ('flagged downloads file raises alert only', 'benign downloads file raises no alert', 'partial download never scanned or alerted', 'subfolder file outside watched top level', 'file outside downloads root never eligible', 'unlisted extension never eligible', 'missing file unavailable raises no alert', 'watcher starts only on existing downloads folder')
    if lines[offset:offset+9] != [f"PASS: {i:02d}/08 {label}" for i, label in enumerate(labels, 1)] + ['DESK-30 downloads monitor alert consent: 8 tests passed.']:
        return False
    offset += 9
    if offset == len(lines):
        return allow_previous
    labels = ('explorer protected never eligible', 'defender protected never eligible', 'system pid refused', 'own process refused', 'other session refused', 'chosen user process eligible identity', 'without consent nothing terminated or moved', 'consent state explicit')
    if lines[offset:offset+9] != [f"PASS: {i:02d}/08 {label}" for i, label in enumerate(labels, 1)] + ['DESK-31 active process consented quarantine: 8 tests passed.']:
        return False
    offset += 9
    if offset == len(lines):
        return allow_previous
    labels = ('yara like minimum strings matched case insensitive', 'yara like below minimum never flagged', 'yara like extension scope enforced', 'local rules loaded invalid entries dropped', 'malformed rules fall back embedded only', 'scheduled next run weekly day computed', 'scheduled task arguments fixed weekly flag only', 'scheduled config round trips local only', 'scheduled scan report only flagged file untouched', 'scheduled report local names flagged only')
    if lines[offset:offset+11] != [f"PASS: {i:02d}/10 {label}" for i, label in enumerate(labels, 1)] + ['DESK-32 antivirus yara rules scheduled scan: 10 tests passed.']:
        return False
    offset += 11
    if offset == len(lines):
        return allow_previous
    labels = ('snapshot versioned copies chosen folder originals untouched', 'snapshot manifest hashes verify', 'second snapshot versioned latest resolved', 'backup inside protected folder refused', 'restore without consent nothing changed', 'changed and deleted files detected against snapshot', 'ransom note and locked extension suspicious', 'consented restore recovers snapshot files', 'replaced file preserved before restore overwrite', 'retention keeps bounded own snapshots only')
    if lines[offset:offset+11] != [f"PASS: {i:02d}/10 {label}" for i, label in enumerate(labels, 1)] + ['DESK-33 ransomware versioned backup restore: 10 tests passed.']:
        return False
    offset += 11
    if offset == len(lines):
        return allow_previous
    labels = ('official https no signals never safe verdict', 'brand impersonation subdomain high risk', 'credentials in url real host after at sign', 'private ip http flagged', 'shortener hidden destination suspected', 'executable download link high risk', 'non web scheme never openable', 'punycode homograph suspected', 'bare official host analyzed as https', 'malformed url unavailable never openable')
    if lines[offset:offset+11] != [f"PASS: {i:02d}/10 {label}" for i, label in enumerate(labels, 1)] + ['DESK-34 safe url local analysis: 10 tests passed.']:
        return False
    offset += 11
    if offset == len(lines):
        return allow_previous
    labels = ('credentials url never openable', 'private 172 range complete boundary', 'link local and cgnat never openable', 'ipv6 loopback and unique local never openable', 'malformed signatures json warning not silent', 'malformed rules json warning not silent', 'invalid signature entries counted warning', 'config warnings shown in scan findings')
    if lines[offset:offset+9] != [f"PASS: {i:02d}/08 {label}" for i, label in enumerate(labels, 1)] + ['DESK-35 review fixes url json: 8 tests passed.']:
        return False
    offset += 9
    if offset == len(lines):
        return allow_previous
    labels = ('aligned authenticated email no signals never safe verdict', 'reply to divergent domain high risk', 'display name brand impersonation flagged', 'spf dmarc fail high risk', 'urgency password bait high risk', 'embedded phishing link analyzed locally', 'eml double extension attachment never extracted', 'macro attachment high risk', 'html attachment credential page flagged', 'non eml and empty unavailable never safe')
    if lines[offset:offset+11] != [f"PASS: {i:02d}/10 {label}" for i, label in enumerate(labels, 1)] + ['DESK-36 email attachment local analysis: 10 tests passed.']:
        return False
    offset += 11
    if offset == len(lines):
        return allow_previous
    labels = ('system scan chosen roots recursive flagged counted', 'system scan skipped entries bytes declared', 'missing system roots unavailable never clean', 'empty system roots unavailable never clean', 'own quarantine backup excluded never rescanned', 'system file limit truncation explicit partial', 'system entry limit truncation explicit partial', 'system byte limit truncation explicit partial', 'system scan progress reported final counts', 'system scan cancellation cooperative')
    if lines[offset:offset+11] != [f"PASS: {i:02d}/10 {label}" for i, label in enumerate(labels, 1)] + ['DESK-37 antivirus system scan bounded: 10 tests passed.']:
        return False
    offset += 11
    if offset == len(lines):
        return allow_previous
    labels = ('flagged realtime file alert only never moved', 'benign realtime file raises no alert', 'partial download never realtime eligible', 'own data excluded from realtime watch', 'recycle system folders excluded realtime', 'file outside watched roots never eligible', 'bounded queue dedupe saturation drop declared', 'logon task arguments fixed limited flag only', 'realtime config off by default round trips', 'alert record bounded oldest falls off')
    if lines[offset:offset+11] != [f"PASS: {i:02d}/10 {label}" for i, label in enumerate(labels, 1)] + ['DESK-38 realtime system monitor optional: 10 tests passed.']:
        return False
    offset += 11
    if offset == len(lines):
        return allow_previous
    labels = ('valid feed parsed version and signatures', 'invalid entry or schema rejects whole feed', 'oversized empty and bad version feed refused', 'newer feed stored atomically status visible', 'older feed downgrade refused previous kept', 'same version feed already updated kept', 'invalid feed update keeps previous no temp left', 'merge dedupes hash keeping strongest severity', 'feed signature matches scan flagged once', 'official feed url fixed absent status honest')
    if lines[offset:offset+11] != [f"PASS: {i:02d}/10 {label}" for i, label in enumerate(labels, 1)] + ['DESK-39 signature feed gesture update local: 10 tests passed.']:
        return False
    offset += 11
    if offset == len(lines):
        return allow_previous
    labels = ('valid sha256 lookup url fixed circl host only hash', 'invalid hash never builds lookup url', 'known file response conhecido never safe verdict', 'known malicious response high risk despite trust', 'not found response desconhecido never clean or malicious', 'hash mismatch response unavailable never presumed', 'malformed oversized response unavailable', 'error status response unavailable', 'file name source sanitized bounded', 'describe declares only hash sent file never sent')
    if lines[offset:offset+11] != [f"PASS: {i:02d}/10 {label}" for i, label in enumerate(labels, 1)] + ['DESK-40 network reputation hash only gesture: 10 tests passed.']:
        return False
    offset += 11
    if offset == len(lines):
        return allow_previous
    labels = ('notice off by default never checks on open', 'enabled checks only with known installed version', 'at most one check per day clock back never checks', 'newer candidate shows notice once', 'equal older missing malformed never shows', 'dismissed version never repeats newer still shows', 'prefs round trip invalid or oversized falls back off', 'prefs saved atomically local absent means off')
    if lines[offset:offset+9] != [f"PASS: {i:02d}/08 {label}" for i, label in enumerate(labels, 1)] + ['DESK-50 optional update notice popup: 8 tests passed.']:
        return False
    offset += 9
    if offset == len(lines):
        return allow_previous
    labels = ('quarantine manager lists antivirus item with origin', 'permanent delete without consent never deletes', 'quarantine manager restore path returns file', 'permanent delete rechecks hash diverged never deletes', 'permanent delete with consent removes only quarantined item', 'quarantine manager lists cleanup session', 'cleanup session permanent delete manifest files only', 'external backup destination inside protected folder refused', 'external backup same drive declared honestly', 'external backup snapshot created in dedicated subfolder', 'external backup restore preserves current differing file', 'quarantine entry description honest verdict origin')
    if lines[offset:offset+13] != [f"PASS: {i:02d}/12 {label}" for i, label in enumerate(labels, 1)] + ['DESK-53 quarantine manager external backup: 12 tests passed.']:
        return False
    offset += 13
    if offset == len(lines):
        return allow_previous
    labels = ('deep cleanup recursive known caches estimated per category', 'deep cleanup recent and executable files never candidates', 'browser cache skipped while browser open', 'deep cleanup moves selection to quarantine', 'deep cleanup undo restores nested paths', 'deep cleanup traversal refused', 'disk analyzer largest and exact duplicates report only', 'disk analyzer never deletes or moves', 'startup launcher recommendation explained', 'startup security protected never recommended disable', 'startup sync protected', 'startup machine entry read only here', 'startup unknown reviewed not auto disabled', 'antivirus hash exclusion active recorded', 'antivirus expired exclusion never applies', 'explorer context command quotes selected path', 'zip script entry inspected without extraction', 'scheduled scan daily system configurable', 'scheduled scan weekly folder remains compatible', 'guided repairs fixed catalog elevation declared', 'guided repairs arbitrary command refused', 'system cleanup recycle windows old report only', 'system scan reports recycle without offering deletion', 'quarantine retention without consent deletes nothing', 'antivirus coverage extensions and folder limits expanded')
    if lines[offset:offset+26] != [f"PASS: {i:02d}/25 {label}" for i, label in enumerate(labels, 1)] + ['DESK-54 advanced maintenance complete effective: 25 tests passed.']:
        return False
    offset += 26
    if offset == len(lines):
        return allow_previous
    labels = ('action history appends cleanup and repair events', 'action history loads recorded events in order', 'action history invalid lines counted never trusted', 'action history sanitizes category lengths controls negatives', 'action history json export declares unauthenticated local record', 'action history csv export quotes and guards formula injection', 'action history export creates new file never overwrites', 'action history export refuses non json csv extension', 'scheduled maintenance off by default absent config', 'scheduled maintenance invalid config falls back off', 'scheduled maintenance config round trips local only', 'scheduled maintenance task arguments fixed limited report flag', 'scheduled maintenance daily next run computed', 'scheduled maintenance report estimates cleanup and quarantine', 'scheduled maintenance report only never moves or deletes', 'scheduled maintenance records history with honest limit note')
    if lines[offset:offset+17] != [f"PASS: {i:02d}/16 {label}" for i, label in enumerate(labels, 1)] + ['DESK-57 action history scheduled maintenance: 16 tests passed.']:
        return False
    offset += 17
    if offset == len(lines):
        return allow_previous
    labels = ('forged system session dll outside category refused', 'blocked executable extension inside category refused', 'extension outside category allow list refused', 'legacy unsigned system manifest refused elevated undo', 'tampered quarantined content hash mismatch refused', 'base kind mismatch with category refused', 'valid schema2 system session restores inside category', 'installer package extension inside open category refused', 'extensionless file inside open category refused', 'alternate data stream name refused', 'junction component hardening refused target untouched', 'extra stored file inventory mismatch refused', 'hardlinked stored file refused shared object untouched', 'system session id closed format enforced', 'protected acl exact three ace policy enforced', 'forged user session executable outside cache refused')
    if lines[offset:offset+17] != [f"PASS: {i:02d}/16 {label}" for i, label in enumerate(labels, 1)] + ['DESK-62 system undo security: 16 tests passed.']:
        return False
    offset += 17
    if offset == len(lines):
        return allow_previous
    labels = ('journal written binding plan hash before manifest', 'structured outcome declares zero freed bytes in quarantine', 'journal only session recovers present items absent declared', 'journal manifest divergence refused nothing restored', 'hardlinked candidate refused shared object untouched', 'quarantine ceiling refuses whole operation nothing moved', 'listing beyond 512 sessions counted truncation declared', 'orphan session visible measured never restorable', 'interrupted journal session listed restorable', 'legacy system session purge only restore refused', 'system purge deletes verified session frees bytes', 'legacy session never restored elevated purge deletes', 'purge extra stored file inventory refused nothing deleted', 'partial purge preserves manifest and unlisted extras', 'cache journal schema2 tampered stored undo refused', 'tampered cache file stays quarantined never restored', 'system session id restore and legacy purge formats closed')
    if lines[offset:offset+18] != [f"PASS: {i:02d}/17 {label}" for i, label in enumerate(labels, 1)] + ['DESK-64 cleanup transactional quarantine: 17 tests passed.']:
        return False
    offset += 18
    if offset == len(lines):
        return allow_previous
    labels = ('versions listed newest first complete declared', 'chosen older version restored not only latest', 'version id closed format traversal refused', 'chosen version restore without consent refused', 'partial retention never prunes complete versions', 'complete retention keeps five complete plus newest partial', 'latest prefers complete over newer partial', 'unknown manifest version never listed or pruned', 'chosen partial version restores contained files', 'external chosen version listed and restored', 'external invalid version id refused', 'nonexistent version resolves null never invented')
    if lines[offset:offset+13] != [f"PASS: {i:02d}/12 {label}" for i, label in enumerate(labels, 1)] + ['DESK-65 backup choosable versions partial retention: 12 tests passed.']:
        return False
    offset += 13
    if offset == len(lines):
        return allow_previous
    labels = ('concordant WSC good and Defender normal active fresh is Protegido', 'adverse Defender flag downgrades WSC good to attention never Protegido', 'Defender ages above declared thresholds adverse at threshold concordant', 'adverse WSC is attention even with concordant or missing Defender', 'missing Defender or unknown WSC is explicit unknown never Protegido', 'unknown Defender flag age or mode is explicit unknown', 'passive Defender unconfirmed principal is unknown flags not evaluated', 'stale or future Defender snapshot unknown boundary fresh concordant', 'known adverse wins over unknown still never Protegido', 'closed wire names for renderer display only', 'exhaustive sweep Protegido only when every signal agrees', 'regression WSC good alone no longer shows Protegido')
    if lines[offset:offset+13] != [f"PASS: {i:02d}/12 {label}" for i, label in enumerate(labels, 1)] + ['DESK-71 protection state defender concordance: 12 tests passed.']:
        return False
    offset += 13
    if offset == len(lines):
        return allow_previous
    labels = ('protected antivirus HKCU disable blocked in plan', 'protected sync HKCU disable blocked in plan', 'unprotected HKCU entry remains eligible', 'protected entry re-enable remains eligible', 'forged plan protected disable refused session nothing written', 'protected catalog and impact labelled category not measured', 'repair exit zero alone completed without proof never verified', 'network reset awaits restart declared', 'sfc verified only on tool verdict phrase unknown stays unproven', 'dism check verified only no corruption phrase', 'service repair post condition confirmed or failure', 'helper exit codes and locale independent service state')
    if lines[offset:offset+13] != [f"PASS: {i:02d}/12 {label}" for i, label in enumerate(labels, 1)] + ['DESK-66 startup protected repair proof: 12 tests passed.']:
        return False
    offset += 13
    if offset == len(lines):
        return allow_previous
    labels = ('first instance acquires the guard', 'second instance is refused while first lives', 'second instance signals the existing window to come forward', 'guard is reacquirable after the first instance exits', 'atomic write creates the target with exact content', 'planted fixed-name temp is never used or overwritten', 'atomic write overwrites with exact new content', 'no unpredictable temp is left behind after success', 'concurrent atomic writes never mix contents', 'concurrent atomic writes leave no temp behind')
    if lines[offset:offset+11] != [f"PASS: {i:02d}/10 {label}" for i, label in enumerate(labels, 1)] + ['DESK-68 single instance atomic temp: 10 tests passed.']:
        return False
    offset += 11
    if offset == len(lines):
        return allow_previous
    labels = ('closed log name catalog id valid stamp only', 'count cap keeps current oldest plus newest predictable', 'byte cap keeps newest within eight mebibytes', 'current log never deleted even above byte cap', 'foreign and folder log untouched partial declared', 'junction log directory refused target untouched', 'junction with log name skipped target untouched', 'readonly overflow partial honest others removed', 'same second write never overwrites closed suffix name', 'missing directory ok describe honest repair unaffected')
    return lines[offset:] == [f"PASS: {i:02d}/10 {label}" for i, label in enumerate(labels, 1)] + ['DESK-71 repair log retention: 10 tests passed.']


def git_value(root, *args):
    code, out, err = run(root, ["git", *args])
    if code != 0:
        raise RuntimeError("Git: " + (err.strip() or "comando indisponivel"))
    return out.strip()


def validate(root, powershell, allow_bypass=False):
    branch = git_value(root, "branch", "--show-current")
    base = git_value(root, "rev-parse", "HEAD")
    if not branch:
        raise RuntimeError("HEAD destacado; selecione uma branch.")
    before = git_value(root, "status", "--porcelain", "--untracked-files=all")
    inputs_before = fingerprint(root)
    steps = []
    py = sys.executable
    steps.append(record(root, "python_tests", [py, "-m", "unittest", "discover", "-s", "tests", "-p", "test_*.py"], python_tests_ok,
                        timeout=PYTHON_TEST_TIMEOUT))
    desktop_digest = None
    bundle_digest = None
    service_digest = None
    if (root / "desktop/SentinelCore.Desktop/SentinelCore.Desktop.csproj").is_file():
        if not shutil.which("dotnet"):
            steps.append(blocked("desktop_build", "SDK .NET 10 indisponivel."))
        else:
            steps.append(record(root, "desktop_build", [py, "tools/build_desktop.py"],
                                lambda o, e: "DESKTOP_BUILD_OK" in o.splitlines()
                                and desktop_bundle_hash(root) is not None))
            if steps[-1]["status"] == "aprovado":
                desktop_digest = hashlib.sha256((root / DESKTOP_EXE).read_bytes()).hexdigest()
                bundle_digest = desktop_bundle_hash(root)
        desktop_build_ok = steps[-1]["status"] == "aprovado"
        if desktop_build_ok:
            steps.append(record(root, "desktop_reproducibility", [py, "tools/check_desktop_build.py"],
                                desktop_repro_ok, timeout=DESKTOP_REPRO_TIMEOUT))
        else:
            steps.append(blocked("desktop_reproducibility", "Build desktop nao aprovado."))
        native_project = "desktop/SentinelCore.ReadTests/SentinelCore.ReadTests.csproj"
        service_present = (root / SERVICE_PROJECT).is_file()
        if service_present:
            if not desktop_build_ok or not (root / native_project).is_file():
                steps.append(blocked("service_lab_build", "Pre-requisitos de build ausentes."))
            else:
                def verify_service(out, err):
                    digest = service_build_digest(out, err)
                    return (digest is not None and digest == service_bundle_hash(root)
                            and digest == service_bundle_hash(root, copied=True))
                step = record(root, "service_lab_build", [py, "tools/check_service_lab_build.py"],
                              verify_service, timeout=SERVICE_BUILD_TIMEOUT)
                steps.append(step)
                if step["status"] == "aprovado":
                    service_digest = service_build_digest(step["stdout"], step["stderr"])
        if not (root / native_project).is_file():
            steps.append(blocked("desktop_read_tests", "Projeto de testes C# ausente."))
        elif not desktop_build_ok or (service_present and service_digest is None):
            steps.append(blocked("desktop_read_tests", "Build desktop ou ServiceLab nao aprovado."))
        else:
            command = ["dotnet", "run", "--project", native_project, "-c", "Release", "--no-launch-profile"]
            if service_present:
                command.append("--no-build")
            steps.append(record_read_tests(root, command))
    if service_digest is not None and (service_bundle_hash(root) != service_digest
                                       or service_bundle_hash(root, copied=True) != service_digest):
        steps.append(blocked("service_lab_artifact_context", "Pacote ServiceLab mudou apos o build."))
    if bundle_digest is not None and desktop_bundle_hash(root) != bundle_digest:
        steps.append(blocked("desktop_artifact_context", "Pacote desktop mudou apos o build."))
    after = git_value(root, "status", "--porcelain", "--untracked-files=all")
    if git_value(root, "rev-parse", "HEAD") != base or git_value(root, "branch", "--show-current") != branch:
        steps.append(blocked("git_context", "Branch ou HEAD mudou durante os testes."))
    inputs_after = fingerprint(root)
    if inputs_before != inputs_after:
        steps.append(blocked("technical_context", "Arquivos tecnicos mudaram durante a validacao."))
    technical_digest = fingerprint(root, include_generated=True)
    status = "falhou" if any(s["status"] == "falhou" for s in steps) else (
        "bloqueado" if any(s["status"] == "bloqueado" for s in steps) else "aprovado")
    digest = None
    return dict(schema=2, data_utc=dt.datetime.now(dt.timezone.utc).isoformat(),
                branch=branch, base_commit=base, status=status, git_antes=before,
                git_depois=after, sha256_stationcare=digest, sha256_tecnico=technical_digest,
                sha256_desktop=desktop_digest, sha256_desktop_bundle=bundle_digest,
                sha256_service_lab_bundle=service_digest,
                sha256_entradas_antes=inputs_before, sha256_entradas_depois=inputs_after,
                bypass_processo=allow_bypass,
                etapas=steps, homologacao_funcional="nao executada")


def report_counts(result):
    """Count approved tests in memory for the context generator; no second report."""
    counts = {"Python": 0, "C#": 0}
    for step in result["etapas"]:
        name = step["id"]
        if step["status"] == "aprovado":
            count, group = None, None
            if name == "python_tests":
                group = "Python"
                matches = re.findall(r"(?m)^Ran ([1-9][0-9]*) tests? in ", step.get("stdout", "") + "\n" + step.get("stderr", ""))
                if len(matches) == 1:
                    count = int(matches[0])
            elif name == "desktop_read_tests":
                group = "C#"
                if native_read_tests_ok(step.get("stdout", ""), step.get("stderr", ""), allow_previous=True):
                    count = sum(int(n) for n in re.findall(r"(?m)^(?:DESK-[^\r\n]+|FND-07A Defender|SVC-01B monitoring lab|SVC-01C host lifecycle lab|SVC-01D/E process lifecycle lab|SVC-03A/B service read identity lab|SVC-03C/05I/01F service composition lab|SVC-01G/02H dedicated service lab|SVC-05J physical checkpoint fixture|SVC-02A machine metric rules|SVC-02B machine collector lab|SVC-05A monitoring history lab|SVC-06A monitoring policy|SVC-02C monitoring session lab|SVC-05B monitoring archive lab|SVC-06B monitoring settings lab|SVC-05C monitoring checkpoint lab|SVC-02D monitoring recovery lab|SVC-06C monitoring policy limits|SVC-02E machine provider|SVC-02F provider composition lab|SVC-05E checkpoint publication lab|PROT-03B signature primitive lab|PROT-04C/D file integrity|PROT-04E/F file signature|PROT-04G/H signer details|PROT-04I/J/K/L catalog foundation|PROT-04J/L local icons|PROT-04K/L bounded resolution and hash|PROT-04M-A batch planning|PROT-04M-B batch execution|UPD-01A/B release catalogue|UPD-02 transport lab|UPD-03 manifest lab|UPD-02B HTTPS candidate|UPD-03B trust checkpoint lab|SVC-05G/H storage recovery lab|DESK-24 safe cleanup quarantine|DESK-25 real startup repair boundaries|DESK-26 real github updater boundaries|DESK-27 expanded cache cleanup quarantine|DESK-28 antivirus scan quarantine|DESK-29 antivirus folder signatures|DESK-30 downloads monitor alert consent|DESK-31 active process consented quarantine|DESK-32 antivirus yara rules scheduled scan|DESK-33 ransomware versioned backup restore|DESK-34 safe url local analysis|DESK-35 review fixes url json|DESK-36 email attachment local analysis|DESK-37 antivirus system scan bounded|DESK-38 realtime system monitor optional|DESK-39 signature feed gesture update local|DESK-40 network reputation hash only gesture|DESK-50 optional update notice popup|DESK-53 quarantine manager external backup|DESK-54 advanced maintenance complete effective|DESK-57 action history scheduled maintenance|DESK-65 backup choosable versions partial retention): ([0-9]+) tests passed\.$", step["stdout"]))
            if group is not None:
                if count is None:
                    counts[group] = None
                elif counts[group] is not None:
                    counts[group] += count
    return dict(etapas_aprovadas=sum(s["status"] == "aprovado" for s in result["etapas"]),
                etapas_total=len(result["etapas"]), testes_em_etapas_aprovadas=counts,
                testes_total_aprovados=sum(counts.values()) if None not in counts.values() else None)


def write_report(target, result):
    # Keep the original schema 2 and all captured output; hash the actual on-disk bytes.
    payload = (json.dumps(result, indent=2, ensure_ascii=False) + "\n").encode("utf-8")
    if target.resolve() != target or target.with_suffix(".tmp").resolve() != target.with_suffix(".tmp"):
        raise RuntimeError("Caminho de relatorio redirecionado.")
    tmp = target.with_suffix(".tmp")
    tmp.write_bytes(payload)
    tmp.replace(target)


def main():
    cli = argparse.ArgumentParser(description=__doc__)
    cli.add_argument("--permitir-bypass", action="store_true", help="Bypass apenas no processo dos testes PS; nao altera GPO.")
    args = cli.parse_args()
    try:
        result = validate(ROOT, shutil.which("powershell.exe"), args.permitir_bypass)
        target = ROOT / "relatorios" / "desenvolvimento" / "validacao.json"
        target.parent.mkdir(parents=True, exist_ok=True)
        write_report(target, result)
    except (RuntimeError, OSError) as exc:
        safe_print("Validacao interrompida: " + str(exc), file=sys.stderr)
        return 2
    for step in result["etapas"]:
        safe_print(f'{step["status"].upper()}: {step["id"]}')
        if step["status"] != "aprovado":
            safe_print(step.get("motivo") or (step.get("stdout", "") + step.get("stderr", "")).strip())
    safe_print("Resultado tecnico: " + result["status"])
    safe_print("Relatorio: relatorios/desenvolvimento/validacao.json")
    safe_print("Homologacao funcional: nao executada")
    return {"aprovado": 0, "falhou": 1, "bloqueado": 2}[result["status"]]


if __name__ == "__main__":
    sys.exit(main())

