"""Generate a per-user installer definition locally; never install, sign or publish.

DESK-19B: from the verified portable ZIP (DESK-19A) this tool writes, into a
new disposable output directory, a closed installer manifest, the extracted
payload and an Inno Setup script for a per-user install
(%LOCALAPPDATA%\\Programs\\SentinelCore, Start Menu shortcut, desktop shortcut
opt-in unchecked, HKCU uninstall entry created by Inno Setup itself).
No elevation, service, scheduled task, PATH/association change, download,
compilation, signing or publishing happens here; compiling and running
the installer are later Windows steps under their own gates. MSIX was ruled
out for the beta because installing outside the Store requires a signing
certificate, which remains a separate gate.
"""
import argparse
import hashlib
import json
from pathlib import Path
import re
import sys
import zipfile

from inno_setup_pin import declaration as inno_declaration
from package_desktop_private import MANIFEST, MAX_BYTES, MAX_FILES, README, WEBVIEW2, checked_path, checked_version

INSTALLER_MANIFEST = 'MANIFESTO-INSTALADOR.json'
SCRIPT = 'SentinelCore.iss'
INSTALLER_README = 'LEIA-ME-INSTALADOR.txt'
DESTINATION = r'%LOCALAPPDATA%\Programs\SentinelCore'
UNINSTALL_KEY = r'HKCU\Software\Microsoft\Windows\CurrentVersion\Uninstall\SentinelCore.PerUser.Candidate_is1'
SAFE_PATH = re.compile(r'[A-Za-z0-9_.-]+(/[A-Za-z0-9_.-]+)*')
README_TEXT = '''SentinelCore - instalador por usuario (candidato, nao assinado, nao publicado)

Este diretorio contem a definicao local do instalador por usuario
(SentinelCore.iss), o payload verificado e o manifesto fechado
(MANIFESTO-INSTALADOR.json). Nada foi instalado, compilado, assinado ou
publicado pela ferramenta que gerou estes arquivos.

Instalacao prevista (etapa Windows futura, fora desta entrega): somente
para o usuario atual, sem administrador, em
%LOCALAPPDATA%\\Programs\\SentinelCore, com atalho no Menu Iniciar, atalho
na area de trabalho apenas se marcado (desmarcado por padrao) e entrada em
Aplicativos instalados no HKCU. Sem servico, sem tarefa agendada, sem
elevacao, sem alterar PATH ou associacoes de arquivo.

Pre-requisito declarado: Microsoft Edge WebView2 Runtime (Evergreen),
instalado separadamente no Windows. O instalador NAO baixa, instala nem
verifica o WebView2.

Compilacao (etapa separada, com gate proprio): somente com o Inno
Setup 6.7.3 oficial pinado no repositorio (DESK-78, hash e assinatura
do ISCC conferidos por tools/inno_setup_pin.py --verificar-iscc antes
de compilar). Gerar este diretorio nao compila nem publica nada, e
nenhum compilador e baixado automaticamente; ISCC ausente ou
divergente recusa a compilacao.

Sem assinatura Authenticode, o Windows pode mostrar "editor desconhecido"
e o SmartScreen pode alertar ou bloquear. Nao desative protecoes. Os
hashes SHA-256 do manifesto provam integridade contra o manifesto, nao
identidade do editor nem seguranca.
'''
FORBIDDEN = ('requires_admin', 'windows_service', 'scheduled_task', 'elevation',
             'download', 'signing', 'publishing', 'path_change', 'file_associations')


def load_portable(zip_path, version=None):
    checked_version(version)
    """Verify the portable ZIP against its closed manifest; return entries."""
    zip_path = Path(zip_path)
    checked_path(zip_path)
    if zip_path.stat().st_size > MAX_BYTES:
        raise ValueError('Portable ZIP exceeds package limit')
    with zipfile.ZipFile(zip_path) as archive:
        names = archive.namelist()
        if len(names) != len(set(names)) or len(names) > MAX_FILES or archive.testzip() is not None:
            raise ValueError('Portable ZIP inventory is not closed')
        if MANIFEST not in names or README not in names:
            raise ValueError('Portable ZIP lacks generated manifest/readme')
        manifest = json.loads(archive.read(MANIFEST))
        if (manifest.get('schema') != 1
                or manifest.get('status') != ('beta_unsigned_public' if version else 'private_unsigned_not_for_distribution')
                or manifest.get('version') != version
                or manifest.get('webview2_runtime') != WEBVIEW2
                or manifest.get('manifest_excludes_itself') is not True):
            raise ValueError('Portable manifest declarations not accepted')
        listed = {f['path']: f for f in manifest['files']}
        if set(listed) != set(names) - {MANIFEST}:
            raise ValueError('Portable manifest inventory is not closed')
        entries = []
        for name in sorted(names):
            if not SAFE_PATH.fullmatch(name) or '..' in name.split('/'):
                raise ValueError('Unsafe payload path: ' + name)
            data = archive.read(name)
            if name != MANIFEST:
                entry = listed[name]
                if (entry['size'] != len(data)
                        or entry['sha256'] != hashlib.sha256(data).hexdigest()):
                    raise ValueError('Portable manifest hash mismatch: ' + name)
            entries.append((name, data))
    if 'SentinelCore.exe' not in {name for name, _ in entries}:
        raise ValueError('Payload lacks SentinelCore.exe')
    return entries


def installer_manifest(entries, version=None):
    checked_version(version)
    """Closed declaration of everything the per-user installer may do."""
    return {
        'schema': 1,
        'status': 'beta_unsigned_public' if version else 'candidate_unsigned_not_published',
        'scope': 'per_user_no_admin',
        'destination': DESTINATION,
        'shortcuts': [
            {'location': 'start_menu', 'target': 'SentinelCore.exe', 'default': True},
            {'location': 'desktop', 'target': 'SentinelCore.exe', 'default': False},
        ],
        'uninstall_entry': UNINSTALL_KEY,
        'version': version,
        'lifecycle': {
            'uninstall': 'remove_only_intact_manifest_files',
            'modified_or_non_manifest': 'preserved_and_reported',
            'user_data': 'preserved',
            'update': 'forward_only_downgrade_refused_never_silent',
            'unknown_version': 'refused',
        },
        'webview2_runtime': WEBVIEW2,
        'inno_setup': inno_declaration(),
        'forbidden': {name: False for name in FORBIDDEN},
        'files': [{'path': name, 'size': len(data),
                   'sha256': hashlib.sha256(data).hexdigest()}
                  for name, data in entries],
    }


def render_script(manifest):
    """Deterministic Inno Setup script; lowest privileges, closed file list."""
    lines = [
        '; SentinelCore per-user installer {} (unsigned).'.format(manifest.get('version') or 'candidate, not published'),
        '; Generated locally from the closed installer manifest; do not edit by hand.',
        '; WebView2 Evergreen is an external prerequisite: not downloaded or verified.',
        '; Uninstall removes only manifest files; user data is preserved.',
        '; Update is forward only: downgrade refused, never silent (DESK-19C).',
        '; Compiler pin (DESK-78): Inno Setup 6.7.3 official only; verify',
        '; ISCC hash/Authenticode with tools/inno_setup_pin.py before compiling.',
        '; No [Languages] section: Default.isl (English) pinned; no plugins/ISPP.',
        '[Setup]',
        'AppId=SentinelCore.PerUser.Candidate',
        'AppName=SentinelCore',
        'AppVersion=' + (manifest.get('version') or 'candidato-nao-publicado'),
        'PrivilegesRequired=lowest',
        r'DefaultDirName={localappdata}\Programs\SentinelCore',
        'DisableDirPage=yes',
        'DisableProgramGroupPage=yes',
        'UninstallDisplayName=SentinelCore',
        r'UninstallDisplayIcon={app}\SentinelCore.exe',
        'OutputBaseFilename=SentinelCore-{}-Setup-PerUser'.format(manifest['version']) if manifest.get('version') else 'OutputBaseFilename=SentinelCore-Setup-PerUser-CANDIDATE',
        'Compression=lzma2',
        'SolidCompression=yes',
        'WizardStyle=modern',
        '',
        '[Tasks]',
        'Name: "desktopicon"; Description: "Criar atalho na area de trabalho"; Flags: unchecked',
        '',
        '[Files]',
    ]
    for entry in manifest['files']:
        path = entry['path']
        directory = path.rsplit('/', 1)[0].replace('/', '\\') if '/' in path else ''
        dest = r'{app}' + ('\\' + directory if directory else '')
        source = 'payload\\' + path.replace('/', '\\')
        lines.append(f'Source: "{source}"; DestDir: "{dest}"; Flags: ignoreversion')
    lines += [
        '',
        '[Icons]',
        r'Name: "{autoprograms}\SentinelCore"; Filename: "{app}\SentinelCore.exe"',
        r'Name: "{autodesktop}\SentinelCore"; Filename: "{app}\SentinelCore.exe"; Tasks: desktopicon',
        '',
    ]
    return '\n'.join(lines)


def generate(zip_path, output, version=None):
    """Write payload + closed manifest + script into a new directory only."""
    entries = load_portable(zip_path, version)
    manifest = installer_manifest(entries, version)
    output = Path(output)
    if output.exists() or output.is_symlink():
        raise FileExistsError('Output directory already exists: ' + str(output))
    output.mkdir(parents=True)
    checked_path(output.resolve())
    payload = output / 'payload'
    payload.mkdir()
    for name, data in entries:
        target = payload.joinpath(*name.split('/'))
        target.parent.mkdir(parents=True, exist_ok=True)
        with target.open('xb') as stream:
            stream.write(data)
    with (output / INSTALLER_MANIFEST).open('x', encoding='utf-8') as stream:
        stream.write(json.dumps(manifest, indent=2, sort_keys=True) + '\n')
    with (output / SCRIPT).open('x', encoding='utf-8', newline='\n') as stream:
        stream.write(render_script(manifest))
    with (output / INSTALLER_README).open('x', encoding='utf-8', newline='\n') as stream:
        readme = README_TEXT
        if version:
            readme = readme.replace('instalador por usuario (candidato, nao assinado, nao publicado)', 'instalador por usuario ' + version + ' (beta publica, nao assinado)').replace('Nada foi instalado, compilado, assinado ou\npublicado pela ferramenta que gerou estes arquivos.', 'Nada foi instalado ou assinado pela ferramenta que gerou estes arquivos.')
        stream.write(readme)
    return {'version': version, 'files': len(entries), 'destination': DESTINATION,
            'scope': manifest['scope'], 'status': manifest['status'],
            'webview2_runtime': WEBVIEW2,
            'inno_setup_version': inno_declaration()['version'],
            'inventory': [name for name, _ in entries]}


def main(argv=None):
    parser = argparse.ArgumentParser(description=__doc__)
    parser.add_argument('--zip', help='Verified portable ZIP from DESK-19A.')
    parser.add_argument('--saida', help='New disposable output directory.')
    parser.add_argument('--versao', help='Closed public beta version matching the ZIP manifest.')
    parser.add_argument('--gerar-local', action='store_true',
                        help='Generate the local installer definition only; never install/sign/publish.')
    args = parser.parse_args(argv)
    if not args.gerar_local or not args.zip or not args.saida:
        print('Bloqueado: geracao local exige --gerar-local, --zip e --saida.', file=sys.stderr)
        return 2
    try:
        report = generate(args.zip, args.saida, checked_version(args.versao))
        print('INSTALADOR_POR_USUARIO_CANDIDATO=' + str(Path(args.saida) / SCRIPT))
        print('ARQUIVOS=' + str(report['files']))
        return 0
    except (OSError, ValueError, KeyError, json.JSONDecodeError, zipfile.BadZipFile) as exc:
        print(str(exc), file=sys.stderr)
        return 1


if __name__ == '__main__':
    sys.exit(main())
