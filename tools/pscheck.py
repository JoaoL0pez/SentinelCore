# Verificador aproximado de sintaxe PowerShell: balanceamento de (), {}, [] respeitando strings, here-strings, comentários e $() em strings
import sys
src = open(sys.argv[1], encoding='utf-8-sig').read()
i, n, line = 0, len(src), 1
stack = []  # (char, line)
mode = ['code']  # pilha de modos: code, dq (string dupla), sub (subexpr dentro de dq)
pairs = {')':'(', '}':'{', ']':'['}
errs = []
def at_line_start(pos):
    j = pos-1
    while j >= 0 and src[j] in ' \t': j -= 1
    return j < 0 or src[j] == '\n'
while i < n:
    c = src[i]
    if c == '\n': line += 1
    m = mode[-1]
    if m in ('code','sub'):
        if c == '#' :
            while i < n and src[i] != '\n': i += 1
            continue
        if src.startswith('<#', i):
            j = src.find('#>', i); line += src[i:j].count('\n'); i = j+2; continue
        if src.startswith("@'", i) and src[i+2:i+4] in ('\r\n','\n\r') or src.startswith("@'\n", i):
            j = src.find("\n'@", i); j = n if j < 0 else j; line += src[i:j+1].count('\n'); i = j+3; continue
        if src.startswith('@"', i) and src[i+2] in '\r\n':
            j = src.find('\n"@', i); line += src[i:j+1].count('\n'); i = j+3; continue
        if c == "'":
            j = i+1
            while True:
                k = src.find("'", j)
                if k < 0: errs.append(f'linha {line}: aspa simples sem fim'); k = n; break
                if k+1 < n and src[k+1] == "'": j = k+2; continue
                break
            line += src[i:k].count('\n'); i = k+1; continue
        if c == '`': i += 2; continue
        if c == '"': mode.append('dq'); i += 1; continue
        if c in '({[':
            stack.append((c, line, len(mode)))
        elif c in ')}]':
            if not stack: errs.append(f'linha {line}: fechamento {c} sem abertura')
            else:
                o, l, md = stack.pop()
                if o != pairs[c]: errs.append(f'linha {line}: {c} fecha {o} aberto na linha {l}')
                if c == ')' and md == 'SUB':
                    mode.pop()  # fim do $( ) -> volta para dq
        i += 1; continue
    if m == 'dq':
        if c == '`': i += 2; continue
        if c == '"':
            if i+1 < n and src[i+1] == '"': i += 2; continue
            mode.pop(); i += 1; continue
        if src.startswith('$(', i):
            mode.append('sub'); stack.append(('(', line, 'SUB')); i += 2; continue
        i += 1; continue
if len(sys.argv)>2:
    pass
for o, l, _ in stack: errs.append(f'linha {l}: {o} não fechado')
if len(mode) > 1: errs.append(f'modo final {mode}')
print('\n'.join(errs[:30]) if errs else 'OK: delimitadores balanceados')
