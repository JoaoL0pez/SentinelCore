# DESK-36 — Proteção de e-mail e anexos (análise local)

Na janela do antivírus: colar o e-mail recebido (cabeçalhos e/ou corpo)
ou escolher um arquivo `.eml` para análise **local**.

Sinais: Reply-To/Return-Path divergentes do remetente, nome exibido
imitando marca fora do domínio real, SPF/DKIM/DMARC falhos em
Authentication-Results colado, isca de urgência e pedido de senha,
links embutidos conferidos pelas regras de navegação segura (DESK-34)
e anexos declarados por nome/tipo: executável/script, extensão dupla
disfarçada de documento, documento com macros, HTML/SVG (página de
login falsa), compactado/imagem e isca financeira.

Limites honestos: nada é enviado, nenhum link é acessado e nenhum
anexo é aberto, decodificado ou extraído — anexo é julgado só pelo
nome/tipo declarado, então conteúdo malicioso com nome comum não é
detectado aqui. Sem Authentication-Results colado, SPF/DKIM/DMARC não
são confirmados. Sem sinais não é garantia de e-mail seguro; filtros
do provedor e o Defender continuam sendo a proteção principal.
Texto limitado a 200 mil caracteres (parcial declarado) e `.eml` a
5 MiB (recusado acima disso, sem abrir anexos).
