# VIS-01 — fundação visual (proposta independente)

Base: 57724390d1f2825d3cb571f630ece2b24b9e503b. Não é uma alteração do roadmap, nem uma release.

## Objetivo
O dashboard deve responder, nessa ordem: qual é o estado real da verificação, como estão os recursos e o que posso fazer? Ações de manutenção são secundárias; alertas e atividades aparecem mais cedo, sem um banner decorativo ocupando a área útil. Não há score global ou contagem de itens verificados inventada. O progresso existente é a fonte de verdade.

## Direção
- Preservar marca orbital, grafite, acento verde-água e semântica de cores de alerta, com tema claro nativo.
- Usar superfícies sóbrias, bordas de 1 px e raio de 10 px. Espaços de 8/12/16/18 px; densidade suficiente sem reduzir alvos de toque.
- Uma ação primária de verificação por página. Detalhes sob demanda; informações técnicas completas e explicações de consentimento preservadas.
- Indicadores compactos, sem animação adicional ou números simulados na aplicação.
- 5/3/2/1 colunas de indicadores conforme largura. Textos podem quebrar, não truncar conteúdo crítico.
- Conservar preferência de texto maior, movimento reduzido, alto contraste e foco de teclado. A identidade orbital não significa saúde do computador.
- Próximos candidatos, não compromissos: uniformizar páginas internas após UX3; revisar duplicidades e Central avançada após integração funcional; README bilíngue com capturas reais de versão correspondente. Não lançar screenshots ilustrativos como produto entregue.

## Fronteira
Só HTML/CSS do dashboard é alterado. JavaScript, flags, IDs operacionais, disponibilidade, ações, protocolos, consentimentos, elevação, segurança, dados, regras e backend permanecem da base. A faixa global e o estado real da coleta continuam sendo controlados pelo código já existente. Não alterar a política de release nem o roadmap. Integrar sob liderança do Muse, por diff e revisão, sem sobrepor mudanças novas de UX3.

## Aceite pendente em Windows/WebView2
Validar 1280x800 e 820x600 (ou mínimo suportado), DPI 100/150/200%, temas claro/escuro, texto grande, alto contraste, teclado, movimento reduzido e rolagem. Conferir inicialização sem host pronto, coleta em curso, parcial, concluída e falha; conferir foco, detalhe expansível, textos longos, estados de habilitação e cada ação nativa com seus consentimentos no modo não elevado e conforme homologação vigente. Não executar operação destrutiva para validar aparência. Comparar com o commit atual do Muse antes de aplicar. Aprovação de testes estáticos não equivale a homologação visual ou funcional Windows.
