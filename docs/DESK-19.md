# DESK-19 — Instalador/portátil (candidato, sem publicar/assinar)

Ordem: portátil primeiro (19A), instalador por usuário sem admin (19B),
desinstalação/atualização (19C), homologação limitada (19D). Publicação,
assinatura Authenticode, instalador para todos os usuários, serviço,
auto-update aplicado e download de runtime são gates fora deste bloco.
Licença/direitos herdados (SEC-01) pendentes antes de distribuição pública;
pacote privado de teste não é release.

## 19A — ZIP portátil local endurecido
`tools/package_desktop_private.py` gera ZIP autocontido win-x64 privado e
não assinado a partir de publish isolado: inventário fechado (classes de
arquivo e diretórios permitidos: raiz, `runtimes/win-x64/native` e satélites
de cultura; sem dados pessoais, cache, logs, símbolos `.pdb` nem executáveis
de laboratório), `MANIFESTO.json` gerado com caminho/tamanho/SHA-256 de cada
arquivo (exclui a si mesmo, declarado) e `LEIA-ME.txt` de uso/remoção.
Bytes reproduzíveis para a mesma entrada (data fixa nas entradas do ZIP).
WebView2 Evergreen é pré-requisito externo declarado no manifesto e no
LEIA-ME: o pacote não baixa, instala nem verifica o runtime. Sem assinatura,
o Windows pode mostrar "editor desconhecido"/SmartScreen — documentado sem
instruir desativar proteções; hash prova integridade, não identidade.
Restore/publish exige autorização explícita (`--permitir-restore`) e Windows
com SDK .NET 10; nada é instalado nem publicado pela ferramenta.

## 19B — Instalador por usuário sem admin (local/fixture)
`tools/installer_user.py` gera localmente, a partir do ZIP portátil do 19A
verificado contra o manifesto fechado (inventário exato, tamanho e SHA-256
por arquivo; adulteração ou arquivo extra recusados), um diretório novo e
descartável com payload extraído, `MANIFESTO-INSTALADOR.json` fechado
(escopo por usuário, destino `%LOCALAPPDATA%\Programs\SentinelCore`,
atalhos, entrada de desinstalação HKCU, proibições declaradas falsas:
admin, serviço, tarefa agendada, elevação, download, assinatura,
publicação, PATH e associações), `SentinelCore.iss` (Inno Setup,
`PrivilegesRequired=lowest`, página de diretório desabilitada, atalho no
Menu Iniciar, área de trabalho opcional desmarcada por padrão, lista de
arquivos fechada vinda do manifesto) e `LEIA-ME-INSTALADOR.txt` com
WebView2/SmartScreen honestos. MSIX registrado como inviável para a beta
sem certificado de assinatura. A ferramenta não compila o instalador, não
instala, não assina, não publica e não usa rede nem subprocesso; geração
exige `--gerar-local` explícito e recusa sobrescrever a saída. Compilar e
executar o instalador em usuário descartável sem admin é etapa Windows
futura; desinstalação/atualização é o 19C.

## 19C — Desinstalação só manifesto e atualização sem downgrade (fixture/local)
`tools/install_lifecycle.py` planeja desinstalação e atualização a partir do
manifesto fechado do instalador (19B, agora com `version: null` — versão
pública não atribuída — e política `lifecycle` declarada; script Inno declara
dados preservados e downgrade recusado). Desinstalação remove somente
arquivos do manifesto com tamanho/SHA-256 ainda íntegros; arquivo do
manifesto modificado e qualquer arquivo fora do manifesto (dados do
usuário) são preservados e relatados, nunca apagados; ausentes são
relatados; atalhos e entrada HKCU são removidos pelo desinstalador; dados em
`%LOCALAPPDATA%\SentinelCore` preservados. Aplicar só em diretório fixture
local marcado (`.sentinelcore-fixture-local`) com `--aplicar-fixture-local`;
sem marcador recusa — desinstalar de verdade é etapa Windows futura.
Atualização compara versões fechadas `vX.Y.Z[-beta.N]` (release acima dos
betas): candidata maior atualiza com diff adicionar/substituir/remover só
via manifesto e dados preservados; igual é sem-ação declarada; menor é
downgrade recusado, nunca silencioso; versão desconhecida/não atribuída
recusa o plano. Sem download, instalação real, assinatura, publicação ou
rede. Limitação declarada: o Inno Setup sozinho não confere hash de arquivo
modificado; a prova desta etapa é o planejador fixture, e a execução real
(compilar, instalar, atualizar, desinstalar em usuário descartável sem
admin) continua gate Windows do 19D/futuro.

## 19D — Homologação integrada limitada (documental/regressão)
Checklist A–D em `docs/evidencias/DESK-19D.md`: A gerado/testado
localmente (19A ZIP portátil, 19B instalador por usuário gerado,
19C desinstalação só manifesto/atualização sem downgrade em
fixture), B gates fora (assinatura Authenticode, publicação,
release, versão pública, instalador para todos os usuários,
serviço, elevação, download de runtime, auto-update aplicado,
licença SEC-01), C regressão, D declaração limitada permitida só
após validação Windows integral e revisão sem bloqueador:
"pacote portátil e instalador por usuário gerados e testados
localmente, não assinados e não publicados". Compilar/instalar/
atualizar/desinstalar em usuário Windows descartável sem admin e
homologação visual não executadas nesta consolidação.
