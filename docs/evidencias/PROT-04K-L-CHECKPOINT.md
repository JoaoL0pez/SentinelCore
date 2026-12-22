# PROT-04K-L-CHECKPOINT — Resolução conservadora, orçamento SHA-256 e progresso (escopo parcial K/L)

<!-- validacao:PROT-04K-L-CHECKPOINT -->
## Validacao registrada — PROT-04K-L-CHECKPOINT

**Data:** 2026-12-09\
**Estado:** 1372 testes e 9/9 critérios funcionais confirmados; integração pendente; escopo K/L parcial\
**Branch e base antes do commit:** feature/resolucao-executaveis / ced875aab52456bbbfb073cc4f44cd1dcc790939\
**Origem:** resultados declarados pelo mantenedor; esta ferramenta nao executa testes.

**Resultados:**

- PROT-04K/L: validação Windows 09/12/2026, 1372 testes (325 PowerShell, 595 Python, 452 C#), 31/31 etapas, desktop sem erros/avisos, 25 caminhos e entradas estáveis; base ced875aab52456bbbfb073cc4f44cd1dcc790939; relatório SHA-256 bd67897353aec17030d73ed9ba5d6ae69a1e71112da7a549f7bca4112b00a2d7; 9/9 critérios funcionais declarados pelo mantenedor. Resolução adicional conservadora, SHA-256 até 64 MiB e progresso; Authenticode até 16 MiB. Integração pendente; escopo parcial, sem identidade principal garantida.
- Homologação 1/9: CONFIRMADO pelo mantenedor: O catálogo carrega normalmente, preservando os ícones originais, pesquisa e seleção.
- Homologação 2/9: CONFIRMADO pelo mantenedor: A seleção de aplicativos apresenta a origem da associação e permite analisar os alvos elegíveis sem procurar manualmente o arquivo.
- Homologação 3/9: CONFIRMADO pelo mantenedor: Os aplicativos sem associação disponível continuam oferecendo a alternativa manual.
- Homologação 4/9: CONFIRMADO pelo mantenedor: Os arquivos de 32 e 64 MiB são analisados corretamente, e o SHA-256 confere com o PowerShell.
- Homologação 5/9: CONFIRMADO pelo mantenedor: O arquivo de 65 MiB é recusado com uma mensagem clara.
- Homologação 6/9: CONFIRMADO pelo mantenedor: O indicador de progresso funciona e a interface permanece responsiva.
- Homologação 7/9: CONFIRMADO pelo mantenedor: O cancelamento, quando possível durante a leitura, não publica um resultado incompleto.
- Homologação 8/9: CONFIRMADO pelo mantenedor: O Authenticode mantém o limite de 16 MiB, sem impedir o cálculo SHA-256 de arquivos elegíveis maiores.
- Homologação 9/9: CONFIRMADO pelo mantenedor: Os temas, botões, navegação, atualização, revisão passiva e as 14 regras continuam funcionando.
- Relatório UTC 2026-12-09T14:09:02.622316+00:00; sha256_tecnico a2bdcd51e88f2125882871d34e57f4671d74fac9c949b57b79efd6cdada3814f; sha256_stationcare 56f444df92745d5395f824c772deed4467917f3ad5c72311a7b21d7e775986c0; sha256_desktop 661529915068ca6f7acbeeb510ff790af2e0d81040a423168c20940e42264114; sha256_desktop_bundle b7386d5822df3c45dc81edc7face372832beda196f14c5ceae899804fe55ed0a; sha256_service_lab_bundle 8897b600881b064aca4b043c4fd5720120f35daf671671b6b37d4730737b8a90; sha256_entradas_depois 09ab0561bd19f1941f2b6cac5d84197b05d7073fa28182834d4b56fbbf3a3658.
- Runner com bypass por processo registrado; homologação não executada pelo runner, declarada separadamente pelo mantenedor. Testes C# de orçamento, conflito, progresso, cancelamento e limite de assinatura aprovados. Reconhecimento de aliases de merge coberto por teste Python; contexto pós-merge real ainda pendente.

**Pendencias e limites:**

- Sem medições reais de tempo, memória gerenciada/nativa ou I/O informadas; responsividade declarada não é medição quantitativa. Ensaio de alocação gerenciada usa stream sintético. Fronteira exata 64 MiB + 1 byte, conflito real, recusa de alvo, detalhe do cancelamento e cobertura por campo não foram confirmados isoladamente; não inferir casos além dos nove critérios declarados.
- SHA-256 até 64 MiB com buffer de 64 KiB; prazo 20 s cooperativo, não interrupção garantida de I/O. Authenticode até 16 MiB; estado de limite não é veredito. Sem garantia de identidade do executável principal, ausência de malware, cobertura total, isolamento de parser nativo ou segurança contra corrida de caminhos.
- Lote PROT-04M, cobertura Store/portáteis e ampliação Authenticode pendentes; medir recursos antes de habilitar lote. Sem rede intencional, execução, remediação ou publicação.
- Base recebida ced875a confirmada pelo ZIP/contexto e relatório; diferença anterior de fingerprint ZIP Linux versus checkout Windows não explicada. Vínculo do relatório/pacotes e branch/HEAD deve ser verificado no Windows; merge atual, arquivamento e retomada em novo chat não confirmados.

**Proxima acao:** Conferir manifesto ativo no Windows, revisar diff, commit e merge local PROT-04K-L, arquivar os dois patches sem sobrescrever e gerar ZIP de HEAD e contexto completo; conferir reconhecimento do merge e evidência no contexto. Antes de habilitar PROT-04M, medir tempo e memória em arquivos benignos e preparar lote explícito e limitado, com confirmação de alvos, orçamento agregado, execução sequencial, cancelamento, cobertura e estados desconhecidos. Não aumentar limite Authenticode sem ensaio próprio. Cobertura Store/portáteis, isolamento de parsers e retomada em novo chat pendentes; sem publicação ou remediação.
<!-- /validacao:PROT-04K-L-CHECKPOINT -->
