# DESK-18D — Homologação integrada limitada e regressão (candidato)

Base: candidato DESK-18C sobre 18B/18A, cópia pós-DESK-18C
(snapshot local `89d3775`, base candidata não formalizada, **não
validada no Windows**, sem reconciliação com HEAD canônico).
Nenhum gate aberto nesta consolidação documental/regressão;
nenhum código de produção alterado.

## A — Homologável com fixtures e fontes declaradas

- [x] 18A: modelo puro de verificação somente leitura — fonte
  fixture declarada como única fonte aceita, consentimento
  vinculado de uso único (≤2 minutos, escopo com
  versão/canal/repositório oficial), estados fechados
  nova/sem nova/indisponível, cobertura
  completa/parcial/indisponível com motivos fechados, sem nova
  versão só com cobertura completa e coleta fresca (≤5 minutos),
  versão pública não atribuída como indisponível honesto sem
  consultar fonte, desconhecido nunca "atualizado", descoberta
  não autoriza ação, resultado volátil de até 5 minutos e
  Dispose determinístico (ledger 14 casos).
- [x] 18B: fonte declarada somente fixture — contrato da API
  pública documentado antes de codar (endpoint de releases,
  paginação `per_page=25&page=N`, rate limit não autenticado,
  campos consumidos só `tag_name`/`draft`/`prerelease`/`body`),
  páginas apenas de provedor fixture em memória com URI fixa
  compilada, página terminal vazia obrigatória (25×3), limites
  agregados de 50 registros/256 KiB, prazo cooperativo de 10 s,
  rejeições com motivos fechados (rate limit, redirect, status,
  mídia, compressão, tamanho divergente, UTF-8 inválido,
  paginação inválida, snapshot instável), parcial nunca "sem
  nova versão" e adaptador HTTPS de laboratório inalcançável
  provado por teste de fronteira (ledger 12 casos).
- [x] 18C: UI honesta somente leitura — nada roda ao abrir, dois
  gestos com escopo exibido e consentimento vinculado emitido na
  exibição (uso único, ≤2 minutos, canal/versão/repositório
  declarados, troca de canal/voltar/fechar invalida),
  cancelar/fechar sem publicar parcial, resultado volátil de até
  5 minutos descartado ao expirar, trocar canal, iniciar outra
  verificação ou fechar, sem persistência/exportação/envio, sem
  botão de baixar/instalar e sem rede (ledger UI 10 casos).
- [ ] UI temas/larguras: homologação visual separada, **não
  executada** nesta consolidação; requer inspeção visual no
  Windows (temas claro/escuro/alto contraste e larguras). Não
  declarada aqui.

## B — Fora da homologação (gates, nunca declarar)

- Rede real de produção (incluindo o endpoint público de
  releases), download de qualquer artefato, instalação aplicada,
  atualização automática e rollback/downgrade: não existem neste
  bloco; são gates separados com autorização expressa do
  mantenedor.
- Token, autenticação, escrita/persistência de resultado,
  notificação de nova versão e verificação em segundo plano:
  fora do escopo.
- Conclusão "atualizado"/"sem nova versão" a partir de cobertura
  parcial, coleta expirada, snapshot instável ou versão pública
  não atribuída: proibida; desconhecido é indisponível honesto.
- Publicação, push, release, licenciamento, assinatura/
  Authenticode e atribuição de versão pública: gates do
  mantenedor, fora deste bloco.

## C — Regressão obrigatória

- Ledgers C# do bloco: fluxo 14, fonte fixture 12, UI 10;
  validador exige ledger nativo completo (1012 linhas) na
  execução corrente.
- Testes reais desta consolidação (Linux): ver nota de entrega
  DESK-18D (Python, fixtures JS e build check com contagens
  reais).
- Não executado aqui: C#/PowerShell/WPF (sem SDK no Linux);
  rede real e validação Windows integral do conjunto DESK-18
  pendentes na base exata aplicada, terminal não elevado.
  Previsão Windows: 1.942 testes (325 PowerShell + 696 Python +
  921 C#), 31 etapas — previsão, não resultado.

## D — Aceite (declaração limitada)

Declaração permitida após validação Windows integral do conjunto
DESK-18 e revisão cruzada sem bloqueador: **"verificação de
versão somente leitura com fixtures e fontes declaradas; nenhum
download, instalação ou rede de produção"** homologada no escopo
do DESK-18 (18A+18B+18C+18D integrados).

Nunca declarar: atualizador homologado, download/instalação
funcionando, rede de produção, computador atualizado a partir de
desconhecido, homologação visual sem inspeção, ou qualquer item
da seção B. Homologação visual/funcional não executada nesta
entrega.

## Riscos sem VM descartável

Sem VM descartável (máquina principal e segunda máquina pessoal).
Mitigações: branch dedicada, validação não elevada, somente
fixtures descartáveis e fontes somente leitura declaradas, nenhum
arquivo pessoal preexistente como alvo, nenhuma rede de produção
neste bloco e merge reversível registrado.
