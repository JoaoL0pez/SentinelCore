# AUD-71 — “Protegido” incorporando o sinal do Defender

## Problema

O cartão principal **Antivírus** mostrava “Protegido” a partir só da
Central de Segurança (WSC, regra SEC-002). Um sinal adverso do Defender
já coletado no mesmo ciclo (tempo real desligado, assinatura velha etc.)
podia coexistir com “Protegido” na superfície.

## Correção

- O **host** calcula o estado principal em
  `ProtectionStateEvaluator.Evaluate` (`ProtectionState.cs`), combinando
  os sinais já coletados no ciclo: saúde WSC da categoria antivírus e o
  snapshot do Defender. Nenhuma coleta nova, escrita, processo ou rede.
- **Protegido** somente quando todos os sinais concordam: WSC bom (0),
  Defender fresco (validade de 5 min da vistoria), modo Normal, os quatro
  indicadores ativos (serviço, antivírus, tempo real, adulteração) e as
  idades dentro dos limiares declarados (assinatura ≤ 7 dias, verificação
  rápida ≤ 14, completa ≤ 30 — mesmos de SEC-010..012).
- Qualquer sinal **adverso** conhecido (WSC ruim/suspenso, indicador
  desligado no modo Normal, idade acima do limiar) ⇒ **Atenção
  necessária**, mesmo que outro sinal seja desconhecido.
- Qualquer sinal **desconhecido** (WSC não confirmado, Defender ausente,
  expirado ou do futuro, modo desconhecido, indicador/idade não
  confirmados, modo passivo sem antivírus principal confirmado) ⇒
  **Não foi possível verificar**, explícito. Ausência de dado nunca é
  Protegido.
- O renderer recebe só o nome fechado (`protegido`/`atencao`/
  `desconhecido`) via `setDesktopProtection`, depois do Defender e antes
  do ciclo terminal; valor inválido ou ausente nunca promove o cartão, e
  novo ciclo limpa o estado anterior (“Verificando…”). A página nunca
  deriva “Protegido” de um sinal isolado e nunca autoriza nada.
- Superfície sem jargão: “Protegido” / “Atenção necessária” / “Não foi
  possível verificar”, com “Confira em Segurança” quando há atenção ou
  desconhecido. Consentimentos inalterados.

## Limites honestos

- Não é antivírus completo, não substitui o Defender nem o antivírus
  principal e não comprova ausência de ameaças; é a leitura honesta dos
  sinais já coletados.
- Com antivírus de terceiros (Defender passivo), o cartão mostra “Não
  foi possível verificar” em vez de presumir o principal; a revisão
  passiva em Segurança explica o contexto. Confirmar o principal
  automaticamente fica fora deste bloco.
- A página integrada de antivírus (UX-4b, flag desligada) já declarava
  o mesmo contrato; este bloco corrige a superfície principal vigente.
  Unificar `AntivirusProtectionState` com `ProtectionState` quando a
  janela única virar padrão.

## Testes

- C# `ProtectionStateTests` (12): concordante, adverso (indicadores e
  idades), desconhecido (WSC, Defender, modo, passivo, expirado/futuro),
  adverso vencendo desconhecido e varredura exaustiva provando que
  Protegido só ocorre com todos os sinais concordantes. Registrado no
  validador como bloco DESK-71.
- Python `tests/test_desktop_protegido_defender.py`: cartão sem derivação
  do WSC isolado, receptor fechado, ordem host→renderer e limites.
- Fixture JS `tests/desktop_protegido_defender_fixtures.js`: WSC bom
  isolado não mostra Protegido; só o estado fechado do host mostra.
