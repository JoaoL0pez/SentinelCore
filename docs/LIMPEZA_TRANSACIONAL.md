# Limpeza/quarentena transacional (DESK-64, candidato)

Frente pós-auditoria sobre a main `fdbe089` (anel luminoso +
atualizador estável + pipeline único). Não publicado; revisão cruzada,
validação Windows e homologação interativa/elevada real pendentes
declaradas na evidência da entrega.

## Contrato

- **Journal antes de mover**: toda limpeza (temp do usuário, caches,
  profunda e sistema) captura SHA-256 + identidade física (volume +
  índice do arquivo) de cada candidato, cria `journal.json` com
  `CREATE_NEW` e flush em disco na sessão nova e só então move,
  reverificando identidade/hash imediatamente antes e depois de cada
  movimento. Divergência recusa o item (com rollback tentado), nunca é
  aceita em silêncio.
- **Sem órfãos invisíveis**: queda após o journal e/ou após movimentos,
  antes do manifesto, deixa sessão *interrompida* visível e
  recuperável pelo mesmo Desfazer de catálogo fechado (vínculo pelo
  SHA-256 pré-move; item planejado ausente é declarado ignorado).
  Pasta com arquivos sem manifesto nem journal é listada como *órfã*
  (bytes medidos, não restaurável, nunca apagada automaticamente).
  Journal e manifesto divergentes recusam o Desfazer inteiro.
- **Identidade/hardlink/TOCTOU**: arquivo com mais de um link nunca é
  candidato nem restaurado (também na limpeza do usuário, antes só no
  sistema/undo); captura nega compartilhamento de escrita/exclusão;
  destino é segurado por handle de cadeia de diretórios; reparse em
  qualquer componente recusa. Manifesto schema 2 registra identidade
  pós-move e o Desfazer a exige quando presente.
- **Contabilidade honesta**: resultado estruturado por item
  (movido/recusado + motivo), bytes planejados, bytes em quarentena e
  **bytes liberados = 0** até o expurgo permanente confirmado. A UI
  mostra parcial/recusa com motivos e o total da quarentena.
- **Teto total de quarentena**: 8 GiB por raiz (usuário e sistema
  separadas), medido de forma limitada antes de criar a sessão;
  medição truncada/desconhecida recusa em vez de presumir. Limites por
  sessão inalterados (profunda/sistema 5.000 arquivos/4 GiB).
- **Visibilidade >512**: a listagem continua limitada a 512 entradas
  exibidas, mas devolve total de sessões, bytes totais, truncamento
  declarado e contagens de interrompidas/órfãs. Nada some em silêncio.
- **Expurgo elevado explícito**: `--expurgar-limpeza-sistema` (UAC,
  confirmação nativa irreversível) é a única via de exclusão de
  sessão de sistema, inclusive legada (schema 1 ou id antigo de 8 hex):
  legacy **só deleta, nunca restaura elevado**. ACL protegida é só
  verificada (nunca criada/adotada), inventário exato, catálogo
  fechado, hash schema 2/journal conferido antes de deletar;
  manifesto/journal saem por último e só com tudo deletado — expurgo
  parcial continua visível e repetível. Retenção por idade só alcança
  sessões `pronta` com consentimento; interrompida/órfã/legada nunca
  entra por idade.
- **Correção**: o helper de sistema gerava id de sessão com 8 hex que
  o próprio validador (32 hex) recusava — Desfazer/última sessão
  nunca funcionavam para sessões novas. Geração agora é 128-bit.

## Limites honestos

- Journal e manifesto moram na mesma sessão: quem pode escrever na
  quarentena do usuário pode forjar ambos; a proteção continua sendo
  catálogo fechado + hash + destino revalidado no Desfazer (e, no
  sistema, ACL exata ProgramData do DESK-62). Não é assinatura.
- Identidade física muda em movimento entre volumes; nesse caso o
  vínculo é o SHA-256, declarado no código.
- Expurgo/Desfazer elevados reais (UAC, ACL em ProgramData, conta
  comum + admin distinto) seguem pendentes de homologação; os testes
  usam fixtures descartáveis não elevadas e a costura `verifyAcl:false`
  do DESK-62.
- Backup não é esta frente.
