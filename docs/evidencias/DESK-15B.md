# DESK-15B — Sessão vinculada com rollback exato em fixture

Base: cópia reconstruível pós-DESK-15A aplicado. Candidato; sem
homologação declarada, sem escrita real, sem push.

- Sessão one-shot (`StartupSession.cs`, sem WPF e sem nenhuma API de
  escrita em registro): confirmação vinculada a sessão, digest da seleção
  exata (identidade origem+nome e ação), principal, escopo
  `HKCU\SOFTWARE\Microsoft\Windows\CurrentVersion\Run` e validade ≤ 2 min;
  apresentação inválida/expirada consome a sessão (repreparar + reconfirmar).
- Preparação somente em fixture descartável (`SENTINELCORE_EXECUTOR_FIXTURE`,
  registro falso em memória nos testes): prova de escopo HKCU Run,
  identidade exata de cada entrada no `Run`, seleção validada pelo plano
  (vazia, máquina, duplicados e alias de caixa recusados) e snapshot byte a
  byte dos bytes originais de aprovação, incluindo ausência original
  (aceita só para desabilitar; reabilitar exige bytes desabilitados
  presentes — mesmo fechamento nos dois sentidos).
- Aplicação somente do subconjunto confirmado: releitura prévia por item
  (divergência bloqueia sem escrever), escrita canônica de 12 bytes na
  fixture, releitura de verificação, indeterminado interrompe sem retry,
  cancelamento preserva aplicados e resultado reconcilia
  (confirmados = aplicados + bloqueados + cancelados + pendentes).
- Desfazer próprio one-shot: restaura byte a byte o snapshot de cada item
  aplicado em ordem inversa (ausência original remove o valor criado), com
  releitura de verificação; repetido ou sem aplicados é recusado.
- Produção `Unavailable` sem fallback (`TryOpenProduction` nulo); escrita
  real em registro é gate proibido neste bloco. Seleção inicialmente
  vazia, sem recomendação automática, sem promessa de desempenho.
- Ressalvas do 15A incorporadas: identidade exata/duplicados inelegíveis
  com motivo `duplicado`, prova HKCU Run, estado inesperado contado em
  `Inesperados` nas contagens, reabilitar com mesmo fechamento.
- Limitação registrada: snapshot de fixture em memória; backup persistido
  validado continua pré-requisito do gate de produção.
- Ledger C# novo de 12 casos; validador 818 → 831 linhas nativas.
- Testes Linux e previsão Windows na nota de entrega; C#/PowerShell/
  Windows não executados no Linux.
