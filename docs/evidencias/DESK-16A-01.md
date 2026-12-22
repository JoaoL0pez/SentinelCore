# DESK-16A-01 — Corretivo do candidato

Bloqueador corrigido: `TipoInicializacao` era observado mas ignorado na
elegibilidade — serviço **desabilitado** podia ser elegível. Agora os
tipos de inicialização são fechados por natureza do item:

- Serviço elegível só com `automatico`, `automatico-atrasado` ou
  `manual`. `desabilitado` é inelegível com motivo
  `tipo-inicializacao-desabilitado` (parado ou em execução; iniciar/
  reiniciar exigiria alterar o tipo de inicialização, gate próprio
  fora do DESK-16), `desconhecido` com
  `tipo-inicializacao-desconhecido` e qualquer outro valor com
  `tipo-inicializacao-inesperado`, contado em `Inesperados`.
- Explorer só aceita `nao-aplicavel`; `desconhecido` e demais valores
  são inelegíveis (`tipo-inicializacao-desconhecido` /
  `tipo-inicializacao-incompativel`), estes últimos contados em
  `Inesperados`.
- `RepairPlanItem` expõe `TipoInicializacao` observado para a UI e a
  confirmação futura; seleção de item desabilitado é recusada.
- Ledger C# 12 → 16 casos (desabilitado parado/em execução,
  desconhecido/inesperado/incompatível, tipos elegíveis fechados,
  Explorer desabilitado). Produção bloqueada, sem escrita/execução.

## Ressalvas registradas para o DESK-16B (não bloqueantes aqui)

1. **Identidade Explorer completa**: hoje `processo:explorer.exe` +
   escopo `usuario-atual`; a sessão 16B deve vincular identidade
   completa do processo do shell (usuário/sessão/caminho) antes de
   qualquer ação, sem resolver por nome parecido.
2. **Dependências no snapshot**: avisos citam dependentes/fila, mas o
   snapshot ainda não captura dependências observadas de spooler/áudio;
   16B deve incluí-las na confirmação ou declarar ausência de leitura.
3. **Base candidata não formalizada**: cópia pós-15D/16A é base
   candidata declarada, não validada no Windows nem reconciliada com o
   HEAD canônico; merge só após validação integral na base exata e
   revisão cruzada sem bloqueador.

Testes e contagens na nota de entrega. C#/PowerShell/WPF não
executados no Linux; validação Windows e homologação pendentes.
Sem push, sem admin/destrutivo, sem homologação declarada.
