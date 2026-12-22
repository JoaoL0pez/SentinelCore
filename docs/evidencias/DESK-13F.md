# DESK-13F — identidade física de fixtures

DESK-13F (candidato): base 10ddd2376fb7f2fc5f5c9287995e891689bb0a38; DESK-13D/E integrado conforme ZIP, contexto e manifesto (1512 testes, 12/12 critérios). Laboratório exclusivamente no executável ReadTests: metadados por handles de leitura de atributos em NTFS local, cadeia de diretórios mantida aberta sem compartilhamento de exclusão, caminho final conferido, volume e IDs de arquivo/diretório, tamanho, datas e atributos rechecados; hardlinks recusados. Ensaio de substituição e restauração por renomeação de arquivos criados pelo teste, sem sobrescrita. Não é contenção comprovada contra corrida adversarial, identidade durável, autorização, backup de produção ou executor de limpeza. Sem mudança na UI, exclusão real, otimização ativa, rede, pacote ou publicação. Ver docs/evidencias/DESK-13F.md.

## Referências técnicas

- Microsoft Learn: https://learn.microsoft.com/windows/win32/api/fileapi/nf-fileapi-createfilew
- Microsoft Learn: https://learn.microsoft.com/windows/win32/api/fileapi/ns-fileapi-by_handle_file_information
- Microsoft Learn: https://learn.microsoft.com/windows/win32/api/fileapi/nf-fileapi-getfileinformationbyhandle

## Escopo e limites

O código de laboratório fica somente em `desktop/SentinelCore.ReadTests/MaintenanceIdentityTests.cs`. Abre handles de atributos com OPEN_EXISTING e OPEN_REPARSE_POINT; não lê conteúdo. Abre e mantém a cadeia de diretórios, confere identidade e caminho final, recusa volume divergente e múltiplos links; usa metadados para idade, extensão e atributos já conhecidos. Sem caminho de usuário, comando, renderer, serviço ou persistência. IDs de 64 bits restritos a NTFS local; não são identidade durável após remoção/recriação. Não há abertura relativa por handle; verificações não são garantia contra ataques concorrentes, alteração de metadados ou reparse points de ancestrais. Ensaio físico cria dados benignos de 8 bytes com nomes fixos em pasta aleatória própria, cria/remove um hardlink próprio e renomeia sem sobrescrever para verificar substituição e retorno. Limpeza de teardown apenas dos slots exatos e diretórios próprios, não recursiva. Não executar em ambiente adversarial. Nenhuma exclusão de dados preexistentes ou alteração do Windows autorizada.

## Testes

10 casos C# preparados; SDK .NET e Windows ausentes no ambiente local. Previsão de validação: 325 PowerShell + 630 Python + 570 C# = 1525 testes, 31 etapas. Regressão de UI existente, sem novo botão.

## Evidência local

630 testes Python aprovados (incluindo 102 do validador e 2 de isolamento); build legado --check e PSCheck aprovados. PSCheck não substitui o parser oficial. A cópia extraída não contém o histórico Git original ou binários do Windows.

## Evidência do checkpoint DESK-13F

DESK-13F: validação Windows 09/12/2026, 1525 testes (325 PowerShell, 630 Python, 570 C#), 31/31 etapas, compilação sem erros/avisos, 17 caminhos e entradas estáveis, sem bypass de processo; base 10ddd2376fb7f2fc5f5c9287995e891689bb0a38; SHA-256 do relatório 7b6ec70215290bc7d5ba42a3c2a887ff65e5462a54829f8b2e85d845dcda609b; 8/8 critérios de regressão declarados pelo mantenedor. Identidade física NTFS e ensaio de substituição/restauração de fixtures aprovados exclusivamente no executável de testes, integração pendente. Sem executor de produção, exclusão de dados reais, otimização ativa, rede, pacote ou publicação. Ver `docs/evidencias/DESK-13F-CHECKPOINT.md`. As previsões anteriores são históricas.
