# DESK-40 — Reputação de rede opcional por gesto, sem enviar o arquivo

- Botão na janela do antivírus: “Reputação de rede (opcional, só por
  gesto): escolher arquivo…”. O arquivo escolhido é primeiro vistoriado
  localmente (regras/assinaturas existentes) e a confirmação mostra o
  nome, o veredito local, o SHA-256 exato e o destino fixo antes de
  qualquer rede. Cancelar não envia nada.
- A consulta vai somente ao CIRCL hashlookup
  (`https://hashlookup.circl.lu/lookup/sha256/<sha256>`), base pública
  de arquivos conhecidos (NSRL e outras fontes), sem conta nem chave de
  API. **O arquivo não é enviado**: sem conteúdo, nome ou caminho — a
  única coisa que sai da máquina é o SHA-256 no caminho da consulta.
  Nada é consultado ao abrir, em segundo plano ou por agendamento; um
  gesto consulta um arquivo escolhido.
- A confirmação declara que o serviço pode registrar/contar consultas e
  que o hash pode identificar um arquivo conhecido; arquivos
  confidenciais não devem ser consultados.
- Transporte endurecido como o feed (DESK-39): HTTPS com validação TLS
  do sistema, sem redirecionamento, host/URL finais exatos, corpo até
  256 KiB, sem cookies, credenciais ou telemetria, timeout de 20 s.
  Hash inválido nunca monta URL, então nada além do hash pode entrar no
  caminho da requisição.
- Resposta conferida de forma estrita: o `SHA-256` retornado precisa
  ser o consultado, `hashlookup:trust` (0–100) precisa ser válido e
  nome/fonte são sanitizados e limitados. Erro, resposta malformada,
  grande demais ou divergente é “indisponível”, nunca presumido.
- Vereditos honestos:
  - `conhecido`: arquivo conhecido na base (nome/fonte/confiança da
    fonte exibidos) — **não** é garantia de arquivo seguro ou limpo;
  - `desconhecido` (404): hash fora da base — não é malicioso nem é
    garantia de limpo;
  - `alto-risco`: registro `KnownMalicious` na base, independente do
    valor de confiança (que avalia a fonte, não a segurança do
    arquivo); o arquivo entra na lista de sinalizados e a quarentena
    reversível continua exigindo confirmação separada.

## Limites honestos

Reputação por hash exato só reconhece arquivos idênticos aos da base;
arquivo alterado ou novo fica desconhecido. A base é de terceiros
(CIRCL, dados CC-BY com atribuição ao serviço) e pode estar
indisponível ou desatualizada — nesse caso o resultado é indisponível,
sem presunção. Não é antivírus completo nem substitui a vistoria local;
o Microsoft Defender continua sendo a proteção principal.
