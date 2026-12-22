# DESK-13S-CHECKPOINT — Política assinada e pré-admissão nativa de escopo

<!-- validacao:DESK-13S-CHECKPOINT -->
## Validacao registrada — DESK-13S-CHECKPOINT

**Data:** 2026-12-10\
**Estado:** 1625 testes, 31 etapas e 8/8 critérios de regressão confirmados; verificador de política assinada e pré-admissão nativa aprovados em fixtures; integração pendente; execução real bloqueada\
**Branch e base antes do commit:** feature/admissao-limpeza / 0cf352e00299b29ccc813cda1537028bffbcf989\
**Origem:** resultados declarados pelo mantenedor; esta ferramenta nao executa testes.

**Resultados:**

- DESK-13S/T: validação Windows 10/12/2026, 1625 testes (325 PowerShell, 651 Python, 649 C#), 31/31 etapas, compilação desktop sem erros/avisos, 22 caminhos e entradas estáveis, sem bypass de processo; base 0cf352e00299b29ccc813cda1537028bffbcf989; SHA-256 do relatório c6fc3a7b2a7b91747d98e3c68d10d7c1d597ef54b77869133830ef55f44b8405; 8/8 critérios de regressão declarados pelo mantenedor em 10/12/2026. Verificação de política assinada e pré-admissão nativa aprovadas em fixtures, sem chamada da UI; integração pendente. Autoridade de produção ausente e entrada real recusada; reserva nova ensaiada no mesmo processo. Sem fonte protegida, estado antirrollback durável, revogação real, executor de disposição de produção, exclusão de dados preexistentes, otimização ativa, rede, pacote ou publicação.
- Homologação 1/8: CONFIRMADO pelo mantenedor: O aplicativo abre normalmente e apresenta o dashboard.
- Homologação 2/8: CONFIRMADO pelo mantenedor: O diagnóstico e as 14 regras continuam funcionando.
- Homologação 3/8: CONFIRMADO pelo mantenedor: A análise simples e ampliada de temporários continuam funcionando.
- Homologação 4/8: CONFIRMADO pelo mantenedor: A revisão dos candidatos e a seleção múltipla continuam funcionando.
- Homologação 5/8: CONFIRMADO pelo mantenedor: As recomendações de otimização continuam funcionando.
- Homologação 6/8: CONFIRMADO pelo mantenedor: As inspeções individual e em lote continuam funcionando.
- Homologação 7/8: CONFIRMADO pelo mantenedor: Os temas claro e escuro permanecem funcionando.
- Homologação 8/8: CONFIRMADO pelo mantenedor: O monitoramento, o histórico, as atualizações offline e o fechamento continuam funcionando, sem exclusão real habilitada.
- Relatório aprovado UTC 2026-12-10T18:41:02.067894+00:00; sha256_tecnico 689687ce726a033dad20d051453b04bafdee375777eb3a6a3bb9877cbfba658f; sha256_stationcare 56f444df92745d5395f824c772deed4467917f3ad5c72311a7b21d7e775986c0; sha256_desktop 97fdc29d61be84cacaf0e19ef312372f963107be1faf165ccd1d89690d048f17; sha256_desktop_bundle 0868c013197c8b3ceeb1206aebd224c4a200ee041e034650909c6d5d73094205; sha256_service_lab_bundle 0d77fefe06b5942106e07ba55429e3d2f9e68ee7bbe2326556514ef4d95d9ee7; sha256_entradas_depois b18ec056bd491536b7dbc53a5345ae8c08a1d26e6d89e5cf30a9b135017453c2.
- 12/12 testes C# específicos DESK-13S/T aprovados: identidade nativa, recusa por ausência de autoridade, política assinada, consentimento, SID, geração e expiração, âncora e formato, recusa nativa, reserva comum, escopo independente, cancelamento e liberação com preservação de fixtures. Campo homologacao_funcional permanece nao executada no relatório técnico; declarações acima são evidência separada, sem revisão visual independente.

**Pendencias e limites:**

- LoadProduction devolve null e TryOpenCurrentUser recusa; chave/piso externos fictícios nos testes, sem provisionamento protegido, estado durável antirrollback, refresh/revogação real nem prova de política GPO/Intune. Definir política pessoal explícita sem fallback permissivo.
- Nova reserva nativa por identidade física, DACL de logon, primeira instância e orçamento cooperativo; colisão ensaiada no mesmo processo, sem prova de concorrência entre processos da nova implementação ou isolamento adversarial multiusuário.
- Sem seleção física vinculada à pré-admissão, DELETE ou disposição no novo componente, executor de produção, exclusão de dados preexistentes ou chamada pela UI. Exigir autorização e homologação isolada; otimização ativa, rede, confiança protegida, pacote, instalação, direitos e publicação pendentes. Sem push.
- Base local reconstruída do ZIP 96e9b35, dois patches Q/R e candidato S/T; sem histórico original ou bundles Windows. Hash técnico bruto local diverge do checkout Windows; vínculo integral deve ser conferido no Windows.

**Proxima acao:** Conferir manifesto e vínculo integral no Windows, integrar DESK-13S localmente (merge: DESK-13S autoridade e admissao DESK-13T), arquivar os dois patches sem sobrescrever e enviar somente contexto atualizado. Próximo bloco DESK-13U/V proposto: fonte protegida de autoridade e estado de política, precedência e revogação, seleção física vinculada à admissão, teste entre processos da nova reserva; avaliar política pessoal sem dependência corporativa, sem fallback permissivo e mantendo autorização e homologação isolada antes de exclusão real. Otimização ativa, confiança protegida, rede, restore/publish privado e distribuição continuam condicionados aos gates e direitos.
<!-- /validacao:DESK-13S-CHECKPOINT -->
