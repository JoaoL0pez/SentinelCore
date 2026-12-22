# DESK-05C3 — diagnóstico complementar de rede

Estado: implementação candidata; validação Windows e homologação pendentes.

## Escopo e limites

- Configuração de adaptadores locais não loopback, até 64; nome, tipo, estado operacional, MAC, DHCP IPv4, IPv4, gateways e DNS configurados (até 32 endereços por campo). Ausência, desconhecido, falhas parciais e truncamento explícitos; não afirma rota efetiva, conectividade, DHCPv6 ou funcionamento de DNS. Coleta pontual em worker, espera de até 10 s, cancelamento cooperativo; chamadas nativas podem terminar após prazo.
- Dados identificáveis somente em memória e exibição local, sem envio pelo aplicativo, histórico ou exportação automática. As 14 regras passivas não são modificadas.
- Testes ativos exclusivamente por cliques na janela WPF nativa, sem mensagens do renderer. Sem destinos automáticos externos: gateway IPv4 configurado único em coleta atual com enumeração completa e estados/gateways ativos conhecidos; quatro tentativas ICMP de até 1 s cada. Não força interface/rota, não prova internet; latência média apenas das respostas e perda aparente da amostra, indeterminada se erro de execução. ICMP pode ser bloqueado por política.
- Resolução de nome DNS completo ASCII informado pelo técnico (até 253 caracteres sem ponto final; validação local; sem IP, URL ou curingas). Usa resolvedor do Windows, que pode consultar cache ou encaminhar a consulta pela rede; prazo solicitado de 5 s. Não testa servidor DNS individual, não comprova acesso à internet. Executar somente em rede e destinos autorizados. Até 32 endereços exibidos; uma operação por janela, cancelamento cooperativo ao fechar.
- Sem alteração de configuração, flush DNS, renovação de IP, reset, comandos externos, elevação, serviço, persistência ou IPC de produção. Soluções administrativas continuam indisponíveis. A janela nativa não utiliza o tema V5; sua finalidade é manter a fronteira do renderer.

## Roteiro de aceite

1. Abrir EXE sem elevação; conferir configuração de rede em Diagnóstico com ipconfig /all (somente leitura), incluindo desconhecidos quando aplicável.
2. Confirmar ausência de sondas automáticas e que o botão nativo abre a janela sem iniciar testes. Em rede autorizada, testar gateway configurado único e comparar respostas com ping, sem inferir falha por bloqueio ICMP. Se ambíguo, confirmar recusa. Não provocar indisponibilidade.
3. Informar um nome DNS interno autorizado, comparar com resolução local; entrada inválida deve ser rejeitada antes de consulta. Não usar destinos públicos sem autorização. Conferir prazo, estados, fechamento e reabertura, responsividade.
4. Verificar 14 regras, inventários, eventos e inicialização, seis telas, ações administrativas indisponíveis. Registrar cenários não exercitados como N/A.

Previsão: 484 testes automatizados, 18 etapas. Compilação, testes C# e homologação Windows pendentes.

<!-- validacao:DESK-05C3 -->
## Validacao registrada — DESK-05C3

**Data:** 2026-12-02\
**Estado:** Validação técnica Windows aprovada e homologação funcional 26/26 confirmada em 02/12/2026; evidência pré-commit\
**Branch e base antes do commit:** feature/desk-05c3-diagnostico-rede / 4fd643a35a81fc07bb5fcb59bf950b770faf69a7\
**Origem:** resultados declarados pelo mantenedor; esta ferramenta nao executa testes.

**Resultados:**

- Relatório validacao.json de 2026-12-02T15:26:19.598601+00:00: 484 testes (191 PowerShell, 130 Python, 163 C#), 18 etapas aprovadas, build desktop sem erros ou avisos.
- SHA-256 técnico: 5acefca0d7db75e8693101adcb5a477f84502439a5c1f6025a7cbb4f9d694e95; entradas antes/depois iguais: 008bcc306c05bc621274e9559f1b029f083a15659db218c6a976d18f31cd3a33.
- SHA-256 StationCare.ps1: 580271742d5b18cb515557f51b222a0784a8ff7b4e88e91ab3a6c4538515c532; executável desktop: 14b054decae1107d43c2587f12cdbe82480504a9d15c753c8489145ecc5f1760; pacote desktop: 7f209218ff0d3c88fb590953f05e1f45122e1c1a9d1d0a535a58e5259c3f6be2.
- Dez novos testes C# de rede e três Python (layout e validador); contrato consolidado aprovado. Bypass restrito ao processo conforme relatório. Dezessete arquivos alterados/novos; Git antes e depois idêntico no relatório.
- Aceite dos 26 critérios declarado pelo mantenedor em 02/12/2026, separado do relatório técnico; 25 inicialmente aprovados e fechamento/reabertura confirmado posteriormente. Sem capturas desta homologação. Critérios condicionais não provam ocorrência de todos os cenários; fechamento durante consulta ativa não foi confirmado separadamente.
- Homologação 01/26: Aplicativo inicia normalmente, sem solicitar UAC.
- Homologação 02/26: Nova seção de configuração de rede aparece na tela Diagnóstico.
- Homologação 03/26: Adaptadores de rede são identificados corretamente.
- Homologação 04/26: Tipos e estados dos adaptadores estão corretos.
- Homologação 05/26: Endereços IPv4 correspondem à configuração do Windows.
- Homologação 06/26: Endereços MAC estão corretos.
- Homologação 07/26: Estado do DHCP está correto, quando identificável.
- Homologação 08/26: Gateways correspondem à configuração do Windows.
- Homologação 09/26: Servidores DNS são apresentados corretamente.
- Homologação 10/26: Informações indisponíveis não são apresentadas como dados válidos.
- Homologação 11/26: Botão Testes ativos de rede está disponível.
- Homologação 12/26: Janela nativa abre normalmente.
- Homologação 13/26: Nenhum teste ativo é iniciado automaticamente ao abrir a janela.
- Homologação 14/26: Teste do gateway é iniciado somente mediante solicitação.
- Homologação 15/26: Quantidade de tentativas e respostas ICMP é coerente.
- Homologação 16/26: Latência e perda aparente de pacotes são apresentadas corretamente, quando mensuráveis.
- Homologação 17/26: Resolução de um nome DNS válido funciona.
- Homologação 18/26: Nome DNS inválido é rejeitado ou tratado adequadamente.
- Homologação 19/26: Interface permanece responsiva durante os testes.
- Homologação 20/26: Nenhuma configuração de rede é alterada pelos testes.
- Homologação 21/26: Inventários de hardware e software continuam funcionando.
- Homologação 22/26: Eventos e programas de inicialização continuam funcionando.
- Homologação 23/26: As 14 regras anteriores de diagnóstico permanecem disponíveis.
- Homologação 24/26: Operações administrativas continuam indisponíveis.
- Homologação 25/26: Layout V5 permanece organizado.
- Homologação 26/26: Fechamento e reabertura funcionam normalmente.

**Pendencias e limites:**

- Integração DESK-05C3 à main pendente; confirmar integridade técnica após merge.
- Coleta pontual de até 64 adaptadores não loopback e até 32 endereços por campo, com espera de até 10 s e cancelamento cooperativo. Não comprova rota efetiva, DHCPv6, conectividade ou funcionamento de DNS; falhas e truncamentos podem resultar em coleta parcial.
- Testes ativos somente sob solicitação em janela nativa, sem ponte de mensagens WebView2. Ping restrito ao gateway IPv4 configurado único em coleta sem ambiguidades; quatro tentativas de até 1 s. Latência das respostas e perda aparente da amostra; erro de execução pode tornar resultado indeterminado. Bloqueio ICMP não comprova falta de conectividade.
- Resolução de nome DNS ASCII explícito pelo resolvedor Windows, até 253 caracteres e 32 endereços exibidos, prazo solicitado de 5 s; pode usar cache ou rede. Não comprova servidor DNS específico nem acesso à internet. Somente destinos autorizados. Cancelamento cooperativo não garante interrupção imediata; fechamento durante consulta não confirmado separadamente.
- Nenhuma alteração de configuração, flush DNS, renovação IP, elevação, persistência ou exportação nova. Dados identificáveis exibidos localmente; janela nativa não usa tema V5. Título da janela ainda DESK-06B1; DOC-02A e ajuste cosmético adiados. Conferir formatação integral antes do commit.
- DESK-05D e demais incrementos, FND-03E, ISO-08, SVC, SEC, assinatura, confiança de distribuição e licença permanecem pendentes; nenhuma release ou remediação real autorizada.

**Proxima acao:** Revisar documentos e diff, integrar DESK-05C3 à main e conferir contexto pós-merge; iniciar DESK-05D relatórios e resultados após revisão dos fontes e requisitos de privacidade, sem remediação real.
<!-- /validacao:DESK-05C3 -->
