# DESK-18A — Modelo de verificação de versão somente leitura (candidato)

Data: 22/12/2026. Base candidata não formalizada: cópia local
`work-desk14` pós-DESK-17D-01 (snapshot `bf8f13d`), não validada no Windows e não é HEAD canônico. Plano aprovado com 8 ajustes
(`ATUALIZADOR_PLANO.md`, fora da cópia).

## Escopo entregue

- `UpdateCheckFlow.cs` puro, sem WPF: compõe o catálogo existente
  (`UpdateCatalogue`) num fluxo somente leitura com fonte fixture
  declarada em memória — única fonte aceita neste subpasso. Não há
  construtor de produção, rede, download, instalação, execução,
  escrita, persistência, token ou elevação; rede real, download e
  instalação seguem gates separados.
- Consentimento vinculado: confirmação emitida ao exibir o escopo
  (versão instalada declarada, canal, repositório oficial declarado,
  nada baixado/instalado/alterado, resultado temporário), vinculada
  à instância e ao canal, uso único, validade de até 2 minutos.
  Sem confirmação, forjada, de outra instância/canal, expirada ou
  reusada (replay): fonte não é consultada.
- Estados fechados `NovaVersao`/`SemNovaVersao`/`Indisponivel`,
  cobertura `Completa`/`Parcial`/`Indisponivel` e motivos fechados.
  `SemNovaVersao` só com cobertura completa e coleta fresca
  (≤5 minutos); parcial, coleta expirada/futura, catálogo
  inválido/ambíguo e falha de fonte viram indisponível — desconhecido
  nunca é apresentado como atualizado.
- Versão pública não atribuída (`PublicVersion = null`, fonte única
  declarada): verificação indisponível com motivo
  `versao-publica-nao-atribuida`, sem consultar fonte e sem comparar
  contra versão fictícia fora de fixture rotulada. Versão instalada
  desconhecida e canal desconhecido também são indisponíveis.
- Descoberta não autoriza ação: nova versão apenas descreve o
  catálogo fixture; apresentação declara isso e não oferece baixar
  nem instalar. Notas seguem texto simples limitado do catálogo.
- Cancelamento cooperativo sem publicar parcial; `Clear`/Dispose
  durante a coleta invalida a geração e nada é publicado; resultado
  volátil por até 5 minutos, descartado ao expirar; Dispose
  determinístico e idempotente.

## Testes

- Ledger C# novo `UpdateCheckFlowTests`: 14 casos (nova/sem nova só
  completa, parcial, versão pública não atribuída sem consulta,
  instalada desconhecida, sem confirmação, forjada/outra
  instância/canal, expirada/replay, catálogo ambíguo, falha de
  fonte, coleta expirada, canais, Clear durante coleta, retenção
  5 minutos/Dispose). Validador: linhas nativas 973 → 988,
  C# 885 → 899.
- Teste Python de fronteira novo (somente leitura/fixture, tokens
  obrigatórios e proibidos).

## Não executado

C#/PowerShell/WPF não compilados/executados no Linux; validação
Windows integral, fonte real e homologação visual/funcional não
executadas. Declaração máxima deste subpasso: verificação de versão
somente leitura com fixtures e fontes declaradas; nenhum download,
instalação ou rede de produção.
