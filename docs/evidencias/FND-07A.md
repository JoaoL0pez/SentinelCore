# FND-07A — detalhes locais do Microsoft Defender

## Escopo
- Base informada: `8b9b027094151f102c2a805283149e7a76fc8c8c`, branch `feature/fnd-07a-defender`.
- Consulta WMI local nativa somente leitura, 12 campos permitidos, modos distintos, valores desconhecidos sem inferência de ausência.
- Detalhes informativos fora das 14 regras e do relatório; nenhuma atualização, scan, elevação, remediação ou alteração de política.
- Referências: https://learn.microsoft.com/en-us/previous-versions/windows/desktop/defender/msft-mpcomputerstatus e https://learn.microsoft.com/en-us/defender-endpoint/microsoft-defender-antivirus-windows . Propriedades opcionais dependem da versão e permissões locais.

## Critérios de aceite
- Ledger atual com dez novos testes C# e dois Python de regressão; execução consolidada no Windows.
- Desktop abre sem elevação; Segurança apresenta os detalhes ou desconhecido explícito; dados disponíveis coerentes com fonte local de leitura quando acessível.
- Regras, inventários, exportação, laboratório fictício e fechamento preservados; controles administrativos reais indisponíveis.

## Limites
Não comprova versão mais recente ou conformidade com política; modo passivo não é falha automática. Fonte indisponível não comprova ausência ou não aplicabilidade. Não coleta dados de ameaças, exclusões ou identificadores do Defender no modelo. Espera limitada não garante interrupção de WMI síncrono. Score e semântica de aplicabilidade pendentes.

Validação técnica e homologação Windows pendentes.

<!-- validacao:FND-07A -->
## Validacao registrada — FND-07A

**Data:** 2026-12-03\
**Estado:** Validação técnica Windows aprovada e homologação funcional 12/12 confirmada pelo mantenedor; evidência pré-commit\
**Branch e base antes do commit:** feature/fnd-07a-defender / 8b9b027094151f102c2a805283149e7a76fc8c8c\
**Origem:** resultados declarados pelo mantenedor; esta ferramenta nao executa testes.

**Resultados:**

- Relatório integral validacao.json de 2026-12-03T16:00:19.420954+00:00: 632 testes (275 PowerShell, 164 Python, 193 C#), 24 etapas aprovadas, compilação desktop sem erros ou avisos.
- SHA-256 técnico: 5b35a38ad3e5d0b71003ff1afde9b8e10377e3d542adf0a1ad413fdfedfb3a43; entradas antes/depois iguais: d94e5e5580ae5e20db3dbfba5cea93483d4a877dae806eb399cc9ae25c2ffafb.
- SHA-256 StationCare.ps1: 721351b0b451df7d35010f9804633bcf5bee09653167d953eafa6f4cb8fb18c6 (inalterado); executável desktop: 57331644940a95ad4ac3d82735bce7847150109c4172bf0ab186e3bde96f82b4; pacote desktop: a4508cf47d54b103adc799707ab88dfcc357c6b366295142eb5b6c882ce45467.
- Dez testes C# adicionais de Defender e dois Python; 17 arquivos alterados ou novos; Git antes/depois idêntico. Bypass restrito ao processo conforme relatório.
- Testes de fonte local fixa, flags tipadas, versões, idades, datas, modos distintos, campos desconhecidos independentes, fonte ausente/ambígua/negada, JSON mínimo e cancelamento antes da consulta.
- Homologação funcional declarada pelo mantenedor em 03/12/2026, separada da validação técnica.
- Homologação 01/12: Aplicativo inicia sem solicitar UAC.
- Homologação 02/12: Dashboard e as 14 regras de diagnóstico funcionam.
- Homologação 03/12: Tela Segurança apresenta os novos detalhes do Microsoft Defender.
- Homologação 04/12: Modo de operação e estado das proteções são exibidos corretamente.
- Homologação 05/12: Versões, idade e data das assinaturas são apresentadas corretamente.
- Homologação 06/12: Informações indisponíveis não são apresentadas como proteção desativada.
- Homologação 07/12: Atualização dos dados funciona normalmente.
- Homologação 08/12: Inventários e diagnósticos complementares permanecem funcionais.
- Homologação 09/12: Exportação HTML e JSON funciona normalmente.
- Homologação 10/12: Laboratório de operações permanece exclusivamente simulado.
- Homologação 11/12: Nenhuma ação administrativa real do Defender está disponível.
- Homologação 12/12: Fechamento e reabertura funcionam normalmente.

**Pendencias e limites:**

- Integração FND-07A à main e verificação do vínculo ao relatório integral no Windows pendentes; conferir diff e integridade pós-merge.
- Leitura somente informativa: idade da assinatura não comprova atualidade ou conformidade; modo passivo não é falha automática; fonte indisponível não prova ausência ou não aplicabilidade. Espera limitada não garante interrupção de WMI síncrono.
- FND-07B: revisar regras, severidade, score sem duplicidade e estados desconhecido/não aplicável; detalhes Defender não entram no score nem na exportação nesta entrega.
- Equivalência integral da cópia reconstruída não comprovada; motor PowerShell coincidente.
- FND-05 e FND-06 parciais; limpeza real, modo automático e manutenção composta suspensos; cancelamento cooperativo não é rollback; confirmação não substitui autorização. FND-03E, isolamento IPC, política e auditoria de produção, SVC, SEC, paridade integral e retirada HTTP pendentes. Nenhuma release ou remediação real autorizada.

**Proxima acao:** Conferir prévia e aplicação do registrador vinculado ao relatório integral, revisar diff, integrar FND-07A à main e conferir contexto pós-merge. Iniciar FND-07B: revisar semântica das regras, severidade, desconhecido e não aplicável e evitar penalidades duplicadas no score; preservar leitura e bloqueios de ações reais.
<!-- /validacao:FND-07A -->
