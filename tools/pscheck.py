"""Verificação estrutural simples de script PowerShell (DESK-51).

Implementação própria: percorre o texto uma vez, ignorando
comentários, strings simples/duplas e here-strings, e confere o
balanceamento de (), {} e []. Uso: pscheck.py <arquivo.ps1>
Saída de sucesso: "OK: delimitadores balanceados" (exit 0).
"""
import sys

OPEN = {"(": ")", "{": "}", "[": "]"}
CLOSE = {v: k for k, v in OPEN.items()}


def check(text):
    errors = []
    stack = []  # (char, linha)
    modes = ["code"]  # code | dq ; subexpr empilha ("code", profundidade)
    i, line, n = 0, 1, len(text)
    while i < n:
        ch = text[i]
        if ch == "\n":
            line += 1
            i += 1
            continue
        if modes[-1] == "dq":
            if ch == "`":
                i += 2
                continue
            if ch == '"':
                modes.pop()
                i += 1
                continue
            if text.startswith("$(", i):
                stack.append(("(", line))
                modes.append(("code", len(stack)))
                i += 2
                continue
            i += 1
            continue
        # modo código
        if ch == "#":
            while i < n and text[i] != "\n":
                i += 1
            continue
        if text.startswith("<#", i):
            end = text.find("#>", i + 2)
            if end < 0:
                errors.append(f"linha {line}: comentário de bloco não fechado")
                break
            line += text.count("\n", i, end)
            i = end + 2
            continue
        if ch == "@" and i + 1 < n and text[i + 1] in "\"'":
            quote = text[i + 1]
            marker = "\n" + quote + "@"
            end = text.find(marker, i + 2)
            if end < 0:
                errors.append(f"linha {line}: here-string não fechada")
                break
            line += text.count("\n", i, end)
            i = end + len(marker)
            continue
        if ch == "'":
            i += 1
            while i < n:
                if text[i] == "\n":
                    line += 1
                if text[i] == "'":
                    if i + 1 < n and text[i + 1] == "'":
                        i += 2
                        continue
                    break
                i += 1
            i += 1
            continue
        if ch == '"':
            modes.append("dq")
            i += 1
            continue
        if ch in OPEN:
            stack.append((ch, line))
        elif ch in CLOSE:
            if not stack or stack[-1][0] != CLOSE[ch]:
                errors.append(f"linha {line}: '{ch}' sem abertura correspondente")
            else:
                stack.pop()
                if (ch == ")" and isinstance(modes[-1], tuple)
                        and len(stack) < modes[-1][1]):
                    modes.pop()  # volta para a string dupla
        i += 1
    for ch, opened in stack:
        errors.append(f"linha {opened}: '{ch}' não fechado")
    return errors


def main(argv):
    if len(argv) != 2:
        print("uso: pscheck.py <arquivo.ps1>", file=sys.stderr)
        return 2
    with open(argv[1], encoding="utf-8-sig") as fh:
        errors = check(fh.read())
    if errors:
        for err in errors:
            print(err)
        return 1
    print("OK: delimitadores balanceados")
    return 0


if __name__ == "__main__":
    sys.exit(main(sys.argv))
