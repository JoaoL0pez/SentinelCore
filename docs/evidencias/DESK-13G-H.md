# DESK-13G/H — revisão visual e disposição por handle em fixture

DESK-13G/H (candidato): base e2965e9ddeb4fc97ab92ffc9a0c54a44426b9237, DESK-13F integrado conforme ZIP, contexto e manifesto (1525 testes e 8/8 critérios). Revisão explícita e volátil de até 128 candidatos observados na mesma análise, nomes de folhas sanitizados, categoria, nível, tamanho lógico, seleção múltipla informativa e contagem total; sem caminhos completos, exportação, conteúdo ou autorização. Mudança de escopo ou nova análise invalida revisão. Laboratório ReadTests separado ensaia disposição por handle exclusivo de slots fixos próprios em NTFS, comparação de identidade/metadados e ausência confirmada após fechar o handle; falha ou ausência não confirmada não é sucesso. Sem executor de produção, exclusão de dados preexistentes, rollback de exclusão, otimização ativa, rede, pacote ou publicação. Ver docs/evidencias/DESK-13G-H.md.

## Fronteira

A lista exibe somente nomes de folhas (caracteres de controle/formatação substituídos), nível, categoria e tamanho lógico. Não distingue caminhos completos nem prova identidade; a numeração vale apenas para a revisão atual. Até 128 linhas compartilhadas, ordem de enumeração, não amostra representativa; contagem agregada mantém o limite original de 10000 entradas/categoria. Sem caminhos exportados ou persistência. A análise usa guardas de caminho existentes e não comprova contenção em concorrência.

A disposição usa FILE_DISPOSITION_INFO com BOOLEAN de um byte, acesso DELETE apenas na fixture e compartilhamento zero. Reabre exclusivamente o nome fixo após fechar o handle, aceita somente ERROR_FILE_NOT_FOUND; ausência do nome não prova liberação física de espaço. Não há fallback de exclusão. Estado indeterminado exige revisão, não repetir automaticamente. A fixture cria diretório aleatório, nomes a.tmp/b.tmp/note.txt com CreateNew, não recebe caminhos de usuário e não é compilada no desktop. Teardown de slots próprios, não recursivo. Recriar dados fictícios não é restauração de dados apagados. A contenção de ancestrais continua limitada aos checks e handles já existentes; não há garantia adversarial, não executar em ambiente hostil.

Referências: https://learn.microsoft.com/windows/win32/api/fileapi/nf-fileapi-setfileinformationbyhandle e https://learn.microsoft.com/windows/win32/api/winbase/ns-winbase-file_disposition_info.

## Validação

13 testes C# preparados, não executados localmente (SDK .NET e Windows ausentes). Previsão Windows 1541 testes, 31 etapas. Regressão visual pendente.

## Evidência local

633 testes Python aprovados, inclusive 103 do validador e 12 de manutenção; build legado --check e PSCheck aprovados. PSCheck não substitui o parser oficial. Cópia reconstruída em Linux, sem histórico Git original e binários Windows.

## Evidência do checkpoint DESK-13G/H

DESK-13G/H: validação Windows 09/12/2026, 1541 testes (325 PowerShell, 633 Python, 583 C#), 31/31 etapas, compilação desktop sem erros/avisos, 21 caminhos e entradas estáveis, sem bypass de processo; base e2965e9ddeb4fc97ab92ffc9a0c54a44426b9237; SHA-256 do relatório 264f4f93f2b5e76b020aece03aec5719fe91f2fff3afa7a8ecbb1a2699c5d730; 12/12 critérios funcionais declarados pelo mantenedor. Revisão visual homologada somente leitura; disposição por handle e verificação de ausência aprovadas exclusivamente em fixtures ReadTests; integração pendente. Sem executor de produção, exclusão de dados reais, rollback de exclusão, otimização ativa, rede, pacote ou publicação. Ver `docs/evidencias/DESK-13G-CHECKPOINT.md`. As previsões anteriores são históricas.
