# Atualizador pronto para a estável — canal, âncora e re-hash

Fecha os bloqueadores do atualizador apontados na auditoria de
estabilização (canal estável, âncora anti-replay e re-conferência
antes de executar), sem mudar consentimento nem origem oficial.

## Canal

- Instalada estável só recebe estável: prerelease (beta/rc) nunca é
  oferecida a quem já está na estável.
- Instalada prerelease pode subir para prerelease maior ou para a
  estável correspondente (rc → estável).
- Versão instalada estável é reconhecida pela versão informacional
  do build de release; build de desenvolvimento (`1.0.0+hash`)
  continua não sendo versão pública e fica sem atualização.

## Âncora anti-replay

- Piso monotônico persistido localmente (`atualizador-ancora.txt`):
  a maior versão já instalada nesta máquina.
- Candidata menor ou igual à âncora nunca é oferecida, mesmo após
  reinstalação de versão antiga.
- Âncora ilegível recusa a seleção (fail-closed), nunca é ignorada.
- A âncora é só piso local: não autentica publicador nem substitui
  assinatura digital, que segue pendência de distribuição.

## Re-hash antes de executar

- O download verificado devolve caminho, SHA-256 esperado e tamanho.
- Imediatamente antes de abrir o instalador, tamanho e SHA-256 são
  conferidos de novo (re-hash anti-troca na pasta do usuário).
- Divergência apaga o arquivo e nada é executado.

## Preservado

- Nada automático: verificação e instalação só por gesto, com
  consentimento em duas etapas; aviso opcional desligado por padrão.
- Sem downgrade, sem token, sem telemetria, origem oficial fixa.
- SHA-256 prova bytes, não autentica o publicador; build não
  assinada continua declarada até a assinatura fechar.
