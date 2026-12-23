# DESK-22-FIX1 — Barra lateral em 820×600 (candidato)

Base candidata: cópia pós-DESK-21C-01 (snapshot local `05c2a7d`),
**não validada no Windows** nesta entrega. Nenhum gate aberto;
produção segue recusada.

## Achado e correção

Na homologação visual, em janela 820×600 o item **Configurações**
da barra lateral ficava encoberto/cortado. A janela mínima é
820×550 e a barra inferior nativa mais o título reduzem o viewport
do WebView para bem menos de 600px de altura, enquanto a lateral
(brand com margem de 38px, seis botões de ~52px e rodapé) pede
~511px; a regra anterior de viewport baixo
(`max-height:600px`) só reduzia o `padding-top` do rodapé.

Correção somente de CSS em `dashboard.html`: a regra de viewport
baixo passa a `max-height:640px` e compacta a lateral — padding
16/10/12px, margem da marca 14px, ícone da marca 30px, gap da
navegação 3px, botões com padding 8/10px e fonte 13px, ícones
18px e rodapé com `padding-top:8px`/fonte 11px. Estimativa de
altura compactada: ~345px, cabendo no viewport de 820×600 sem
corte nem rolagem, com os seis itens visíveis. Layout em alturas
maiores e o fallback estreito (≤760px) não mudam; nenhum
comportamento, texto ou ação foi alterado.

## Testes e limites

- Teste de fronteira existente atualizado
  (`test_sidebar_short_viewport_navigation_and_narrow_fallback`)
  conferindo o novo breakpoint e as regras compactas; contagem
  Python inalterada.
- Não executado nesta entrega (Linux): compilação C#/WPF, testes
  C#, validação Windows integral e conferência visual em
  820×600 no notebook — a prova é aplicar sobre o HEAD validado,
  revalidar integralmente na nova base exata, conferir a lateral
  em 820×600 (Configurações visível e clicável) e revisão
  cruzada sem bloqueador.
- Previsão Windows: **1.986 testes** (325 PowerShell + 725 Python
  + 936 C#), 31 etapas — previsão, não resultado.
