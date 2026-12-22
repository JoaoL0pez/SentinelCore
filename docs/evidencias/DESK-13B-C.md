# DESK-13B/C — candidato de manutenção somente leitura

Base: `5af7eb139a9abebe58910eabdabaf18caa201a5e`. ZIP com comentário coincidente, CRCs íntegros, manifesto DESK-13A-CHECKPOINT presente. Contexto declara main limpa, pais dbc4d86 e 25fcec2, 1479 testes e 8/8 critérios anteriores. Cópia Linux não contém histórico Git original ou binários Windows; não equiparar fingerprints entre ambientes.

## Coletor

Raízes fixas por pastas conhecidas do Windows (Windows e LocalApplicationData do usuário corrente, acrescidas de Temp); não usa TEMP arbitrário, não aceita caminhos do renderer. Caminho lexical local, unidade fixa e atributos de todos os componentes verificados antes/depois, sem recursão. Rejeita UNC, reparse/offline e metadados inválidos; somente .tmp/.temp com dois timestamps UTC válidos anteriores em pelo menos sete dias. Exclui atributos conservadores e marcadores de evidência; nomes não provam conteúdo. Orçamento de 10000 entradas por categoria; limite exato é conservadoramente parcial. Subpastas comuns excluídas como cobertura parcial; nenhuma leitura de conteúdo. Falhas parciais preservam estimativa conhecida quando possível; ausência/denial de raiz indisponível. Tamanho lógico, não espaço recuperável. Checks gerenciados são best effort e não demonstram contenção contra TOCTOU, hardlinks ou aliases; não autorizam executor. Nenhuma lista de caminhos, histórico de manutenção ou exportação.

## Janela

Soluções rápidas → Análise de manutenção… via ação nativa fixa, guardas de origem e exclusão modal existentes. Nenhuma análise ao abrir, usuário pré-selecionado, Windows opcional; escolha e clique explícitos, mudança limpa resultado. Worker com cancelamento ligado à vida da janela e 15 s cooperativos; não promete prazo rígido para chamada do sistema. Aguarda término antes de permitir novo ciclo/fechamento. Cancelamento ou timeout não publica resultado. Recomendações do último relatório minimizado (CPU/RAM/disco), sem amostra adicional; política e energia desconhecidas. Tema nativo com fallback de alto contraste. Sem alteração de configuração ou execução de comandos.

## Corretivo 01 — evidência de falha Windows

DESK-13B/C: validação Windows de 09/12/2026 falhou em desktop_read_tests (30/31 etapas; 325 PS, 624 Python, 539 casos C# passaram antes da interrupção; build sem erros/avisos). SHA-256 do relatório c226d4393be27bc2dd29717dcae3a6eb112a6ed503b5485e9d2eb688af8f2c26. Caso 06: CheckDirectoryPath rejeitou UNC conforme projetado, mas InvalidDataException não estava no filtro Expected do coletor. Corretivo inclui esse tipo explícito, preserva guardas e cancelamento e reforça caso 06 com caminho lexical inválido e projeção indisponível vazia. Sem relaxamento de proteção ou execução de manutenção. Revalidação Windows completa pendente; previsão 1495 testes/31 etapas.

## Validação

624 testes Python aprovados no Linux, incluindo fronteiras estáticas, roteamento e ledger estrito. 12 testes C# novos preparados: regras puras e árvore descartável de fixtures, sem varrer temporários reais na suíte. Previsão Windows 1495 testes (325 PS, 624 Python, 546 C#), 31 etapas. SDK .NET e PowerShell oficial indisponíveis localmente; compilação, execução dos casos físicos, modal e homologação ainda pendentes. Não elevar nem mudar ACL para analisar; testar regressão dos recursos existentes e confirmação dos estados da nova UI. Empacotamento, confiança persistente, rede real, execução de manutenção e publicação continuam bloqueados.

## Checkpoint DESK-13B/C — 09/12/2026

DESK-13B/C após corretivo 01: validação Windows 09/12/2026, 1495 testes (325 PowerShell, 624 Python, 546 C#), 31/31 etapas, compilação sem erros/avisos, 27 caminhos e entradas estáveis, sem bypass de processo; base 5af7eb139a9abebe58910eabdabaf18caa201a5e; SHA-256 do relatório aprovado ad6f8f9dd19db8e20b7d59f239d77c311f808767b69adf2b4ecb8225d9d588bd; 12/12 critérios funcionais declarados pelo mantenedor. Coletor de temporários e modal de manutenção homologados no escopo somente leitura; integração pendente. Sem exclusão, otimização ativa, persistência protegida de confiança, consulta HTTPS ou pacote real. Ver `docs/evidencias/DESK-13B-CHECKPOINT.md`. Os registros de candidato e falha abaixo são históricos.
