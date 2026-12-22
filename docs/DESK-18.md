# DESK-18 — Atualizador via GitHub (somente leitura/verificação)

Distribuição definida: GitHub open source, sem canal próprio; o
atualizador é conveniência opt-in, nunca requisito. Neste bloco só
verificação de versão somente leitura com fixtures e fontes
declaradas; nenhum download, instalação ou rede de produção.
Rede real, download, instalação aplicada e publicação/push são
gates separados com autorização expressa do mantenedor. Descoberta
não autoriza ação; desconhecido nunca é "atualizado".

## 18A — Modelo de verificação somente leitura (candidato)

`UpdateCheckFlow.cs` puro, sem WPF/rede: fonte fixture declarada em
memória como única fonte aceita, consentimento vinculado de uso
único (≤2 minutos, escopo com versão/canal/repositório oficial),
estados fechados nova/sem nova/indisponível, cobertura
completa/parcial/indisponível com motivos fechados, sem nova versão
só com cobertura completa e coleta fresca, versão pública não
atribuída como indisponível honesto sem consultar fonte, resultado
volátil de até 5 minutos e Dispose determinístico. Ver
`docs/evidencias/DESK-18A.md`.

## Próximos subpassos

18B fonte declarada com fixtures (transporte simulado, adaptador
HTTPS inalcançável provado), 18C UI honesta sem baixar/instalar,
18D homologação integrada limitada com a declaração máxima do bloco.
