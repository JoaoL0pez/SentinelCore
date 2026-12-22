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
