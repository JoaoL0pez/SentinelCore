#!/usr/bin/env python3
"""Assina assinaturas/feed.json (DESK-53, ECDSA P-256/SHA-256).

Uso: python tools/assinar_feed.py CAMINHO_DA_CHAVE_PRIVADA_PEM

A chave privada nunca fica no repositório nem é impressa. O payload
canônico é o mesmo verificado pelo aplicativo (SignatureFeed.cs):
linhas fixas + assinaturas ordenadas por hash. Requer openssl no PATH.
"""
import base64
import json
import subprocess
import sys
import tempfile
from pathlib import Path

ROOT = Path(__file__).resolve().parent.parent
FEED = ROOT / "assinaturas" / "feed.json"


def canonical(feed):
    lines = ["sentinelcore-feed-v2", feed["version"], feed["publishedUtc"]]
    for item in sorted(feed["signatures"], key=lambda x: x["sha256"]):
        lines.append(f"{item['sha256'].lower()}|{item['name']}|{item['severity']}")
    return "\n".join(lines)


def main():
    if len(sys.argv) != 2:
        print(__doc__)
        return 2
    key = Path(sys.argv[1])
    if not key.is_file():
        print("chave privada não encontrada (caminho não impresso por segurança)")
        return 2
    feed = json.loads(FEED.read_text(encoding="utf-8"))
    feed["schema"] = 2
    payload = canonical(feed).encode("utf-8")
    with tempfile.NamedTemporaryFile(delete=False) as tmp:
        tmp.write(payload)
        tmp_path = tmp.name
    try:
        result = subprocess.run(
            ["openssl", "dgst", "-sha256", "-sign", str(key), tmp_path],
            capture_output=True, check=True)
    finally:
        Path(tmp_path).unlink(missing_ok=True)
    feed["signature"] = base64.b64encode(result.stdout).decode("ascii")
    ordered = {k: feed[k] for k in
               ("schema", "version", "publishedUtc", "signature", "signatures")}
    FEED.write_text(json.dumps(ordered, ensure_ascii=False,
                               separators=(",", ":")) + "\n", encoding="utf-8")
    print(f"feed assinado: versão {feed['version']}, "
          f"{len(feed['signatures'])} assinatura(s)")
    return 0


if __name__ == "__main__":
    raise SystemExit(main())
