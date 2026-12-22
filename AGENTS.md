# AGENTS.md — SentinelCore

## Missão e estado
Ferramenta de diagnóstico, manutenção e remediação auditável de endpoints Windows, de propósito geral para Windows pessoal e corporativo; call center é apenas um cenário de uso. Não incorporar dependências de empresa específica. SentinelCore é a identidade escolhida, exibida no desktop e no painel legado desde FND-10A; o motor conserva a versão 2.0.0 e os nomes físicos StationCare por compatibilidade. Consulte `docs/IDENTIDADE_COMPATIBILIDADE.md`. A versão 2.1.0 é uma proposta, não uma release. Consulte as pendências de licença e publicação antes de redistribuir.

## Leitura inicial obrigatória
- `docs/FLUXO_OPERACIONAL.md` e contexto gerado: seguir caminhos, comandos, gates e ciclo dos patches; conferir Git antes de orientar. Não depender da conversa anterior.
- `README.md`, `CHANGELOG.md`, `ROADMAP.md` e `AUTHORS.md`.
- `docs/ARQUITETURA.md`, `docs/GUIA_DO_TECNICO.md` e `docs/ANALISE_SISTEMA_ORIGINAL.md` (documentos herdados; não representam automaticamente novas funcionalidades).
- `docs/ESTADO_ATUAL.md`, `docs/VISAO_DO_PRODUTO.md`, `docs/PLANO_DE_TESTES.md`, `docs/adr/README.md` e ADRs pertinentes.
- Código e testes relacionados à tarefa. Em caso de divergência, registre-a; não trate documentação como prova de implementação.

## Usabilidade (requisito aprovado em 08/12/2026)
Modo simplificado por padrão, linguagem clara, seleção visual e mínima digitação; detalhes técnicos expansíveis para profissionais. Identidade visual coerente, acessibilidade e estados desconhecidos explícitos. Inspeção visual de aplicativos locais e verificação em lote são objetivos planejados em ROADMAP PROT-04I/M, não recursos já disponíveis. Assinatura não equivale a segurança; não converter ausência em malware.

## Contratos técnicos
- Compatibilidade inicial: Windows PowerShell 5.1, Windows 10/11 (avaliar versões suportadas), domínio e workgroup, sem dependência externa obrigatória em execução.
- Editar `src/01_base.ps1` a `src/07_servidor.ps1` e `src/ui.html`; `tools/build.py` gera `StationCare.ps1` e os BATs. Não editar diretamente artefatos gerados. Atualize nomes e comandos em conjunto se houver renomeação futura.
- Preservar API, códigos de saída e formato de relatórios existentes quando possível; mudanças incompatíveis requerem migração documentada.
- Separar detecção, recomendação, autorização, execução e verificação pós-ação. Regras têm IDs estáveis; ausência de dados não é sucesso.

## Segurança
Privilégio mínimo; modo auditoria sem alterações; nenhuma remediação destrutiva por padrão. Validar entradas e permissões no servidor, não só na interface. Não desativar controles corporativos ou contornar GPO/Intune. Antes de alterar estado reversível, validar backup persistido; falhas bloqueiam a operação. Não confundir exclusão permanente com ação reversível. Não encerrar sessão remota, reiniciar ou parar serviços sem autorização explícita e janela adequada. Não registrar segredos; use dados fictícios em fixtures. Não execute comandos administrativos ou destrutivos em máquinas reais para testes sem autorização.

## Direção futura de proteção (03/12/2026)
Consultar `docs/PROTECAO_AMEACAS.md`, ADR-0009 (proposta, aceite pendente) e ROADMAP PROT. Operação offline continua disponível; futuras consultas de inteligência online são opcionais, com dados assinados, fontes autorizadas e sem envio de arquivos pessoais por padrão. Não confundir inspeção diária, heurística, reputação ou atualização de regras com eficácia antivírus demonstrada. Não executar amostras maliciosas em estações reais, aceitar código remoto arbitrário, alterar regras automaticamente por texto/IA, desativar proteções ou habilitar quarentena/bloqueio real sem gates e autorização. Perfis ajustam sensibilidade e recursos dentro da política vigente, não contornam controles. SVC-01A permanece somente leitura e sem rede; evolução de rede exige ADR próprio.

## Metodologia aprovada pelo mantenedor (22/12/2026)
- Desenvolver blocos funcionais maiores e coerentes, priorizando entregas utilizáveis pelo usuário final; não reiniciar o desenvolvimento nem refazer funcionalidades já homologadas.
- Reaproveitar os mecanismos de segurança já desenvolvidos e evitar novos laboratórios redundantes: compor política, admissão, reserva, revisão e executor existentes antes de criar infraestrutura nova.
- Executar testes específicos durante o desenvolvimento e a validação consolidada no fechamento de cada bloco; consolidar documentação e patches quando possível, preservando evidências e checkpoints obrigatórios.
- Manter qualidade, segurança e rastreabilidade: base declarada, critérios de aceitação, testes executados e não executados, limitações e gates explícitos em cada entrega.
- Prioridades até a primeira beta pública: 1) limpeza inteligente funcional; 2) otimização funcional; 3) soluções rápidas e reparos; 4) atualizador integrado ao GitHub; 5) instalador e versão portátil; 6) auditoria e preparação da release.
- Autonomia delegada para decisões técnicas reversíveis; operações privilegiadas, destrutivas, publicação e alterações irreversíveis exigem autorização específica do mantenedor. Sem `git push`, sem arquivos pessoais preexistentes como alvos de teste e respeitando as pendências de licenciamento/distribuição do código herdado.
- Estado de referência: Alpha de uso pessoal sobre `main` em `1b4681c67260d18cd4b7c2b76372e7cb957dd9c9` (checkpoint DESK-13Y/Z); a validação de 1.668 testes/31/31/12/12 foi registrada na base pré-merge `da9e042` e não se transfere automaticamente ao merge. Limpeza efetiva continua bloqueada até homologação dos gates.

## Fluxo de trabalho
1. Identificar tarefa e baseline; ler módulos e riscos.
2. Definir escopo, critérios de aceitação e impacto em contratos.
3. Implementar o bloco funcional coerente em branch dedicada, em incrementos revisáveis.
4. Gerar artefatos e executar testes aplicáveis.
5. Atualizar CHANGELOG (seção Não lançado), ESTADO_ATUAL, ROADMAP, DIARIO_DESENVOLVIMENTO, documentação de uso e ADR quando pertinente. Preservar entradas históricas.
6. Entregar resumo, arquivos alterados, testes executados e não executados, resultados, riscos e próximo passo. Não marcar como homologado sem evidência.

## Autonomia com checkpoints (03/12/2026)
O mantenedor delega decisões técnicas reversíveis, pesquisa, implementação e testes locais em blocos coerentes. Preservar incrementos pequenos e evidências individuais; consolidar o patch por checkpoint, sem exigir envio de contexto a cada alteração. A cada incremento atualizar os documentos pertinentes (roadmap, estado, diário, changelog, visão, arquitetura, ADR, plano de testes e evidência); distinguir candidato, teste local, homologação e integração. Não reescrever registros históricos nem marcar pendências como aprovadas. Parar antes de depender de teste Windows/VM não executado, integração privilegiada, mutação real, mudança irreversível, licença ou publicação. Não declarar homologação, commit/merge remoto ou execução futura sem evidência. Cópias reconstruídas não equivalem ao HEAD Windows; registrar divergências e verificar aplicação antes de validar. Solicitar só o relatório integral e a homologação aplicável.

## Handoff econômico (09/12/2026)
Após merge, solicitar normalmente apenas CONTEXTO_IA.md; reconstruir a base a partir do último ZIP íntegro e dos patches exatos (inclusive corretivos e fechamento), reconciliando commit declarado, manifesto, estado Git e impressões digitais quando comparáveis. Não afirmar equivalência ao HEAD Windows sem comprovação. Solicitar ZIP novo somente em checkpoint crítico, alteração externa, divergência, perda de artefatos ou impossibilidade de reconstrução segura. Manter relatório integral e homologação separados.

## Build atual (a partir da raiz)
```sh
python tools/build.py
python tools/pscheck.py StationCare.ps1
```
FND-09A: `python tools/build.py --check` confere os três artefatos sem escrever. Após editar `src/`, gere explicitamente os artefatos e revise o diff antes da validação consolidada, que bloqueia divergências antes de sobrescrever.

FND-09B: `python tools/check_desktop_build.py` compara dois builds desktop limpos em pasta temporária; exige Windows e SDK .NET 10. A validação consolidada inclui a etapa e reconfere o pacote habitual após os testes. Não altere o build habitual para forçar igualdade.

PSCheck é apenas um verificador aproximado de delimitadores; não é parser oficial nem teste funcional. O build sobrescreve arquivos gerados. Em Windows isolado, usar o parser oficial do PowerShell e testes do plano. Pester, PSScriptAnalyzer e CI são propostas, não ferramentas já configuradas.

## Continuidade
A IA não é fonte de verdade. Código, histórico Git, testes e documentação versionada são. Consulte `docs/CONTINUIDADE_IA.md`. Não invente resultados de testes nem declare a publicação autorizada sem evidência.

## Registro automatizado de validações
Para novas entregas, executar `python tools/registrar_validacao.py --contexto` e criar um manifesto ativo em `docs/validacoes/<ID>.json` com branch, HEAD completo antes do commit, resultados comprovados e limites. Consulte `docs/AUTOMACAO_DOCUMENTACAO.md`. Execute a prévia e depois `--aplicar` após revisão; confira `git diff`. Um manifesto histórico nunca grava documentos. Não reutilize manifestos de outra branch ou HEAD; use uma branch por entrega ou checkpoint consolidado; neste último, um manifesto canônico vincula o relatório único às evidências individuais. Não declare resultados não confirmados. A ferramenta não executa testes nem faz commits. DOC-02A permite atualização opcional de entrada exata do CHANGELOG e acréscimo de baseline; ADR permanece separado. Use `validacao_sha256` para vincular o relatório integral local; consulte o manual.

## Validacao tecnica consolidada (DOC-02)
Use `python tools/validar_projeto.py` na raiz; `--permitir-bypass` somente se autorizado e necessario para os testes PowerShell. A ferramenta exige Windows PowerShell 5.1 para aprovacao completa, e executa apenas testes revisados. Atualize a lista explicita PS_TESTS quando adicionar testes PowerShell. Consulte `docs/VALIDACAO_AUTOMATIZADA.md`. Relatorio tecnico local nao substitui homologacao funcional nem manifesto de registro. Preserve e compartilhe validacao.json integral apos revisar dados sensiveis; nao altere seus bytes para vincular o manifesto. A contagem em memoria do contexto nao gera relatorio duplicado. Nunca marque etapas bloqueadas como aprovadas.

## Contexto de continuidade (DOC-03)
Use `python tools/gerar_contexto_ia.py` para gerar `relatorios/desenvolvimento/CONTEXTO_IA.md` revisável; menu opcional `--interativo` (comandos diretos continuam sem perguntas); modos `tecnico`, `tarefa` (com `--tarefa FND-02B`) e `completo` em `docs/GUIA_GERACAO_CONTEXTO_IA.md`. O contexto não substitui a leitura dos fontes e não executa testes. Compare o Git atual e a evidência histórica; a impressão digital técnica do relatório schema 2 não comprova homologação funcional. Revise antes de compartilhar; nunca inclua segredos ou dados de estações.
