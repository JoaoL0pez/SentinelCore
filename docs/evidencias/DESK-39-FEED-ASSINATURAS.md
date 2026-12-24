# DESK-39 — Feed de assinaturas atualizado por gesto, guardado localmente

- Botão na janela do antivírus: “Feed de assinaturas: atualizar agora
  (só por gesto)…”, com confirmação mostrando a origem oficial fixa
  (`https://raw.githubusercontent.com/JoaoL0pez/SentinelCore/main/assinaturas/feed.json`)
  e os limites antes de baixar. Nada é baixado ao abrir, em segundo
  plano ou por agendamento; nenhum arquivo, hash ou dado pessoal é
  enviado — a requisição só baixa o feed.
- O feed (`assinaturas/feed.json` no repositório) é dado, nunca código:
  schema 1, versão numérica crescente, data de publicação e assinaturas
  SHA-256 com nome e severidade. Validação estrita no cliente: tamanho
  até 4 MiB, até 10.000 assinaturas, cada entrada conferida, duplicado
  recusado; qualquer problema recusa o feed inteiro e mantém o local
  anterior. Feed mais antigo que o local também é recusado (sem
  downgrade); mesma versão é declarada “já atualizado”.
- Download endurecido: HTTPS com validação TLS do sistema, sem
  redirecionamento, host final exato `raw.githubusercontent.com`, URL
  final idêntica à oficial, corpo limitado, sem cookies, credenciais ou
  telemetria, timeout de 30 s.
- Cópia local em `%LOCALAPPDATA%\SentinelCore\assinaturas-feed.json`,
  gravada de forma atômica (temporário conferido + substituição), com
  status visível na janela (versão, quantidade e data; ausência ou
  feed inválido declarados, nunca silenciosos).
- As assinaturas do feed são combinadas às embutidas e às do
  `assinaturas.json` do usuário, deduplicadas por hash mantendo a maior
  severidade, e valem para vistoria de arquivos/pastas/sistema,
  Downloads, tempo real, varredura agendada e processos ativos.
- O feed inicial contém somente a assinatura de teste EICAR; só entram
  hashes confirmados, nunca inventados.

## Limites honestos

O feed não é assinado digitalmente: a confiança é o HTTPS e o
repositório oficial do projeto, declarado na confirmação. Assinatura é
só hash exato — arquivo alterado não confere — e ausência de assinatura
correspondente não é garantia de arquivo limpo. Não é antivírus
completo; o Microsoft Defender continua sendo a proteção principal.
