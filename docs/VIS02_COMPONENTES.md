# VIS-02 — componentes e identidade visual

Candidato local, não integrado. Base pública 57724390d1f2825d3cb571f630ece2b24b9e503b; incremental sobre VIS-01. Não altera roadmap.

## Princípio de produto
Simplificar a leitura, não descaracterizar a identidade. O mantenedor prefere o fundo geométrico com iluminação, mais expressivo que uma interface plana. Preservar marca orbital e efeitos existentes, inclusive suas preferências de movimento. A iluminação é decoração e nunca representa estado de saúde. Não reintroduzir o banner grande ou o anel fixo de 14 itens.

## Componentes
- Paleta temática vigente; acento verde-água para ação principal, texto claro/escuro conforme tema. Amarelo e demais cores de gravidade continuam ligados às condições reais.
- Espaços 4/8/12/16/24 px (24 reservado a separações futuras); cartões raio 10, controles raio 8; alvos de ação 44 px.
- Painéis internos compactos, título 18 px (20 com texto grande), hierarquia e respiro. Cabeçalhos têm geometria iluminada à direita, não sob texto largo; menor intensidade em janelas estreitas. Sidebar preserva iluminação visível (opacidade .85), ambiente .50.
- Botões primários, secundários e indisponíveis distinguíveis. Filtros selecionados usam contorno e traço inferior, além de cor/peso. Nenhum estado de disponibilidade é alterado.
- Regras, tags, tabelas e cartões de ferramentas compartilham espaçamento. Layout empilha linhas em larguras estreitas, permite quebra de textos longos. Alto contraste conserva cores de sistema; foco e movimento reduzido existentes mantidos.
- Mudança é CSS sobre a superfície atual; HTML após </style>, JS, host, flags, permissões, consentimentos e 14 regras permanecem idênticos ao VIS-01. Não refatora janela única em paralelo com Muse.

## Integração
Aplicar incremental somente se VIS-01 integral estiver presente; alternativa é patch acumulado VIS-01+02 sobre a base original, nunca ambos. Se Muse já integrou variantes de VIS-01 ou UX3, revisar conflito manualmente: não substituir o HTML atual. Reconciliar tokens com CSS morto e estilos novos em seu checkpoint, sem remover controles/estados de segurança.

## Gate de aceitação
Validar no Windows: comparação antes/depois, marca orbital e iluminação presentes no tema escuro, tema claro legível, foco/teclado, texto grande, alto contraste, movimento reduzido e preferência desempenho, viewport 1280x800/820x600, DPI 100/150/200%, strings longas e estados real/pêndente/parcial/falha. Conferir todas as páginas e seus controles visíveis/ocultos pelo host, não executar operações destrutivas para validar CSS. Não é exigida aprovação recorrente do consultor. Sem renderização ou homologação Windows nesta sessão; os testes de código não medem desempenho nem clipping real.
