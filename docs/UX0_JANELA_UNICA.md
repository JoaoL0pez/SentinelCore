# UX-0 — Fundação da janela única (atrás de flag)

Estado: fundação preparada, **desligada por padrão**, sem mudança de
comportamento e sem página integrada ainda. Nenhuma página vira padrão antes
de homologação interativa (teclado, Narrator, temas, 1280×800 e 820×600).

## Contrato de segurança (bloqueante)

- O renderer **nunca autoriza**: o host é dono do plano, da seleção e do
  resumo. A página devolve apenas IDs opacos emitidos pelo host, de uso
  único e com expiração.
- Nenhum caminho, script, comando, argumento de helper ou "confirmado" vem
  da página. Schema fechado (v2), origem conferida, campos desconhecidos
  recusados, geração de snapshot em toda troca.
- Consentimento destrutivo/irreversível/elevado continua **nativo**, com o
  resumo exato recalculado pelo host e padrão seguro (Enter nunca confirma
  destruição). Seletores nativos e UAC permanecem.
- Navegar não cancela análise em andamento; execução irreversível bloqueia
  navegação; confirmação pendente invalida com troca de página/seleção ou
  expiração; seleção restaurada nunca restaura autorização.
- Cancelamento idempotente, dispose total, progresso honesto, resultado
  estruturado com contagens/motivos e parcial declarado — sem `ex.Message`
  cru na superfície.
- Navegação/download/devtools/clipboard/drag do WebView2 continuam
  controlados pelo host; CSP preservada.

## Flag

`SENTINELCORE_UX_JANELA_UNICA` (lista de páginas separada por vírgula) é
interruptor de homologação, não configuração do usuário. Ela só habilita
*apresentação* integrada por página; nunca relaxa consentimento, validação
ou autorização. Janela antiga permanece como rollback por um ciclo, com a
mesma regra de negócio/controlador nas duas apresentações.

## Sequência

UX-0 fundação → UX-1 leitura → UX-2 Limpar/Otimizar/Reparar → UX-3 Central
decomposta em destinos nomeados → UX-4a Quarentena → UX-4b Antivírus →
UX-4c Backup → UX-4d Atualizações. Auditoria crítica de UI aplicada dentro
dessas etapas (fundir/demover/remover sem apagar anti-claims), sem frente
paralela e sem atrasar bloqueios de segurança.

Critérios mensuráveis: ≤3 cliques até a ação principal e ≤5 até o
consentimento; tetos de elementos visíveis por página; 0 botões
duplicados/depósito; detalhe a ≤1 clique; evidência antes/depois em
claro/escuro/alto contraste.
