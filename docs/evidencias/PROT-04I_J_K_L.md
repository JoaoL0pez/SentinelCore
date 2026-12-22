# PROT-04I e fundação parcial J/K/L — candidato

Base reconstruída: SentinelCore_base_a5710a4.zip e os patches PROT-04G_H, PROT-04H_Fechamento, DOC-03D_Continuidade_Roadmap_v2 e DOC-03D_Fechamento aplicados sequencialmente. O mantenedor informou conclusão do DOC-03D, mas não forneceu o HEAD/ZIP/contexto pós-merge neste turno. A cópia não é o Git Windows real; conferir status, log, base e aplicação antes da validação. Teste de retomada em novo chat não realizado.

## Escopo

- PROT-04I: seletor nativo, resumo, detalhes expansíveis, escolha de paleta conforme preferência do painel e fallback de alto contraste; Windows/UX pendentes.
- J parcial: lista de registros locais com busca, nome/versão/fabricante, pictograma genérico, fontes e cobertura; Store e aplicativos portáteis não necessariamente representados; ícones reais pendentes.
- K/L parciais: DisplayIcon literal .exe, índice 0 opcional, sem expansão ou execução; não comprova executável principal. Mostrar alvo, exigir confirmação de sugestão e usar validação FileIntegrity prévia à leitura. Fallback manual. Opt-in Authenticode preservado. Limite de 16 MiB e prazo cooperativo de 20 s mantidos. Sem inspeção em lote ou aumento de orçamento.
- Sem rede intencional, remediação, instalação, persistência, consulta externa ou veredito de malware. O diálogo nativo pode ter comportamento próprio do Windows; escolher somente arquivos locais conhecidos. As proteções do motor existentes não são isolamento contra arquivo hostil ou corrida de caminho. Nenhum recurso de ícone real é aberto na listagem.

## Critérios funcionais propostos (Windows, não executados aqui)

1. Abrir Segurança e Inspecionar aplicativos e arquivos, conferir temas e teclado; listagem só após gesto explícito.
2. Listar registros, pesquisar por nome/fabricante/versão, verificar cobertura, pictogramas e resultado vazio.
3. Selecionar aplicativo com sugestão, conferir alvo, recusar confirmação e observar ausência de leitura; se conhecido e benigno, confirmar. Aplicativo sem sugestão oferece seleção manual.
4. Selecionar TXT benigno pelo diálogo; Authenticode desmarcado inicialmente, SHA-256 nos detalhes; opt-in TXT fora do escopo.
5. Verificar EXE benigno assinado e não assinado dentro do limite; resumo e detalhes corretos, sem classificação como malware; alterações limpam os resultados.
6. Cancelamento/fechamento, 14 regras, atualização, revisão passiva, navegação e temas preservados. Nenhum teste em malware, GPO, serviços ou rede remota.

## Validação

Python total: 586/586 (incluindo desktop: 216/216; validador: 91/91). Build legado --check e PSCheck aprovados. Previsão Windows: 1349 testes (325 PowerShell, 586 Python, 438 C#), 31 etapas. Oito verificações C# de catálogo preparadas, não executadas aqui. Compilação, validação consolidada, homologação funcional, integração e novo handoff pendentes. Não publicar.
