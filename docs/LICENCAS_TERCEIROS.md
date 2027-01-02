# Licenças de terceiros — inventário verificável (DESK-72)

Inventário de tudo que é de terceiros no SentinelCore, conferido contra os
arquivos do repositório e contra os próprios pacotes restaurados (nuspec e
arquivos de licença do cache NuGet da máquina de validação, em
2026-12-31). Nada aqui é inferido de memória: cada linha diz onde a prova
está. Lacuna é declarada como lacuna, nunca preenchida com suposição.

O SentinelCore em si é Apache-2.0 (`LICENSE`, `NOTICE`, `AUTHORS.md`). A
ressalva de direitos herdados (SEC-01A) continua valendo e **não** é
resolvida por este inventário: ele cobre componentes de terceiros
redistribuídos, pré-requisitos externos e ferramentas de build/CI.

O teste de contrato `tests/test_licencas_terceiros.py` amarra este
documento aos arquivos de projeto: pacote novo, versão nova ou action nova
sem inventário quebra a suíte. O empacotador
(`tools/package_desktop_private.py`) recusa gerar o pacote se o
`SentinelCore.deps.json` trouxer componente ou versão fora deste
inventário, e embute os textos integrais no `AVISOS-DE-TERCEIROS.txt` do
ZIP/instalador.

## 1. Redistribuído no ZIP portátil e no instalador

Conjunto conferido no `SentinelCore.deps.json` e no payload de um pacote
real já gerado (instalador da RC4, mesmas versões dos `.csproj` atuais),
mais o `System.CodeDom.dll` presente no payload.

| Componente | Versão | Licença (conforme o próprio pacote) | Prova |
|---|---|---|---|
| Microsoft.Web.WebView2 (Core, Wpf, WinForms e `WebView2Loader.dll`) | 1.0.4314.35 | BSD-3-Clause — texto no `LICENSE.txt` do pacote; material de terceiros no `NOTICE.txt` do pacote | `PackageReference` em `desktop/SentinelCore.Desktop/SentinelCore.Desktop.csproj`; nuspec `<license type="file">LICENSE.txt</license>` |
| System.Management | 10.0.15 | MIT | `PackageReference` nos `.csproj` Desktop, ReadTests e ServiceLab; nuspec `<license type="expression">MIT</license>`, © Microsoft Corporation |
| System.CodeDom (transitivo de System.Management; `System.CodeDom.dll` vai no payload, embora não apareça nas `libraries` do deps.json) | 10.0.15 | MIT | dependência declarada no nuspec do System.Management 10.0.15; nuspec próprio `<license type="expression">MIT</license>`, © Microsoft Corporation |
| runtimepack.Microsoft.NETCore.App.Runtime.win-x64 (runtime .NET autocontido, inclui `coreclr.dll`, `hostfxr.dll`, `createdump.exe` etc.) | 10.0.16 observado | MIT + avisos de terceiros do runtime | deps.json do pacote real; nuspec `<license type="expression">MIT</license>`; `LICENSE.TXT` © .NET Foundation and Contributors |
| runtimepack.Microsoft.WindowsDesktop.App.Runtime.win-x64 (WPF/Windows Forms do runtime) | 10.0.16 observado | MIT | deps.json do pacote real; nuspec `<license type="expression">MIT</license>`; `LICENSE` © .NET Foundation and Contributors. Este pacote **não** traz arquivo `THIRD-PARTY-NOTICES` próprio (conferido na listagem do pacote restaurado) |

Textos integrais vendorizados byte a byte em `docs/licencas-terceiros/`
(copiados dos pacotes restaurados; o empacotador os embute no
`AVISOS-DE-TERCEIROS.txt`):

| Arquivo | Bytes | SHA-256 |
|---|---:|---|
| `webview2-1.0.4314.35-LICENSE.txt` | 1487 | `0af8f1b807512aae39c2ac1aa4d0cae65cabecb6fd554b8439a5162a0d6eca55` |
| `webview2-1.0.4314.35-NOTICE.txt` | 3894 | `106423785c5b7eba0a8e61d1837f2132e9c828e20ad530f565d981c1df60dd90` |
| `dotnet-runtime-10.0.16-LICENSE.txt` | 1139 | `d7a68596ab69b06f51ca278a6545148e4269a9381c26d597c13df5d88e08cf5b` |
| `dotnet-runtime-10.0.16-THIRD-PARTY-NOTICES.txt` | 83209 | `30223b42688d7bd349b4dcf0008ee14b4f2364a6a7fc504ee2e4276f873c7e20` |
| `windowsdesktop-runtime-10.0.16-LICENSE.txt` | 1137 | `a89886665765362eb77e0f8e26602c924520041d1711b2eedc136434fe4d01ab` |

Para System.Management e System.CodeDom o pacote declara só a expressão
MIT no nuspec (sem arquivo de licença próprio); o
`AVISOS-DE-TERCEIROS.txt` reproduz o texto canônico da MIT com o titular
declarado no nuspec (© Microsoft Corporation).

Achado que motivou o bloco: até a DESK-71 o pacote gerado **não** incluía
nenhum texto de licença de terceiro (o publish não copia os arquivos de
licença dos pacotes e o aviso gerado declarava a ausência). A partir da
DESK-72 os textos acima vão embutidos no aviso gerado; se um publish
futuro emitir `LICENSE.txt`/`NOTICE.txt`/`THIRD-PARTY-NOTICES.txt` na
raiz, o empacotador também os preserva.

**Faixa do SDK fixada, patch do runtime não (DESK-75); lockfile
NuGet presente (DESK-77).** O `global.json` da raiz fixa a seleção
do SDK em `10.0.100` com `rollForward` `latestFeature` e
`allowPrerelease` `false`: o host escolhe a maior feature band
`10.0.x` instalada e nunca sobe para 11 (defeito DESK-45) nem aceita
prerelease; os workflows pedem SDK `10.0.x` e verificam o
selecionado antes de compilar/validar. O **patch** dentro de 10.0
flutua de propósito: o runtime pack acompanha o SDK (10.0.16 no
pacote conferido) e, se o patch do runtime mudar, o empacotador
recusa o pacote até os textos vendorizados serem atualizados e este
inventário conferido — é o comportamento desejado, mas significa
que empacotar pode exigir este passo manual. Ver
`docs/SDK_GLOBAL_JSON.md`. Os pacotes NuGet, por outro lado, estão
travados por lockfile desde a DESK-77: `packages.lock.json` por
projeto (gerado por restore real, com `contentHash`), fonte única
`nuget.org` no `nuget.config` da raiz e restore travado
(`--locked-mode`, NU1004 em divergência) nos workflows e nas tools
de build/pacote. O lockfile não trava o runtime pack. A
versão/licença do Inno Setup foram fixadas na DESK-78 (seção 3). Ver
`docs/LOCKFILE_NUGET.md` e `docs/INNO_SETUP_PIN.md`.

## 2. Pré-requisito externo (não redistribuído)

| Componente | Situação |
|---|---|
| Microsoft Edge WebView2 Runtime (Evergreen) | Instalado separadamente no Windows; o pacote e o instalador **não** baixam, instalam nem verificam. Não é redistribuído, então nenhuma licença dele é reproduzida aqui; o uso é regido pelos termos da Microsoft para o runtime. Versão é a que estiver na máquina do usuário (Evergreen), não fixada pelo SentinelCore |
| Windows 10/11 e componentes do sistema (Defender, WMI, PowerShell, Segoe UI) | Plataforma do usuário; nada é copiado para o pacote. A fonte da interface é a do sistema (`'Segoe UI Variable Text','Segoe UI',system-ui`), nenhuma fonte é redistribuída |

## 3. Somente build/CI (não vai no pacote do usuário)

| Ferramenta | Versão fixada onde | Observação |
|---|---|---|
| .NET SDK | `global.json` `10.0.100`/`latestFeature` (DESK-75) e `10.0.x` nos workflows com verificação fail-fast; projetos `net10.0`/`net10.0-windows`, `Microsoft.WindowsDesktop.App` (FrameworkReference no ReadTests) | Só compila; o que é redistribuído é o runtime da seção 1 |
| NuGet (fonte de pacotes) | fonte única `nuget.org` no `nuget.config` da raiz (DESK-77), lockfile por projeto com `contentHash` e restore travado nos gates | Só restore de build; os pacotes redistribuídos são os da seção 1. Sem feed privado nem credencial |
| Python | 3.12 nos workflows | `tools/` e `tests/` usam **somente a biblioteca padrão** (conferido por AST no teste de contrato); nenhum pacote PyPI, sem `requirements.txt` |
| Node | 22 fixado no `.nvmrc` (DESK-76), instalado por `actions/setup-node` nos dois workflows com verificação fail-fast `v22.x`; 22.14.0 portátil na máquina de validação | Só roda fixtures JS de teste; nenhum `package.json`, nenhuma dependência npm; o JS do dashboard é próprio, sem biblioteca externa. O patch dentro de 22 flutua de propósito, como o Python 3.12 e o SDK `10.0.x` |
| GitHub Actions `actions/checkout@11d5960a326750d5838078e36cf38b85af677262` | SHA fixado nos workflows | CI apenas |
| GitHub Actions `actions/setup-python@a26af69be951a213d495a4c3e4e4022e16d87065` | SHA fixado nos workflows | CI apenas |
| GitHub Actions `actions/setup-dotnet@67a3573c9a986a3f9c594539f4ab511d57bb3ce9` | SHA fixado nos workflows | CI apenas |
| GitHub Actions `actions/setup-node@49933ea5288caeca8642d1e84afbd3f7d6820020` | SHA fixado nos workflows | CI apenas |
| GitHub Actions `actions/upload-artifact@ea165f8d65b6e75b540449e92b4886f43607fa02` | SHA fixado nos workflows | CI apenas |
| Inno Setup | **6.7.3 oficial pinada (DESK-78)** em `tools/inno_setup_pin.py` | O repositório só gera o script `SentinelCore.iss` (`tools/installer_user.py`, que declara o pin no manifesto e no cabeçalho do script); compilar é etapa própria com gate e exige `python tools/inno_setup_pin.py --verificar-iscc` verde sobre a instalação real — SHA-256/tamanho de ISCC/ISCmplr/runtime/loader/helpers LZMA/`Default.isl`/`license.txt`, VERSIONINFO real (`FileVersion`/`ProductVersion` `0.0.0.0`, `CompanyName` Jordan Russell) e Authenticode válido do publicador (Pyrsys B.V., thumbprint `E0AB19C8D38CBF9C44709925122A7A02F8C70CB7`). ISCC ausente ou divergente recusa sem baixar nada. O executável gerado carrega o runtime do Inno Setup; idioma é o `Default.isl` em inglês pinado (sem `[Languages]`, sem plugin/ISPP). Ver `docs/INNO_SETUP_PIN.md` |
| SignPath | workflow manual desativado (`.github/workflows/signpath.yml`), só comentário sobre a action futura | Nada é submetido nem assinado hoje |

As licenças das actions de CI não foram reproduzidas porque elas não são
redistribuídas ao usuário; os SHAs acima são a identidade conferível do
que roda no CI.

Licença do Inno Setup pinado, vendorizada byte a byte da instalação
oficial 6.7.3 medida (CRLF, sem newline final) em
`docs/licencas-terceiros/` — ela não vai no `AVISOS-DE-TERCEIROS.txt`
do ZIP portátil (o ZIP não carrega runtime do Inno); quem a amarra é
o pin e o contrato da DESK-78:

| Arquivo | Bytes | SHA-256 |
|---|---:|---|
| `inno-setup-6.7.3-license.txt` | 1521 | `2e5346868c2a18434489824e11d65c3031620f792fefc415d05f19cd441abf5c` |

É a licença própria permissiva do Inno Setup (uso para qualquer
propósito, inclusive comercial, com retenção de avisos e origem não
deturpada). Desde a 6.5 o projeto oferece também licença comercial e
pede a compra a quem usa comercialmente; o SentinelCore é open source
e não comercial hoje — uso comercial futuro exige decisão do
mantenedor antes, declarada em `docs/INNO_SETUP_PIN.md`.

## 4. Conteúdo e dados

- **Feed de assinaturas** (`assinaturas/feed.json`): contém só nome,
  severidade e SHA-256 da entrada de teste `EICAR-Test-File`. O arquivo de
  teste EICAR em si **não** está no repositório nem no pacote.
- **Marca e imagens** (`desktop/SentinelCore.Desktop/Assets/`): logo
  orbital própria (SVG/PNG/ICO) e capturas do README; proveniência em
  `docs/MARCA_E_CAPTURAS.md`. Nenhum ícone/fonte de terceiro vendorizado
  foi encontrado na árvore (conferido: os únicos binários versionados são
  esses cinco arquivos).
- **Código**: nenhum cabeçalho de copyright de terceiro nos fontes
  C#/JS/HTML do desktop (conferido por busca); projetos de referência
  creditados em `AUTHORS.md`, com a ressalva SEC-01A no `NOTICE`.

## 5. Como manter

1. Dependência nova ou versão nova: atualizar a tabela da seção 1, os
   textos em `docs/licencas-terceiros/` (byte a byte do pacote, com
   SHA-256 novo) e o registro fechado em
   `tools/package_desktop_private.py` (`KNOWN_COMPONENTS`).
2. Action nova ou SHA novo: atualizar a seção 3.
3. O teste `tests/test_licencas_terceiros.py` falha se algo disso ficar
   para trás; o empacotador falha se o pacote trouxer o que o inventário
   não conhece. Nenhum dos dois inventa licença: desconhecido é recusa,
   não chute.
4. Versão nova do Inno Setup: seguir `docs/INNO_SETUP_PIN.md` (medir a
   instalação oficial nova, atualizar pin, licença vendorizada e esta
   seção no mesmo bloco); `tests/test_inno_setup_pin.py` amarra os três.
