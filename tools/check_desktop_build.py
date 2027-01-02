"""Compare two clean desktop builds at the same disposable path on Windows."""
import os
from pathlib import Path
import re
import shutil
import subprocess
import sys
import tempfile

from build_desktop import ROOT, PROJECT, render_desktop
from contexto_integridade import desktop_bundle_hash

SOURCE_DIRS = (PROJECT, Path('desktop/SentinelCore.Core'))
# DESK-77: a copia isolada precisa das mesmas regras de restore da
# arvore real (lockfile por projeto + fonte NuGet unica), senao o
# build reproduzivel/pacote restauraria sem trava.
SOURCE_FILES = (Path('desktop/Directory.Build.props'), Path('nuget.config'))
BUILD_TIMEOUT = 120


def copy_sources(root, destination, source_dirs=SOURCE_DIRS):
    """Copy the two reviewed project trees, excluding generated bin/obj trees."""
    root = Path(root).resolve()
    for relative in source_dirs:
        source = root / relative
        if source.resolve() != source or not source.is_dir():
            raise ValueError('Invalid source directory: ' + relative.as_posix())
        for current, dirs, files in os.walk(source, followlinks=False):
            here = Path(current)
            dirs[:] = sorted(d for d in dirs if d not in ('bin', 'obj'))
            for name in dirs + files:
                item = here / name
                if item.is_symlink() or item.resolve() != item:
                    raise ValueError('Linked source entry: ' + item.relative_to(root).as_posix())
            target = destination / here.relative_to(root)
            target.mkdir(parents=True, exist_ok=True)
            for name in sorted(files):
                item = here / name
                if not item.is_file():
                    raise ValueError('Invalid source entry: ' + item.relative_to(root).as_posix())
                shutil.copyfile(item, target / name)
    for relative in SOURCE_FILES:
        source = root / relative
        if not source.exists():
            continue
        if source.is_symlink() or source.resolve() != source or not source.is_file():
            raise ValueError('Invalid source file: ' + relative.as_posix())
        target = destination / relative
        target.parent.mkdir(parents=True, exist_ok=True)
        shutil.copyfile(source, target)


def invoke(command, root, timeout):
    result = subprocess.run(command, cwd=root, timeout=timeout, capture_output=True,
                            text=True, encoding='utf-8', errors='replace')
    if result.returncode:
        raise ValueError('dotnet failed ({}):\n{}\n{}'.format(
            result.returncode, result.stdout, result.stderr))
    return result.stdout.strip()


def build_once(root):
    sdk = invoke(['dotnet', '--version'], root, 15)
    if not re.fullmatch(r'10\.\d+\.\d+(?:[-+][0-9A-Za-z.+-]+)?', sdk):
        raise ValueError('Expected .NET 10 SDK; found: ' + sdk)
    target = root / PROJECT / 'obj/desktop-mock.html'
    target.parent.mkdir(parents=True, exist_ok=False)
    target.write_text(render_desktop(root), encoding='utf-8')
    # DESK-77: restore travado pelo packages.lock.json copiado.
    invoke(['dotnet', 'build', str(PROJECT / 'SentinelCore.Desktop.csproj'),
            '-c', 'Release', '--nologo', '--disable-build-servers',
            '-p:RestoreLockedMode=true'], root, BUILD_TIMEOUT)
    digest = desktop_bundle_hash(root)
    if digest is None:
        raise ValueError('Incomplete or invalid desktop bundle')
    return sdk, digest


def compare(root):
    # A single source snapshot, two builds at exactly the same absolute path.
    # No generated files from the ordinary working tree are read or deleted.
    with tempfile.TemporaryDirectory(prefix='sc-build-') as tmp:
        parent = Path(tmp).resolve()
        snapshot, work = parent / 'source', parent / 'work'
        copy_sources(root, snapshot)
        first = None
        for _ in range(2):
            shutil.copytree(snapshot, work)
            result = build_once(work)
            shutil.rmtree(work)
            if first is None:
                first = result
            else:
                if first != result:
                    raise ValueError('Desktop builds differ: {} / {}'.format(first, result))
        return first


def main():
    if os.name != 'nt' or not shutil.which('dotnet'):
        print('Requer Windows e SDK .NET 10 x64.', file=sys.stderr)
        return 2
    try:
        sdk, digest = compare(ROOT)
        print('DESKTOP_REPRO_SDK=' + sdk)
        print('DESKTOP_REPRO_SHA256=' + digest)
        print('DESKTOP_REPRO_OK')
        return 0
    except (OSError, ValueError, subprocess.TimeoutExpired) as exc:
        print(str(exc), file=sys.stderr)
        return 1


if __name__ == '__main__':
    sys.exit(main())
