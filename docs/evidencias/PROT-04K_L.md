# PROT-04K/L — candidato de resolução e orçamento

Base recebida: ZIP git archive ced875aab52456bbbfb073cc4f44cd1dcc790939 (comentário do ZIP coincide), contexto main limpa, pais a5fb4c6 e 8c010e0; manifesto PROT-04J-L-CHECKPOINT presente e 1358 testes/7 critérios anteriores declarados. O gerador antigo não reconhecia o merge com barra PROT-04J/L; correção restrita aos aliases J/L e K/L e IDs canônicos com hífen. A impressão digital de bytes do ZIP extraído em Linux (7c3ecb43f28768c477a024dc2654665c5c1aa50c0f8dede8631e4a43302f2e24) difere da do checkout Windows declarada (ff754511824c7354d643e0823be462d41e1ab848bca711161de2c015020e4ad5); causa não demonstrada, sem equiparar arquivo ZIP a checkout byte a byte. Verificar patch e validar no checkout real.

PROT-04K/L (candidato): fonte adicional InstallLocation + nome exato do registro + .exe, somente em raízes de programas locais, até 128 consultas de atributos/3 s cooperativos, sem enumeração ou execução; conflito positivo com DisplayIcon bloqueia a sugestão. Confirmação do arquivo e origem explícita; SHA-256 até 64 MiB, buffer de 64 KiB, progresso por bytes e prazo cooperativo de 20 s. Authenticode permanece até 16 MiB; acima disso, se solicitado em EXE/DLL, estado limite_tamanho sem chamada ao provedor; SHA-256 permanece independente. Não comprova executável principal, ausência de malware, cobertura total ou segurança contra corridas de caminho. Candidato Windows pendente.

## Testes

- Python: 595 testes executados localmente, incluindo 4 novos testes (catálogo, progresso, ledger, alias de merge).
- 10 novos casos C# preparados (não executados neste ambiente): formato, rejeições, raízes e projeção, conflito, orçamento/cancelamento, SHA-256 sintético de 64 MiB em buffer fixo, alocação gerenciada na thread abaixo de 1 MiB e prazo cooperativo 20 s, progresso, rejeição antes da leitura acima do limite, cancelamento e estado Authenticode explícito. Não mede alocação nativa ou I/O real.
- Previsão Windows: 1372 testes (325 PowerShell, 595 Python, 452 C#), 31 etapas.

## Homologação Windows pendente

1. Catálogo automático, ícones/fallback, busca por nome, versão e fabricante e cobertura preservados; sem iniciar SHA-256 sozinho.
2. Verificar sugestões em apps benignos existentes; origem e alvo na confirmação; recusar sem publicar hash. Apps sem evidência ou conflito mantêm fallback manual. Não editar registro para provocar casos.
3. Comparar SHA-256 de arquivo benigno de 32 e/ou 64 MiB com Get-FileHash. Arquivo de 64 MiB + 1 byte deve ser recusado sem digest. Observar tempo e memória no Gerenciador de Tarefas; registrar amostras, sem extrapolar.
4. EXE/DLL benigno conhecido acima de 16 e até 64 MiB, se disponível: assinatura opt-in deve mostrar não avaliada por tamanho; SHA-256 separado. Não procurar malware nem criar executável fictício para teste. Reconfirmar arquivos assinados e não assinados até 16 MiB e TXT.
5. Progresso corresponde aos bytes; 100% não equivale ao fim. Cancelar durante leitura se possível; sem digest parcial; fechar/reabrir e verificar ausência de estado antigo. Se leitura muito rápida, declarar caso não observado.
6. Regressão: temas, quatro botões e foco, seleção manual, detalhes e referência, 14 regras, revisão passiva, atualização e fechamento.
7. Contexto pós-merge: reconhecimento de J/L; teste de retomada em novo chat ainda pendente.

Aplicar candidato PROT-04K/L em branch dedicada sobre main ced875a limpa; validar no Windows, conferir relatório integral e homologar associação, ambiguidades, progresso, cancelamento, limites e custo de leitura. Não aumentar limite Authenticode antes de ensaio próprio. Depois fechar manifesto, commit, merge e novo contexto. Cobertura Store/portáteis e PROT-04M lote continuam pendentes.

## Fechamento — evidência posterior

PROT-04K/L: validação Windows 09/12/2026, 1372 testes (325 PowerShell, 595 Python, 452 C#), 31/31 etapas, desktop sem erros/avisos, 25 caminhos e entradas estáveis; base ced875aab52456bbbfb073cc4f44cd1dcc790939; relatório SHA-256 bd67897353aec17030d73ed9ba5d6ae69a1e71112da7a549f7bca4112b00a2d7; 9/9 critérios funcionais declarados pelo mantenedor. Resolução adicional conservadora, SHA-256 até 64 MiB e progresso; Authenticode até 16 MiB. Integração pendente; escopo parcial, sem identidade principal garantida. Ver manifesto e evidência PROT-04K-L-CHECKPOINT. As seções anteriores são históricas. Medições reais de recursos e testes específicos não declarados permanecem pendentes.
