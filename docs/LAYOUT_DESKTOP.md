# Layout desktop — integração V5

Decisões do mantenedor: produto único, geometria luminosa, tema escuro padrão, tema claro, efeitos completos padrão e opções Equilibrado/Desempenho. Protótipos V2 a V5 aprovados fora do repositório; primeira integração em DESK-06B1.

- `dashboard.html`: estrutura, estilos e SVG locais da V5; `dashboard.js`: navegação e renderização por DOM, sem dados de demonstração. `tools/build_desktop.py` incorpora ambos no recurso existente; o motor legado e sua fixture histórica continuam intactos.
- O host WPF continua coletando quatro resultados tipados e enviando apenas dados para a página. Não existe ponte página-host, nem execução administrativa.
- 14 regras previstas. Regras não recebidas ficam aguardando/desconhecidas; contadores não são índice de saúde. Configuração de rede não prova internet. Antivírus é estado agregado, não prova versões/assinaturas do Defender. CPU/RAM/disco são amostras únicas; identificação e horário locais não persistidos pela página.
- Histórico e gráficos temporais indisponíveis até integração real. Soluções rápidas são catálogo visual inativo; spooler real adiado. Nenhum serviço ou broker.
- Preferências somente por sessão; reduz movimento quando solicitado pelo navegador e pausa efeitos se documento oculto. Minimização WPF, consumo real de CPU/GPU/RAM, persistência de preferências e acabamento acessível ainda requerem validação. Não confundir teste Chromium com homologação Windows.
- Licença/autorização, assinatura e todos os gates de produção continuam pendentes.

## DESK-06C — consistência dos indicadores (candidato)
CPU e RAM em uso, disco do sistema em uso = 100 - percentual livre arredondado. O diagnóstico conserva espaço livre e os limites existentes: CPU/RAM >= 85% atenção, disco livre < 20% atenção e < 10% crítico. Renderer usa a classificação recebida para o mesmo ID, valor e horário da amostra; sem correspondência, desconhecido, nunca verde por inferência. Texto acessível além de cor, nos dois temas. Dados opcionais DiscoUnidade e DiscoLivreBytes no schema 1: capacidade usada = total menos bytes livres, em GiB, sem estimar a partir de percentuais arredondados; snapshots antigos continuam válidos. Não agregar unidades de rede. Sem novo score, histórico temporal ou modificação das regras.

## DESK-06D/E — marca e experiência de abertura (planejadas)
Solicitação do mantenedor: criar identidade própria, logo no canto superior esquerdo junto ao nome SentinelCore, ícone do executável/janela/taskbar e imagem para README/GitHub. Elaborar conceitos e obter aprovação antes de fixar a marca; conferir direitos, legibilidade em tamanhos pequenos, temas claro/escuro e consistência SVG/PNG/ICO. Não reutilizar logotipo de terceiros. Tela de inicialização original inspirada na experiência do Opera GX, sem copiar marca, animação, áudio ou assets. Mostrar logo e transição leve durante inicialização real, encerrar quando a interface estiver pronta, tratar falha sem ocultar erros, respeitar movimento reduzido e modo desempenho; som desativado por padrão, se vier a existir. Sem atraso artificial, bloqueio de leitura, rede, elevação ou inicialização automática com Windows. Medir tempo de abertura e impacto; testar DPI, múltiplos monitores, temas, falhas e fechamento. Nenhum asset ou splash criado ainda.

## Evidência DESK-06C
Checklist 8/8 declarado pelo mantenedor após relatório de 819 testes; cores, percentual utilizado, unidade e capacidades, legibilidade em ambos os temas e regressão aprovados. Sem screenshot novo para inspeção independente.

## Evidência consolidada SVC-02F
Checkpoint anterior SVC-02D integrado no merge 87ad22c conforme contexto. Checkpoint DESK-06C, SVC-02E/F e SVC-05D/E: relatório Windows de 03/12/2026 com 835 testes (325 PowerShell, 211 Python, 299 C#), 30 etapas aprovadas e regressão visual DESK-06C 8/8 declarada após relatório intermediário de 819 testes, pacote desktop idêntico. Cinco incrementos; 20 casos C# novos desde 811. SVC-05D proposta documental; provedor WMI e publicação de checkpoints com fixtures; sem execução real de WMI no novo provedor, serviço ou armazenamento físico. Registro preparado em 04/12/2026; integração pendente. Ver `docs/validacoes/SVC-02F.json`; nenhuma nova homologação de serviço ou armazenamento.

## DESK-06D — candidato visual local

Assets em `desktop/SentinelCore.Desktop/Assets/`: `sentinelcore.svg` (matriz), `sentinelcore.png` (256 px), `sentinelcore.ico` (16, 24, 32, 48, 64, 128, 256 px). O SVG é incorporado no painel como marca decorativa; nome adjacente permanece texto. Ícone WPF e ApplicationIcon usam o mesmo ICO; nenhum recurso remoto. Rasterização de criação com CairoSVG 2.8.2 e Pillow 12.3.0, sem dependência de build/runtime. Aprovação visual, verificação Windows do ícone, DPI, temas e direitos pendentes; não publicar. O splash DESK-06E será independente e condicionado à aprovação da marca.

## DESK-06D1 — estabilidade da barra lateral

Em desktop (> 760 px), `aside.sidebar` usa sticky, topo zero, altura de 100vh e alinhamento inicial no grid; SVG inferior mantém 51% da altura visível, independente do conteúdo principal. O menu pode rolar em janelas baixas, com rodapé compacto até 600 px de altura. Layout estreito existente (até 760 px) permanece em fluxo normal. Logo, paleta, animações e fundo da área principal preservados. Aceite visual da marca 7/7 declarado; regressão da geometria no Windows pendente.

## DESK-06D2 — barra de título e comandos nativos

Barra WPF e título (Windows 11 build 22000+) usam azul-petróleo `#102C3F` e texto `#F0FAFF`. Botões existentes têm fundo azul, bordas discretas, estados hover/pressionado/foco/desabilitado. A cor da moldura é aplicada via DWM ao HWND atual; não há moldura customizada, alteração de tema do sistema, nem substituição dos comandos nativos. Windows 10 e falhas DWM mantêm a legenda padrão; em alto contraste a barra usa recursos do sistema e os botões recuperam o estilo padrão. A paleta superior permanece azul nos dois temas do painel; sem sincronização de tema entre WPF e HTML. Acessibilidade, DPI e Snap Layouts exigem confirmação no Windows. Referência: https://learn.microsoft.com/windows/win32/api/dwmapi/ne-dwmapi-dwmwindowattribute.

## DESK-06E — experiência de abertura candidata

A camada `StartupSurface` ocupa apenas o conteúdo da janela nativa, com fundo azul-petróleo, marca vetorial de três peças e texto de inicialização. Movimento de aproximação das peças e aparecimento do núcleo, finito (até 470 ms), sem áudio ou loop. `StartupVisual.cs` não inicia tarefas nem espera pela animação: a prontidão do documento local retira a camada imediatamente, inclusive antes de a animação terminar; falha retira a camada e mantém a mensagem existente. A coleta continua após mostrar o painel. Alto contraste usa recursos do sistema sem arte; animações desabilitadas no Windows usam a marca estática. Sem nova opção persistida, nem imposição de duração mínima. Aceite visual D1/D2 8/8 declarado; D2 validado tecnicamente (967 testes). Homologar abertura, alto contraste, janela mínima, DPI e tempo real no Windows.

## DESK-08A/B — barra de diagnóstico e histórico
Legenda branca ainda observada no Windows pelo mantenedor após DESK-06E; manter fallback nativo e registrar acabamento pendente. A barra recebe quarto botão WPF, Atualizar diagnóstico, com o mesmo estilo e alto contraste dos demais. Rótulo de estado indica coleta ou bloqueio por timeout, título remove identificador de checkpoint. Histórico e atividades recentes passam a exibir resumos reais da sessão, nunca dados fictícios; série de recursos contínua continua indisponível. Verificar largura mínima em Windows.

## DESK-08C/D — controles e tendências
Quinto botão nativo Auto, com estilo e alto contraste existentes, menu desligado/5/15 min. Histórico exibe medidas e variação das duas últimas amostras; desconhecido explícito. Confirmar largura mínima, foco por teclado, menu e diálogos WPF; tema e barra nativa preservados, legenda branca pendente.

## DESK-08E/F — arquivo histórico e gráficos
Barra WPF com status separado e botões em WrapPanel, novo menu Histórico… com salvar/abrir. Seção Histórico contém gráficos SVG de três séries (CPU azul, RAM âmbar, disco livre verde) e listas textuais; arquivo importado separado e identificado como não autenticado. Escala fixa 0–100, eixo ordinal, amostra desconhecida interrompe linha. Sem mudança na identidade, na legenda nativa ou nos temas. Verificar altura/rolagem em largura mínima no Windows.

## DESK-09A/B — organização de produto (candidato)

DESK-09A/B (candidato): mover atualização para Dashboard/Diagnóstico, exportação para Diagnóstico, janela de testes ativos para a seção de rede, salvar/abrir histórico e duração para Histórico, intervalos 0/5/15 para Configurações. Rodapé nativo com estado da coleta; laboratório nativo oculto por padrão, opt-in explícito `--laboratorio` nesta compilação de desenvolvimento, sem acesso pelo renderer. Controles nativos antigos ficam colapsados como guardas transitórios. Retirar rótulos internos de versão das áreas visíveis; não alterar a legenda DWM. Novo ADR-0011 limita o canal local a nove intenções sem argumentos, com origem exata, readiness, janela ativa, exclusão de objetos adicionais, serialização e rechecagem nativa; diálogo de arquivo/rede permanece nativo e exige decisão adicional. Sem executor, shell, elevação, IPC de serviço, novas consultas, persistência, remediação ou mudança de política. 8 novos testes Python (contratos), 116 testes do desktop, 76 do validador, 45 do contexto, verificação do build legado e fixture de Chromium aprovados localmente; previsão 1111 testes consolidados. Windows/WebView2 real, diálogos e teste de integração do canal pendentes. Não é versão de distribuição.


## DESK-09C/D — central contextual (candidato)

Nove cartões filtráveis e painel de prioridades da última coleta terminal. Quatro controles de consulta/navegação e cinco indisponíveis. Estados nativos, data e orientações; sem repetir barra superior nem mostrar laboratório. DESK-09A/B: relatório Windows de 07/12/2026 13:53:36 UTC, branch feature/ensaio-portatil-recursos, base 1fae812; SHA-256 do relatório integral `caa48cfd00cf50ccd608b9ac2f44551a4346ed5a5a5ca9386a44d001e5401ae8`; 1111 testes (325 PowerShell, 443 Python, 343 C#), 30 etapas, 48 arquivos alterados, entradas preservadas, compilação sem avisos/erros. Mantenedor confirmou 7/7 critérios funcionais: barra antiga ausente, atualização no Dashboard, exportação e diálogo de rede em Diagnóstico, histórico e duração, monitoramento em Configurações, rodapé e navegação/temas/redimensionamento. Não comprova testes hostis do canal, distribuição, desempenho integral ou operações privilegiadas. Integração Git pendente.

## DESK-09E/F — observações locais consecutivas

DESK-09E/F (candidato): Segurança apresenta mudanças das quatro regras SEC entre duas coletas locais consecutivas, e Soluções rápidas lista condições de atenção/críticas repetidas nas duas amostras. Desconhecido é disponibilidade de evidência, não perda/recuperação; ausência de mudança não comprova ausência de ameaça. Comparação somente após resumo terminal coerente, em ordem temporal; timeout, resumo inválido ou contagens divergentes interrompem a sequência. Nova coleta oculta comparações anteriores; histórico importado não participa. Apenas projeção volátil de IDs/estados e horário, sem nova coleta, novos limiares, persistência, rede, ação administrativa, inferência causal ou alteração do Defender. ADR-0009 continua proposta. 9 novos testes Python estáticos, 133 testes Python desktop e fixtures JS em Node aprovados localmente; previsão 1128 testes Windows (325 PS, 460 Python, 343 C#).


## DESK-09G/H — central de alertas e observações Defender

DESK-09G/H (candidato): Central de alertas no Dashboard substitui quatro cartões provisórios duplicados; apresenta crítico, atenção e não confirmado em ordem de prioridade a partir das 14 regras existentes, somente após resumo terminal coerente. Timeout explicitado; nova coleta e inconsistência ocultam evidência anterior. Segurança acrescenta orientação conforme modo do Defender, sem tratar modos diferentes de Normal como falha automática, e compara modo e quatro indicadores booleanos (serviço, antivírus, tempo real, adulteração) entre amostras consecutivas válidas em memória. Distingue desconhecido de falso; lacuna ou timeout interrompe comparação, mudança não demonstra incidente ou reparo. Sem novos coletores, novas regras nativas, limiares, persistência, comandos, rede, elevação, alteração do Defender ou alegação de eficácia. 10 novos testes Python de contrato; 143 testes Python desktop e fixtures JS em Node aprovados localmente (DOM fictício, `node tests/desktop_alert_fixtures.js` a partir da raiz). Previsão 1138 testes Windows (325 PS, 470 Python, 343 C#). Windows e homologação real pendentes; armazenamento protegido, serviço e remediações continuam bloqueados pelos gates; ADR-0009 segue proposta.

## DESK-10A — salvamento automático (candidato)

Na página Histórico, um painel próprio exibe estado desligado, ativo por sessão ou falha. Botão nativo contextual alterna ativação/desativação; escolha e confirmação de arquivo são nativas. O renderer não recebe caminho. A lista de sessão e o painel de arquivo continuam separados.

## DESK-10B/C (candidato)

Configurações > Aparência: salvar preferências visuais e restaurar padrões, com estado de confirmação. Armazenamento local em painel separado mostra estado do histórico automático e limites. Nenhum comando administrativo.
