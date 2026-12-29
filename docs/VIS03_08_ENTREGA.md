# VIS-03–08 — candidato visual consolidado

Base pública 57724390d1f2825d3cb571f630ece2b24b9e503b. Base local: VIS-01 e VIS-02. Consulta ao HEAD público precedeu a implementação; não inclui branches locais não publicadas do Muse.

## Escopo executado
- VIS-03 diagnóstico: resultados e categorias em destaque, contagem pendente/não confirmada honesta; escopo técnico de eventos, inicialização e rede em disclosure nativo de HTML (somente texto, sem ocultar resultados, alertas ou ações). Segurança: postura, verificações sob demanda em cartões, detalhes de proteção; aviso Defender explícito; um único botão de vistoria de arquivos nessa página.
- VIS-04: soluções rápidas com cinco cartões de ação e grupos de investigação/consultas, sem entradas duplicadas. Central avançada fica até decomposição funcional de UX3 pelo líder. Não inclui criação/ativação de fluxos integrados inexistentes na base. Mantém todos os 29 pares página/intenção distintos preexistentes; 33 → 29 botões por retirada de duplicatas.
- VIS-05: histórico prioriza coletas e depois preferências de salvamento; configurações em colunas independentes para evitar espaço vazio, empilhadas em viewport estreito.
- VIS-06: marca orbital aprovada, geometria iluminada na sidebar e nos cabeçalhos; nenhum ativo alterado. Efeitos existentes respeitados, inclusive pausa/estático no spinner de coleta e indicadores. Sem novas animações, dependências, chamadas remotas ou persistência.
- VIS-07: README PT/EN com lockup oficial, download e navegação destacados, seis áreas de valor em tabelas legíveis, limites de segurança e instalação, links de documentação e créditos preservados. Corrige a alegação de que hash autentica publicador. Capturas reais somente após homologação e sanitização; nenhum screenshot falso, histórico ou de release futura. Muse deve revisar versão e afirmações contra a release efetivamente publicada.
- VIS-08: testes locais e critérios de aceite abaixo. Não é homologação visual final Windows.

## Fronteiras de integração
Somente HTML/CSS principal, README, documentação de design e testes de apresentação. IDs originais e suas funções JS, código C#, flags, catálogo de intenções, estados de disponibilidade, critérios de proteção, regras, dados, consentimento nativo, UAC e política de release não foram alterados. A retirada de duplicatas é uma mudança explícita de markup, com inventário exato atualizado e teste de preservação de cada funcionalidade por página.

Muse detém roadmap, implementação funcional, revisão, merge e release. Não aplicar às cegas em um dashboard que já mudou. Usar diff como referência e adaptar apenas apresentação às páginas de UX3 e de antivírus em desenvolvimento. Capturas para README devem ser do binário que efetivamente será distribuído, revisadas e com registro de hash/proveniência em docs/MARCA_E_CAPTURAS.md. Atualizar CHANGELOG/ESTADO/ROADMAP/diário nos checkpoints canônicos do Muse, sem criar trilha concorrente.

## Checklist de homologação do candidato
- Windows 10/11, WebView2, tema escuro/claro, 1280×800 e 820×600, DPI 100/150/200%, opção texto grande e zoom; nenhuma sobreposição, corte ou rolagem horizontal; verificar seis páginas e menus.
- Navegação por Tab/Shift+Tab, foco visível, Enter/Espaço nos detalhes e filtros, Esc nos detalhes preexistentes, Narrator, alto contraste e efeitos completo/equilibrado/desempenho; não deslocar foco inadvertidamente.
- Inicialização sem host, coleta em curso, concluída, parcial/falha, dados desconhecidos, textos longos e dispositivo sem conectividade. Contadores e estados derivam da coleta, não efeitos.
- Cada ação única leva ao controlador correto; consentimento nativo continua obrigatório, flag e rollback mantidos, sem operação destrutiva na homologação visual. Verificar também UX3 e antivírus sobre a base atual do Muse.
- Comparar capturas antes/depois e medir uso de CPU/GPU em idle e coleta, com efeitos ligados/desligados, na mesma máquina. Publicar capturas somente após sanitização/registro. Não promover release por este pacote.
- Revisar pipeline e suíte Windows consolidada; revisão cruzada; README sem promessas de capacidade futura e links corretos. Resultado registrado como candidato, não homologado até evidências.
