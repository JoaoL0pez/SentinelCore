# DESK-17D — Homologação integrada limitada e regressão (candidato)

Base: candidato DESK-17C+01–05 sobre 17B/17A+01/17A, cópia
pós-DESK-17C-05 (snapshot local `3c4e9a9`, base candidata não
formalizada, **não validada no Windows**, sem reconciliação com HEAD
canônico). Nenhum gate aberto nesta consolidação
documental/regressão; nenhum código de produção alterado.

## A — Homologável com fixtures e fontes declaradas

- [x] 17A+01: modelo fechado somente leitura — SEC-001–SEC-012,
  fonte/horário/estado fechado/motivo/orientação, cobertura
  completa só fresca e sem desconhecido/indisponível, limiares
  declarados (assinatura 7, rápida 14, completa 30 dias), passivo
  desconhecido `modo-passivo-contexto-nao-confirmado`, desconhecido
  nunca saudável (ledger 19 casos).
- [x] 17B: histórico de detecções do Defender somente leitura —
  fonte WMI documentada, projeção fechada minimizada (nunca
  `Resources`/`DomainUser`/`ProcessName`), janela de 30 dias,
  limite de 50 com truncamento explícito, fonte
  consultada/parcial/indisponível, passivo de terceiros e acesso
  negado como indisponível honesto sem pedir elevação (ledger 20
  casos).
- [x] 17C+01–05: UI honesta somente leitura — confirmação em dois
  gestos vinculada ao escopo e de uso único, progresso por fonte,
  cancelamento sem resultado parcial, cobertura efetiva incluindo
  histórico consistente e alertas de histórico, histórico vazio
  sem conclusão sobre ameaças, textos proibidos por contrato
  (limpo/protegido/score/sem malware/remover/quarentenar),
  complementar ao Defender/antivírus principal, nunca substituto
  (ledger fluxo 25 casos).
- [x] Ressalva de retenção — fonte ≠ resultado: a retenção de 5
  minutos vale **só para a cópia volátil do resultado** no
  SentinelCore (descartada ao expirar, fechar, Clear/Dispose ou
  iniciar outra vistoria, sem persistência/exportação/envio).
  Os registros **na fonte** (histórico do Defender, Central de
  Segurança) seguem a retenção própria do Windows/Defender: o
  SentinelCore não os apaga, expira nem controla, e a janela de
  consulta de 30 dias/limite de 50 não é garantia de retenção da
  fonte nem prova de ausência fora dela. Cobertura completa só
  fresca; stale/parcial/indisponível rebaixa para parcial
  (17C-05; distinção fonte/resultado: 17D-01).
- [ ] UI temas/larguras: homologação visual separada, **não
  executada** nesta consolidação; requer inspeção visual no
  Windows (temas claro/escuro/alto contraste e larguras). Não
  declarada aqui.

## B — Fora da homologação (gates, nunca declarar)

- Detecção própria, motor antivírus, tempo real, remoção,
  quarentena ou qualquer resposta a ameaça: não existem neste
  bloco; antivírus completo é update futuro pós-beta, gates PROT
  próprios.
- Iniciar verificação, atualizar assinaturas, alterar preferências
  do Defender, elevação para coletar, rede/reputação/envio de
  hash/amostra, persistência ou notificação de resultado: fora do
  escopo.
- Veredito de computador limpo/protegido, score/percentual ou
  conclusão de ausência de ameaças a partir de histórico vazio:
  proibidos; histórico vazio é fato de coleta da fonte declarada.
- Publicação, push, release, licenciamento e assinatura: gates do
  mantenedor, fora deste bloco.

## C — Regressão obrigatória

- Ledgers C# do bloco: modelo 19, histórico 20, fluxo 25;
  validador exige ledger nativo completo (973 linhas) na execução
  corrente.
- Testes reais desta consolidação (Linux): ver nota de entrega
  DESK-17D (Python, fixtures JS e build check com contagens reais).
- Não executado aqui: C#/PowerShell/WPF (sem SDK no Linux);
  coleta real somente leitura e validação Windows integral do
  conjunto DESK-17 pendentes na base exata aplicada, terminal não
  elevado. Previsão Windows: 1.902 testes (325 PowerShell +
  692 Python + 885 C#), 31 etapas — previsão, não resultado.

## D — Aceite (declaração limitada)

Declaração permitida após validação Windows integral do conjunto
DESK-17 e revisão cruzada sem bloqueador: **"vistoria somente
leitura com fixtures e fontes declaradas; nenhuma detecção
própria, remoção ou quarentena"** homologada no escopo do DESK-17
(17A+01+17B+17C+01–05+17D+01 integrados), com a ressalva da seção A: retenção volátil de até 5 minutos
**só do resultado**; registros na fonte seguem a retenção
própria do Windows/Defender, sem apagamento/expiração pelo
SentinelCore.

Nunca declarar: antivírus homologado, detecção própria, remoção ou
quarentena, computador limpo/protegido, homologação visual sem
inspeção, ou qualquer item da seção B. Homologação
visual/funcional não executada nesta entrega.

## Riscos sem VM descartável

Sem VM descartável (máquina principal e segunda máquina pessoal).
Mitigações: branch dedicada, validação não elevada, somente
fixtures descartáveis e fontes somente leitura declaradas, nenhum
arquivo pessoal preexistente como alvo, elevação nunca pedida para
coletar e merge reversível registrado.
