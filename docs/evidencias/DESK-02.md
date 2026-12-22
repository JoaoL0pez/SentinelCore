# DESK-02 — Shell desktop e mock

## Escopo
Projeto C# WPF, .NET 10 LTS, x64, WebView2 SDK 1.0.4314.35, Runtime Evergreen instalado separadamente. Build framework-dependent; não é instalador ou release. Geração de HTML incorporado a partir de src/ui.html e fixtures estáticas do mock existente. O painel web e o motor permanecem intactos. Sem HTTP, host objects, mensagens privilegiadas, execução de PowerShell ou coleta real. Apenas diagnóstico, análise e inicialização simulados; downloads, comandos, mutações e configuração não disponíveis. Conteúdo restrito por CSP e eventos WebView2; janela asInvoker recusa token administrativo. O runtime pode manter cache no perfil local; não há dados reais no mock.

## Aceite
Em Windows, instalar SDK .NET 10 x64 e WebView2 Runtime Evergreen por fonte oficial quando necessário. Executar `python tools/build_desktop.py` (primeiro restore NuGet pode exigir rede) e `python tools/validar_projeto.py --permitir-bypass`. Executar `desktop/SentinelCore.Desktop/bin/Release/net10.0-windows/win-x64/SentinelCore.exe` sem elevação. Confirmar janela própria, banner de simulação, navegação e diagnóstico fictício, rejeição de ação real, fechamento e nova abertura. Testar também sem rede após build. Nenhuma alteração real ou publicação autorizada. DESK-03/04, acabamento visual DESK-06 e rollback real FND-03E pendentes. A existência de um exe não equivale a homologação funcional.

## Correção de inicialização
Primeira execução no Windows: compilação aprovada (0 avisos, 0 erros), 252 testes automatizados, mas janela exibiu `OperationCanceled` ao carregar o painel. Hipótese por inspeção: combinação de NavigateToString com filtro restrito a about:blank. Nova navegação a URI sintética fixa sob `.invalid`, resposta do recurso incorporado em memória somente para o primeiro GET de documento autorizado; demais requisições interceptadas recebem 403. Conclusão correlacionada ao NavigationId e checagem de inicialização do DOM. CSP, bloqueios de navegação externa, frames, downloads, permissões e ponte host preservados. Sem listener. Dois testes estáticos de regressão adicionados; compilação e abertura no Windows pendentes.

<!-- validacao:DESK-02 -->
## Validacao registrada — DESK-02

**Data:** 2026-11-30  
**Estado:** Validação técnica aprovada no Windows após correção do WebView2; homologação funcional do shell e mock confirmada pelo mantenedor; evidência pré-commit  
**Branch e base antes do commit:** feature/desk-02-aplicativo / 9a43057e5a563ea8fe5d0ab21789a7134fa7ebfc  
**Origem:** resultados declarados pelo mantenedor; esta ferramenta nao executa testes.

**Resultados:**

- Validação técnica final de 30/11/2026 às 19:33:12.007902 UTC, branch feature/desk-02-aplicativo, base 9a43057e5a563ea8fe5d0ab21789a7134fa7ebfc, 16/16 etapas aprovadas com código de saída zero; 183 testes PowerShell e 71 Python, total 254. Build desktop DESKTOP_BUILD_OK, 0 avisos, 0 erros; SDK .NET 10.0.404 informado pelo mantenedor. Build PowerShell 3093 linhas, PSCheck e parser oficial aprovados.
- SHA-256 técnico 3a41530eecfb9a25d14b742be289fd47244f4feb5bf688db22ef5d92784b60ce; entradas antes e depois e7b068b5a87daaa3dd8359f6722d435b4b05818bec0869354b5f90d7de12e270; contexto gerado às 19:33:25.221025 UTC confirma branch, HEAD e igualdade das impressões digitais.
- SHA-256 StationCare.ps1 580271742d5b18cb515557f51b222a0784a8ff7b4e88e91ab3a6c4538515c532 (igual ao baseline FND-04A). SHA-256 SentinelCore.exe 8f6a2c09021213a401922f688dbf0e0c7147960014f4b36cf7ec664d85ac5460; o hash do executável framework-dependent é apenas do apphost, não da DLL que contém código e recursos; não demonstra integridade integral do pacote desktop.
- Primeira validação às 19:24:26 UTC: 252 testes e compilação aprovados, mas abertura exibiu OperationCanceled; hipótese de cancelamento da navegação inicial por inspeção. Patch CorrecaoWebView altera carregamento de conteúdo incorporado e inclui dois testes estáticos. Mantenedor confirmou abertura após correção; validação final passou. Não se afirma causa interna do runtime comprovada isoladamente.
- Homologação funcional manual declarada pelo mantenedor: 10/10. Executável abre normalmente; não solicita elevação; não abre navegador externo; interface carrega completamente; navegação entre menus funciona; diagnóstico simulado funciona; resultados simulados apresentados; minimizar e maximizar funcionam; fecha normalmente; reabre sem erros.
- Escopo: protótipo WPF/WebView2 local, dados fictícios em memória, sem listener HTTP no desenho implementado; nenhuma operação real ou integração do PowerShell pelo desktop. Homologação manual registrada separadamente do campo homologacao_funcional do relatório automatizado, que indica nao executada.

**Pendencias e limites:**

- Confirmar integração DESK-02 após commit e merge. O registro não executa testes e não substitui o histórico Git.
- Teste explícito offline e verificações negativas de bloqueios do WebView2 e ações reais não constam do checklist enviado; não declarar homologação destes cenários. Validar em DESK-03/04; não habilitar operações privilegiadas.
- Hash do apphost não cobre SentinelCore.dll, recursos incorporados ou dependências; estender evidência de integridade no próximo ciclo. Não declarar pacote ou build reproduzível integralmente homologado.
- DESK-03 contrato e motor de leitura, DESK-04 IPC autenticado e autorizado, identidade, ACL, expiração, revogação e NTFS, DESK-05 paridade; preservar modo web e automático até aceite da substituição. FND-04B HTTP suspensa, não homologada.
- FND-03E adiada pelo mantenedor; rollback real pendente em estação reserva isolada, com recuperação comprovada e autorização. Foundation restantes, DESK-06 visual premium, DESK-07 e DOC-04 pendentes.
- Preparar material de portfólio LinkedIn ao final, com números de testes efetivamente comprovados e distinção entre testes automatizados, homologação manual e cobertura; preservar créditos, verificar licença/autorização e nome antes de publicação; nenhuma release oficial.

**Proxima acao:** Revisar o registro DESK-02, efetuar commit e merge e confirmar integração pelo Git. Iniciar DESK-03 com contrato tipado e motor de leitura sem elevação; proteger fronteira de privilégios em DESK-04 antes de habilitar ações reais. Melhorar a impressão digital do build desktop para incluir DLL, recursos e dependências. FND-03E adiada; DESK-06 visual premium após consolidação funcional, DESK-07 distribuição e licença pendentes.
<!-- /validacao:DESK-02 -->
