# DESK-05D — Relatórios e resultados

Base esperada: 64a6d6b5f973524f94fc7a7185ca99e71a8f089a. Implementação candidata; validação Windows e aceite pendentes.

- Botão nativo de exportação habilitado após concluir as tentativas de coleta; reutiliza o resumo em memória, sem recolher dados nem emitir comandos do renderer.
- HTML estático com escape e CSP; JSON schema 1 do desktop, ID aleatório por consolidação e horários UTC. Não substitui contrato legado.
- Projeção minimizada: catálogo de 14 regras, valores percentuais permitidos e totais das amostras de hardware, software, eventos, inicialização e rede. Sem hostname, usuário, domínio, número de série, IP, MAC, nomes de programas, mensagens de eventos ou comandos. Não garante anonimato absoluto; revisar antes de compartilhar.
- Estado indisponível e vazio distintos; amostras parciais não são totais integrais. Sem índice global, testes ativos de rede, histórico, PDF ou CSV detalhado. FND-08 permanece pendente.
- Salvar por diálogo nativo em arquivo novo, sem sobrescrever. Unidades de rede e UNC diretos recusados; pasta selecionada pelo usuário pode ser sincronizada ou redirecionada. Não há upload implementado. Arquivo temporário na pasta de destino para publicar sem substituição; não é armazenamento protegido de auditoria.

## Roteiro funcional (pendente)

Abrir sem elevação; aguardar conclusão das coletas; exportar HTML e JSON para arquivos novos em pasta local de teste; confirmar dados conhecidos, desconhecidos, totais e horários; abrir HTML localmente e verificar JSON; conferir ausência de identificadores diretos; cancelar diálogo; testar tentativa de sobrescrita somente de um arquivo de teste; confirmar que as funcionalidades anteriores permanecem disponíveis. Não alterar configuração nem provocar falhas reais.

<!-- validacao:DESK-05D -->
## Validacao registrada — DESK-05D

**Data:** 2026-12-02\
**Estado:** Validação técnica Windows aprovada e homologação funcional 18/18 confirmada em 02/12/2026; evidência pré-commit\
**Branch e base antes do commit:** feature/desk-05d-relatorios / 64a6d6b5f973524f94fc7a7185ca99e71a8f089a\
**Origem:** resultados declarados pelo mantenedor; esta ferramenta nao executa testes.

**Resultados:**

- Relatório validacao.json de 2026-12-02T18:34:54.902593+00:00: 497 testes (191 PowerShell, 133 Python, 173 C#), 18 etapas aprovadas, build desktop sem erros ou avisos.
- SHA-256 técnico: 1f08c33f79fd7d66f6126fcf27d7551eefbcbdf2e7698e3dcdd22c686262e09d; entradas antes/depois iguais: 6843c29af8665d96b2007e7c47435cf58cd0fb547cf1e5de0d3cc5b6d7cc7b49.
- SHA-256 StationCare.ps1: 580271742d5b18cb515557f51b222a0784a8ff7b4e88e91ab3a6c4538515c532; executável desktop: b7ae2d7e82456efef5b61ee6f46704e4ea73d717fbde733fd9815b2c36628c71; pacote desktop: cee19b90e21bafd1fb30e1d5e5421da42771c70c2081afe3dfcd6c53577b4fc8.
- Dez novos testes C# de relatórios e três Python de layout e validador; contrato consolidado aprovado. Bypass restrito ao processo conforme relatório. Treze arquivos alterados/novos; Git antes e depois idêntico.
- Aceite dos 18 critérios declarado pelo mantenedor em 02/12/2026, separado do relatório técnico. Sem capturas ou arquivos exportados nesta homologação; não presume anonimato absoluto nem ensaios de cenários adicionais.
- Homologação 01/18: Aplicativo inicia sem solicitar UAC.
- Homologação 02/18: Botão Exportar relatório está disponível após a coleta.
- Homologação 03/18: Exportação HTML funciona.
- Homologação 04/18: Relatório HTML abre normalmente no navegador.
- Homologação 05/18: Exportação JSON funciona.
- Homologação 06/18: Arquivo JSON contém dados estruturados legíveis.
- Homologação 07/18: As 14 regras de diagnóstico aparecem no relatório.
- Homologação 08/18: Resumos dos inventários, eventos, inicialização e rede estão presentes.
- Homologação 09/18: Data, horário e identificador da coleta estão presentes.
- Homologação 10/18: Resultados desconhecidos ou parciais são identificados corretamente.
- Homologação 11/18: Usuário, domínio, IP, MAC e número de série não são exportados.
- Homologação 12/18: Cancelar a exportação não cria arquivos.
- Homologação 13/18: Arquivos existentes são preservados ao tentar exportar para o mesmo caminho.
- Homologação 14/18: Nenhum relatório é salvo automaticamente.
- Homologação 15/18: Exportação não dispara nova coleta.
- Homologação 16/18: Funcionalidades anteriores continuam operacionais.
- Homologação 17/18: Interface permanece responsiva.
- Homologação 18/18: Fechamento e reabertura funcionam normalmente.

**Pendencias e limites:**

- Integração DESK-05D à main pendente; conferir integridade técnica e formatação antes do encerramento.
- Resumo minimizado da coleta em memória, catálogo de 14 regras e agregados das amostras; estados parciais e indisponíveis distintos de zero. Não representa inventário integral ou índice global. Não inclui resultados de testes ativos de rede.
- HTML estático com escape e CSP; JSON schema 1 do desktop não substitui contrato legado. Sem hostname, usuário, domínio, IP, MAC, número de série, nomes de programas ou mensagens brutas; não garante anonimato absoluto. Revisar antes de compartilhar.
- Exportação explícita por diálogo nativo, somente arquivo novo, sem sobrescrita. Unidades de rede e UNC diretos recusados; pasta local pode estar sincronizada ou redirecionada. Sem upload implementado ou armazenamento protegido de auditoria.
- PDF, CSV detalhado, inventários detalhados e histórico persistente pendentes (FND-08). Sem nova coleta automática, elevação ou remediação real. DOC-02A e título da janela adiados.
- DESK-05E e DESK-05F, FND-03E, ISO-08, SVC, SEC, assinatura, confiança de distribuição e licença permanecem pendentes; nenhuma release ou operação real autorizada.

**Proxima acao:** Revisar documentos e diff, integrar DESK-05D à main e conferir contexto pós-merge; avaliar DESK-05E conforme fontes, contratos e gates de segurança, sem habilitar operações reais não autorizadas.
<!-- /validacao:DESK-05D -->
