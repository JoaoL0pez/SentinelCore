# DESK-34 — Navegação segura de URLs

Análise local de link colado pelo usuário na janela do antivírus, sem rede, DNS, busca de reputação ou envio da URL. Sinais: esquema não-web (bloqueado para abertura), HTTP sem HTTPS, credenciais antes do `@` (destino real depois do `@`), porta incomum, host IP/local, punycode/homógrafo, subdomínios demais, marca conhecida fora do domínio oficial, encurtador, domínio muito numérico, download executável/compactado, URL muito longa e isca combinada.

Vereditos honestos: `sem-sinais` (nunca garantia de site seguro), `suspeito`, `alto-risco`, indisponível para URL malformada. Abrir no navegador só após conferir e confirmar, com o destino real (`esquema://host`) na confirmação e aviso reforçado em alto risco; editar o texto invalida a conferência anterior.

Limites: heurística local não detecta todo phishing, não verifica certificado, conteúdo da página nem reputação; Defender/SmartScreen do navegador continuam proteções principais. Homologação funcional/visual não executada nesta etapa até validação registrada.
