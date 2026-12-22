"""Private lab transfer only: bind the tested bundle to a reviewed report.

No execution, extraction, installation, trust in archive-supplied hashes or ACL changes.
"""
import argparse
import hashlib
import json
import os
from pathlib import Path, PureWindowsPath
import re
import stat
import sys
import zipfile

from contexto_integridade import (SERVICE_OUTPUT, SERVICE_REQUIRED, fingerprint,
                                 safe_file, service_bundle_hash)
from validar_projeto import (PS_TESTS, git_value, native_read_tests_ok,
                            python_tests_ok, service_build_digest)

ROOT = Path(__file__).resolve().parents[1]
REPORT = 'relatorios/desenvolvimento/validacao.json'
OUTPUT = 'relatorios/desenvolvimento/ServiceLab-transfer.zip'
MANIFEST = 'manifest.json'
MAX_FILES = 512
MAX_BYTES = 64 * 1024 * 1024
MAX_ARCHIVE = MAX_BYTES + 1024 * 1024
STAGES = ('build_reproducibility', 'build', 'pscheck', 'powershell_51', 'parser',
          *PS_TESTS, 'python_tests', 'desktop_build', 'desktop_reproducibility',
          'service_lab_build', 'desktop_read_tests')


def sha(raw):
    return hashlib.sha256(raw).hexdigest()


def digest_value(value):
    if not isinstance(value, str) or not re.fullmatch('[0-9a-f]{64}', value):
        raise ValueError('SHA-256 invalido')
    return value


def strict_json(raw):
    def pairs(items):
        result = {}
        for key, val in items:
            if key in result:
                raise ValueError('Campo JSON duplicado')
            result[key] = val
        return result
    return json.loads(raw, object_pairs_hook=pairs)


def local_context(root, report_hash):
    digest_value(report_hash)
    path = safe_file(root, REPORT)
    if path is None or path.stat().st_size > 20_000_000:
        raise ValueError('Relatorio integral ausente ou excessivo')
    raw = path.read_bytes()
    if len(raw) > 20_000_000 or sha(raw) != report_hash:
        raise ValueError('SHA-256 do relatorio divergente')
    report = strict_json(raw)
    if (not isinstance(report, dict) or report.get('schema') != 2
            or report.get('tipo') == 'resumo' or report.get('status') != 'aprovado'
            or not isinstance(report.get('etapas'), list)):
        raise ValueError('Relatorio integral nao aprovado')
    stages = report['etapas']
    if (not all(isinstance(s, dict) and s.get('status') == 'aprovado'
                and type(s.get('codigo_saida')) is int and s['codigo_saida'] == 0
                and isinstance(s.get('stdout'), str) and isinstance(s.get('stderr'), str)
                for s in stages) or tuple(s.get('id') for s in stages) != STAGES):
        raise ValueError('Ledger incompleto ou divergente')
    ledger = {s['id']: (s['stdout'], s['stderr']) for s in stages}
    expected = digest_value(report.get('sha256_service_lab_bundle'))
    if (service_build_digest(*ledger['service_lab_build']) != expected
            or not native_read_tests_ok(*ledger['desktop_read_tests'])
            or not python_tests_ok(*ledger['python_tests'])):
        raise ValueError('Evidencia de build ou testes divergente')
    branch = git_value(root, 'branch', '--show-current')
    commit = git_value(root, 'rev-parse', 'HEAD')
    status = git_value(root, 'status', '--porcelain', '--untracked-files=all')
    inputs = fingerprint(root)
    if (not branch or report.get('branch') != branch or report.get('base_commit') != commit
            or report.get('git_antes') != report.get('git_depois') or report.get('git_depois') != status
            or report.get('sha256_entradas_antes') != inputs or report.get('sha256_entradas_depois') != inputs
            or report.get('sha256_tecnico') != fingerprint(root, include_generated=True)
            or service_bundle_hash(root) != expected or service_bundle_hash(root, copied=True) != expected):
        raise ValueError('Base, entradas ou pacote divergente; revalidar')
    return expected


def valid_name(name):
    parts = name.split('/')
    reserved = {'CON', 'PRN', 'AUX', 'NUL', *(f'COM{i}' for i in range(1, 10)),
                *(f'LPT{i}' for i in range(1, 10))}
    if (len(name) > 240 or any(not re.fullmatch(r'[A-Za-z0-9_][A-Za-z0-9_.-]{0,99}', p)
                              or p.endswith('.') or p.split('.')[0].upper() in reserved for p in parts)):
        raise ValueError('Nome de arquivo nao permitido')
    return parts


def check_names(names):
    if not SERVICE_REQUIRED <= set(names) or len(names) > MAX_FILES:
        raise ValueError('Pacote incompleto ou excessivo')
    files, dirs = set(), {}
    for name in names:
        parts = valid_name(name)
        key = name.lower()
        if key in files:
            raise ValueError('Nome duplicado')
        files.add(key)
        for i in range(1, len(parts)):
            parent = '/'.join(parts[:i])
            if dirs.setdefault(parent.lower(), parent) != parent:
                raise ValueError('Diretorio ambiguo')
    if files & dirs.keys():
        raise ValueError('Conflito arquivo/diretorio')


def bundle_digest(entries):
    check_names(list(entries))
    digest = hashlib.sha256()
    # Same component-wise, case-insensitive ordering as WindowsPath in the report.
    for name in sorted(entries, key=PureWindowsPath):
        digest.update((name + '\0' + sha(entries[name]) + '\n').encode('utf-8'))
    return digest.hexdigest()


def read_bundle(root):
    return read_directory(root / SERVICE_OUTPUT)


def read_directory(directory):
    if directory.resolve() != directory or not directory.is_dir():
        raise ValueError('Diretorio do pacote ausente ou indireto')
    if getattr(directory.lstat(), 'st_file_attributes', 0) & 0x400:
        raise ValueError('Reparse no diretorio do pacote')
    entries = {}
    total = 0
    for here, dirs, files in os.walk(directory, followlinks=False):
        parent = Path(here)
        for name in dirs + files:
            p = parent / name
            if p.is_symlink() or p.resolve() != p or getattr(p.lstat(), 'st_file_attributes', 0) & 0x400:
                raise ValueError('Link/reparse no pacote')
        for name in files:
            p = parent / name
            if not p.is_file() or len(entries) >= MAX_FILES or p.stat().st_size > MAX_BYTES - total:
                raise ValueError('Arquivo invalido ou pacote excessivo')
            with p.open('rb') as stream:
                data = stream.read(MAX_BYTES - total + 1)
            total += len(data)
            if total > MAX_BYTES:
                raise ValueError('Pacote excessivo')
            entries[p.relative_to(directory).as_posix()] = data
    check_names(list(entries))
    return entries


def verify_archive(path, expected_bundle, expected_report):
    digest_value(expected_bundle)
    digest_value(expected_report)
    path = Path(path)
    if not path.is_file() or path.stat().st_size > MAX_ARCHIVE:
        raise ValueError('ZIP ausente ou excessivo')
    with zipfile.ZipFile(path) as archive:
        infos = archive.infolist()
        names = [i.filename for i in infos]
        if len(infos) > MAX_FILES + 1 or len(names) != len(set(names)) or names.count(MANIFEST) != 1:
            raise ValueError('Inventario ZIP invalido')
        for info in infos:
            if (info.orig_filename != info.filename or info.is_dir() or info.flag_bits & 1
                    or info.compress_type != zipfile.ZIP_STORED
                    or stat.S_IFMT(info.external_attr >> 16) not in (0, stat.S_IFREG)
                    or info.file_size != info.compress_size):
                raise ValueError('Entrada ZIP nao permitida')
        if (archive.getinfo(MANIFEST).file_size > 4096
                or sum(i.file_size for i in infos if i.filename != MANIFEST) > MAX_BYTES
                or any(n != MANIFEST and not n.startswith('bundle/') for n in names)):
            raise ValueError('Limites ou estrutura ZIP invalidos')
        payload_names = [n[len('bundle/'):] for n in names if n != MANIFEST]
        check_names(payload_names)
        check_manifest(archive.read(MANIFEST), expected_bundle, expected_report)
        entries = {name: archive.read('bundle/' + name) for name in payload_names}
        if bundle_digest(entries) != expected_bundle:
            raise ValueError('Bytes do pacote divergentes')
        return len(entries)


def check_manifest(raw, expected_bundle, expected_report):
    manifest = strict_json(raw)
    expected = {'schema': 1, 'purpose': 'private-service-lab-transfer',
                'report_sha256': expected_report, 'bundle_sha256': expected_bundle}
    if manifest != expected or type(manifest.get('schema')) is not int:
        raise ValueError('Manifesto divergente da evidencia externa')


def verify_extracted(path, expected_bundle, expected_report):
    """Verify a manually extracted private copy; never extract or execute it."""
    digest_value(expected_bundle)
    digest_value(expected_report)
    root = Path(os.path.abspath(path))
    if root.resolve() != root or not root.is_dir() or getattr(root.lstat(), 'st_file_attributes', 0) & 0x400:
        raise ValueError('Diretorio extraido invalido')
    if {p.name for p in root.iterdir()} != {MANIFEST, 'bundle'}:
        raise ValueError('Estrutura extraida invalida')
    manifest = safe_file(root, MANIFEST)
    if manifest is None or getattr(manifest.lstat(), 'st_file_attributes', 0) & 0x400 or manifest.stat().st_size > 4096:
        raise ValueError('Manifesto extraido invalido')
    with manifest.open('rb') as stream:
        raw = stream.read(4097)
    if len(raw) > 4096:
        raise ValueError('Manifesto excessivo')
    check_manifest(raw, expected_bundle, expected_report)
    entries = read_directory(root / 'bundle')
    if bundle_digest(entries) != expected_bundle:
        raise ValueError('Bytes extraidos divergentes')
    return len(entries)


def export(root, report_hash):
    root = Path(root).resolve()
    expected = local_context(root, report_hash)
    entries = read_bundle(root)
    if bundle_digest(entries) != expected:
        raise ValueError('Bytes do pacote divergentes')
    output = root / OUTPUT
    if output.parent.resolve() != output.parent or not output.parent.is_dir():
        raise ValueError('Diretorio de destino invalido')
    # Exclusive creation; never overwrite another package. Only remove our failed output.
    handle = output.open('xb')
    try:
        with handle:
            with zipfile.ZipFile(handle, 'w', compression=zipfile.ZIP_STORED) as archive:
                archive.writestr(MANIFEST, json.dumps({'schema': 1, 'purpose': 'private-service-lab-transfer',
                    'report_sha256': report_hash, 'bundle_sha256': expected}, sort_keys=True))
                for name, data in entries.items():
                    archive.writestr('bundle/' + name, data)
        count = verify_archive(output, expected, report_hash)
        if local_context(root, report_hash) != expected:
            raise ValueError('Contexto mudou durante exportacao')
        return output, expected, count
    except BaseException:
        output.unlink()
        raise


def main():
    parser = argparse.ArgumentParser(description=__doc__)
    commands = parser.add_subparsers(dest='command', required=True)
    create = commands.add_parser('export')
    create.add_argument('--report-sha256', required=True)
    for mode in ('verify', 'verify-extracted'):
        verify = commands.add_parser(mode)
        verify.add_argument('path', type=Path)
        verify.add_argument('--report-sha256', required=True)
        verify.add_argument('--bundle-sha256', required=True)
    args = parser.parse_args()
    try:
        if args.command == 'export':
            path, bundle, count = export(ROOT, args.report_sha256)
            print('ZIP=' + str(path))
            print('BUNDLE_SHA256=' + bundle)
        elif args.command == 'verify':
            count = verify_archive(args.path, args.bundle_sha256, args.report_sha256)
        else:
            count = verify_extracted(args.path, args.bundle_sha256, args.report_sha256)
        print('REPORT_SHA256=' + args.report_sha256)
        print('FILES=' + str(count))
        print('SERVICE_LAB_TRANSFER_OK')
        return 0
    except (OSError, RuntimeError, ValueError, zipfile.BadZipFile) as exc:
        print(str(exc), file=sys.stderr)
        return 1


if __name__ == '__main__':
    sys.exit(main())
