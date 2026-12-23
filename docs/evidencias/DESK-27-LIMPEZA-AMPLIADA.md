# DESK-27 — Limpeza ampliada de caches do usuário (reversível)

Data: 23/12/2026. Base local pós-DESK-26 (beta3 publicada).

## Escopo
Categorias fechadas do usuário atual, somente primeiro nível, arquivos
antigos (criação e modificação), movidos para quarentena com manifesto
por categoria e Desfazer — nada é excluído de forma permanente:

- `CrashDumps` (`%LOCALAPPDATA%\CrashDumps`, `.dmp`, ≥30 dias);
- INetCache (`Microsoft\Windows\INetCache`, `.tmp/.temp/.dat/.cache/.bin`, ≥7 dias);
- D3DSCache (cache de shaders DirectX, mesmas extensões, ≥7 dias);
- Explorer (`thumbcache_*.db`/`iconcache_*.db`, ≥7 dias).

Limites por sessão: 1–32 arquivos, até 64 MiB; análise limitada a 128
candidatos. Rechecagem na hora de mover (categoria, nome sem travessia,
extensão/prefixo, atributos, idade, tamanho); divergência vira ignorado.

## Fora do escopo
Documentos/arquivos pessoais, perfis de navegador, Temp do Windows,
subpastas, recentes, executáveis/scripts, elevação e exclusão permanente.

## UI
Seção "Limpeza ampliada" na janela de manutenção: analisar, selecionar,
confirmar, mover para quarentena e desfazer, com textos honestos.

## Testes
Ledger C# DESK-27 com 10 casos sobre fixture descartável (nenhum arquivo
pessoal como alvo); validador e fixture Python atualizados.
