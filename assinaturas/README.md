# Feed de assinaturas do SentinelCore

`feed.json` é o feed oficial de assinaturas SHA-256. O aplicativo só o
baixa por gesto explícito do usuário (botão na janela do antivírus),
valida o formato e cada entrada, recusa feed inválido ou mais antigo que
o local e guarda a cópia local nos dados do usuário. Nada é baixado ao
abrir, em segundo plano ou por agendamento, e nenhum arquivo ou hash do
usuário é enviado.

Formato: `schema` 2, `version` numérica com pontos (sempre crescente),
`publishedUtc`, `signature` (ECDSA P-256/SHA-256 do mantenedor sobre o
payload canônico; chave pública embutida no aplicativo, privada fora do
repositório — assinar com `tools/assinar_feed.py`) e `signatures` com
`sha256` (64 hex), `name` e `severity` (`alto` ou `suspeito`). Feed sem
assinatura válida é recusado pelo aplicativo. Só entram hashes confirmados de
amostras conhecidas/teste — nunca hashes inventados. Ausência de
assinatura correspondente não é garantia de arquivo limpo.
