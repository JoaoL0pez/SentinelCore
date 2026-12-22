# DESK-13D/E — análise ampliada e revisão fictícia

DESK-13D/E (candidato): base ede3b1fa4267f591b1460be68901d59118530848, DESK-13B/C integrado conforme ZIP, contexto e manifesto de 1495 testes/12 critérios. Análise ampliada opt-in de até dois níveis abaixo das mesmas raízes, sem conteúdo, com orçamento compartilhado de 10000 entradas por categoria, prazo cooperativo de 15 s e exclusões conservadoras. Repetição de guardas de diretório e falha de enumeração invalidam a categoria; cobertura parcial para limites e entradas desconhecidas. Laboratório isolado de revisão e execução fictícia com IDs inventados, seleção destacada, 128 alvos/1 GiB, confirmação de uso único, expiração de dois minutos e revalidação de metadados fictícios. Sem exclusão, otimização ativa, autorização de produção, persistência, rede ou pacote real. Ver docs/evidencias/DESK-13D-E.md.

## Limites e testes

- Primeiro nível permanece padrão; ampliação exige seleção explícita. Profundidade 0, 1 ou 2; diretórios contam para o orçamento global de cada categoria. Nunca usar enumeração recursiva automática. Subpastas de evidência, protegidas ou redirecionadas não são percorridas. A verificação de caminhos é gerenciada e não fornece contenção contra substituição concorrente, hardlinks ou aliases.
- Dados de saída são agregados, não caminhos, sem exportação ou persistência; sem espaço recuperável garantido. Uma falha de enumeração/rechecagem invalida a categoria, sem reaproveitar bytes anteriores.
- Laboratório separado sem I/O ou callbacks: IDs GUID e revisões fictícias, estado único em memória, decisão vinculada a ID de revisão, UTC, expiração, duplicatas e cancelamento. Resultado WouldRemove representa apenas hipótese. Não é autorização, exclusão, verificação de identidade real nem backup.
- Testes Windows: 7 casos da ampliação em árvore descartável e 7 do laboratório puro, além da regressão integral. Nenhuma exclusão fora da árvore criada pelo runner de testes.
- Homologação: padrão inicial, alternar opção e invalidar resultado, usuário/Windows, cobertura e cancelamento, temas e regressão; não exigir que a contagem ampliada seja sempre maior, pois a árvore muda entre leituras.
- Sem SDK .NET no ambiente local; compilação e execução C# pendentes no Windows. Restore/publish e mutação real não autorizados.

## Evidência local

627 testes Python aprovados; build legado --check e PSCheck aprovados (este último não substitui parser). Previsão Windows: 325 PS + 627 Python + 560 C# = 1512 testes, 31 etapas; 14 novos casos C# ainda não executados.

## Resultado posterior

DESK-13D/E: validação Windows 09/12/2026, 1512 testes (325 PowerShell, 627 Python, 560 C#), 31/31 etapas, compilação sem erros/avisos, 22 caminhos e entradas estáveis, sem bypass de processo; base ede3b1fa4267f591b1460be68901d59118530848; SHA-256 do relatório 0ff3ada9e20f0f09b256624d95a8f392132070a85e26f151f711fed11aac302a; 12/12 critérios funcionais declarados pelo mantenedor. Análise ampliada de temporários homologada somente leitura; planejamento e execução fictícia aprovados em laboratório, integração pendente. Sem exclusão real, otimização ativa, persistência protegida de confiança, consulta HTTPS ou pacote real. Ver `docs/evidencias/DESK-13D-CHECKPOINT.md` para o registro integral de critérios e limites.
