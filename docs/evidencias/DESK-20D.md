# DESK-20D — Homologação limitada de auditoria/release e checklist de lançamento (candidato)

Base: candidato DESK-20C sobre 20B/20A e corretivos FIX1/FIX2,
cópia pós-DESK-20C (snapshot local `120a6e2`, base candidata não
formalizada, **não validada integralmente no Windows**, sem
reconciliação com HEAD canônico). Nenhum gate aberto nesta
consolidação documental/regressão; nenhum código de produção
alterado, nada publicado, assinado ou enviado.

## A — Auditoria consolidada (documental, candidato)

- [x] 20A direitos/licenciamento/proveniência: matriz por
  componente, bloqueador SEC-01A (código herdado sem
  LICENSE/autorização comprovada: não publicar fonte nem
  binário), ativos sem proveniência registrada, marca não
  verificada, decisão Apache-2.0 vs GPL-3.0 preparada para o
  mantenedor sem escolher; nenhum LICENSE/NOTICE criado.
- [x] 20B auditoria técnica REL-01: matriz tela×ação sem tela
  homologada nesta cópia (somente leitura candidata à
  homologação; fixture/produção recusada e ocultar/remover da
  beta), legado HTTP elevado recomendado fora do pacote público
  da beta, varredura de segredos/dados pessoais da cópia local
  sem segredo real identificado e sem registrar valores
  (varredura definitiva pendente na base canônica), SBOM local
  com transitivas/avisos/SDK pendentes de confirmação canônica,
  telemetria ausente no desktop, textos honestos com achados
  por arquivo.
- [x] 20C preparação sem publicar: documentos públicos
  estado×ação, proteção de branch/tag/CODEOWNERS/CI preparada e
  não aplicada, receita do pacote candidato reproduzível
  (manifesto SHA-256, avisos de terceiros, fora
  PDB/fontes/logs/laboratório/legado elevado, WebView2 declarado
  não baixado), política de versões/suporte com versão pública
  não atribuída, rascunhos CONTRIBUTING/SECURITY e modelo de
  notas de release, decisão de assinatura Authenticode preparada
  (A não assinada honesta/B OV/C EV ou Trusted Signing) sem
  decidir, README beta em rascunho marcado "não publicar".
- [x] FIX1/FIX2 corretivos de compilação Windows sem mudança de
  comportamento (CS0165/CS0219/CS0169; CS0549/CS0509/CS0115 e
  `safe_print` do validador); revalidação integral pendente.
- [ ] Jornada em Windows limpo sem SDK, conta comum sem admin —
  **não executada**: obter cópia local do pacote candidato,
  verificar hash, instalar/portátil, usar somente as funções
  anunciadas, operar offline, atualizar de candidata anterior
  por canal autorizado, falha de rede/disco/política, preservar
  preferências, desinstalar preservando dados, download manual
  alternativo. Requer pacote candidato gerado da base validada e
  inspeção visual (temas claro/escuro/alto contraste e
  larguras); homologação visual/funcional não executada nem
  declarada aqui.

## Checklist beta open source (estado honesto)

- [ ] Direitos herdados comprovados ou componente
  substituído/removido (SEC-01A aberto).
- [ ] Licença decidida pelo mantenedor; LICENSE/NOTICE/AUTHORS
  coerentes.
- [ ] Marca e URL canônica confirmadas; créditos preservados.
- [ ] Histórico destinado à publicação varrido na base canônica;
  segredos revogados se houver.
- [ ] SBOM, dependências e avisos de terceiros conferidos no
  pacote real.
- [x] Matriz REL-01 tela×ação registrada sem simulação
  apresentada como recurso (20B; ocultar/remover da beta ainda
  por aplicar no pacote).
- [ ] Validação Windows integral verde na base exata, relatório
  integral preservado com SHA-256 e contagens reais.
- [ ] Revisão cruzada sem bloqueador, ressalvas tratadas.
- [ ] Jornada Windows limpo sem SDK/admin executada e registrada.
- [ ] Versão pública atribuída; tag, binário, notas e manifesto
  coerentes.
- [ ] Assinatura decidida (assinar ou comunicar não
  assinado/SmartScreen sem instruir desativar proteções).
- [x] README/notas com limitações reais e remoção documentada em
  rascunho "não publicar" (20C; substituir o histórico só no
  gate de publicação).
- [x] Procedimento de correção/retirada de release documentado
  abaixo, sem prometer recolher cópias já distribuídas.
- [ ] Autorização expressa do mantenedor para push/publicação.

## Procedimento de correção/retirada (documentado, não executado)

Se uma release futura autorizada apresentar defeito grave ou
problema de direitos/segurança: marcar a release como retirada
nas notas oficiais, remover o download do canal oficial,
publicar aviso com versão afetada e orientação de remoção,
lançar correção como nova versão maior (nunca substituir o
binário da mesma versão nem downgrade silencioso) e registrar o
incidente. Cópias já baixadas por terceiros não podem ser
recolhidas nem apagadas remotamente; nenhuma promessa nesse
sentido é feita ao usuário.

## B — Fora da homologação (gates, nunca declarar)

- `git push`, tornar o repositório público, criar/publicar
  release, escolher/aplicar licença, assinar executáveis,
  atribuir versão pública e divulgação pública: gates expressos
  do mantenedor, fora do DESK-20.
- Limpeza, otimização ou reparo reais, escrita real em registro,
  rede de produção, download/instalação pelo atualizador,
  serviço residente/elevação e arquivos pessoais preexistentes
  como alvos: produção recusada/`Unavailable`, sem fallback.
- Beta pública, pacote assinado/publicado, jornada em Windows
  limpo executada ou homologação visual a partir desta
  consolidação documental: proibido declarar.

## C — Regressão obrigatória

- Testes reais desta consolidação (Linux): ver nota de entrega
  DESK-20D (Python e build check com contagens reais),
  incluindo o teste de fronteira desta declaração limitada.
- Não executado aqui: C#/PowerShell/WPF (sem SDK no Linux),
  validação Windows integral do conjunto DESK-20 na base exata
  aplicada em terminal não elevado, geração do pacote candidato,
  jornada em Windows limpo e homologação visual/funcional.
  Previsão Windows: 1.962 testes (325 PowerShell + 716 Python +
  921 C#), 31 etapas — previsão, não resultado.

## D — Aceite (declaração máxima condicionada)

Declaração máxima permitida **somente após** validação Windows
integral verde na base exata com relatório preservado, revisão
cruzada sem bloqueador (ressalvas pré-merge tratadas), jornada em
Windows limpo executada e registrada, checklist acima fechado e
autorização expressa do mantenedor para publicar: **"beta
pública de diagnóstico e vistoria somente leitura, com fluxos de
manutenção em fixtures e produção recusada, pacote não
assinado/assinado conforme gate, limitações declaradas"** —
ajustada ao que for realmente validado e ao gate de assinatura
decidido.

Enquanto qualquer condição faltar, a declaração máxima é:
**"auditoria e preparação de release documentais candidatas, não
publicadas"**. Nunca declarar beta pública lançada, release,
pacote assinado, licença aplicada, jornada executada ou
homologação visual sem evidência.

## Riscos sem VM descartável

Sem VM descartável (máquina principal e segunda máquina
pessoal). Mitigações: branch dedicada, validação não elevada,
somente fixtures/diretórios descartáveis locais, nenhum arquivo
pessoal preexistente como alvo, nenhuma publicação, assinatura
ou execução real neste bloco e merge reversível registrado.
