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
VERSION_RE = re.compile(r'v\d+\.\d+\.\d+(-(beta|rc)\.\d+)?')

def checked_version(version):
    if version is not None and not VERSION_RE.fullmatch(version):
        raise ValueError('Version not closed: ' + str(version))
    return version

def archive_name(version=None):
    return 'SentinelCore-{}-Portable-x64.zip'.format(version) if version else ARCHIVE
MAX_BYTES = 512 * 1024 * 1024
MAX_FILES = 2048
# Preserve only known root notice names supplied by the publish tree.
NOTICE_NAMES = {'license.txt', 'notice.txt', 'third-party-notices.txt', 'thirdpartynotices.txt'}
MANIFEST = 'MANIFESTO.json'
README = 'LEIA-ME.txt'
NOTICES = 'AVISOS-DE-TERCEIROS.txt'
LICENSE = 'LICENSE'
NOTICE = 'NOTICE'
GENERATED = {MANIFEST, README, NOTICES, LICENSE, NOTICE}
# Closed directory classes: root, the win-x64 native runtime, culture satellites.
ALLOWED_DIRS = {'runtimes', 'runtimes/win-x64', 'runtimes/win-x64/native'}
CULTURE = re.compile(r'[a-z]{2,3}(-[A-Za-z]{2,4})?')
FIXED_DATE = (1980, 1, 1, 0, 0, 0)  # reproducible ZIP bytes for identical input
WEBVIEW2 = 'external_required_not_installed_or_verified'
README_TEXT = '''SentinelCore - pacote portatil privado (nao assinado, nao publicado)

Uso: extraia o ZIP para uma pasta descartavel e execute SentinelCore.exe.
Nao exige administrador, SDK nem instalacao; nada e instalado no sistema.
Remocao: feche o aplicativo e apague a pasta extraida. Dados que o
aplicativo venha a gravar fora da pasta (ex.: cache em %LOCALAPPDATA%)
nao sao removidos por este pacote.

Pre-requisito declarado: Microsoft Edge WebView2 Runtime (Evergreen),
instalado separadamente no Windows. Este pacote NAO baixa, instala nem
verifica o WebView2; sem ele a interface pode nao abrir.

Este pacote nao e assinado (sem Authenticode): o Windows pode mostrar
"editor desconhecido" e o SmartScreen pode alertar ou bloquear. Nao
desative protecoes para executa-lo. O MANIFESTO.json lista cada arquivo
com tamanho e SHA-256; conferir o hash prova integridade contra o
manifesto, nao identidade do editor nem seguranca. O arquivo
AVISOS-DE-TERCEIROS.txt lista os componentes de terceiros deste pacote.
LICENSE contem a Apache-2.0 adotada e NOTICE a atribuicao e a ressalva
de direitos herdados (SEC-01A); nenhum dos dois autoriza distribuicao
publica das porcoes herdadas antes da confirmacao de direitos.
'''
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
                posix = relative.as_posix()
                if not path.is_dir() or not (posix in ALLOWED_DIRS
                        or (len(relative.parts) == 1 and CULTURE.fullmatch(name))):
                    raise ValueError('Unexpected package directory: ' + posix)
                continue
            if not path.is_file():
                raise ValueError('Unexpected package entry: ' + relative.as_posix())
            if path.suffix.lower() == '.pdb':
                continue  # omit development symbols from the candidate
            if (path.suffix.lower() == '.xml' and len(relative.parts) == 1
                    and path.with_suffix('.dll').is_file()):
                continue  # omit package XML documentation paired with an included DLL
            if relative.as_posix() in GENERATED:
                raise ValueError('Generated package file supplied by publish tree: ' + relative.as_posix())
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


# DESK-72: closed third-party inventory (docs/LICENCAS_TERCEIROS.md). Each
# redistributed component maps to the license its own package declares
# (nuspec expression or LICENSE file) and to the verbatim texts vendored
# under docs/licencas-terceiros/ (byte-exact, hash in the inventory).
# An unknown component, or a version different from the vendored text,
# refuses packaging instead of shipping an uninventoried license.
LICENSE_TEXTS = 'docs/licencas-terceiros'
KNOWN_COMPONENTS = {
    'microsoft.web.webview2': ('1.0.4314.35', 'BSD-3-Clause (LICENSE.txt do pacote)',
        ('webview2-1.0.4314.35-LICENSE.txt', 'webview2-1.0.4314.35-NOTICE.txt')),
    'system.management': ('10.0.15', 'MIT (expressao do nuspec)', ()),
    'system.codedom': ('10.0.15', 'MIT (expressao do nuspec)', ()),
    'runtimepack.microsoft.netcore.app.runtime.win-x64': ('10.0.16',
        'MIT (expressao do nuspec)',
        ('dotnet-runtime-10.0.16-LICENSE.txt',
         'dotnet-runtime-10.0.16-THIRD-PARTY-NOTICES.txt')),
    'runtimepack.microsoft.windowsdesktop.app.runtime.win-x64': ('10.0.16',
        'MIT (expressao do nuspec)',
        ('windowsdesktop-runtime-10.0.16-LICENSE.txt',)),
}
# Reference assemblies of the WebView2 package share its license/version.
KNOWN_ALIASES = {'microsoft.web.webview2.core': 'microsoft.web.webview2',
                 'microsoft.web.webview2.winforms': 'microsoft.web.webview2',
                 'microsoft.web.webview2.wpf': 'microsoft.web.webview2'}
# System.CodeDom.dll is redistributed (transitive of System.Management)
# but absent from deps.json libraries; detect it by the shipped file.
KNOWN_FILES = {'system.codedom.dll': ('system.codedom', '10.0.15')}
MIT_MICROSOFT = """The MIT License (MIT)

Copyright (c) Microsoft Corporation. All rights reserved.

Permission is hereby granted, free of charge, to any person obtaining a copy
of this software and associated documentation files (the "Software"), to deal
in the Software without restriction, including without limitation the rights
to use, copy, modify, merge, publish, distribute, sublicense, and/or sell
copies of the Software, and to permit persons to whom the Software is
furnished to do so, subject to the following conditions:

The above copyright notice and this permission notice shall be included in all
copies or substantial portions of the Software.

THE SOFTWARE IS PROVIDED "AS IS", WITHOUT WARRANTY OF ANY KIND, EXPRESS OR
IMPLIED, INCLUDING BUT NOT LIMITED TO THE WARRANTIES OF MERCHANTABILITY,
FITNESS FOR A PARTICULAR PURPOSE AND NONINFRINGEMENT. IN NO EVENT SHALL THE
AUTHORS OR COPYRIGHT HOLDERS BE LIABLE FOR ANY CLAIM, DAMAGES OR OTHER
LIABILITY, WHETHER IN AN ACTION OF CONTRACT, TORT OR OTHERWISE, ARISING FROM,
OUT OF OR IN CONNECTION WITH THE SOFTWARE OR THE USE OR OTHER DEALINGS IN THE
SOFTWARE."""


def _vendored_text(name):
    path = ROOT / LICENSE_TEXTS / name
    if not path.is_file() or path.is_symlink():
        raise ValueError('Vendored license text missing: ' + name)
    return path.read_bytes().decode('utf-8').replace('\r\n', '\n').strip('\n')


def notices_text(entries, version=None):
    """Deterministic third-party notices; unknown components refuse (DESK-72)."""
    components, found = [], {}
    deps = dict(entries).get('SentinelCore.deps.json', b'')
    try:
        libraries = json.loads(deps).get('libraries', {})
    except (ValueError, AttributeError):
        libraries = {}
    if isinstance(libraries, dict):
        for key in sorted(libraries):
            info = libraries[key] if isinstance(libraries[key], dict) else {}
            if info.get('type') == 'project':
                continue
            components.append('- {} ({})'.format(key, info.get('type', 'desconhecido')))
            name, _, found_version = key.rpartition('/')
            found[KNOWN_ALIASES.get(name.lower(), name.lower())] = found_version
    for name, _ in entries:
        known = KNOWN_FILES.get(name.rsplit('/', 1)[-1].lower())
        if known and known[0] not in found:
            found[known[0]] = known[1]
            components.append('- {} (transitivo, arquivo {})'.format(
                known[0], name.rsplit('/', 1)[-1]))
    unknown = sorted(set(found) - set(KNOWN_COMPONENTS))
    if unknown:
        raise ValueError('Third-party component not inventoried (DESK-72): '
                         + ', '.join(unknown))
    for name, found_version in sorted(found.items()):
        expected = KNOWN_COMPONENTS[name][0]
        if found_version != expected:
            raise ValueError('Third-party version not inventoried (DESK-72): '
                             '{} {} (inventariado {})'.format(name, found_version, expected))
    preserved = sorted(name for name, _ in entries if name.lower() in NOTICE_NAMES)
    lines = [
        'SentinelCore - avisos de terceiros ({})'.format(version or 'pacote privado, nao publicado'),
        '',
        'Componentes de terceiros redistribuidos neste pacote, conforme',
        'SentinelCore.deps.json:',
        *(components or ['- nenhum componente declarado no deps.json']),
        '',
        'Inventario completo e verificavel: docs/LICENCAS_TERCEIROS.md no',
        'repositorio. Licenca de cada componente, conforme o proprio pacote:',
    ]
    for name in sorted(found):
        expected, license_id, _ = KNOWN_COMPONENTS[name]
        lines.append('- {} {}: {}'.format(name, expected, license_id))
    lines += [
        '',
        'O Microsoft Edge WebView2 Runtime (Evergreen) NAO esta neste pacote:',
        'e pre-requisito externo, nao baixado, instalado nem verificado.',
        '',
        'Arquivos de aviso originais do publish preservados neste pacote: '
        + (', '.join(preserved) if preserved else 'nenhum'),
        '',
        'A revisao de direitos herdados (SEC-01A) e pre-requisito de',
        'qualquer distribuicao das porcoes herdadas; estes avisos cobrem',
        'somente os componentes de terceiros listados acima.',
        ('Beta publica nao assinada; confira hashes na release.' if version else 'Este pacote nao e para distribuicao.'),
    ]
    texts = []
    if any(not KNOWN_COMPONENTS[name][2] for name in found):
        texts.append(('MIT - System.Management/System.CodeDom '
                      '(titular conforme o nuspec dos pacotes)', MIT_MICROSOFT))
    for name in sorted(found):
        for vendored in KNOWN_COMPONENTS[name][2]:
            texts.append((vendored, _vendored_text(vendored)))
    for title, text in texts:
        lines += ['', '=' * 72, title, '=' * 72, '', text]
    lines.append('')
    return '\n'.join(lines).encode('utf-8')


def generated_entries(items, version=None):
    checked_version(version)
    """Deterministic README/notices + closed manifest with per-file SHA-256."""
    entries = [(name, path.read_bytes()) for name, path, _ in items]
    readme = README_TEXT
    if version:
        readme = readme.replace('pacote portatil privado (nao assinado, nao publicado)', 'pacote portatil ' + version + ' (beta publica, nao assinado)').replace('nenhum dos dois autoriza distribuicao\npublica das porcoes herdadas antes da confirmacao de direitos.', 'a ressalva SEC-01A permanece registrada.')
    entries.append((README, readme.encode('utf-8')))
    entries.append((NOTICES, notices_text(entries, version)))
    for name in (LICENSE, NOTICE):
        source = ROOT / name
        if not source.is_file() or source.is_symlink():
            raise ValueError('Required package legal file missing: ' + name)
        entries.append((name, source.read_bytes()))
    manifest = {
        'schema': 1,
        'status': 'beta_unsigned_public' if version else 'private_unsigned_not_for_distribution',
        'version': version,
        'webview2_runtime': WEBVIEW2,
        'third_party_notices': NOTICES,
        'license': LICENSE,
        'notice': NOTICE,
        'manifest_excludes_itself': True,
        'files': [{'path': name, 'size': len(data),
                   'sha256': hashlib.sha256(data).hexdigest()}
                  for name, data in sorted(entries)],
    }
    entries.append((MANIFEST, (json.dumps(manifest, indent=2, sort_keys=True) + '\n').encode('utf-8')))
    return sorted(entries)


def create_archive(directory, target, version=None):
    items = inventory(directory)
    entries = generated_entries(items, version)
    if len(entries) > MAX_FILES or sum(len(d) for _, d in entries) > MAX_BYTES:
        raise ValueError('Package limit exceeded with generated files')
    # Exclusive creation, no overwrite. Caller owns a disposable output directory.
    with zipfile.ZipFile(target, 'x', compression=zipfile.ZIP_DEFLATED, compresslevel=6) as archive:
        for name, data in entries:
            info = zipfile.ZipInfo(name, FIXED_DATE)
            info.compress_type = zipfile.ZIP_DEFLATED
            info.external_attr = 0o100644 << 16
            archive.writestr(info, data)
    if target.stat().st_size > MAX_BYTES:
        raise ValueError('ZIP exceeds manifest package limit')
    with zipfile.ZipFile(target) as archive:
        if archive.namelist() != [name for name, _ in entries] or archive.testzip() is not None:
            raise ValueError('ZIP verification failed')
        manifest = json.loads(archive.read(MANIFEST))
        listed = {f['path']: f for f in manifest['files']}
        if set(listed) != set(archive.namelist()) - {MANIFEST}:
            raise ValueError('Manifest inventory is not closed')
        if manifest.get('webview2_runtime') != WEBVIEW2:
            raise ValueError('WebView2 prerequisite not declared')
        if manifest.get('third_party_notices') != NOTICES or NOTICES not in archive.namelist():
            raise ValueError('Third-party notices not declared')
        if manifest.get('license') != LICENSE or LICENSE not in archive.namelist():
            raise ValueError('License not declared')
        if manifest.get('notice') != NOTICE or NOTICE not in archive.namelist():
            raise ValueError('Notice not declared')
        for name in archive.namelist():
            data = archive.read(name)
            if name != MANIFEST and (listed[name]['size'] != len(data)
                    or listed[name]['sha256'] != hashlib.sha256(data).hexdigest()):
                raise ValueError('Manifest hash mismatch: ' + name)
    return {'version': version, 'status': 'beta_unsigned_public' if version else 'private_unsigned_not_for_distribution', 'files': len(entries), 'runtime_files': len(items),
            'notices': sorted(name for name, _ in entries
                              if name in {NOTICES, LICENSE, NOTICE} or name.lower() in NOTICE_NAMES),
            'uncompressed_bytes': sum(len(d) for _, d in entries),
            'zip_bytes': target.stat().st_size, 'sha256': sha256_file(target),
            'webview2_runtime': WEBVIEW2,
            'inventory': [name for name, _ in entries]}


def build_private(root, dotnet, version=None):
    checked_version(version)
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
        # Deterministic bytes across random temp paths (DESK-21A evidence):
        # no debug directory/PDB path embedded in SentinelCore.dll, and any
        # remaining source path mapped to a fixed prefix.
        invoke([dotnet, 'publish', str(PROJECT / 'SentinelCore.Desktop.csproj'), '-c', 'Release',
                '-r', 'win-x64', '--self-contained', 'true', '-p:PublishSingleFile=false',
                '-p:PublishTrimmed=false', '-p:Deterministic=true',
                '-p:ContinuousIntegrationBuild=true', '-p:DebugType=none',
                '-p:DebugSymbols=false', '-p:RestoreLockedMode=true',
                '-p:PathMap={}=/_/sentinelcore'.format(work)] + (['-p:Version=' + version[1:], '-p:InformationalVersion=' + version[1:]] if version else []) + [
                '--disable-build-servers', '--nologo', '-o', str(published)], work, 600)
        archive = temporary / archive_name(version)
        report = create_archive(published, archive, version)
        if fingerprint(root, include_generated=True) != before:
            raise ValueError('Source fingerprint changed during packaging')
        report.update(sdk=sdk, source_sha256=before,
                      webview2_runtime=WEBVIEW2)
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
        partial.rename(final / archive_name(version))
        return final, report


def main(argv=None):
    parser = argparse.ArgumentParser(description=__doc__)
    parser.add_argument('--permitir-restore', action='store_true', help='Allow dotnet restore of dependencies for private build; no release upload.')
    parser.add_argument('--versao', help='Closed public beta version, e.g. v0.1.0-beta.1.')
    args = parser.parse_args(argv)
    if not args.permitir_restore:
        print('Bloqueado: restore/publish privado exige autorizacao explicita.', file=sys.stderr)
        return 2
    if os.name != 'nt' or not shutil.which('dotnet'):
        print('Requer Windows e SDK .NET 10.', file=sys.stderr)
        return 2
    try:
        final, report = build_private(ROOT, shutil.which('dotnet'), checked_version(args.versao))
        print('PACOTE_NAO_ASSINADO=' + str(final / archive_name(args.versao)))
        print('SHA256=' + report['sha256'])
        return 0
    except (OSError, ValueError, subprocess.TimeoutExpired, zipfile.BadZipFile) as exc:
        print(str(exc), file=sys.stderr)
        return 1


if __name__ == '__main__':
    sys.exit(main())
