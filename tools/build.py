"""Render the legacy artifacts deterministically; --check never writes them."""
import argparse
from pathlib import Path
import re
import sys

ROOT = Path(__file__).resolve().parents[1]

FINALIZER = """
} finally {
    if ($scOwnedLease) {
        if (Close-SCServerResources $listener $Script:Job $Script:Motor) { Close-SCInstanceLease $scOwnedLease }
        else { throw 'Encerramento do motor nao confirmado.' }
    }
}
exit 0
"""


def render_artifacts(root):
    b = Path(root) / "src"
    html = (b/'ui.html').read_text(encoding='utf-8')
    if re.search(r"^'@", html, re.M):
        raise ValueError("here-string terminator inside html")
    parts = [(b/f).read_text(encoding='utf-8') for f in ['01_base.ps1','02_diagnostico.ps1','03_analise.ps1','04_limpeza_otimizacao.ps1','05_rede_reparo_updates.ps1','06_tarefas.ps1']]
    ui = "\n# =====================================================================\n# INTERFACE DO PAINEL (HTML/CSS/JS embutidos - sem downloads externos)\n# =====================================================================\n$Global:SCHtml = @'\n" + html.rstrip('\n') + "\n'@\n"
    srv = (b/'07_servidor.ps1').read_text(encoding='utf-8')
    # Keep individual source modules parseable; wrap the generated server lifetime.
    marker = '# SC_INSTANCE_SCOPE_BEGIN: build.py wraps the remaining generated script in try/finally.'
    if parts[0].count(marker) != 1 or srv.count('# SC_INSTANCE_SCOPE_END:') != 1:
        raise ValueError('Unexpected server lifetime markers')
    if parts[0].count(marker + '\n$scOwnedLease = $null\n') != 1:
        raise ValueError('Unexpected lease initialization anchor')
    parts[0] = parts[0].replace(marker, marker + '\ntry {', 1)
    # Initialize the owner before entering try so a failed gate cannot release a stale variable.
    parts[0] = parts[0].replace('try {\n$scOwnedLease = $null', '$scOwnedLease = $null\ntry {', 1)
    txt = (''.join(parts) + ui + srv + FINALIZER).replace('\r\n','\n').replace('\n','\r\n')
    bat1 = '@echo off\r\ntitle SentinelCore - Painel legado\r\nrem Abre o painel no navegador (pede permissao de administrador). Basta dar dois cliques.\r\npowershell.exe -NoProfile -ExecutionPolicy Bypass -File "%~dp0StationCare.ps1" %*\r\nif errorlevel 1 pause\r\n'
    bat2 = '@echo off\r\ntitle SentinelCore - Manutencao automatica\r\nrem Modo automatico suspenso durante FND-05A; retorna codigo 3 sem iniciar manutencao.\r\nrem Codigo de saida: 0 = saudavel, 1 = avisos, 2 = critico, 3 = falha ou execucao incompleta.\r\nrem Relatorios em pasta de rede: StationCare_Automatico.bat -PastaRelatorio "\\\\servidor\\ti\\relatorios"\r\npowershell.exe -NoProfile -ExecutionPolicy Bypass -File "%~dp0StationCare.ps1" -Automatico %*\r\nexit /b %errorlevel%\r\n'
    return {"StationCare.ps1": b'\xef\xbb\xbf' + txt.encode('utf-8'),
            "StationCare.bat": bat1.encode('ascii'),
            "StationCare_Automatico.bat": bat2.encode('ascii')}


def main(argv=None, root=ROOT):
    cli = argparse.ArgumentParser(description=__doc__)
    cli.add_argument('--check', action='store_true', help='Conferir bytes sem gravar artefatos.')
    args = cli.parse_args(argv)
    root = Path(root).resolve()
    try:
        artifacts = render_artifacts(root)
        mismatches = []
        for name, expected in artifacts.items():
            target = root / name
            if target.is_symlink() or target.resolve() != target:
                raise ValueError('Artefato redirecionado: ' + name)
            if args.check and (not target.is_file() or target.read_bytes() != expected):
                mismatches.append(name)
        if args.check:
            if mismatches:
                print('Artefatos ausentes ou divergentes: ' + ', '.join(mismatches), file=sys.stderr)
                return 1
            print('BUILD_CHECK_OK')
        else:
            for name, data in artifacts.items():
                (root / name).write_bytes(data)
            print(len(artifacts['StationCare.ps1'].decode('utf-8-sig').splitlines()), 'linhas')
        return 0
    except (OSError, ValueError) as exc:
        print(str(exc), file=sys.stderr)
        return 1


if __name__ == '__main__':
    sys.exit(main())
