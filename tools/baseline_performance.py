"""DESK-70: baseline de performance somente medicao (sem telemetria/rede).

Mede coletas passivas locais (inventario de fontes/testes/docs do repo):
tempo de parede, CPU do processo e pico de RAM quando a plataforma
informa. Numero sem contexto (maquina/base/metodo) nao vira promessa:
a comparacao e orcamento de regressao sobre a baseline medida na mesma
maquina, nunca garantia em maquina de usuario nem score inventado.
Coleta que falha registra "nao-foi-possivel-medir", nunca zero/sucesso.
Nenhum limiar muda comportamento do produto.
"""
import argparse
import json
import os
import pathlib
import platform
import sys
import time

ROOT = pathlib.Path(__file__).resolve().parents[1]
SCHEMA = 1
MARGEM_PADRAO = 0.25
PISO_MS = 50.0


def _pico_ram_bytes():
    """Pico de RAM do processo, ou None quando nao foi possivel medir."""
    try:
        import resource
        rss = resource.getrusage(resource.RUSAGE_SELF).ru_maxrss
        # Linux: KiB; macOS: bytes.
        return rss if sys.platform == "darwin" else rss * 1024
    except Exception:
        pass
    try:  # Windows: WorkingSetSize via psapi, sem dependencia externa.
        import ctypes

        class PMC(ctypes.Structure):
            _fields_ = [("cb", ctypes.c_ulong),
                        ("PageFaultCount", ctypes.c_ulong)] + [
                (n, ctypes.c_size_t) for n in (
                    "PeakWorkingSetSize", "WorkingSetSize",
                    "QuotaPeakPagedPoolUsage", "QuotaPagedPoolUsage",
                    "QuotaPeakNonPagedPoolUsage", "QuotaNonPagedPoolUsage",
                    "PagefileUsage", "PeakPagefileUsage")]

        pmc = PMC()
        pmc.cb = ctypes.sizeof(pmc)
        ok = ctypes.windll.psapi.GetProcessMemoryInfo(
            ctypes.windll.kernel32.GetCurrentProcess(),
            ctypes.byref(pmc), pmc.cb)
        return int(pmc.PeakWorkingSetSize) if ok else None
    except Exception:
        return None


def medir(nome, coleta):
    """Executa uma coleta passiva e devolve a medicao honesta."""
    inicio = time.perf_counter()
    cpu_inicio = time.process_time()
    try:
        detalhe = coleta()
    except Exception as exc:  # falha e desconhecido, nao zero nem sucesso
        return {"nome": nome, "estado": "nao-foi-possivel-medir",
                "motivo": type(exc).__name__, "parede_ms": None,
                "cpu_ms": None, "pico_ram_bytes": None, "detalhe": None}
    parede = (time.perf_counter() - inicio) * 1000
    cpu = (time.process_time() - cpu_inicio) * 1000
    return {"nome": nome, "estado": "medido",
            "parede_ms": round(parede, 3), "cpu_ms": round(cpu, 3),
            "pico_ram_bytes": _pico_ram_bytes(), "detalhe": detalhe}


def _inventario(padrao, *pastas):
    def coleta():
        arquivos = 0
        bytes_total = 0
        for pasta in pastas:
            for caminho in sorted((ROOT / pasta).rglob(padrao)):
                if caminho.is_file():
                    arquivos += 1
                    bytes_total += caminho.stat().st_size
        if arquivos == 0:
            raise LookupError("coleta vazia")
        return {"arquivos": arquivos, "bytes": bytes_total}
    return coleta


COLETAS = (
    ("inventario-fontes-desktop", _inventario("*.cs", "desktop")),
    ("inventario-testes", _inventario("test_*.py", "tests")),
    ("inventario-docs", _inventario("*.md", "docs")),
)


def coletar(maquina, base):
    return {
        "schema": SCHEMA,
        "contexto": {
            "maquina": maquina,
            "base": base,
            "metodo": "coleta passiva local em processo; parede="
                      "perf_counter, cpu=process_time, ram=pico do "
                      "processo quando a plataforma informa",
            "sistema": platform.system(),
            "python": platform.python_version(),
            "processadores_logicos": os.cpu_count(),
        },
        "medicoes": [medir(nome, coleta) for nome, coleta in COLETAS],
        "promessa": None,
    }


def comparar(baseline, atual, margem=MARGEM_PADRAO):
    """Orcamento de regressao; contexto divergente nao e comparavel."""
    if baseline.get("schema") != SCHEMA or atual.get("schema") != SCHEMA:
        return {"resultado": "nao-foi-possivel-medir",
                "motivo": "schema divergente", "itens": {}}
    if (baseline["contexto"]["maquina"] != atual["contexto"]["maquina"]):
        return {"resultado": "nao-foi-possivel-medir",
                "motivo": "maquina divergente da baseline", "itens": {}}
    antes = {m["nome"]: m for m in baseline["medicoes"]}
    itens = {}
    for medicao in atual["medicoes"]:
        nome = medicao["nome"]
        referencia = antes.get(nome)
        if (referencia is None or referencia["estado"] != "medido"
                or medicao["estado"] != "medido"):
            itens[nome] = "nao-foi-possivel-medir"
        elif (medicao["parede_ms"] > referencia["parede_ms"] * (1 + margem)
              and medicao["parede_ms"] - referencia["parede_ms"] > PISO_MS):
            itens[nome] = "regressao-acima-do-orcamento"
        else:
            itens[nome] = "dentro-do-orcamento"
    if "regressao-acima-do-orcamento" in itens.values():
        resultado = "regressao-acima-do-orcamento"
    elif "nao-foi-possivel-medir" in itens.values() or not itens:
        resultado = "nao-foi-possivel-medir"
    else:
        resultado = "dentro-do-orcamento"
    return {"resultado": resultado, "margem": margem, "piso_ms": PISO_MS,
            "itens": itens}


def main(argv=None):
    parser = argparse.ArgumentParser(description=__doc__)
    parser.add_argument("--maquina", required=True,
                        help="rotulo da maquina (contexto da baseline)")
    parser.add_argument("--base", required=True,
                        help="commit/base medido (contexto da baseline)")
    parser.add_argument("--saida", help="arquivo JSON novo (nunca sobrescreve)")
    parser.add_argument("--comparar", help="baseline JSON anterior")
    parser.add_argument("--margem", type=float, default=MARGEM_PADRAO)
    args = parser.parse_args(argv)
    atual = coletar(args.maquina, args.base)
    saida = {"coleta": atual}
    codigo = 0
    if any(m["estado"] != "medido" for m in atual["medicoes"]):
        codigo = 4
    if args.comparar:
        baseline = json.loads(pathlib.Path(args.comparar).read_text(
            encoding="utf-8"))["coleta"]
        comparacao = comparar(baseline, atual, args.margem)
        saida["comparacao"] = comparacao
        codigo = {"dentro-do-orcamento": 0,
                  "regressao-acima-do-orcamento": 3}.get(
                      comparacao["resultado"], 4)
    texto = json.dumps(saida, ensure_ascii=False, indent=2, sort_keys=True)
    if args.saida:
        destino = pathlib.Path(args.saida)
        with destino.open("x", encoding="utf-8") as arquivo:
            arquivo.write(texto + "\n")
    print(texto)
    return codigo


if __name__ == "__main__":
    raise SystemExit(main())
