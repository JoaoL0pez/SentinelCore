# DESK-59 — usabilidade simples e direta

Base: DESK-58 `288cd2a`. Feedback literal do Dev testando a RC5:
muita informação técnica confusa; botões intuitivos e objetivos
estilo Avast/Driver Booster, bonito, moderno e direto; cada seção
da esquerda abre com a ação principal (Limpar/Otimizar/Diagnosticar)
dentro do aplicativo, sem janela nova nem relatório no caminho;
remover jargão ("somente leitura", "estado agregado", "não
atesta"); Rede mostrando Conectado/IP/velocidade; Antivírus
mostrando Protegido/Atenção; botão "Verificar" e, no fim, sugestão
de alteração, sem avisar que não altera nada.

## O que mudou

- Dashboard: textos curtos e diretos; "Verificar agora" no lugar de
  "Atualizar diagnóstico"; ações rápidas Limpar/Otimizar/Verificar
  arquivos/Central avançada; cartões Rede (Conectado/Sem conexão/
  Atenção, com IP e velocidade do link quando a placa informa) e
  Antivírus (Protegido/Atenção necessária); resumo Tudo certo/Uso
  alto/Atenção/Crítico/Verificando; linhas de resultado sem ID,
  medição e amostra na vista principal (detalhe técnico no título
  ao passar o mouse); orientação curta por estado.
- Seções: Diagnóstico abre com Verificar agora (principal) +
  Limpar/Otimizar/Reparar e fecha sugerindo a correção; Segurança
  abre com Verificar arquivos (principal) + Verificar agora;
  Soluções rápidas abre com Limpar (principal) + Otimizar/Reparar/
  Verificar arquivos. Botão principal destacado com o acento LED.
- Rede: novo campo `VelocidadeMbps` (velocidade do link da placa,
  limitada e validada; nulo quando não informado) exibido como
  "conexão de até X Mbps" — é a velocidade da conexão local, não
  medição de internet. Detalhes de adaptador simplificados (IP,
  velocidade, roteador, DNS; tipo/MAC no título).
- Janelas nativas: títulos/botões sem "somente leitura"
  (Verificar segurança, Verificar agora, Verificar o PC,
  Atualizações), mantendo os textos de consentimento e confirmação
  das ações reais.
- Identidade luz/LED do DESK-58 preservada.

## Limites

- Mudança de linguagem e apresentação; nenhum consentimento,
  padrão de segurança ou comportamento de ação foi alterado.
  Detalhes técnicos e avisos continuam nas confirmações e nos
  relatórios exportados.
- "Protegido" resume o estado do antivírus informado pelo Windows;
  não é garantia de sistema limpo e o SentinelCore continua
  complementar ao Defender.
- Velocidade exibida é a do link local informado pela placa, não
  teste de velocidade de internet.

## Validação e homologação visual

- Novo teste Python `tests/test_desktop_ux_simples.py` trava o
  jargão fora da tela principal e confere ação principal por seção,
  Rede/Antivírus diretos e o campo de velocidade.
- Validação Windows integral não elevada 5/5 na base exata, com
  relatório preservado fora do repositório.
- Capturas de homologação visual preservadas fora do repositório,
  sem executar limpeza, quarentena, reparo ou ação destrutiva.
