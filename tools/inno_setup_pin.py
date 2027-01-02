"""DESK-78: pin fechado do Inno Setup usado para compilar o instalador.

O repositorio gera o ``SentinelCore.iss`` (``tools/installer_user.py``);
compilar e publicar sao etapas proprias com gate. Este modulo fixa a
unica edicao aceita para compilar -- Inno Setup 6.7.3 oficial -- por
versao, fonte, SHA-256/tamanho dos arquivos que participam da
compilacao, metadados reais do executavel (VERSIONINFO) e assinatura
Authenticode, e verifica uma instalacao existente de forma fechada:
ausente ou divergente e recusa deterministica, nunca download,
instalacao ou troca silenciosa de versao.

Identidade medida na instalacao oficial por usuario (winget
``JRSoftware.InnoSetup`` 6.7.3) da maquina de validacao em 2027-01-02:
``ISCC.exe`` declara FileVersion/ProductVersion ``0.0.0.0`` (o
compilador nao carrega a versao no VERSIONINFO), entao a versao 6.7.3
e provada pelo conjunto -- hash/tamanho de cada arquivo, CompanyName/
ProductName/FileDescription reais, Authenticode valido do publicador
e o ``license.txt`` da edicao vendorizado byte a byte em
``docs/licencas-terceiros/inno-setup-6.7.3-license.txt``. Ver
``docs/INNO_SETUP_PIN.md``.
"""
import argparse
import hashlib
import json
import os
from pathlib import Path
import subprocess
import sys

VERSION = '6.7.3'
SOURCE = ('jrsoftware.org (instalador oficial innosetup-6.7.3.exe; '
          'winget JRSoftware.InnoSetup --version 6.7.3)')
LICENSE_FILE = 'inno-setup-6.7.3-license.txt'
LICENSE_SIZE = 1521
LICENSE_SHA256 = ('2e5346868c2a18434489824e11d65c3031620f792fefc415d'
                  '05f19cd441abf5c')
# Arquivos da instalacao que participam da compilacao do nosso .iss:
# compilador, DLL do compilador, runtime embutido no instalador
# (classico e custom style do WizardStyle=modern), loader, helpers
# LZMA (Compression=lzma2), idioma padrao (sem [Languages] no .iss,
# vale o Default.isl em ingles) e a licenca da edicao. Nenhum plugin,
# ISPP ou .isl adicional e usado pelo script gerado.
PINNED_FILES = {
    'ISCC.exe': (1456272, '0a8757031b33777e4c9cbffee40f11a5062b36d25c'
                          'be144c1db73b6102b80ad7'),
    'ISCmplr.dll': (1524880, '85a1e3090d3a5b85319f001b7c8f9ecfad45f37'
                             'eff030a67bbe29ef58b7aa2c3'),
    'Setup.e32': (4427264, 'a80d75ba8d8c336050c37f7707de8bb017cc93597'
                           '329e0ea18d474156b3e0da5'),
    'SetupCustomStyle.e32': (5810688, '9675a2a5c78c66b691cc80270031da'
                                      '42bebad5725fbf60853cb4e5f90251bd5e'),
    'SetupLdr.e32': (950272, '5475964893adbb33ccc420ad4d88bbdff27dfaa'
                             'ca7580cd6058ea2798893490d'),
    'islzma.dll': (139408, '8af307ce3738ab1d37cc7e76b2f76615e2045597'
                           'd4367c3e40d52b5f2fbd353d'),
    'islzma32.exe': (203408, 'fd977c3ac44c56997d2b4fd6647e97e2457c439'
                             '91a6ae26a4b2252c0eabdfebb'),
    'islzma64.exe': (226448, '87a50495aff580b78cad57906a765d3cf28ca5'
                             '08cfa95c24c1247c286ddf71b2'),
    'Default.isl': (21993, '42a5f6f7dbbddf26cc278f67db5d894235ce1d12'
                           '6a6856702e31bd02023a1316'),
    'license.txt': (LICENSE_SIZE, LICENSE_SHA256),
}
# VERSIONINFO real do ISCC.exe 6.7.3 (medido, nao presumido).
EXPECTED_VERSIONINFO = {
    'FileVersion': '0.0.0.0',
    'ProductVersion': '0.0.0.0',
    'CompanyName': 'Jordan Russell',
    'ProductName': 'Inno Setup',
    'FileDescription': 'Inno Setup Command-Line Compiler',
}
EXPECTED_SIGNER_SUBJECT = 'CN=Pyrsys B.V., O=Pyrsys B.V., S=Noord-Holland, C=NL'
EXPECTED_SIGNER_THUMBPRINT = 'E0AB19C8D38CBF9C44709925122A7A02F8C70CB7'
ENV_OVERRIDE = 'SENTINELCORE_ISCC'


def declaration():
    """Declaracao fechada do compilador exigido (manifesto/.iss)."""
    size, digest = PINNED_FILES['ISCC.exe']
    return {
        'name': 'Inno Setup',
        'version': VERSION,
        'source': SOURCE,
        'iscc_size': size,
        'iscc_sha256': digest,
        'iscc_file_version': EXPECTED_VERSIONINFO['FileVersion'],
        'authenticode_signer': EXPECTED_SIGNER_SUBJECT,
        'authenticode_thumbprint': EXPECTED_SIGNER_THUMBPRINT,
        'license_file': 'docs/licencas-terceiros/' + LICENSE_FILE,
        'license_sha256': LICENSE_SHA256,
        'language': 'Default.isl (ingles padrao; sem [Languages] no .iss)',
        'plugins': 'nenhum (sem ISPP, sem .isl adicional)',
        'compile_gate': 'separado: gerar o .iss nao compila nem publica; '
                        'compilar exige ISCC verificado por este pin',
    }


def candidate_paths(explicit=None, environ=None):
    """Candidatos deterministicos; o primeiro existente e o julgado.

    Ordem: caminho explicito, variavel de ambiente, instalacao por
    usuario (winget), Program Files (x86), Program Files. PATH nao e
    consultado: compilador achado por acaso nao e identidade.
    """
    environ = os.environ if environ is None else environ
    candidates = []
    if explicit:
        candidates.append(Path(explicit))
    if environ.get(ENV_OVERRIDE):
        candidates.append(Path(environ[ENV_OVERRIDE]))
    for var in ('LOCALAPPDATA', 'ProgramFiles(x86)', 'ProgramFiles'):
        base = environ.get(var)
        if base:
            sub = 'Programs' if var == 'LOCALAPPDATA' else ''
            candidates.append(Path(base, sub, 'Inno Setup 6', 'ISCC.exe'))
    seen, unique = set(), []
    for candidate in candidates:
        key = str(candidate).lower()
        if key not in seen:
            seen.add(key)
            unique.append(candidate)
    return unique


def windows_metadata(iscc_path):
    """VERSIONINFO + Authenticode reais via PowerShell (somente leitura)."""
    script = (
        "$p = $env:SENTINELCORE_ISCC_PATH; $f = Get-Item -LiteralPath $p; "
        "$v = $f.VersionInfo; $s = Get-AuthenticodeSignature -LiteralPath $p; "
        "[ordered]@{ FileVersion = $v.FileVersion; "
        "ProductVersion = $v.ProductVersion; CompanyName = $v.CompanyName; "
        "ProductName = $v.ProductName; FileDescription = $v.FileDescription; "
        "SignatureStatus = [string]$s.Status; "
        "SignerSubject = $s.SignerCertificate.Subject; "
        "SignerThumbprint = $s.SignerCertificate.Thumbprint } "
        "| ConvertTo-Json -Compress")
    env = dict(os.environ, SENTINELCORE_ISCC_PATH=str(iscc_path))
    result = subprocess.run(
        ['powershell', '-NoProfile', '-NonInteractive', '-Command', script],
        capture_output=True, text=True, timeout=120, env=env)
    if result.returncode != 0:
        raise ValueError('metadata query failed: ' + result.stderr.strip())
    return json.loads(result.stdout)


def verify(iscc_path=None, environ=None, metadata_reader=None):
    """Verifica a instalacao pinada; levanta ValueError em divergencia.

    Nunca baixa, instala ou procura outra versao: ausente, arquivo
    divergente, metadado divergente ou assinatura invalida recusam.
    """
    candidates = candidate_paths(iscc_path, environ)
    environ = os.environ if environ is None else environ
    if iscc_path or environ.get(ENV_OVERRIDE):
        # Caminho nomeado e autoritativo: ausente/divergente recusa,
        # nunca cai para outra instalacao que por acaso exista.
        chosen = candidates[0] if candidates[0].is_file() else None
    else:
        chosen = next((c for c in candidates if c.is_file()), None)
    if chosen is None:
        raise ValueError(
            'Inno Setup {} pinado nao encontrado (procurado em: {}); '
            'instale a edicao oficial {} -- nada e baixado '
            'automaticamente'.format(
                VERSION, '; '.join(str(c) for c in candidates) or 'nenhum',
                VERSION))
    if chosen.name.lower() != 'iscc.exe' or chosen.is_symlink():
        raise ValueError('ISCC recusado (nome/link): ' + str(chosen))
    root = chosen.parent
    checked = {}
    for name, (size, digest) in PINNED_FILES.items():
        path = root / name
        if path.is_symlink() or not path.is_file():
            raise ValueError('arquivo pinado ausente/link: ' + name)
        data = path.read_bytes()
        actual = hashlib.sha256(data).hexdigest()
        if len(data) != size or actual != digest:
            raise ValueError(
                'divergencia do pin Inno Setup {}: {} tem {} bytes '
                'sha256 {}, esperado {} bytes sha256 {}'.format(
                    VERSION, name, len(data), actual, size, digest))
        checked[name] = actual
    reader = metadata_reader or windows_metadata
    metadata = reader(chosen)
    for field, expected in EXPECTED_VERSIONINFO.items():
        if metadata.get(field) != expected:
            raise ValueError(
                'VERSIONINFO divergente: {}={!r}, esperado {!r}'.format(
                    field, metadata.get(field), expected))
    if metadata.get('SignatureStatus') != 'Valid':
        raise ValueError('Authenticode do ISCC nao valido: {!r}'.format(
            metadata.get('SignatureStatus')))
    if metadata.get('SignerSubject') != EXPECTED_SIGNER_SUBJECT:
        raise ValueError('assinante Authenticode divergente: {!r}'.format(
            metadata.get('SignerSubject')))
    if metadata.get('SignerThumbprint') != EXPECTED_SIGNER_THUMBPRINT:
        raise ValueError('thumbprint Authenticode divergente: {!r}'.format(
            metadata.get('SignerThumbprint')))
    return {'version': VERSION, 'iscc': str(chosen), 'files': checked,
            'metadata': {k: metadata.get(k) for k in
                         list(EXPECTED_VERSIONINFO) +
                         ['SignatureStatus', 'SignerSubject',
                          'SignerThumbprint']}}


def main(argv=None):
    parser = argparse.ArgumentParser(description=__doc__)
    parser.add_argument('--verificar-iscc', action='store_true',
                        help='Verifica o ISCC pinado; nunca baixa/compila.')
    parser.add_argument('--iscc', help='Caminho explicito do ISCC.exe.')
    args = parser.parse_args(argv)
    if not args.verificar_iscc:
        print('Bloqueado: verificacao exige --verificar-iscc.',
              file=sys.stderr)
        return 2
    try:
        report = verify(args.iscc)
    except (OSError, ValueError, subprocess.SubprocessError) as exc:
        print('INNO_SETUP_PIN_RECUSADO: ' + str(exc), file=sys.stderr)
        return 1
    print('INNO_SETUP_PIN_OK=' + report['version'])
    print('ISCC=' + report['iscc'])
    print('ISCC_SHA256=' + report['files']['ISCC.exe'])
    return 0


if __name__ == '__main__':
    sys.exit(main())
