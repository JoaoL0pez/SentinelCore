# Análise técnica — "Otimizador Empresarial" (PedroJcodificador/otimizador-pc-windows)

## 1. Propósito

Ferramenta de **manutenção preventiva e diagnóstico de estações Windows 10/11** voltada a suporte de TI corporativo. Ela junta, num único script PowerShell, o que um técnico faria manualmente num atendimento: levantar o estado da máquina, apontar a causa provável do problema relatado (lentidão, travamento, câmera, áudio, rede, impressão), limpar, otimizar, reparar e atualizar — sempre com **backup do que altera** e opção de **desfazer**, e um **relatório HTML** para anexar ao chamado.

## 2. Estrutura do repositório

| Arquivo | Função |
|---|---|
| `README.md` | Documentação de uso, funcionalidades, segurança, requisitos e roadmap |
| `Otimizador-Empresa/OtimizadorEmpresa.ps1` | Todo o sistema (~1.070 linhas, PowerShell 5.1, UTF-8 com BOM) |
| `Otimizador-Empresa/INICIAR_EMPRESA.bat` | Abre o menu interativo (console) |
| `Otimizador-Empresa/MANUTENCAO_AUTOMATICA.bat` | Roda `-Automatico`: limpeza segura + relatório, sem perguntas |

Parâmetros: `-Automatico` e `-PastaRelatorio "\\servidor\ti\relatorios"`. Pastas criadas ao lado do script: `backup\`, `logs\`, `relatorios\`.

## 3. Funcionalidades (como cada uma funciona por dentro)

**Infra comum**
- Autoelevação para administrador (`Start-Process -Verb RunAs`).
- `Set-RegSeguro`: antes de gravar qualquer valor de registro, salva o valor original (ou a inexistência dele) em `backup\registro.json`.
- `Novo-PontoRestauracao`: `Checkpoint-Computer` antes de otimizar/atualizar.
- Log com horário em `logs\NOMEPC_data.txt`.
- Tela inicial: estação, ligado desde (uptime), último desligamento (eventos 1074/6006/6008 — distingue quem desligou e se foi inesperado), barra de RAM colorida.

**1. Diagnóstico + relatório HTML** — Identificação (nome, domínio, usuário, modelo, série, Windows, boot, desligamento, Inicialização Rápida), Hardware (CPU, RAM, pentes/dual channel, SMART/desgaste/temperatura, espaço por unidade, bateria), Segurança (antivírus via SecurityCenter2 decodificando `productState`, firewall por perfil, BitLocker), Atualizações (último hotfix, reboot pendente, dispositivos com erro), Rede (IP/gateway/DNS, HTTPS), Desempenho (itens de inicialização, plano de energia, temporários, top memória). Cada item recebe status ok/aviso/erro.

**2. Análise de problemas** — mede 5 s de contadores (CPU, desempenho do processador, paginação, commit, ociosidade e fila de disco), calcula CPU por processo e traduz processos conhecidos (MsMpEng, TiWorker, SearchIndexer…). Regras: uptime ≥ 5 dias, reboot pendente, RAM esgotada/insuficiente, CPU alta, throttling (evento 37), disco saturado, Windows em HD, pouco espaço, erros de disco, SMART ruim, boot lento (eventos 100–109), muitos itens de inicialização, plano Economia, bateria; telas azuis com 15 códigos traduzidos, Kernel-Power 41, WHEA, apps travando; dispositivos com erro (código traduzido), câmera ausente/desativada/bloqueada por GPO ou privacidade/em uso, serviços de áudio; rede (APIPA, sem gateway, DNS, Wi-Fi < 50 %, cabo < 1 Gbps); spooler, fila travada, impressora offline. Oferece correções automáticas que o técnico escolhe.

**3. Limpeza** — temporários (> 1 dia) de todos os perfis, CrashDumps, INetCache, miniaturas, Temp do Windows, WER, logs CBS > 7 dias, cache do Windows Update (para/reinicia serviços), Otimização de Entrega, DNS; cache de Chrome/Edge/Brave/Firefox sem tocar em histórico/senhas/cookies; Lixeira e DISM só com confirmação.

**4. Otimização** — Alto desempenho só em desktop (guarda o plano anterior), desliga sugestões/apps patrocinados (ContentDeliveryManager), zera `StartupDelayInMSec`, opcionais: animações/transparência e apps da Store em segundo plano; TRIM/desfragmentação.

**5. Inicialização** — lista `Win32_StartupCommand` e orienta o que manter; abre o Gerenciador de Tarefas.

**6. Rede** — gateway, DNS, HTTPS, flush DNS, reset Winsock/TCP-IP com aviso de acesso remoto.

**7. Reparo** — DISM RestoreHealth, SFC, `chkdsk /scan`.

**8. Atualizações** — API COM `Microsoft.Update.Session` (respeita WSUS/Intune), lista, aceita EULA, baixa e instala com ponto de restauração.

**9. Manutenção completa** — limpeza + otimização + diagnóstico. **10. Desfazer** — restaura registro e plano de energia.

## 4. Pontos fortes

- Escopo muito bem escolhido para helpdesk: o diagnóstico explica **evidência e o que fazer**, não só números.
- Segurança acima da média para esse tipo de ferramenta: backup de registro, ponto de restauração, nada pessoal apagado, temporários recentes preservados, PowerShell puro auditável.
- Modo automático pensado para GPO/RMM/tarefa agendada e relatórios em pasta de rede.
- Leitura correta de vários sinais difíceis (productState do antivírus, desligamento inesperado, throttling, CPU por processo).

## 5. Problemas e limitações encontrados

| # | Problema | Impacto |
|---|---|---|
| 1 | Interface apenas em console com `Read-Host`; o técnico não vê progresso de tarefas longas (DISM/SFC/updates) nem resultados organizados | Usabilidade |
| 2 | Correções montadas com `[scriptblock]::Create()` concatenando nomes/IDs de dispositivo entre aspas simples — um nome com `'` quebra ou injeta código | Segurança/robustez |
| 3 | "Esvaziar a Lixeira de todos os usuários" usa `Clear-RecycleBin`, que só esvazia a do usuário que executa | Funcionalidade não cumpre o que promete |
| 4 | Não há simulação: a limpeza só informa o espaço depois de apagar | Previsibilidade |
| 5 | Inicialização só lista e manda abrir o Gerenciador de Tarefas; não mostra se o item já está desativado nem permite desativar com backup | Produtividade |
| 6 | Modo automático sempre sai com código 0 — RMM/tarefa agendada não sabe se a máquina tem problema crítico | Integração |
| 7 | Relatório só em HTML: não há saída estruturada (JSON/CSV) para um painel central ou planilha | Escalabilidade |
| 8 | Sem histórico de execuções, sem nº de chamado/técnico no relatório, sem nome da empresa | Rastreabilidade/corporativo |
| 9 | Sem inventário de software (está no roadmap) e sem alerta (Teams/e-mail, também no roadmap) | Gestão |
| 10 | Variável `$st` reutilizada no diagnóstico (objeto de status sobrescrito no laço de discos) | Manutenibilidade |
| 12 | `Get-Backup` usa `@(... | ConvertFrom-Json)`: no PowerShell 5.1 o array JSON volta como um único objeto, então a partir do 3º valor salvo o `registro.json` fica aninhado e o **Desfazer pode falhar** | Confiabilidade do backup |
| 11 | Dois `.bat` e um `.ps1` soltos; o usuário final precisa saber qual abrir | Experiência |

## 6. O que a nova versão (StationCare Enterprise) mantém e melhora

Mantém **todas** as 10 funcionalidades, as mesmas regras de diagnóstico, as mesmas garantias de segurança e o mesmo formato (`.ps1` + `.bat`). Melhorias:

1. **Painel web local interativo** (abre no navegador com 1 clique, só em `localhost` e protegido por token): status ao vivo, cada módulo explica o que faz / o que não faz / tempo / risco, opções em chaves liga-desliga, **barra de progresso e log em tempo real**, botão de cancelar.
2. **Correções como dados** (tipo + parâmetro validado), sem gerar código a partir de texto.
3. **Simulação da limpeza** (mostra quanto vai liberar antes) e Lixeira realmente de todos os usuários.
4. **Inicialização gerenciável**: mostra se está ativo, recomendação (Manter / Avaliar / Pode desativar) e desativa/reativa com backup e desfazer.
5. **Índice de saúde (0–100)**, nº do chamado, técnico e nome da empresa no relatório; relatório redesenhado e imprimível.
6. **Relatório em HTML + JSON**, **inventário de software** com exportação CSV, **histórico de execuções**.
7. **Modo automático com código de saída** (0 = ok, 1 = avisos, 2 = crítico) e **alerta opcional via webhook (Teams/Power Automate)**.
8. **Diagnóstico de rede ampliado** (latência do gateway, proxy WinHTTP, sincronização de horário).
9. Encerramento automático do painel após inatividade.
