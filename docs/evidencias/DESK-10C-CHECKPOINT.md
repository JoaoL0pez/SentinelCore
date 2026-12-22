# DESK-10C-CHECKPOINT — Checkpoint portatil, observacao de recursos, alertas e persistencia local

<!-- validacao:DESK-10C-CHECKPOINT -->
## Validacao registrada — DESK-10C-CHECKPOINT

**Data:** 2026-12-07\
**Estado:** Validacao tecnica Windows aprovada; 38 criterios funcionais declarados em seis blocos; integracao Git pendente\
**Branch e base antes do commit:** feature/ensaio-portatil-recursos / 1fae812fe4b33f3ba599d126486ac85c895c3245\
**Origem:** resultados declarados pelo mantenedor; esta ferramenta nao executa testes.

**Resultados:**

- Relatorio Windows UTC 2026-12-07T17:35:52.774543+00:00; 1159 testes (325 PowerShell, 483 Python, 351 C#), 30/30 etapas, 61 arquivos antes do registro documental, entradas e Git antes/depois iguais; SDK 10.0.404, build reprodutivel, zero erros/avisos.
- SHA-256 tecnico 8debe4eb93f87c62a93d4c4a1a5d56057204cf425c5a0c581f48b227616d84ac; entradas cfbcfb9cb4ad9df491d162c6a731ca737413813a083b4326a3c6121390f1b6a7.
- Motor 56f444df92745d5395f824c772deed4467917f3ad5c72311a7b21d7e775986c0; apphost c8188e4bf8f3e39a978f31f9dc1891db7c3d430b1baec131bc8b78d26df2b72c; bundle 153b7d4fa8c1bfce452956bc4a03ed099faed18b2e35eabf87a3483f3badec72.
- Serie acumulada desde 1033: SVC-07C/D e DESK-08G 1055; SVC-07E/F 1069; SVC-07G/H 1080; DESK-08H/I 1094; DESK-08J 1103; DESK-09A/B 1111; C/D 1119; E/F 1128; G/H 1138; DESK-10A 1153; B/C 1159. Total adicional 126; contagens nao devem ser somadas.
- Ensaios portateis parciais SVC-07C-H registrados em ENSAIO_RECURSOS.md: coortes e condicoes diferentes, comparativo A/B dispensado, sem atribuicao exclusiva nem aprovacao SVC-G05.
- DESK-08H/I: relatorio manual 5737 ms; security 5020 ms (87,5% da espera observada), sem prova de custo CPU/I/O. DESK-08J: seis testes C# aprovados, abertura confirmada; detalhes internos de latencia nao fornecidos.
- O campo homologacao_funcional do JSON continua nao executada. As 38 declaracoes seguintes foram fornecidas separadamente pelo mantenedor, em seis checklists, e nao sao testes automatizados.
- Homologação 1/38: DESK-09A/B (1111 testes acumulados) — Ausencia da antiga barra superior de ferramentas.
- Homologação 2/38: DESK-09A/B (1111 testes acumulados) — Atualizacao do diagnostico pelo Dashboard.
- Homologação 3/38: DESK-09A/B (1111 testes acumulados) — Exportacao e janela de testes de rede no Diagnostico.
- Homologação 4/38: DESK-09A/B (1111 testes acumulados) — Salvar, abrir historico e consultar detalhes tecnicos.
- Homologação 5/38: DESK-09A/B (1111 testes acumulados) — Controle do monitoramento em Configuracoes.
- Homologação 6/38: DESK-09A/B (1111 testes acumulados) — Indicador de coleta no rodape.
- Homologação 7/38: DESK-09A/B (1111 testes acumulados) — Navegacao, temas e redimensionamento normais.
- Homologação 8/38: DESK-09C/D (1119 testes acumulados) — Exibicao das prioridades do diagnostico.
- Homologação 9/38: DESK-09C/D (1119 testes acumulados) — Funcionamento dos filtros de ferramentas.
- Homologação 10/38: DESK-09C/D (1119 testes acumulados) — Atualizacao do diagnostico pela central.
- Homologação 11/38: DESK-09C/D (1119 testes acumulados) — Abertura da janela de testes de rede sem iniciar sondas.
- Homologação 12/38: DESK-09C/D (1119 testes acumulados) — Atalhos de seguranca e inventario.
- Homologação 13/38: DESK-09C/D (1119 testes acumulados) — Operacoes administrativas permanecem indisponiveis.
- Homologação 14/38: DESK-09C/D (1119 testes acumulados) — Apresentacao visual adequada.
- Homologação 15/38: DESK-09E/F (1128 testes acumulados) — Painel de mudancas na pagina Seguranca.
- Homologação 16/38: DESK-09E/F (1128 testes acumulados) — Painel de alertas recorrentes em Solucoes rapidas.
- Homologação 17/38: DESK-09E/F (1128 testes acumulados) — Comparacao apresentada apos a segunda coleta.
- Homologação 18/38: DESK-09E/F (1128 testes acumulados) — Funcionamento normal das funcionalidades anteriores.
- Homologação 19/38: DESK-09G/H (1138 testes acumulados) — Central de alertas exibida no Dashboard.
- Homologação 20/38: DESK-09G/H (1138 testes acumulados) — Remocao dos antigos cartoes duplicados.
- Homologação 21/38: DESK-09G/H (1138 testes acumulados) — Orientacoes do Defender na pagina Seguranca.
- Homologação 22/38: DESK-09G/H (1138 testes acumulados) — Painel de mudancas do Defender apos duas coletas.
- Homologação 23/38: DESK-09G/H (1138 testes acumulados) — Funcionamento normal das funcionalidades anteriores.
- Homologação 24/38: DESK-10A (1153 testes acumulados) — Painel de salvamento automatico exibido.
- Homologação 25/38: DESK-10A (1153 testes acumulados) — Salvamento desligado por padrao.
- Homologação 26/38: DESK-10A (1153 testes acumulados) — Ativacao e criacao do arquivo JSON.
- Homologação 27/38: DESK-10A (1153 testes acumulados) — Novas coletas acrescentadas ao arquivo.
- Homologação 28/38: DESK-10A (1153 testes acumulados) — Historico preservado apos fechar e reabrir.
- Homologação 29/38: DESK-10A (1153 testes acumulados) — Continuidade ao selecionar o arquivo existente.
- Homologação 30/38: DESK-10A (1153 testes acumulados) — Desativacao interrompe novas gravacoes.
- Homologação 31/38: DESK-10A (1153 testes acumulados) — Funcionamento normal das funcionalidades anteriores.
- Homologação 32/38: DESK-10B/C (1159 testes acumulados) — Botoes de salvar e restaurar preferencias disponiveis.
- Homologação 33/38: DESK-10B/C (1159 testes acumulados) — Tema preservado apos fechar e reabrir.
- Homologação 34/38: DESK-10B/C (1159 testes acumulados) — Efeitos visuais preservados apos reabrir.
- Homologação 35/38: DESK-10B/C (1159 testes acumulados) — Restauracao dos padroes funcionando.
- Homologação 36/38: DESK-10B/C (1159 testes acumulados) — Painel de armazenamento apresentado corretamente.
- Homologação 37/38: DESK-10B/C (1159 testes acumulados) — Monitoramento e historico automatico desligados ao reabrir.
- Homologação 38/38: DESK-10B/C (1159 testes acumulados) — Funcionamento normal das funcionalidades anteriores.

**Pendencias e limites:**

- Os checklists cobrem cenarios funcionais declarados, nao todos os testes negativos, concorrencia, crash ou resistencia a adulteracao. Canal WebView2 exige ensaio negativo real antes da distribuicao; laboratorio opt-in nao e fronteira de seguranca.
- Historico local e preferencias visuais nao autenticados, sem autoridade de remediacao; monitoramento e salvamento automatico desligados por abertura. Preferencia de intervalo persistente adiada.
- Legenda branca, detalhes internos do coletor de seguranca e otimizacao pendentes; comparativo A/B dispensado para continuidade, nao aprovado. SVC-G05 e limites de producao pendentes.
- WMI laboratorial, identidade dedicada, ACL, armazenamento fisico protegido, IPC de producao, SCM, sessao zero, remediacao real e protecao operacional nao aprovados.
- Licenca, assinatura, distribuicao, revisao de marca e publicacao pendentes; nao executar push.
- A copia reconstruida localmente tem fingerprint diferente do Windows; a lista de 61 arquivos coincide, mas nao prova igualdade de bytes. Verificacao integral do relatorio e bundle deve ocorrer no Windows original.

**Proxima acao:** Conferir vinculo ao relatorio integral e previa; registrar e integrar na main local sem publicar. Gerar ZIP e contexto pos-merge. Retomar ADR-0008, SVC-G02 (WMI em VM) e SVC-G03/G04/G05; projetar host separado de leitura com fixtures, sem SCM ou instalacao ate gates e autorizacao.
<!-- /validacao:DESK-10C-CHECKPOINT -->
