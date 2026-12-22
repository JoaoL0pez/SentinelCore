# PROT-04M-B — candidato

PROT-04M-A: relatório Windows de 09/12/2026 aprovado, 1381 testes (325 PowerShell, 596 Python, 460 C#), 31 etapas, zero erros/avisos, 17 caminhos estáveis; SHA-256 do relatório fd397605746fbfa61941d35bef3ab04ff1498e91ff8fbc20d41276041901f356. Duas execuções do laboratório observadas em captura do mantenedor: 12/12 hashes conferem, limpeza 2/2, 576 MiB lidos; 32 MiB média 61,15 ms, 64 MiB média 89,48 ms, máximo 97,51 ms, alocação gerenciada por leitura cerca de 108–125 KiB, working set amostrado até 37,1 MiB e memória privada até 14,9 MiB. Evidência visual, não JSON integral nem código de saída explícito. Processo de testes e cache não representam pico absoluto, UI ou outros equipamentos. Gate de revisão aceito para candidato limitado SHA-256, sem extrapolar para Authenticode.

PROT-04M-B (candidato): janela modal de seleção múltipla com ícones, pesquisa que limpa seleção, seleção de sugestões visíveis, revisão de caminhos e confirmação explícita (Não por padrão). Executa SHA-256 sequencialmente, até quatro caminhos distintos, 64 MiB por arquivo e 256 MiB reservados, prazos cooperativos de 20 s por alvo e 60 s por lote. Progresso geral por alvos finalizados e individual por bytes; cancelamento preserva resultados completos anteriores e marca interrupções e exclusões. Sem Authenticode em lote, exportação, execução de aplicativos ou remediação. Resultados voláteis. Windows e interface pendentes.

## Homologação pendente

1. Abrir Segurança, inspeção individual e botão Inspecionar aplicativos em lote. Conferir ícones, pesquisa e seleção por clique/teclado.
2. Selecionar sugestões visíveis; conferir até quatro caminhos e exclusões, inclusive sem alvo ao selecionar manualmente. Alterar pesquisa limpa seleção.
3. Recusar confirmação: nenhuma leitura. Confirmar apenas arquivos benignos conhecidos; verificar caminhos e origem.
4. Conferir hashes de pelo menos dois alvos pelo Get-FileHash, progresso e resumo. Nenhum veredito de malware.
5. Cancelar durante leitura se houver tempo; resultados anteriores completos preservados, demais sem hash. Não induzir lentidão. Fechar janela durante atividade pede cancelamento e aguarda retorno.
6. Conferir temas, botões, foco, regressão individual, revisão passiva e 14 regras.

Oito novos testes C# determinísticos de execução e dois Python de regressão preparados. Previsão 1391 testes (325 PowerShell, 598 Python, 468 C#), 31 etapas. Compilação WPF, C# e homologação Windows pendentes. Seleção em lote restrita às sugestões visíveis; não é varredura de todos os aplicativos. Prazos cooperativos não interrompem I/O bloqueada; duplicação lexical não garante identidade física.

## Fechamento PROT-04M-A/B — evidência posterior

PROT-04M-A/B: validação Windows 09/12/2026, 1391 testes (325 PowerShell, 598 Python, 468 C#), 31/31 etapas, desktop sem erros/avisos, 22 caminhos e entradas estáveis; base f9146944916eea8b9a2e054478d61b474777855a; SHA-256 do relatório a097e33b6b57f8f1d58afcd60cc9a0b77eea1d9deb22ab1d862d1a61afa25f19; 11/11 critérios funcionais declarados pelo mantenedor. Lote SHA-256 sequencial de até quatro alvos, 64 MiB por arquivo, 256 MiB reservados, confirmação explícita, progresso e cancelamento; integração pendente, escopo inicial limitado. Ver `docs/evidencias/PROT-04M-CHECKPOINT.md`. As descrições anteriores de candidato são históricas; os limites e pendências do manifesto permanecem.
