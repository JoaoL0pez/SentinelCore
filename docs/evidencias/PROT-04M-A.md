# PROT-04M-A — fundação do lote e ensaio de recursos

PROT-04M-A (candidato): planejamento puro de lote por índices selecionados, em ordem do catálogo, máximo de quatro sugestões distintas por caminho lexical e reserva conservadora de 256 MiB (4 × 64 MiB). Sem alvo, duplicado e limite são explícitos; sugestões aguardam confirmação e não são identidade ou autorização. Sem leitura em lote, UI de seleção múltipla, assinatura em lote ou exportação. Laboratório opt-in separado mede seis leituras reais de arquivos temporários benignos de 32/64 MiB no Windows, pelo leitor existente, com prazo cooperativo de 20 s por leitura e sem Authenticode. Gate de desempenho e validação Windows pendentes.

## Base e testes

ZIP de f9146944916eea8b9a2e054478d61b474777855a e contexto pós-merge: main limpa, PROT-04J-L e PROT-04K-L reconhecidos, manifesto K/L presente. O repositório local do laboratório é uma importação do ZIP, não contém histórico Git real. A validação Windows anterior tem 1372 testes; não é uma nova aprovação.

Oito novos casos C# determinísticos de plano puro: seleção vazia, ordem e cobertura, duplicados lexicais, ausência e caminhos remotos, reserva agregada, confirmação, índices inválidos e cancelamento. Ledger estrito e compatibilidade com relatórios históricos têm regressão Python. Não há executor de lote, chamada ao provedor de assinatura nem alterações na janela. Limites são decisões iniciais revisáveis; duplicação lexical não comprova identidade física. Nenhuma autorização deriva da sugestão. Previsão de validação: 1381 testes (325 PowerShell, 596 Python, 460 C#), 31 etapas; Windows pendente.

## Ensaio explícito no Windows

Após validação consolidada e sem elevação, fechar Desktop, conferir espaço local temporário de pelo menos 96 MiB livres mais margem e executar na raiz:

```powershell
$lab = '.\desktop\SentinelCore.ReadTests\bin\Release\net10.0-windows\win-x64\SentinelCore.ReadTests.exe'
if (Test-Path -LiteralPath $lab -PathType Leaf) {
    & $lab --hash-budget-lab
    $LASTEXITCODE
}
```

O modo aceita somente esse argumento fixo. Cria pasta temporária exclusiva e arquivos de zeros de 32 e 64 MiB, escritos em blocos. Lê cada tamanho três vezes com FileIntegrity.ReadLocal, compara hashes fixos independentes e mede tempo monotônico, CPU do processo, bytes alocados na thread, working set e memória privada antes e máximos amostrados a cada cerca de 10% e no fim. Remoção restrita aos arquivos criados, sem recursão; limpeza incompleta sinalizada. Não abrir executáveis, não tocar arquivos de aplicativos ou registro. Prazo cooperativo não garante interrupção de I/O bloqueada. Não é benchmark de disco frio: escrita prévia/cache, overhead de amostragem, antivírus e concorrência influenciam. Memória amostrada não é pico absoluto nem separa alocações nativas. Processo de testes não equivale ao consumo total da interface. Sem medição de Authenticode. Saída JSON sem caminhos ou identidade de máquina.

Enviar JSON integral e código de saída: status completed, seis amostras com hash_ok true, cleanup_ok true; revisar tempos individuais frente a 20 s e memória/CPU antes de decidir orçamento real. Se falhar, não repetir indiscriminadamente; conservar evidência e investigar. Regressão visual reduzida: abrir Desktop, carregar catálogo, pesquisar, analisar arquivo benigno, verificar detalhes, temas e fechar. Não declarar lote homologado nesta entrega.

## Fechamento PROT-04M-A/B — evidência posterior

PROT-04M-A/B: validação Windows 09/12/2026, 1391 testes (325 PowerShell, 598 Python, 468 C#), 31/31 etapas, desktop sem erros/avisos, 22 caminhos e entradas estáveis; base f9146944916eea8b9a2e054478d61b474777855a; SHA-256 do relatório a097e33b6b57f8f1d58afcd60cc9a0b77eea1d9deb22ab1d862d1a61afa25f19; 11/11 critérios funcionais declarados pelo mantenedor. Lote SHA-256 sequencial de até quatro alvos, 64 MiB por arquivo, 256 MiB reservados, confirmação explícita, progresso e cancelamento; integração pendente, escopo inicial limitado. Ver `docs/evidencias/PROT-04M-CHECKPOINT.md`. As descrições anteriores de candidato são históricas; os limites e pendências do manifesto permanecem.
