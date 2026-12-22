# DESK-13F-CHECKPOINT — Identidade física NTFS em laboratório

<!-- validacao:DESK-13F-CHECKPOINT -->
## Validacao registrada — DESK-13F-CHECKPOINT

**Data:** 2026-12-09\
**Estado:** 1525 testes, 31 etapas e 8/8 critérios de regressão confirmados; identidade física NTFS aprovada em laboratório; integração pendente; execução real bloqueada\
**Branch e base antes do commit:** feature/identidade-limpeza / 10ddd2376fb7f2fc5f5c9287995e891689bb0a38\
**Origem:** resultados declarados pelo mantenedor; esta ferramenta nao executa testes.

**Resultados:**

- DESK-13F: validação Windows 09/12/2026, 1525 testes (325 PowerShell, 630 Python, 570 C#), 31/31 etapas, compilação sem erros/avisos, 17 caminhos e entradas estáveis, sem bypass de processo; base 10ddd2376fb7f2fc5f5c9287995e891689bb0a38; SHA-256 do relatório 7b6ec70215290bc7d5ba42a3c2a887ff65e5462a54829f8b2e85d845dcda609b; 8/8 critérios de regressão declarados pelo mantenedor. Identidade física NTFS e ensaio de substituição/restauração de fixtures aprovados exclusivamente no executável de testes, integração pendente. Sem executor de produção, exclusão de dados reais, otimização ativa, rede, pacote ou publicação.
- Homologação 1/8: CONFIRMADO pelo mantenedor: O aplicativo abre normalmente e apresenta o dashboard.
- Homologação 2/8: CONFIRMADO pelo mantenedor: O diagnóstico e as 14 regras continuam funcionando.
- Homologação 3/8: CONFIRMADO pelo mantenedor: A análise simples e ampliada de temporários continuam funcionando.
- Homologação 4/8: CONFIRMADO pelo mantenedor: As recomendações de otimização continuam funcionando.
- Homologação 5/8: CONFIRMADO pelo mantenedor: As inspeções individual e em lote continuam funcionando.
- Homologação 6/8: CONFIRMADO pelo mantenedor: Os temas claro e escuro permanecem funcionando.
- Homologação 7/8: CONFIRMADO pelo mantenedor: O monitoramento, o histórico e as atualizações offline continuam funcionando.
- Homologação 8/8: CONFIRMADO pelo mantenedor: O aplicativo fecha e reabre normalmente, sem habilitar exclusões reais.
- Relatório aprovado UTC 2026-12-09T19:39:56.062031+00:00; sha256_tecnico ba829ba6f59e4a2d6cda64cff51b5233278d2165ef63cad12ef78d8e9a35658f; sha256_stationcare 56f444df92745d5395f824c772deed4467917f3ad5c72311a7b21d7e775986c0; sha256_desktop fcdb099c4f2a92124e497ef9431d0273ee8a7223c4cb71036e114d47ddb3ff5a; sha256_desktop_bundle a1b9bdd39466a5a955c32110f1d04c4078d00fe0acab105400a67ed38ae69a2e; sha256_service_lab_bundle f555dc34f4ea5b9b2bc53b1d41f8d0b1c749c058e795311e3c1438b7784220f5; sha256_entradas_depois edba85abbb085999973de2fcf23d00d19786adf14531d761e625340335006c87.
- 10 testes C# específicos aprovados: identidade de volume/arquivo/diretório por handles, distinção de tamanho igual, elegibilidade, slots fechados, hardlinks, alteração de metadados, substituição/restauração e cancelamento. Campo homologacao_funcional permanece nao executada no relatório técnico; as declarações acima são evidência separada. Sem revisão visual independente.

**Pendencias e limites:**

- Laboratório somente no ReadTests, NTFS local, IDs de 64 bits, handles de leitura de atributos, nomes fixos e dados criados pelo teste. Sem leitura de conteúdo ou integração com a interface.
- Não há prova de contenção contra todas as condições de corrida, abertura relativa por handle ou identidade durável após remoção/recriação. Não autoriza exclusão real, nem constitui backup de produção.
- Teardown limitado aos slots e diretórios próprios, sem recursão. Ensaio de renomeação sem sobrescrita não equivale a limpeza efetiva nem recuperação após falha de produção.
- Otimização ativa, persistência protegida de confiança, rede, pacote real, instalação, direitos e assinatura pendentes. Sem push.
- Cópia reconstruída localmente não contém histórico original ou bundles Windows; vínculo integral exige conferência no checkout original.

**Proxima acao:** Conferir manifesto e vínculo integral no Windows, integrar DESK-13F localmente (merge: DESK-13F identidade fisica NTFS), arquivar os dois patches sem sobrescrever e gerar ZIP/contexto. Próximo bloco proposto: revisão de alvos somente leitura e ensaio de execução por handles em fixtures descartáveis, com contenção, verificação pós-operação e recuperação; não habilitar exclusão de dados reais sem gates e autorização. Otimização ativa, confiança protegida, rede, restore/publish privado e distribuição continuam condicionados aos gates e direitos.
<!-- /validacao:DESK-13F-CHECKPOINT -->
