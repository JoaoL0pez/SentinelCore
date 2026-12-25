# SEC-01A — direitos do código herdado (aberto)

Estado em 2026-12-24: **aberto**. O SentinelCore evoluiu de
Otimizador Empresarial (PedroJcodificador) e StationCare Enterprise
(Davi de Souza Freitas), creditados em `AUTHORS.md` e no `NOTICE`.
Nenhum dos repositórios de origem tinha arquivo `LICENSE` na cópia
herdada nem na conferência pública de 2026-12-24 (API do GitHub:
`license: null` em `PedroJcodificador/otimizador-pc-windows` e licença
não encontrada em `davifreitax/stationcare-enterprise`).

O mantenedor relatou que o código herdado era open source, que os
créditos devem permanecer e que cerca de 80% do aplicativo foi feito
do zero. Isso é evidência relevante, mas não prova a licença exata
nem fecha o SEC-01A.

## Consequências enquanto aberto

- O `NOTICE` mantém a ressalva: Apache-2.0 cobre o que o mantenedor
  tem direito de licenciar; não relicencia direitos herdados.
- A SignPath Foundation exige licença OSI para todos os componentes e
  nenhum componente proprietário; SEC-01A pode bloquear a assinatura
  gratuita (ver `docs/ASSINATURA_SIGNPATH.md`).
- A versão estável não deve ser declarada sem resolver isto ou sem
  decisão expressa do mantenedor assumindo a ressalva.

## Caminhos lícitos, em ordem

1. Confirmar a licença original dos projetos de origem.
2. Obter autorização escrita dos autores para uso sob Apache-2.0.
3. Substituir o material herdado sem direitos confirmados.
4. Manter privado o que não puder ser distribuído.

## Contatos (preparados, não enviados)

Enviar é decisão do mantenedor. Texto sugerido, curto e sem pressão:

> Olá, [nome]. Sou mantenedor do SentinelCore, projeto open source
> (Apache-2.0) que evoluiu do seu [projeto], com créditos mantidos em
> AUTHORS.md e NOTICE. Você confirma sob qual licença o código
> original foi publicado, ou autoriza o uso das partes herdadas sob
> Apache-2.0? Se preferir outra licença ou a remoção de trechos,
> ajusto. Obrigado.

Registrar qualquer resposta neste arquivo, com data e alcance exato
da autorização, antes de declarar o SEC-01A fechado.
