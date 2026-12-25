# SEC-01A — direitos do código herdado (legado removido no DESK-52)

Estado em 2026-12-25: **painel legado removido da árvore atual no DESK-52; créditos de Pedro e Davi mantidos; contatos enviados em 2026-12-25 aguardando resposta como cortesia; auditoria DESK-51 concluída**. Isto não é um fechamento jurídico do SEC-01A: o histórico Git anterior ainda contém o material removido e silêncio não é autorização (ver `docs/SEC-01A_AUDITORIA_PROVENIENCIA.md`). O mantenedor declarou que o SentinelCore desktop é desenvolvimento próprio e que Otimizador Empresarial (PedroJcodificador) e StationCare Enterprise (Davi de Souza Freitas) foram referência de ideia, creditados em `AUTHORS.md` e no `NOTICE`; a medição confirma sobreposição desprezível no desktop distribuído e quantifica o material literal restante na árvore legada histórica, removendo cópias exatas (capturas, documento e ferramenta) neste bloco. Nenhum dos repositórios de origem tinha
arquivo `LICENSE` na cópia herdada nem nas conferências públicas de
2026-12-24 e 2026-12-25 (API do GitHub: `license: null` nos dois
repositórios de origem).

O mantenedor relatou que o código herdado era open source, que os
créditos devem permanecer e que cerca de 80% do aplicativo foi feito
do zero. Isso é evidência relevante, mas não prova a licença exata
nem fecha o SEC-01A.

## Consequências enquanto aberto

- O `NOTICE` mantém a ressalva: Apache-2.0 cobre o que o mantenedor
  tem direito de licenciar; não relicencia direitos herdados.
- A SignPath Foundation exige licença OSI para todos os componentes e
  nenhum componente proprietário; a candidatura foi submetida em
  2026-12-25 e aguarda resposta, nada assinado, e o SEC-01A pode
  afetar a elegibilidade (ver `docs/ASSINATURA_SIGNPATH.md`).
- A versão estável não deve ser declarada sem resolver isto ou sem
  decisão expressa do mantenedor assumindo a ressalva.

## Caminhos lícitos, em ordem

1. Confirmar a licença original dos projetos de origem.
2. Obter autorização escrita dos autores para uso sob Apache-2.0.
3. Substituir o material herdado sem direitos confirmados.
4. Manter privado o que não puder ser distribuído.

## Contatos aos autores (envio autorizado em 2026-12-25)

O mantenedor autorizou o envio pelos canais públicos. Conferência de
2026-12-25: os dois repositórios de origem têm issues habilitadas e
discussões desabilitadas; nenhum dos autores expõe e-mail público no
perfil. O canal público é, portanto, uma issue em cada repositório de
origem. A issue fechada nº 2 de `davifreitax/stationcare-enterprise`
("Pedido de autorização de uso e definição de licença") era de
terceiro, sem resposta visível do autor; por isso o contato do
SentinelCore foi aberto como issue nova (nº 3), sem duplicar pedido
respondido.

Textos finais abaixo. Registrar data, canal, URL e texto integral de
cada envio e de cada resposta neste arquivo. Silêncio não é
autorização; sem resposta, o SEC-01A continua aberto.

### Para PedroJcodificador — `PedroJcodificador/otimizador-pc-windows`

Título: Licença e autorização de uso do Otimizador Empresarial em
projeto derivado (SentinelCore)

> Olá, Pedro. Tudo bem?
>
> Sou mantenedor do SentinelCore
> (https://github.com/JoaoL0pez/SentinelCore), ferramenta Windows de
> diagnóstico, manutenção e segurança, publicada como open source sob
> Apache-2.0. O projeto evoluiu a partir do StationCare Enterprise,
> que por sua vez é descrito como versão empresarial/reescrita do seu
> Otimizador Empresarial, mantendo funcionalidades e regras de
> diagnóstico originais. Seus créditos estão preservados em
> `AUTHORS.md` e no `NOTICE`, mas não encontramos um arquivo de
> licença no seu repositório — e não queremos presumir nenhuma
> permissão.
>
> Você poderia confirmar, por favor?
>
> 1. Você é o autor e titular dos direitos do Otimizador
>    Empresarial? Houve empregador, cliente ou coautor com direitos
>    sobre o código?
> 2. O projeto foi publicado sob alguma licença ou termos de uso (em
>    algum commit, README ou acordo fora do GitHub)? Se sim, quais?
> 3. Se não houver licença, você autoriza o uso, a modificação e a
>    redistribuição das partes herdadas do Otimizador Empresarial
>    como parte do SentinelCore, em código-fonte e binário, sob
>    Apache-2.0, preservando seu crédito como autor original?
> 4. Como você prefere ser creditado (nome/usuário e link)?
>
> Se ajudar, uma resposta simples como esta já resolve: "Eu,
> [nome], declaro ser titular dos direitos sobre o Otimizador
> Empresarial e autorizo o uso, a modificação e a redistribuição do
> seu código como parte do SentinelCore, em código-fonte e binário,
> sob Apache-2.0, desde que meu crédito como autor original seja
> preservado."
>
> Se preferir outra licença, condições diferentes ou a remoção dos
> trechos herdados, entendemos totalmente e ajustamos. Obrigado pelo
> trabalho original e pelo tempo.

### Para Davi de Souza Freitas — `davifreitax/stationcare-enterprise`

Título: Licença e autorização de uso do StationCare Enterprise em
projeto derivado (SentinelCore)

> Olá, Davi. Tudo bem?
>
> Sou mantenedor do SentinelCore
> (https://github.com/JoaoL0pez/SentinelCore), ferramenta Windows de
> diagnóstico, manutenção e segurança, publicada como open source sob
> Apache-2.0. O projeto evoluiu a partir do StationCare Enterprise
> 2.0.0, mantendo o motor e os nomes físicos StationCare por
> compatibilidade. Seus créditos estão preservados em `AUTHORS.md` e
> no `NOTICE`, mas não encontramos um arquivo de licença no
> repositório — e não queremos presumir nenhuma permissão.
>
> Você poderia confirmar, por favor?
>
> 1. Você é o autor e titular dos direitos do StationCare
>    Enterprise? Houve empregador, cliente ou coautor com direitos
>    sobre o código, a documentação ou as capturas de tela?
> 2. O projeto foi publicado sob alguma licença ou termos de uso (em
>    algum commit, README ou acordo fora do GitHub)? Se sim, quais?
>    Você tinha autorização do autor do Otimizador Empresarial para a
>    reescrita, e em quais termos?
> 3. Se não houver licença, você autoriza o uso, a modificação e a
>    redistribuição das partes herdadas do StationCare Enterprise
>    (código, documentação e capturas) como parte do SentinelCore, em
>    código-fonte e binário, sob Apache-2.0, preservando seu crédito
>    como autor original?
> 4. Como você prefere ser creditado (nome/usuário e link)?
>
> Se ajudar, uma resposta simples como esta já resolve: "Eu,
> [nome], declaro ser titular dos direitos sobre o StationCare
> Enterprise e autorizo o uso, a modificação e a redistribuição do
> seu código, documentação e capturas como parte do SentinelCore, em
> código-fonte e binário, sob Apache-2.0, desde que meu crédito como
> autor original seja preservado."
>
> Se preferir outra licença, condições diferentes ou a remoção dos
> trechos herdados, entendemos totalmente e ajustamos. Obrigado pelo
> trabalho original e pelo tempo.

## Registro de envios e respostas

- 2026-12-25 — PedroJcodificador: issue nº 2 em
  `PedroJcodificador/otimizador-pc-windows`,
  https://github.com/PedroJcodificador/otimizador-pc-windows/issues/2
- 2026-12-25 — Davi de Souza Freitas: issue nº 3 em
  `davifreitax/stationcare-enterprise`,
  https://github.com/davifreitax/stationcare-enterprise/issues/3
- Respostas: nenhuma registrada até 2026-12-25; registrar aqui a
  resposta integral de cada autor, com data e alcance, quando houver.

Só declarar o SEC-01A fechado com licença original confirmada ou
autorização escrita registrada acima, cobrindo os dois elos.
