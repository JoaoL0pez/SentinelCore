# DESK-05B2 — inventário nativo de software

Base informada: merge 02720fa73d0b3d47ac6fc9c5bdfbf83fe068c73d, branch feature/desk-05b2-inventario-software. Implementação candidata; validação Windows e homologação ainda pendentes.

## Escopo e limites

- Consulta local somente leitura de Uninstall em HKLM nas visões 64/32 aplicáveis e HKCU na visão padrão do processo. Não carrega nem consulta outros perfis. Não usa Win32_Product, comandos de instalação/desinstalação, expansão de valores, execução externa ou rede.
- Projeta apenas nome, versão, fabricante, data registrada quando válida (yyyyMMdd) e origem. Exclui entradas sem nome elegível e componentes explicitamente marcados como SystemComponent DWORD 1. Não presume que uma data registrada seja a data original de instalação. Entradas distintas permanecem distintas; não equivale a contagem de programas únicos ou a inventário completo. Não garante cobertura de aplicativos Store, portáteis, componentes ocultos, outros usuários ou instalações sem registro Uninstall.
- Limite de processamento de 512 subchaves por fonte, até 1536 entradas; fontes truncadas ou com falhas de leitura identificadas como parciais, fontes negadas indisponíveis. Campos opcionais inválidos/desconhecidos não são preenchidos artificialmente. Ausência de chave é fonte consultada sem entradas. Enumeração de nomes depende do Registro; prazo de espera de 20 s e cancelamento cooperativo, não garantia de interrupção imediata de chamada nativa. Uma coleta por abertura, após hardware, em worker independente.
- Interface no Dashboard, pesquisa por nome/versão/fabricante, filtro de origem e páginas de 50 registros. Somente texto, sem HTML de dados, sem exportação/persistência nova, sem ponte de comandos. Preserva seis telas, 14 regras e funções administrativas desabilitadas. Não altera motor legado, autorização, IPC ou serviço.

## Aceite proposto (não executado)

1. Iniciar o executável Release sem elevação nem UAC; confirmar que o Dashboard e o inventário de hardware permanecem acessíveis.
2. Comparar alguns programas conhecidos e respectivas versões/fabricantes com Aplicativos instalados do Windows e registros locais de leitura; não exigir igualdade de contagens entre escopos diferentes.
3. Conferir as fontes de máquina e usuário atual, estados e contagem de registros; data ausente ou inválida aparece como desconhecida.
4. Buscar por nome, versão e fabricante; testar ausência de correspondências; limpar busca.
5. Filtrar por origem e navegar pelas páginas quando houver mais de 50 correspondências; conferir contagens.
6. Confirmar legibilidade em tema claro/escuro e janela redimensionada; sem congelamento durante coleta.
7. Confirmar as 14 regras, navegação e ações administrativas indisponíveis; fechar e reabrir normalmente.

## Validação técnica prevista

Dez novos testes C# com fontes simuladas e três Python (layout e validador). Ledger exige os rótulos novos e preserva os anteriores. Previsão 445 testes, 18 etapas; aprovação e hashes somente após execução Windows. Não confundir teste de fixture com coleta real. Registro definitivo no manifesto após aceite; ROADMAP, ESTADO_ATUAL, DIARIO e CHANGELOG no encerramento.

<!-- validacao:DESK-05B2 -->
## Validacao registrada — DESK-05B2

**Data:** 2026-12-02  
**Estado:** Validação técnica Windows aprovada em 01/12/2026 e homologação funcional 17/17 confirmada em 02/12/2026; evidência pré-commit  
**Branch e base antes do commit:** feature/desk-05b2-inventario-software / 02720fa73d0b3d47ac6fc9c5bdfbf83fe068c73d  
**Origem:** resultados declarados pelo mantenedor; esta ferramenta nao executa testes.

**Resultados:**

- Relatório validacao.json de 2026-12-01T21:45:32.188164+00:00: 445 testes (191 PowerShell, 121 Python, 133 C#), 18 etapas aprovadas, build desktop sem erros ou avisos.
- SHA-256 técnico: e4da56a5981b9cac037f38ce16187c243a23628b1aa23add9e52523b945b73fb; entradas antes/depois iguais: 19c807cede55215661097769252f5ea2f56eced0b626c8bf1a53fca30ed7cb62.
- SHA-256 StationCare.ps1: 580271742d5b18cb515557f51b222a0784a8ff7b4e88e91ab3a6c4538515c532; executável desktop: 2cacc20508524a7d41084250ffc139b387267028c7f27ab517db9ea973b01da8; pacote desktop: e97b56bd4a33db355e8225e4a9262bbb6fa0b90680ef52f0c96d8a6c9c8aa303.
- Dez novos testes C# de software e três Python (layout e validador); contrato consolidado aprovado na primeira execução registrada da entrega. Bypass restrito ao processo conforme relatório.
- Aceite dos 17 critérios declarado pelo mantenedor em 02/12/2026, separado do relatório técnico de 01/12/2026. Não foi fornecido print específico do inventário de software. Paginação aprovada conforme critério condicional; não foi informado se havia mais de 50 registros.
- Homologação 01/17: Aplicativo inicia normalmente, sem solicitar UAC.
- Homologação 02/17: Inventário de software aparece no Dashboard.
- Homologação 03/17: Programas conhecidos da estação são identificados.
- Homologação 04/17: Nomes dos programas estão corretos.
- Homologação 05/17: Versões dos programas estão corretas, quando disponíveis.
- Homologação 06/17: Fabricantes são apresentados corretamente, quando disponíveis.
- Homologação 07/17: Datas de instalação são apresentadas quando disponíveis.
- Homologação 08/17: Origem dos registros é identificada corretamente.
- Homologação 09/17: Contagem de registros é coerente com a listagem.
- Homologação 10/17: Pesquisa por nome, versão e fabricante funciona.
- Homologação 11/17: Filtros por origem funcionam.
- Homologação 12/17: Paginação funciona, caso existam mais de 50 registros.
- Homologação 13/17: Inventário de hardware continua funcionando.
- Homologação 14/17: As 14 regras de diagnóstico permanecem disponíveis.
- Homologação 15/17: Interface permanece responsiva e sem erros visuais.
- Homologação 16/17: Operações administrativas continuam indisponíveis.
- Homologação 17/17: Fechamento e reabertura funcionam normalmente.

**Pendencias e limites:**

- Integração DESK-05B2 à main pendente; confirmar integridade técnica após merge.
- Título da janela ainda indica DESK-06B1; ajuste cosmético adiado. DOC-02A (automação de registro e CHANGELOG) adiada por decisão do mantenedor.
- Consulta Uninstall local da máquina e usuário atual; contagem de registros, não de instalações únicas. Não garante cobertura de Store, portáteis, outros perfis, componentes ocultos ou instalações sem registro; data registrada não garante a data original de instalação.
- Limite de 512 subchaves por fonte, até 1536 entradas, e espera de 20 segundos com cancelamento cooperativo; não garante interrupção imediata de chamada nativa. Falhas simuladas em fixtures não comprovam todos os cenários reais.
- Sem nova persistência, exportação, transmissão externa ou operações administrativas. DESK-05C e demais incrementos, FND-03E, ISO-08, SVC, SEC, confiança de distribuição, assinatura e licença permanecem pendentes; nenhuma release ou remediação real autorizada.

**Proxima acao:** Revisar documentos e diff, integrar DESK-05B2 à main e confirmar contexto pós-merge; iniciar DESK-05C diagnóstico complementar somente de leitura, após revisão dos requisitos e dependências.
<!-- /validacao:DESK-05B2 -->
