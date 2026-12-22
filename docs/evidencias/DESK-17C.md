# DESK-17C — UI de vistoria honesta (evidência)

Data: 22/12/2026. Base: cópia pós-DESK-17B (snapshot local `8f44e9b`).
Base candidata não formalizada, **não validada no Windows**; merge só
após validação Windows integral na base exata e revisão cruzada sem
bloqueador.

## Escopo entregue

- `SecurityInspectionFlow.cs` sem WPF: vistoria somente leitura que só
  roda por gesto explícito, compondo os coletores existentes (Defender,
  WSC/BitLocker, ambiente/UAC e histórico do Defender) com progresso
  por fonte (4 fontes), cancelamento cooperativo entre fontes e falha
  de fonte como desconhecido/parcial — nunca ok por ausência. Modo do
  Defender é repassado ao histórico (passivo de terceiros continua
  indisponível honesto). Cancelar não publica resultado parcial como
  conclusão.
- Resultado volátil: vive só na instância da janela, `Clear()`/
  `Dispose()` ao fechar, sem persistência, exportação ou envio novos.
- `SecurityInspectionPresentation`: resumo com declaração
  complementar ao Defender/antivírus principal, cobertura, horários e
  contagens; alertas (atenção/desconhecido/indisponível) com motivo,
  fonte, coleta e orientação para a Segurança do Windows ou
  administrador; detalhes por achado; histórico apenas descrito
  (janela de 30 dias, truncamento explícito, ação anterior do Defender
  em linguagem passada, nenhuma ação oferecida sobre itens).
- `SecurityInspectionWindow.cs`: entrada pela seção de segurança da
  janela de manutenção, botão explícito "Fazer vistoria (somente
  leitura)", barra e texto de progresso por fonte, cancelar, resumo,
  alertas, histórico e detalhes técnicos expansíveis. Nada roda ao
  abrir; fechar cancela a coleta e descarta o resultado volátil.
- Somente leitura de ponta a ponta: nenhuma escrita, verificação
  iniciada, alteração de proteção, ação sobre ameaça ou rede neste
  bloco; complementar ao Defender, nunca substituto.

## Textos proibidos (contrato de UI)

Sem veredito global de computador limpo/protegido, sem "sem malware",
sem score nem percentual, sem botão ou oferta de remover/quarentenar/
corrigir agora e sem promessa de detecção — garantido por teste de
fronteira Python sobre fluxo e janela e por caso do ledger C# sobre as
linhas apresentadas. Histórico vazio é fato da janela consultada,
nunca ausência de ameaças; histórico indisponível nunca é "sem
detecções".

## Testes

- Ledger C# novo `SecurityInspectionFlowTests`: 14 casos (gesto
  explícito, progresso por fonte, resumo/alerta/histórico honestos,
  textos proibidos, falha de fonte parcial, passivo, cancelamento sem
  resultado parcial, volátil/Dispose, truncamento).
- Python: fronteira somente leitura/textos proibidos + ledger no
  validador (linhas nativas e contagem C# atualizadas).
- Não executado: C#/PowerShell/WPF no Linux, coleta real somente
  leitura, validação Windows integral e homologação visual/funcional
  pendentes. Sem homologação declarada.
