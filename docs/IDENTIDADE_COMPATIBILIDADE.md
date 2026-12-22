# Identidade e compatibilidade — SentinelCore

## Decisão incremental FND-10A

SentinelCore é a identidade do projeto em desenvolvimento. O desktop já usa esse nome. O painel HTTP legado passa a exibir SentinelCore e a indicação de painel legado; os títulos de console e BAT e a identificação dos novos relatórios HTML acompanham a marca. A versão do motor continua 2.0.0 (baseline original), sem declarar release 2.1.0 ou equivalência de paridade com o desktop. Nenhuma ação administrativa é habilitada pela mudança de identidade.

## Contratos preservados nesta entrega

| Elemento | Nome ou contrato atual | Tratamento |
|---|---|---|
| Desktop | `SentinelCore.exe`, `SentinelCore.dll`, projetos `SentinelCore.*` | Sem alteração dos fontes nativos ou identidade de assembly |
| Motor legado | `StationCare.ps1` | Mesmo caminho e parâmetros; conteúdo gerado com marca de exibição atualizada |
| Lançadores | `StationCare.bat`, `StationCare_Automatico.bat` | Mesmo nome, alvo, argumentos e códigos; automático suspenso (3) |
| Build | `tools/build.py`, `--check` | Mesmos três artefatos, BOM/CRLF preservados |
| API e relatórios | Rotas, campos, versões e IDs atuais | Sem mudança de contrato; novos relatórios HTML exibem a marca atualizada |
| Evidência técnica | `sha256_stationcare` | Campo histórico preservado; novo hash do motor esperado |
| Dados locais | `config.json`, `relatorios/`, `backup/`, `logs/`, `historico/` ao lado do motor (pasta externa de relatório quando configurada) | Não mover, renomear, copiar ou reescrever |
| Exclusão mútua | `Global\SentinelCore.Legacy.Server.v1` | Não alterar |
| Rótulos operacionais herdados | Descrição de ponto de restauração, texto de reinício e alerta webhook StationCare | Preservados por compatibilidade e rastreabilidade; revisão separada |
| Evidências anteriores | Documentação histórica, screenshots, Git e manifests de validação | Não reescrever |

## FND-10B — Inventário interno e estratégia de transição

Referência: base Windows `4f37a0d5105e0f12cece58f92963a55d589d2c2c` (FND-10A). Inventário estático dos arquivos versionados em cópia reconstruída; não é inventário do parque. Para atualizar o levantamento, na raiz, use `git grep -n -i StationCare -- src tools tests desktop README.md AGENTS.md docs` e confira também `git ls-files` para os nomes físicos. Não substituir ocorrências em massa: distinguir dependências, rótulos, fixtures e história.

| ID | Referências internas verificadas | Tratamento em futura entrega |
|---|---|---|
| MIG-01 | `tools/build.py`, três artefatos na raiz e `tests/test_build.py` | Definir conjunto único de saídas e atualizar geração, conferência byte a byte, BOM/CRLF, argumentos dos BATs e testes em conjunto. Nunca editar gerados diretamente. |
| MIG-02 | `src/01_base.ps1`: argumentos de relançamento com `$PSCommandPath`, mensagens e parâmetros; `src/07_servidor.ps1` e `src/ui.html`: orientações de reabertura e suspensão | Rever nomes de alvo, caminho com espaços, mensagens, encaminhamento de parâmetros e códigos; manter guardas de privilégio e de execução. |
| MIG-03 | `tools/validar_projeto.py`, `tools/contexto_integridade.py`, `tools/gerar_contexto_ia.py`, `tests/test_validar_projeto.py`, `tests/test_gerar_contexto_ia.py` | Alterar os caminhos de parser, PSCheck, lista de gerados e hashes em conjunto. Preservar `sha256_stationcare` e evidências schema 2 ou versionar migração explicitamente; não reescrever manifestos históricos. |
| MIG-04 | `tools/build_desktop.py` (substituição de texto da fixture histórica), `tools/mock_server.py` (caminhos fictícios), `tests/test_desktop_mock.py` | Revisar a fixture e mock separadamente; preservar `SentinelCore.exe`/DLL e pacote desktop nativo. |
| MIG-05 | `src/01_base.ps1`: `$Global:SCBase` a partir de `$PSCommandPath`, configuração, backups e pastas; mutex `Global\SentinelCore.Legacy.Server.v1` | Manter uma raiz de dados e o mesmo mutex. Não mover nem duplicar dados nesta transição de nomes. |
| MIG-06 | `src/01_base.ps1`, `src/03_analise.ps1`, `src/06_tarefas.ps1`: rótulos de restauração, reinício e webhook | Preservar até revisão específica de consumidores e rastreabilidade. Não disparar ações reais para testar textos. |
| MIG-07 | `README.md`, `AGENTS.md`, `docs/ARQUITETURA.md`, `docs/GUIA_DO_TECNICO.md`, `docs/PLANO_DE_TESTES.md`, `docs/VALIDACAO_AUTOMATIZADA.md` | Atualizar instruções vigentes quando a mudança for aprovada. Preservar referências históricas em `AUTHORS.md`, `LEIA_PRIMEIRO.md`, análise original, histórico Git e evidências. |

### Consumidores externos (não inspecionados)

Antes da mudança, o responsável deve inventariar, somente por consulta autorizada, scripts de GPO (incluindo SYSVOL), tarefas agendadas, RMM, atalhos, scripts locais/remotos, pipelines, regras de AppLocker/WDAC, allowlists e documentação externa. Verificar tanto os três nomes físicos quanto caminhos de pasta, argumentos e referências a hashes. Não presumir que existam consumidores nem que estejam ausentes. Exemplos históricos de GPO/RMM no README não são evidência de implantação. Não coletar credenciais, tokens, webhooks ou dados de endpoints para este documento.

Registro mínimo por consumidor: identificador fictício ou interno, tipo, proprietário, ambiente, caminho/argumentos sanitizados, versão, política aplicável, dependência, decisão (manter/migrar/retirar), responsável pela revisão, evidência e estado (não verificado/verificado/aprovado). Manter inventário real fora do repositório compartilhável. Ausência de evidência ou consumidor sem responsável bloqueia a troca.

### Estratégia proposta (não implementada)

1. Manter os três nomes atuais como únicos artefatos legados até confirmar consumidores externos, necessidade da transição e autorização específica. A identidade exibida já é SentinelCore; não há urgência técnica em trocar nomes físicos.
2. Se ainda necessário, propor os nomes `SentinelCore.ps1`, `SentinelCore.bat` e `SentinelCore_Automatico.bat`, na mesma raiz. A decisão deve comparar migração coordenada dos consumidores (preferida quando todos forem controláveis) com compatibilidade temporária por adaptadores mínimos (somente após desenho e revisão separados). Não aprovar automaticamente novos lançadores, cópias completas do motor, links ou dois serviços. Um único motor canônico e uma única raiz de dados.
3. Preparar alteração atômica no conjunto versionado de geração, consumidores internos e testes; atualizar a distribuição apenas em janela autorizada, com política corporativa preservada. Não alterar ACLs, exceções, política de execução, autorização, sessão, parâmetros ou esquemas para acomodar o nome. Não introduzir bypass adicional. O modo automático permanece suspenso com código 3 antes de efeitos; os códigos 0/1/2 continuam apenas contrato histórico.
4. Antes de qualquer ensaio, confirmar ambiente isolado e recuperação (`docs/HOMOLOGACAO_VM.md`), backup externo verificado dos artefatos e dados autorizados, hashes e configuração dos consumidores; manter `config.json`, `backup/registro.json`, `backup/plano_energia.txt`, `logs/`, `historico/` e `relatorios/` (inclusive destino externo) intactos. A troca de nome não autoriza migração de dados.
5. Validar geração/checagem de bytes, parser PS5.1, argumentos e códigos em fixtures, nome e mensagens no mock, continuidade de evidência técnica, integridade dos dados e exclusão mútua em laboratório autorizado. Repetir regressão desktop; ensaios de execução legada real, políticas corporativas e adaptadores exigem aceite adicional. Não executar BATs, agendar tarefas nem iniciar motor elevado nesta entrega.
6. Se houver falha, suspender a transição, confirmar que não há execução concorrente e restaurar o conjunto versionado anterior e configurações dos consumidores a partir do backup verificado, conforme procedimento autorizado. Preservar logs e evidências; não sobrescrever dados/backup de forma cega, não usar o próprio motor de manutenção para reverter a troca de nomes. Revalidar antes de retomar. Só retirar nomes antigos depois de verificar todos os consumidores e aceitar explicitamente a retirada.

**Gate de decisão:** sem inventário externo aceito, plano de reversão comprovado, critérios de laboratório atendidos e autorização do mantenedor, manter os nomes atuais. Se a opção for aposentar o legado em vez de renomear, planejar essa retirada separadamente (paridade e contratos ainda pendentes). Licença, marca, assinatura e publicação continuam gates independentes; nenhuma redistribuição está autorizada.

## Migração física futura (não executada)

Antes de qualquer renomeação, inventariar referências em GPO/RMM, atalhos, tarefas agendadas, scripts e ferramentas de validação. Definir a estratégia de transição, impedir cópias concorrentes, preservar dados e backups, revisar consumidores e documentar como reverter. Em ambiente autorizado e recuperável, testar os nomes novos e antigos, argumentos, códigos de saída, políticas de execução, exclusão mútua, relatórios, builds e histórico. Não ativar tarefas automáticas, não copiar dados de produção nem criar lançadores elevados adicionais neste incremento. A renomeação física fica pendente até revisão e aceite específicos.

## Origem, licença e publicação

`AUTHORS.md` preserva a origem declarada de Otimizador Empresarial, StationCare Enterprise e a manutenção proposta de SentinelCore; os links e avisos históricos permanecem intactos. O nome exibido não transfere direitos e não prova disponibilidade de marca. Não foi fornecida licença original; verificar titularidade, licença e permissões de redistribuição, avisos exigidos, dependências, marca e assinatura antes de qualquer publicação. Não criar LICENSE unilateralmente nem distribuir binários como release.

## Verificação

- `python tools/build.py --check` deve aprovar os mesmos três artefatos. Executar o validador consolidado e conferir o parser oficial no Windows.
- Desktop: abrir sem elevação e conferir regressão de leitura. Painel legado: usar somente o mock local (`python tools/mock_server.py 8765 5` e URL exibida), verificar título e marca, sem operações reais. Fechar o mock com Ctrl+C.
- Conferir créditos e mapa; não executar BAT, reparos, rollback ou tarefas agendadas para homologar o nome.
