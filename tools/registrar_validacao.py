"""Atualiza documentos a partir de evidencias declaradas. Preview por padrao."""
import argparse
import difflib
import hashlib
import json
from pathlib import Path
import re
import sys
import subprocess
import unicodedata
from datetime import date

ROOT = Path(__file__).resolve().parent.parent


def read(path):
    return path.read_text(encoding='utf-8-sig')


def git(root, *args):
    result = subprocess.run(['git', '-C', str(root), *args],
                            capture_output=True, text=True, encoding='utf-8', errors='replace')
    if result.returncode != 0:
        raise ValueError(f'Git: {" ".join(args)}: {result.stderr.strip() or "verificacao falhou"}')
    return result.stdout.strip()


def contexto(root):
    return {'branch': git(root, 'branch', '--show-current'),
            'base_commit': git(root, 'rev-parse', 'HEAD')}


def verificar_contexto(root, data):
    modo = data.get('modo')
    if modo == 'historico':
        for campo in ('commit_implementacao', 'commit_integracao'):
            valor = data.get(campo, '')
            if not isinstance(valor, str) or not re.fullmatch(r'[0-9a-f]{7,64}', valor):
                raise ValueError(f'Commit historico invalido: {campo}')
            git(root, 'rev-parse', '--verify', valor + '^{commit}')
        git(root, 'merge-base', '--is-ancestor', data['commit_implementacao'], data['commit_integracao'])
        git(root, 'merge-base', '--is-ancestor', data['commit_integracao'], 'refs/heads/main')
        return False
    if modo != 'ativo':
        raise ValueError('Manifesto sem modo ativo/historico: nao pode atualizar documentos.')
    atual = contexto(root)
    if not atual['branch'] or atual['branch'] == 'main':
        raise ValueError('Use uma branch de desenvolvimento para registrar validacao ativa.')
    for campo, valor in atual.items():
        if data.get(campo) != valor:
            raise ValueError(f'Manifesto desatualizado ou de outra branch: {campo}. Atual: {valor}')
    return True


def verificar_relatorio(root, data):
    """Optional binding to the complete local report, never to a compact copy."""
    if 'validacao_sha256' not in data:
        return
    from contexto_integridade import fingerprint, safe_file, desktop_bundle_hash, service_bundle_hash
    expected = data['validacao_sha256']
    if not isinstance(expected, str) or not re.fullmatch(r'[a-f0-9]{64}', expected):
        raise ValueError('SHA-256 do relatorio invalido.')
    path = safe_file(root, 'relatorios/desenvolvimento/validacao.json')
    if not path or path.stat().st_size > 20_000_000:
        raise ValueError('Relatorio completo ausente ou acima do limite.')
    raw = path.read_bytes()
    if hashlib.sha256(raw).hexdigest() != expected:
        raise ValueError('SHA-256 do relatorio completo divergente.')
    report = json.loads(raw)
    if (not isinstance(report, dict) or report.get('schema') != 2 or report.get('tipo') == 'resumo' or report.get('status') != 'aprovado'
            or report.get('branch') != data.get('branch') or report.get('base_commit') != data.get('base_commit')
            or not isinstance(report.get('etapas'), list) or not report['etapas']
            or not all(isinstance(s, dict) and s.get('status') == 'aprovado' and s.get('codigo_saida') == 0 for s in report['etapas'])
            or report.get('sha256_entradas_antes') != report.get('sha256_entradas_depois')
            or report.get('sha256_entradas_depois') != fingerprint(root)
            or report.get('sha256_tecnico') != fingerprint(root, include_generated=True)):
        raise ValueError('Relatorio nao aprovado, incompleto ou divergente da base tecnica atual.')
    if report.get('sha256_desktop_bundle') is not None and report['sha256_desktop_bundle'] != desktop_bundle_hash(root):
        raise ValueError('Pacote desktop divergente; revalidar.')
    service = report.get('sha256_service_lab_bundle')
    if service is not None or any(s.get('id') == 'service_lab_build' for s in report['etapas']):
        if (not isinstance(service, str) or not re.fullmatch(r'[a-f0-9]{64}', service)
                or service != service_bundle_hash(root) or service != service_bundle_hash(root, copied=True)):
            raise ValueError('Pacote ServiceLab divergente; revalidar.')


def sem_acento(text):
    return ''.join(c for c in unicodedata.normalize('NFD', text.casefold())
                   if not unicodedata.combining(c))


def verificar_registro_manual(text, task, diario=False):
    if f'<!-- validacao:{task} -->' in text:
        return
    for heading in re.findall(r'(?m)^#{2,6}\s+([^\n]+)', text):
        if diario and re.search(r'(?<![A-Z0-9-])' + re.escape(task) + r'(?![A-Z0-9-])', heading, re.I):
            raise ValueError(f'Registro manual existente no diario: {task}; preserve ou migre explicitamente.')
        if not diario and re.search(r'\b(homologacao|validacao registrada)\b', sem_acento(heading)):
            raise ValueError(f'Possivel homologacao manual existente nas evidencias: {task}; revise antes de migrar.')


def block(text, key, body, before=None):
    start, end = f'<!-- validacao:{key} -->', f'<!-- /validacao:{key} -->'
    new = f'{start}\n{body.rstrip()}\n{end}'
    if text.count(start) != text.count(end) or text.count(start) > 1:
        raise ValueError(f'Marcadores inconsistentes: {key}')
    if start in text:
        a, b = text.index(start), text.index(end)
        if b < a:
            raise ValueError(f'Marcadores invertidos: {key}')
        return text[:a] + new + text[b + len(end):]
    if before and before in text:
        return text.replace(before, new + '\n\n' + before, 1)
    return text.rstrip() + '\n\n' + new + '\n'


def section(text, heading, body):
    pattern = rf'(?m)^{re.escape(heading)}[ \t]*\n[\s\S]*?(?=^## |\Z)'
    result, count = re.subn(pattern, lambda _: heading + '\n' + body.rstrip() + '\n\n', text)
    if count != 1:
        raise ValueError(f'Secao ausente ou duplicada: {heading}')
    return result


def prepare(root, data):
    keys = ('id', 'roadmap_id', 'titulo', 'data', 'estado', 'estado_roadmap', 'proxima_acao', 'resultados', 'pendencias')
    for k in keys:
        if k not in data:
            raise ValueError(f'Campo obrigatorio: {k}')
    for k in ('id', 'roadmap_id'):
        if not re.fullmatch(r'[A-Z][A-Z0-9-]{1,30}', data[k]):
            raise ValueError(f'ID invalido: {k}')
    baseline_keys = [k for k in ('baseline', 'baseline_acrescimo') if k in data]
    if len(baseline_keys) != 1:
        raise ValueError('Informe baseline ou baseline_acrescimo, exclusivamente.')
    for k in ('titulo', 'estado', 'estado_roadmap', 'proxima_acao', *baseline_keys):
        if not isinstance(data[k], str) or not data[k].strip() or '\n' in data[k] or '\r' in data[k] or '<!--' in data[k]:
            raise ValueError(f'Campo textual invalido: {k}')
    if '|' in data['estado_roadmap']:
        raise ValueError('Estado do roadmap nao pode conter |')
    date.fromisoformat(data['data'])
    for k in ('resultados', 'pendencias'):
        if not isinstance(data[k], list) or not data[k] or any(not isinstance(x, str) or not x.strip() or '\n' in x or '\r' in x or '<!--' in x for x in data[k]):
            raise ValueError(f'Lista invalida: {k}')
    task = data['id']
    ev = f'docs/evidencias/{task}.md'
    body = (f"## Validacao registrada — {task}\n\n"
            f"**Data:** {data['data']}\\\n**Estado:** {data['estado']}\\\n"
            f"**Branch e base antes do commit:** {data.get('branch', 'nao informada')} / {data.get('base_commit', 'nao informado')}\\\n"
            f"**Origem:** resultados declarados pelo mantenedor; esta ferramenta nao executa testes.\n\n"
            '**Resultados:**\n\n' + '\n'.join('- ' + x for x in data['resultados']) +
            '\n\n**Pendencias e limites:**\n\n' + '\n'.join('- ' + x for x in data['pendencias']) +
            f"\n\n**Proxima acao:** {data['proxima_acao']}\n")
    names = ['ROADMAP.md', 'docs/ESTADO_ATUAL.md', 'docs/DIARIO_DESENVOLVIMENTO.md', ev]
    old = {n: read(root/n) if (root/n).exists() else '' for n in names}
    for n in names[:3]:
        if not old[n]:
            raise ValueError(f'Documento obrigatorio ausente: {n}')
    verificar_registro_manual(old[names[2]], task, diario=True)
    verificar_registro_manual(old[ev], task)
    new = dict(old)
    lines = old[names[0]].splitlines(keepends=True)
    hits = [i for i, line in enumerate(lines) if re.match(r'^\|\s*' + re.escape(data['roadmap_id']) + r'\s*\|', line)]
    if len(hits) != 1:
        raise ValueError('ID do roadmap ausente ou duplicado')
    i = hits[0]
    cols = lines[i].rstrip('\n').split('|')
    if len(cols) != 7 or cols[-1].strip():
        raise ValueError('Formato da tabela do roadmap inesperado')
    cols[-2] = ' ' + data['estado_roadmap'] + ' '
    lines[i] = '|'.join(cols) + '\n'
    new[names[0]] = ''.join(lines)
    if 'baseline_acrescimo' in data:
        matches = re.findall(r'(?m)^## Baseline[ \t]*\n([\s\S]*?)(?=^## |\Z)', old[names[1]])
        if len(matches) != 1 or not matches[0].strip():
            raise ValueError('Secao Baseline ausente, duplicada ou vazia.')
        baseline = matches[0].strip()
        addition = data['baseline_acrescimo']
        if not baseline.endswith('\n\n' + addition) and baseline != addition:
            if addition in baseline:
                raise ValueError('Acrescimo do baseline ja presente em posicao inesperada.')
            baseline += '\n\n' + addition
    else:
        baseline = data['baseline']
    current = section(old[names[1]], '## Baseline', baseline)
    new[names[1]] = section(current, '## Próxima ação', f"**Ultima entrega:** {task} — {data['titulo']} ({data['estado']}).\n\n**Proxima acao:** {data['proxima_acao']}\n\nConsulte `{ev}` para resultados e pendencias. Este registro substitui o estado anterior, sem apagar as evidencias historicas.")
    new[names[2]] = block(old[names[2]], task, body, '## Modelo para futuras entregas')
    new[ev] = block(old[ev] or f'# {task} — {data["titulo"]}\n', task, body)
    changelog_keys = ('changelog_pendente', 'changelog_final')
    if any(k in data for k in changelog_keys):
        prefix = '- ' + task + ':'
        for k in changelog_keys:
            value = data.get(k)
            if (not isinstance(value, str) or not value.startswith(prefix + ' ') or
                    value.rstrip() != value or any(x in value for x in ('\n', '\r', '<!--'))):
                raise ValueError('Entrada CHANGELOG invalida: ' + k)
        path = 'CHANGELOG.md'
        old[path] = read(root/path)
        lines = old[path].splitlines(keepends=True)
        hits = [i for i, line in enumerate(lines) if line.startswith(prefix)]
        headings = [i for i, line in enumerate(lines) if line.rstrip('\n') == '## Nao lancado' or line.rstrip('\n') == '## Não lançado']
        if len(hits) != 1 or len(headings) != 1:
            raise ValueError('Entrada CHANGELOG ou secao Nao lancado ausente ou duplicada.')
        i = hits[0]
        end = next((j for j in range(headings[0]+1, len(lines)) if lines[j].startswith('## ')), len(lines))
        if not headings[0] < i < end or lines[i].rstrip('\n') not in (data['changelog_pendente'], data['changelog_final']):
            raise ValueError('Entrada CHANGELOG divergente; nenhuma gravacao.')
        lines[i] = data['changelog_final'] + ('\n' if lines[i].endswith('\n') else '')
        new[path] = ''.join(lines)
    return old, new


def main():
    parser = argparse.ArgumentParser(description=__doc__)
    parser.add_argument('manifesto', type=Path, nargs='?')
    parser.add_argument('--contexto', action='store_true', help='Mostrar branch e HEAD para o manifesto ativo')
    parser.add_argument('--aplicar', action='store_true', help='Gravar apos revisar a previa')
    args = parser.parse_args()
    try:
        if args.contexto:
            if args.manifesto or args.aplicar:
                raise ValueError('--contexto deve ser usado sozinho')
            print(json.dumps(contexto(ROOT), ensure_ascii=False, indent=2))
            return 0
        if not args.manifesto:
            raise ValueError('Informe um manifesto ou --contexto')
        data = json.loads(read(args.manifesto))
        if not verificar_contexto(ROOT, data):
            print('Manifesto historico: integracao confirmada no Git. Nenhum documento alterado.')
            return 0
        verificar_relatorio(ROOT, data)
        old, new = prepare(ROOT, data)
        changed = [n for n in new if old[n] != new[n]]
        for n in changed:
            for line in difflib.unified_diff(old[n].splitlines(True), new[n].splitlines(True), 'antes/'+n, 'depois/'+n):
                sys.stdout.write(line if line.endswith('\n') else line + '\n')
        if not changed:
            print('Nenhuma alteracao necessaria.')
            return 0
        if not args.aplicar:
            print('\nPREVIA: nenhum arquivo gravado. Revise e use --aplicar.')
            return 0
        verificar_contexto(ROOT, data)
        verificar_relatorio(ROOT, data)
        for n in changed:
            path = ROOT/n
            path.parent.mkdir(parents=True, exist_ok=True)
            tmp = path.with_name(path.name + '.validacao.tmp')
            tmp.write_text(new[n], encoding='utf-8', newline='\n')
            tmp.replace(path)
        print(f'\n{len(changed)} documento(s) atualizado(s). Revise git diff antes do commit.')
        return 0
    except (OSError, ValueError, TypeError, KeyError) as exc:
        print(f'ERRO: {exc}. Se houve gravacao parcial, confira git diff.', file=sys.stderr)
        return 1


if __name__ == '__main__':
    sys.exit(main())
