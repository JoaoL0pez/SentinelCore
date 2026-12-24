# DESK-35 — Correções da revisão cruzada

- URL: credenciais na URL e IP local/privado bloqueiam abertura (`CanOpen=false`), faixas 10/8, 127/8, 172.16/12, 192.168/16, 169.254/16, 100.64/10, ::1, fe80::/10, fc00::/7 e IPv4 mapeado.
- JSON local inválido/grande/entradas inválidas em assinaturas/regras gera aviso `config-local-invalida` visível nos achados da vistoria; fallback embutido declarado, nunca silencioso.
- Sem rede, sem amostras reais; sem sinais não é garantia de limpo/seguro.
