"""Build and verify ServiceLab without running it or installing a service."""
import os
from pathlib import Path
import re
import shutil
import subprocess
import sys
import tempfile

from check_desktop_build import copy_sources, invoke
from contexto_integridade import SERVICE_PROJECT, service_bundle_hash

ROOT = Path(__file__).resolve().parent.parent
SOURCE_DIRS = (Path('desktop/SentinelCore.ServiceLab'), Path('desktop/SentinelCore.Core'),
               Path('desktop/SentinelCore.MachineRead'))
TEST_PROJECT = 'desktop/SentinelCore.ReadTests/SentinelCore.ReadTests.csproj'


def sdk_version(root):
    sdk = invoke(['dotnet', '--version'], root, 15)
    if not re.fullmatch(r'10\.\d+\.\d+(?:[-+][0-9A-Za-z.+-]+)?', sdk):
        raise ValueError('Expected .NET 10 SDK; found: ' + sdk)
    return sdk


def build(root, project):
    # DESK-77: restore travado pelo packages.lock.json.
    invoke(['dotnet', 'build', project, '-c', 'Release', '--nologo', '--disable-build-servers', '--no-incremental', '-warnaserror', '-p:RestoreLockedMode=true'], root, 120)


def compare(root):
    # Clean, isolated builds at identical absolute paths; no ordinary output deletion.
    with tempfile.TemporaryDirectory(prefix='sc-service-build-') as tmp:
        parent = Path(tmp).resolve()
        snapshot, work = parent / 'source', parent / 'work'
        copy_sources(root, snapshot, SOURCE_DIRS)
        results = []
        for _ in range(2):
            shutil.copytree(snapshot, work)
            sdk = sdk_version(work)
            build(work, SERVICE_PROJECT)
            digest = service_bundle_hash(work)
            if digest is None:
                raise ValueError('Incomplete isolated ServiceLab bundle')
            results.append((sdk, digest))
            shutil.rmtree(work)
        if results[0] != results[1]:
            raise ValueError('ServiceLab builds differ')
        return results[0]


def verify(root):
    sdk, reproduced = compare(root)
    if sdk_version(root) != sdk:
        raise ValueError('Ordinary SDK differs from isolated SDK')
    # Build the consumer once; its reviewed MSBuild target builds and copies ServiceLab.
    build(root, TEST_PROJECT)
    digest = service_bundle_hash(root)
    if digest is None or digest != service_bundle_hash(root, copied=True):
        raise ValueError('Incomplete or divergent copied ServiceLab bundle')
    return sdk, reproduced, digest


def main():
    if os.name != 'nt' or not shutil.which('dotnet'):
        print('Requer Windows e SDK .NET 10 x64.', file=sys.stderr)
        return 2
    try:
        sdk, reproduced, digest = verify(ROOT)
        print('SERVICE_LAB_SDK=' + sdk)
        print('SERVICE_LAB_REPRO_SHA256=' + reproduced)
        print('SERVICE_LAB_BUNDLE_SHA256=' + digest)
        print('SERVICE_LAB_BUILD_OK')
        return 0
    except (OSError, ValueError, subprocess.TimeoutExpired) as exc:
        print(str(exc), file=sys.stderr)
        return 1


if __name__ == '__main__':
    sys.exit(main())
