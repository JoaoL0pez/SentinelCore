# DESK-06B1 — integração visual de leitura

Base 7460e28, 410 testes anteriormente aprovados. V5 aprovada pelo mantenedor; implantação apenas de leitura.

## Critérios previstos
- 18 etapas, 416 testes (191 PowerShell, 112 Python, 113 C#); build desktop sem erros/avisos.
- Abertura sem elevação, 14 regras nativas, valores e identificação reais, estados desconhecidos explícitos, nenhuma saúde global inventada.
- Seis telas, filtros, temas claro/escuro, efeitos Completo/Equilibrado/Desempenho; fechamento normal.
- Nenhuma operação real, histórico indisponível, detalhes do Defender planejados e controles de manutenção inativos.

## Limites e aceite
Aceite Windows pendente. Teste Chromium com fixtures isoladas não comprova o runtime WPF. Sem novos privilégios, serviço, IPC de produção, histórico, remediação ou assinatura. Preferências por sessão; desempenho e minimização WPF pendentes.

<!-- validacao:DESK-06B1 -->
## Validacao registrada — DESK-06B1

**Data:** 2026-12-01  
**Estado:** Validação técnica aprovada no Windows e 15 critérios funcionais confirmados pelo mantenedor; leitura apenas; evidência pré-commit  
**Branch e base antes do commit:** feature/desk-06b1-layout / 7460e28664bd035f00610db895fa310576377dea  
**Origem:** resultados declarados pelo mantenedor; esta ferramenta nao executa testes.

**Resultados:**

- Validação consolidada de 01/12/2026 às 19:48:30 UTC: 416 testes (191 PowerShell, 112 Python, 113 C#), 18 etapas aprovadas; build desktop sem erros ou avisos.
- SHA-256 técnico 698dd09bef8e08983908eb8b86e8a32506ae141c3c326df50a9aee5c9d2b4917; contexto posterior confirmou igualdade das impressões digitais técnicas, do executável e do pacote desktop.
- Homologação 01/15: Aplicativo abre normalmente, sem solicitar UAC.
- Homologação 02/15: Layout V5 é carregado corretamente.
- Homologação 03/15: Menu lateral e navegação funcionam.
- Homologação 04/15: Cards, ícones, cores e tipografia aparecem corretamente.
- Homologação 05/15: Informações reais da estação são exibidas.
- Homologação 06/15: As 14 regras nativas de diagnóstico continuam disponíveis.
- Homologação 07/15: Redimensionamento e maximização da janela funcionam.
- Homologação 08/15: Funcionalidades administrativas ainda não implementadas permanecem inativas.
- Homologação 09/15: Nenhum erro visual, travamento ou tela em branco.
- Homologação 10/15: Aplicativo fecha e reabre normalmente.
- Homologação 11/15: As seis telas e seus respectivos filtros funcionam.
- Homologação 12/15: Alternância entre tema claro e escuro funciona.
- Homologação 13/15: Modos Completo, Equilibrado e Desempenho funcionam.
- Homologação 14/15: Dados desconhecidos são identificados corretamente, sem inventar um índice global de saúde.
- Homologação 15/15: Histórico e funcionalidades futuras do Defender estão sinalizados como indisponíveis ou planejados.

**Pendencias e limites:**

- Integração à main e revisão final documental pendentes.
- Preferências por sessão; desempenho e minimização WPF não homologados especificamente.
- Sem serviço, broker, IPC de produção, persistência protegida, histórico real, novas permissões, remediação real ou assinatura de distribuição.
- ISO-08, camada de rejeição remota, confiança de implantação, Foundation restante (FND-03E adiada), SVC, SEC, licença e publicação continuam condicionados aos gates aplicáveis.
- Validação com Smart App Control ativado não comprovada; nenhum resultado de release ou distribuição declarado.

**Proxima acao:** Revisar registro e diff, atualizar CHANGELOG e resumos documentais vigentes, realizar commit e merge e confirmar integração pelo Git. Retomar DESK-05 em incrementos revisáveis, preservando gates Foundation e de segurança, sem antecipar remediação real. Acabamento DESK-06C e distribuição DESK-07 permanecem pendentes.
<!-- /validacao:DESK-06B1 -->
