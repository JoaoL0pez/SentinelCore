# PROT-04J/L — catálogo primeiro e recursos locais (candidato)

Base reconstruída a partir de SentinelCore_base_a5710a4.zip e seis patches anteriores até PROT-04I_Fechamento. O mantenedor informou que concluiu o fechamento, mas não enviou o novo HEAD, ZIP ou contexto. Não inferir hash ou integração real; conferir Git antes de aplicar. Novo chat ainda não testado.

Candidato PROT-04J/L: catálogo aberto automaticamente ao entrar no modal, lista pesquisável com ícones locais elegíveis e fallback genérico; botão de análise do aplicativo, confirmação do arquivo associado, caminho somente nos detalhes e seletor manual secundário. Identificação do executável ainda limitada a DisplayIcon literal .exe índice zero; sem garantia de alvo principal ou cobertura integral de apps. Limite da análise 16 MiB e prazo cooperativo 20 s mantidos. Sem rede intencional, execução do aplicativo, remediação ou lote. Windows pendente.

## Fronteiras e limites

- Recursos locais .exe/.dll/.ico com índice limitado, sem expansão, busca, atalhos ou execução; somente raízes de instalação restritas e caminho fixo local elegível. Parser nativo não isolado; uso em instalações benignas conhecidas. Ícone não é prova de identidade ou confiança. Handle HICON liberado, bitmap congelado; orçamento 128 tentativas, 64 MiB/recurso, 512 MiB de comprimentos somados e cinco segundos cooperativos entre tentativas. Prazo total 20 s cooperativo, não rígido. Falhas/limites preservam registros com pictograma genérico. Sem rede intencional, embora não se garanta comportamento de SO ou corrida de caminhos.
- Não há nova resolução principal: índice zero de EXE continua sugestão; os demais recursos são somente ícones. Confirmação do alvo e Authenticode opt-in mantidos. Sem assinatura não é malware. Análise 16 MiB, Store/portáteis, resolução ampliada, progresso granular e lote pendentes.

## Verificações locais

589 Python (218 desktop, 92 validador) aprovados; build legado --check e PSCheck aprovados. Quatro novos C# preparados, não executados. Previsão Windows 1356 testes (325 PS, 589 Python, 442 C#), 31 etapas. Sem SDK .NET ou Windows local; nenhuma homologação visual ou nativa declarada.

## Homologação Windows proposta

1. Abrir Segurança e o modal; catálogo carrega automaticamente, sem verificar integridade antes da ação. Conferir ícones reais de apps benignos elegíveis, fallback, cobertura e busca.
2. Selecionar aplicativo com alvo sugerido; não digitar caminho, confirmar/rejeitar análise explícita. Caminho somente em detalhes; sem alvo, usar seletor manual.
3. TXT e EXE conhecido assinado/não assinado, assinatura inicialmente desmarcada, resultados e detalhes coerentes; troca de alvo limpa referência e resultados.
4. Atualizar, cancelar, fechar, testar teclado, temas e 14 regras. Não modificar políticas, registros ou executar amostras hostis. Ensaio de desempenho real e cobertura ampliada pendentes.


## Refinamento visual — 09/12/2026

Relatório Windows inicial `validacao(20261209-134247).json`: branch `feature/catalogo-visual-apps`, base `a5fb4c62ccd7f346c60c2afc77e8338f95600135`, 1356 testes (325 PS, 589 Python, 442 C#), 31 etapas aprovadas, compilação sem avisos/erros, entradas preservadas. SHA-256 técnico `af7e93f0048634e9c8a147153ab78bce66e66458e1e200563123106055b2537c`. Capturas do mantenedor mostram 23 registros, 10 ícones locais, seleção com alvo (AnyDesk) e sem alvo (Dell SubAgent), e fundos brancos com texto pouco visível nos botões desabilitados. Não comprovam todos os critérios de homologação.

Correção candidata: usar o template ToolbarButtonStyle da janela principal em Atualizar, Analisar, Cancelar e Selecionar outro arquivo; sem Background/Foreground locais que sobreponham os estados do template. Tema claro e alto contraste ao abrir permanecem nativos; sem mudança de lógica de análise, limites, ícones ou confirmação. Dois testes Python de contrato adicionais; previsão Windows 1358 testes e 31 etapas. Validação Windows e homologação visual e funcional pendentes; sem commit/merge real nesta entrega.

## Fechamento do refinamento — evidência posterior

PROT-04J/L: Windows 09/12/2026, 1358 testes (325 PowerShell, 591 Python, 442 C#), 31/31 etapas, desktop sem erros/avisos, 18 caminhos e entradas estáveis; base a5fb4c62ccd7f346c60c2afc77e8338f95600135 confirma o HEAD pré-commit deste bloco. Relatório SHA-256 5752cda24d1d6538787a5c3caa3fa9cd9337e0260d95dfa3b2110942cf51a87c; sete critérios de refinamento confirmados pelo mantenedor; integração pendente. Catálogo automático, ícones locais elegíveis e fallback, seleção por app com confirmação do arquivo; resolução, orçamento e cobertura ainda parciais. Ver manifesto e evidência PROT-04J-L-CHECKPOINT. As seções anteriores são históricas; nenhuma integração real ou homologação adicional é inferida.
