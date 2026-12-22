# DESK-18C — UI honesta de verificação de versão (candidato)

Base candidata não formalizada: cópia local pós-DESK-18B (snapshot
`e9ca87a`), não validada no Windows, não é HEAD canônico.

Escopo somente leitura: `UpdateWindow.cs` compõe o fluxo 18A com
fonte fixture declarada; `UpdateCheckUi.cs` concentra a apresentação
pura. Nada roda ao abrir; dois gestos com escopo exibido antes da
confirmação, consentimento vinculado emitido na exibição (uso único,
≤2 minutos, canal/versão/repositório declarados, troca de canal,
voltar ou fechar invalida), cancelar/fechar sem publicar parcial e
resultado volátil de até 5 minutos descartado ao expirar, trocar
canal, iniciar outra verificação ou fechar, sem persistência,
exportação ou envio. Sem botão de baixar/instalar e sem rede: com a
versão pública não atribuída a verificação é indisponível sem
consultar fonte; desconhecido nunca é apresentado como conclusão de
versão e descoberta não autoriza ação.

Testes: ledger C# novo `UpdateCheckUiTests` com 10 casos (preparado,
não executado no Linux); teste Python de fronteira novo. Validação
Windows integral, rede real e homologação visual/funcional não
executadas. Integrado ≠ validado ≠ autorizado para
rede/download/instalação.
