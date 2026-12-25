"""Plan uninstall/update from the closed installer manifest; fixture/local only.

DESK-19C: uninstall may remove only files listed in the installer manifest
whose size and SHA-256 still match; modified manifest files and every
non-manifest file (user data) are preserved and reported, never deleted.
Update planning compares declared versions vX.Y.Z[-beta.N]: a lower
candidate is refused as downgrade (never silent), equal is a declared
no-op, unknown/unassigned versions refuse planning. Applying anything is
restricted to a local fixture directory carrying the fixture marker and an
explicit flag; nothing is downloaded, installed for real, signed or
published here. The real Inno Setup uninstall/update run remains a later
Windows step under its own gate.
"""
import argparse
import hashlib
import json
from pathlib import Path
import re
import sys

from installer_user import DESTINATION, FORBIDDEN, SAFE_PATH, UNINSTALL_KEY
from package_desktop_private import WEBVIEW2, checked_path

FIXTURE_MARKER = '.sentinelcore-fixture-local'
DATA_PRESERVED = ('%LOCALAPPDATA%\\SentinelCore', 'arquivos fora do manifesto')
VERSION = re.compile(r'v(0|[1-9][0-9]*)\.(0|[1-9][0-9]*)\.(0|[1-9][0-9]*)'
                     r'(?:-(beta|rc)\.([1-9][0-9]*))?')


def parse_version(text):
    """Closed version vX.Y.Z[-beta.N]; release outranks its betas."""
    if not isinstance(text, str):
        return None
    match = VERSION.fullmatch(text)
    if not match:
        return None
    major, minor, patch, stage, number = match.groups()
    rank = {'beta': 0, 'rc': 1}.get(stage, 2)
    return (int(major), int(minor), int(patch),
            (rank, int(number) if number else 0))


def load_manifest(path):
    """Validate the closed installer manifest declarations; return it."""
    path = Path(path)
    checked_path(path)
    manifest = json.loads(path.read_text(encoding='utf-8'))
    if (manifest.get('schema') != 1
            or manifest.get('status') not in {'candidate_unsigned_not_published', 'beta_unsigned_public'}
            or manifest.get('scope') != 'per_user_no_admin'
            or manifest.get('destination') != DESTINATION
            or manifest.get('uninstall_entry') != UNINSTALL_KEY
            or manifest.get('webview2_runtime') != WEBVIEW2
            or manifest.get('forbidden') != {name: False for name in FORBIDDEN}):
        raise ValueError('Installer manifest declarations not accepted')
    files = manifest.get('files')
    if not isinstance(files, list) or not files:
        raise ValueError('Installer manifest lacks closed file list')
    seen = set()
    for entry in files:
        name = entry.get('path')
        if (not isinstance(name, str) or not SAFE_PATH.fullmatch(name)
                or '..' in name.split('/') or name in seen
                or not isinstance(entry.get('size'), int) or entry['size'] < 0
                or not re.fullmatch(r'[0-9a-f]{64}', str(entry.get('sha256')))):
            raise ValueError('Installer manifest file entry not closed: ' + str(name))
        seen.add(name)
    if 'SentinelCore.exe' not in seen:
        raise ValueError('Installer manifest lacks SentinelCore.exe')
    version = manifest.get('version')
    if version is not None and parse_version(version) is None:
        raise ValueError('Installer manifest version not closed: ' + str(version))
    return manifest


def _inventory(root):
    root = Path(root)
    checked_path(root)
    if root.is_symlink() or not root.is_dir():
        raise ValueError('Fixture root is not a plain directory')
    found = {}
    for path in sorted(root.rglob('*')):
        relative = path.relative_to(root).as_posix()
        if path.is_symlink():
            raise ValueError('Symlink refused in fixture root: ' + relative)
        if path.is_file():
            found[relative] = path
    return found


def plan_uninstall(root, manifest):
    """Classify every file: remove only intact manifest files, preserve rest."""
    found = _inventory(root)
    listed = {entry['path']: entry for entry in manifest['files']}
    remove, preserved, missing = [], [], []
    for name, entry in sorted(listed.items()):
        path = found.get(name)
        if path is None:
            missing.append(name)
            continue
        data = path.read_bytes()
        if len(data) == entry['size'] and hashlib.sha256(data).hexdigest() == entry['sha256']:
            remove.append(name)
        else:
            preserved.append({'path': name, 'reason': 'modificado-apos-instalacao'})
    for name in sorted(set(found) - set(listed) - {FIXTURE_MARKER}):
        preserved.append({'path': name, 'reason': 'fora-do-manifesto-dado-preservado'})
    return {
        'action': 'uninstall',
        'remove_only_manifest': remove,
        'preserved': preserved,
        'missing': missing,
        'shortcuts_removed': ['start_menu', 'desktop_se_criado'],
        'uninstall_entry_removed': UNINSTALL_KEY,
        'data_preserved': list(DATA_PRESERVED),
        'complete': not preserved and not missing,
    }


def apply_uninstall_fixture(root, manifest):
    """Apply the plan only inside a marked local fixture directory."""
    root = Path(root)
    if not (root / FIXTURE_MARKER).is_file():
        raise ValueError('Refused: fixture marker absent; real uninstall is a Windows gate')
    plan = plan_uninstall(root, manifest)
    for name in plan['remove_only_manifest']:
        root.joinpath(*name.split('/')).unlink()
    for directory in sorted((p for p in root.rglob('*') if p.is_dir()),
                            key=lambda p: len(p.parts), reverse=True):
        try:
            directory.rmdir()
        except OSError:
            pass  # preserved data keeps its directory
    return plan


def plan_update(installed, candidate):
    """Update only forward; downgrade refused, equal declared, unknown refused."""
    current = parse_version(installed.get('version'))
    offered = parse_version(candidate.get('version'))
    if current is None or offered is None:
        return {'action': 'update', 'decision': 'recusado',
                'reason': 'versao-desconhecida-ou-nao-atribuida',
                'installed': installed.get('version'),
                'candidate': candidate.get('version')}
    if offered < current:
        return {'action': 'update', 'decision': 'recusado',
                'reason': 'downgrade-nunca-silencioso',
                'installed': installed['version'],
                'candidate': candidate['version']}
    if offered == current:
        return {'action': 'update', 'decision': 'sem-acao',
                'reason': 'mesma-versao-declarada',
                'installed': installed['version'],
                'candidate': candidate['version']}
    before = {e['path']: e['sha256'] for e in installed['files']}
    after = {e['path']: e['sha256'] for e in candidate['files']}
    return {
        'action': 'update', 'decision': 'atualizar',
        'reason': 'candidata-maior-que-instalada',
        'installed': installed['version'], 'candidate': candidate['version'],
        'add': sorted(set(after) - set(before)),
        'replace': sorted(name for name in set(before) & set(after)
                          if before[name] != after[name]),
        'remove_only_manifest': sorted(set(before) - set(after)),
        'data_preserved': list(DATA_PRESERVED),
    }


def main(argv=None):
    parser = argparse.ArgumentParser(description=__doc__)
    parser.add_argument('--manifesto', help='Closed installer manifest (installed).')
    parser.add_argument('--candidato', help='Candidate manifest for update planning.')
    parser.add_argument('--raiz-fixture', help='Local fixture install directory.')
    parser.add_argument('--planejar-local', action='store_true',
                        help='Plan only; never remove, download, install or publish.')
    parser.add_argument('--aplicar-fixture-local', action='store_true',
                        help='Apply uninstall inside a marked local fixture only.')
    args = parser.parse_args(argv)
    if not args.manifesto or not (args.planejar_local or args.aplicar_fixture_local):
        print('Bloqueado: exige --manifesto e --planejar-local ou '
              '--aplicar-fixture-local.', file=sys.stderr)
        return 2
    try:
        manifest = load_manifest(args.manifesto)
        if args.candidato:
            plan = plan_update(manifest, load_manifest(args.candidato))
        elif args.raiz_fixture and args.aplicar_fixture_local:
            plan = apply_uninstall_fixture(args.raiz_fixture, manifest)
        elif args.raiz_fixture:
            plan = plan_uninstall(args.raiz_fixture, manifest)
        else:
            print('Bloqueado: informe --raiz-fixture ou --candidato.', file=sys.stderr)
            return 2
        print(json.dumps(plan, indent=2, sort_keys=True))
        return 0
    except (OSError, ValueError, KeyError, json.JSONDecodeError) as exc:
        print(str(exc), file=sys.stderr)
        return 1


if __name__ == '__main__':
    sys.exit(main())
