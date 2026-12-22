# DESK-04C2B — Identidade Windows entre processos de teste

Base 3943cc5; C2A integrada (365 testes, 7/7 revisão). Escopo: processo filho descartável do mesmo logon, evidências do SO e mensagem fictícia. Validação Windows e revisão pendentes.

## Critérios previstos
- Oito novos testes C# com processos distintos, incluindo rejeições por PID, expectativa de usuário/sessão, preâmbulo, desconexão e token anônimo. Três novos testes Python de ledger, contexto e isolamento do runtime.
- Meta: 18 etapas técnicas, 191 PowerShell, 97 Python e 88 C# (376 testes); ainda não são resultados de Windows.
- Revisar docs/IDENTIDADE_IPC_WINDOWS_LAB.md e abrir Desktop não elevado, conferir 14 regras e fechar.

## Limites e aceite
Sem alteração do runtime, serviço, broker, autorização ou remediação. Testes com outros usuários/logons/sessões reais, clientes remotos, impostores e confiança de implantação permanecem em DESK-04C3. Não encerrar gate C2 por aprovação deste laboratório.
