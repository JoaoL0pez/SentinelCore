# Anel luminoso de diagnóstico (compacto)

Refinamento visual aprovado por Dev (2026-12-29), sem restaurar o banner
anterior e sem pontuação artificial de saúde.

- Anel SVG de 54 px (44 px em janela estreita) integrado à faixa
  "Verificação do PC", ao lado da barra LED existente.
- Preenchimento e contagem central (`10/14`) derivam somente dos itens
  das 14 regras já respondidos — mesma fonte honesta do DESK-63, nunca
  por tempo.
- Cor pelo andamento/resultado real: analisando = acento orbital;
  concluído sem atenção = sucesso; atenção/elevado = âmbar; crítico ou
  falha = vermelho; parcial = âmbar. Concluído não afirma PC saudável.
- Ponto orbital discreto gira só durante a análise, respeitando efeitos
  completo/equilibrado/estático, pausa, `prefers-reduced-motion` e
  `forced-colors`; temas claro/escuro pelas variáveis existentes.
- Acessibilidade: anel é decorativo (`aria-hidden`); o `progressbar`
  com `aria-valuenow/valuetext` e o anúncio de início/fim seguem como
  fonte para leitor de tela. Sem nova dependência nem animação de layout.

Homologação interativa/alto contraste ao vivo seguem pendentes e
declaradas; captura headless não é homologação nem captura de README.
