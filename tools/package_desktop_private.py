"""Build a private, unsigned self-contained desktop ZIP; never install or publish."""
import argparse
import hashlib
import json
import os
from pathlib import Path
import re
import shutil
import stat
import subprocess
import sys
import tempfile
import zipfile

from build_desktop import ROOT, PROJECT, render_desktop
from check_desktop_build import copy_sources, invoke
from contexto_integridade import fingerprint

ARCHIVE = 'SentinelCore-Portable-x64-PRIVATE.zip'
MAX_BYTES = 512 * 1024 * 1024
MAX_FILES = 2048
# Preserve only known root notice names supplied by the runtime; completeness needs rights review.
NOTICE_NAMES = {'license.txt', 'third-party-notices.txt', 'thirdpartynotices.txt'}
REQUIRED = {'SentinelCore.exe', 'SentinelCore.dll', 'SentinelCore.deps.json',
            'SentinelCore.runtimeconfig.json', 'coreclr.dll', 'hostfxr.dll',
            'hostpolicy.dll', 'System.Private.CoreLib.dll', 'System.Management.dll',
            'Microsoft.Web.WebView2.Core.dll', 'Microsoft.Web.WebView2.Wpf.dll'}


def checked_path(path):
    if path.is_symlink() or path.resolve() != path:
        raise ValueError('Linked or redirected path: ' + str(path))
    if getattr(path.stat(), 'st_file_attributes', 0) & getattr(stat, 'FILE_ATTRIBUTE_REPARSE_POINT', 1024):
        raise ValueError('Reparse point: ' + str(path))


def inventory(directory):
    """Allow only reviewed runtime file classes in a fresh publish tree."""
    checked_path(directory)
    items, seen, total = [], set(), 0
    for current, dirs, files in os.walk(directory, followlinks=False, onerror=lambda exc: (_ for _ in ()).throw(exc)):
        here = Path(current)
        for name in sorted(dirs + files):
            path = here / name
            checked_path(path)
            relative = path.relative_to(directory)
            for part in relative.parts:
                if (not re.fullmatch(r'[A-Za-z0-9_.-]+', part) or part.startswith('.') or part.endswith('.')
                        or re.fullmatch(r'(CON|PRN|AUX|NUL|COM[0-9]|LPT[0-9])', part.split('.')[0], re.IGNORECASE)):
                    raise ValueError('Unsafe package path: ' + relative.as_posix())
            key = relative.as_posix().lower()
            if key in seen:
                raise ValueError('Case-colliding package entry: ' + relative.as_posix())
            seen.add(key)
            if len(seen) > MAX_FILES:
                raise ValueError('Package entry limit exceeded')
            if name in dirs:
                if name.lower() in {'bin', 'obj', 'logs', 'backup', 'historico', 'relatorios'} or not path.is_dir():
                    raise ValueError('Unexpected package directory: ' + relative.as_posix())
                continue
            if not path.is_file():
                raise ValueError('Unexpected package entry: ' + relative.as_posix())
            if path.suffix.lower() == '.pdb':
                continue  # omit development symbols from the candidate
            notice = len(relative.parts) == 1 and name.lower() in NOTICE_NAMES
            if (not notice and path.suffix.lower() not in {'.dll', '.exe', '.json', '.config'}
                    or (path.suffix.lower() == '.exe' and relative.as_posix() not in {'SentinelCore.exe', 'createdump.exe'})
                    or (path.suffix.lower() == '.json' and relative.as_posix() not in {'SentinelCore.deps.json', 'SentinelCore.runtimeconfig.json'})
                    or (path.suffix.lower() == '.config' and relative.as_posix() != 'SentinelCore.dll.config')
                    or 'servicelab' in key or 'readtests' in key or 'stationcare' in key):
                raise ValueError('Unexpected runtime file: ' + relative.as_posix())
            size = path.stat().st_size
            if size <= 0:
                raise ValueError('Empty runtime file: ' + relative.as_posix())
            total += size
            if total > MAX_BYTES:
                raise ValueError('Package byte limit exceeded')
            items.append((relative.as_posix(), path, size))
    names = {name for name, _, _ in items}
    if not REQUIRED.issubset(names) or not names.intersection({'WebView2Loader.dll', 'runtimes/win-x64/native/WebView2Loader.dll'}):
        raise ValueError('Incomplete self-contained runtime or WebView2 loader')
    return sorted(items)


def sha256_stream(stream):
    digest = hashlib.sha256()
    for block in iter(lambda: stream.read(65536), b''):
        digest.update(block)
    return digest.hexdigest()


def sha256_file(path):
    with path.open('rb') as stream:
        return sha256_stream(stream)


def create_archive(directory, target):
    items = inventory(directory)
    # Exclusive creation, no overwrite. Caller owns a disposable output directory.
    with zipfile.ZipFile(target, 'x', compression=zipfile.ZIP_DEFLATED, compresslevel=6) as archive:
        for name, path, _ in items:
            archive.write(path, name)
    if target.stat().st_size > MAX_BYTES:
        raise ValueError('ZIP exceeds manifest package limit')
    with zipfile.ZipFile(target) as archive:
        if archive.namelist() != [name for name, _, _ in items] or archive.testzip() is not None:
            raise ValueError('ZIP verification failed')
        for name, path, size in items:
            if archive.getinfo(name).file_size != size:
                raise ValueError('ZIP length changed')
            with archive.open(name) as stream:
                if sha256_stream(stream) != sha256_file(path):
                    raise ValueError('ZIP contents changed')
    return {'files': len(items), 'uncompressed_bytes': sum(size for _, _, size in items),
            'zip_bytes': target.stat().st_size, 'sha256': sha256_file(target)}


def build_private(root, dotnet):
    root = Path(root).resolve()
    before = fingerprint(root, include_generated=True)
    with tempfile.TemporaryDirectory(prefix='sc-private-') as tmp:
        temporary = Path(tmp).resolve()
        work, published = temporary / 'sources', temporary / 'publish'
        copy_sources(root, work)
        sdk = invoke([dotnet, '--version'], work, 15)
        if not re.fullmatch(r'10\.\d+\.\d+', sdk):
            raise ValueError('Expected stable .NET 10 SDK')
        resource = work / PROJECT / 'obj/desktop-mock.html'
        resource.parent.mkdir(parents=True, exist_ok=False)
        resource.write_text(render_desktop(work), encoding='utf-8')
        invoke([dotnet, 'publish', str(PROJECT / 'SentinelCore.Desktop.csproj'), '-c', 'Release',
                '-r', 'win-x64', '--self-contained', 'true', '-p:PublishSingleFile=false',
                '-p:PublishTrimmed=false', '--disable-build-servers', '--nologo', '-o', str(published)], work, 600)
        archive = temporary / ARCHIVE
        report = create_archive(published, archive)
        if fingerprint(root, include_generated=True) != before:
            raise ValueError('Source fingerprint changed during packaging')
        report.update(status='private_unsigned_not_for_distribution', sdk=sdk, source_sha256=before,
                      webview2_runtime='external_required_not_installed_or_verified')
        # Only the verified ZIP and private evidence leave the disposable build.
        output = root
        for component in ('relatorios', 'desenvolvimento', 'pacotes-privados'):
            output = output / component
            output.mkdir(exist_ok=True)
            checked_path(output)
        final = Path(tempfile.mkdtemp(prefix='candidate-', dir=output))
        partial = final / (ARCHIVE + '.partial')
        with partial.open('xb') as dest, archive.open('rb') as source:
            shutil.copyfileobj(source, dest)
        if sha256_file(partial) != report['sha256']:
            raise ValueError('Private output copy failed verification')
        with (final / 'pacote_privado.json').open('x', encoding='utf-8') as evidence:
            evidence.write(json.dumps(report, indent=2) + '\n')
        partial.rename(final / ARCHIVE)
        return final, report


def main(argv=None):
    parser = argparse.ArgumentParser(description=__doc__)
    parser.add_argument('--permitir-restore', action='store_true', help='Allow dotnet restore of dependencies for private build; no release upload.')
    args = parser.parse_args(argv)
    if not args.permitir_restore:
        print('Bloqueado: restore/publish privado exige autorizacao explicita.', file=sys.stderr)
        return 2
    if os.name != 'nt' or not shutil.which('dotnet'):
        print('Requer Windows e SDK .NET 10.', file=sys.stderr)
        return 2
    try:
        final, report = build_private(ROOT, shutil.which('dotnet'))
        print('PACOTE_PRIVADO_NAO_ASSINADO=' + str(final / ARCHIVE))
        print('SHA256=' + report['sha256'])
        return 0
    except (OSError, ValueError, subprocess.TimeoutExpired, zipfile.BadZipFile) as exc:
        print(str(exc), file=sys.stderr)
        return 1


if __name__ == '__main__':
    sys.exit(main())
