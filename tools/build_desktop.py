"""Prepare embedded mock from the existing UI; compile on Windows only."""
from pathlib import Path
import json
import os
import shutil
import subprocess
import sys

ROOT = Path(__file__).resolve().parents[1]
PROJECT = Path('desktop/SentinelCore.Desktop')
EXE = PROJECT / 'bin/Release/net10.0-windows/win-x64/SentinelCore.exe'


def replace_once(text, old, new):
    if text.count(old) != 1:
        raise ValueError('Unexpected UI anchor: ' + old[:70])
    return text.replace(old, new, 1)


def section(text, start, end, new):
    if text.count(start) != 1 or text.count(end) != 1:
        raise ValueError('Unexpected UI section')
    a, b = text.index(start), text.index(end)
    if b <= a:
        raise ValueError('Invalid UI section order')
    return text[:a] + new + '\n' + text[b:]


def render_mock(root=ROOT):
    # Existing mock fixtures only; importing does not start a server.
    import mock_server as mock
    html = (root/'src/ui.html').read_text(encoding='utf-8')
    data = {'results':{k:mock.RES[k] for k in ('analise','inicializacao')}}
    # Prevent script termination if a fixture contains markup.
    fixture = 'const FIX = ' + json.dumps(data, ensure_ascii=True).replace('<', '\\u003c') + ';\n'
    csp = '<meta http-equiv="Content-Security-Policy" content="default-src \'none\'; script-src \'unsafe-inline\'; style-src \'unsafe-inline\'; img-src data:; connect-src \'none\'; object-src \'none\'; base-uri \'none\'; form-action \'none\'; frame-src \'none\'">'
    html = replace_once(html, '<head>', '<head>\n'+csp)
    html = section(html, '// Bootstrap only from the fragment;', 'const arr =', '')
    html = section(html, 'async function api(path, body){', 'function toast(', fixture+(root/PROJECT/'mock.js').read_text(encoding='utf-8'))
    html = section(html, 'async function atualizarStatus(){', 'function tabHist(', (root/PROJECT/'overview.js').read_text(encoding='utf-8'))
    html = section(html, 'async function baixarArquivo(nome){', "document.addEventListener('click', e => {", "async function baixarArquivo(nome){toast('Download indisponível no protótipo.','erro');}")
    html = section(html, 'function pgConfig(){', 'async function salvarConfig(){', "function pgConfig(){return '<h1>Configurações</h1><p>Indisponível no protótipo DESK-02.</p>';}")
    html = section(html, 'async function encerrar(){', '/* ======================= RENDERIZAÇÃO DE RESULTADOS', "async function encerrar(){toast('Feche a janela pelo X.');}")
    html = replace_once(html, "['diagnostico','Diagnóstico completo']", "['diagnostico','Diagnóstico básico']")
    html = replace_once(html, "else if (p === 'relatorios') c.innerHTML = pgRelatorios();", "else if (p === 'diagnostico') c.innerHTML = pgDesktopDiagnosis();\n  else if (p === 'relatorios') c.innerHTML = pgRelatorios();")
    html = replace_once(html, 'S.pag = p; location.hash = p;', 'S.pag = p;')
    html = section(html, '  if (!TOKEN)', '  montarNav(); render();', "  S.pag = 'visao';")
    html = replace_once(html, '<title>SentinelCore — painel legado</title>', '<title>SentinelCore — DESK-03E</title>')
    html = replace_once(html, '<b>SentinelCore</b><span>Painel legado</span>', '<b>SentinelCore</b><span>DESK-03E · LEITURA</span>')
    html = replace_once(html, 'S.stT = setInterval(() => { tick++; if (!document.hidden || tick % 12 === 0) atualizarStatus(); }, 5000);', 'S.stT = null;')
    html = html.replace('StationCare.bat', 'aplicativo desktop').replace('Ao vivo', 'Simulado')
    if 'fetch(' in html or 'X-Token' in html or 'navigator.clipboard' in html or len(html.encode('utf-8')) >= 2*1024*1024:
        raise ValueError('Unsafe or oversized mock HTML')
    return html


def render_desktop(root=ROOT):
    """Embed the new read-only dashboard. render_mock remains a legacy regression fixture."""
    html = (root/PROJECT/'dashboard.html').read_text(encoding='utf-8')
    script = (root/PROJECT/'dashboard.js').read_text(encoding='utf-8')
    if '</script' in script.lower():
        raise ValueError('Unexpected script delimiter')
    html = replace_once(html, '/* DESKTOP_SCRIPT */', script)
    if any(term in html for term in ('fetch(', 'X-Token', 'navigator.clipboard', 'chrome.webview', 'localStorage')) or len(html.encode('utf-8')) >= 2*1024*1024:
        raise ValueError('Unsafe or oversized desktop HTML')
    # The existing renderer remains without a reverse channel. Only the isolated,
    # reviewed fixed-intent script is added after the original restrictions.
    actions = (root/PROJECT/'page_actions.js').read_text(encoding='utf-8')
    if '</script' in actions.lower() or any(term in actions for term in
            ('fetch(', 'X-Token', 'navigator.clipboard', 'localStorage', 'eval(', 'innerHTML', 'AddHostObject')):
        raise ValueError('Unsafe page action script')
    html = replace_once(html, '/* PAGE_ACTIONS_SCRIPT */', actions)
    # Only this isolated cosmetic script may access localStorage; no native intents.
    prefs = (root/PROJECT/'visual_preferences.js').read_text(encoding='utf-8')
    if '</script' in prefs.lower() or any(term in prefs for term in
            ('fetch(', 'postMessage', 'X-Token', 'navigator.clipboard', 'eval(', 'innerHTML', 'AddHostObject', 'XMLHttpRequest', 'WebSocket')):
        raise ValueError('Unsafe visual preference script')
    html = replace_once(html, '/* VISUAL_PREFERENCES_SCRIPT */', prefs)
    if len(html.encode('utf-8')) >= 2*1024*1024:
        raise ValueError('Oversized desktop HTML')
    return html


def main():
    if os.name != 'nt' or not shutil.which('dotnet'):
        print('Requer Windows e SDK .NET 10 x64.', file=sys.stderr)
        return 2
    try:
        target = ROOT/PROJECT/'obj/desktop-mock.html'
        target.parent.mkdir(parents=True, exist_ok=True)
        target.write_text(render_desktop(), encoding='utf-8')
        exe = ROOT/EXE
        if exe.exists():
            try: exe.unlink()
            except PermissionError as exc:
                print(f'Executável indisponível para build: {exe}. Feche o SentinelCore e tente novamente; se persistir, verifique permissões ou bloqueio do arquivo. {exc}', file=sys.stderr)
                return 1
        result = subprocess.run(['dotnet','build',str(PROJECT/'SentinelCore.Desktop.csproj'),'-c','Release','--nologo'], cwd=ROOT)
        if result.returncode or not exe.is_file(): return 1
        # Remove only the obsolete generated copy, never the source/test reference.
        stale = exe.parent/'ReadStatus.ps1'
        if stale.exists(): stale.unlink()
        print('DESKTOP_BUILD_OK')
        return 0
    except (OSError, ValueError) as exc:
        print(str(exc), file=sys.stderr)
        return 1

if __name__ == '__main__':
    sys.exit(main())
