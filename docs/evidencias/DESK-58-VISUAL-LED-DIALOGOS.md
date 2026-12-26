# DESK-58 — identidade luz/LED e diálogos no tema SentinelCore

Base: DESK-57 `0facb20`. Feedback do Dev após a RC5/DESK-54:
restaurar as formas de fundo com luz/LED da identidade e fazer os
diálogos simples nativos (ex.: vistoria do antivírus) dentro do tema
e efeitos do SentinelCore, não janela branca. Decisão registrada:
não misturar com o DESK-57 bounded; executar imediatamente depois,
neste bloco, com capturas de homologação.

## O que mudou

- Dashboard: bloco CSS DESK-58 após a identidade fosca do DESK-54
  restaura facetas/ambiente luminoso (`facets`, `ambient`,
  `page-banner::after`), gradientes de luz, brilho LED no anel,
  etiquetas, logo, navegação ativa e hover, nos temas escuro e
  claro. Superfícies foscas e hierarquia do DESK-54 permanecem.
  Alto contraste (`forced-colors`) e telas estreitas escondem as
  formas decorativas.
- `SentinelTheme`: paleta escura/clara, estilos de controles
  (botões, campos, listas, checkboxes), camada de fundo com formas
  facetadas, feixe e pontos LED com brilho, e cor da barra de título
  no Windows 11. Aplicado às janelas nativas: antivírus (que recebia
  `dark` mas nunca aplicava — a janela branca relatada), Central
  avançada, quarentena, manutenção, reparos, inicialização, vistoria
  de segurança, atualizações, integridade, lote, rede, simulação e
  aviso de atualização. Alto contraste mantém a paleta do sistema.
- `SentinelDialog`: diálogos simples de confirmação/aviso no tema,
  com ícone, fundo LED e botões em português, substituindo todos os
  `MessageBox.Show` do desktop. Mesmos botões, mesmo resultado padrão
  declarado e mesma semântica: Esc/fechar = Cancelar (ou Não/OK sem
  Cancelar), Enter só ativa o botão padrão declarado. Nenhum texto de
  consentimento foi alterado.

## Limites

- Mudança somente visual; nenhum comportamento, consentimento,
  padrão ou ação foi alterado.
- Diálogos de arquivo do Windows (abrir/salvar) e o UAC continuam
  sendo do sistema operacional.
- Tema claro dos diálogos segue a última janela nativa aberta
  (`SentinelTheme.CurrentDark`); padrão inicial é escuro, como o app.

## Validação e homologação visual

- Testes Python de layout atualizados (identidade fosca preservada
  no bloco DESK-54 e bloco LED DESK-58 conferido) e asserções de
  diálogo atualizadas para `SentinelDialog`.
- Validação Windows integral não elevada 5/5 na base exata, com
  relatório preservado fora do repositório.
- Capturas de homologação visual não elevada preservadas fora do
  repositório (dashboard, janela do antivírus e diálogo de
  confirmação no tema), sem executar limpeza, quarentena, reparo ou
  ação destrutiva para capturá-las.
