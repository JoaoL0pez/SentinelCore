# Lockfile NuGet por projeto — restore travado (DESK-77)

Estabilização sobre a DESK-76, fechando a lacuna declarada na
DESK-72 e reafirmada na DESK-75/76: não havia lockfile NuGet, então
o restore resolvia o grafo de pacotes na hora, sem trava por hash.
As versões diretas já estavam fixadas nos `.csproj`, mas nada
impedia um restore de resolver transitivo diferente, de uma fonte
configurada na máquina, em silêncio.

## O que entrou

- `desktop/Directory.Build.props`: `RestorePackagesWithLockFile`
  `true` para os cinco projetos em `desktop/` (Core, Desktop,
  PolicyProvisioner, ReadTests, ServiceLab). Todo restore mantém o
  `packages.lock.json` ao lado de cada `.csproj`.
- `packages.lock.json` nos cinco projetos, **gerados por restore
  real** na máquina de validação (SDK 10.0.405, não elevado), nunca
  escritos à mão: versão pedida, versão resolvida e `contentHash`
  (SHA-512 do pacote) de Microsoft.Web.WebView2 1.0.4314.35,
  System.Management 10.0.15 e do transitivo System.CodeDom 10.0.15
  onde o grafo o inclui. Bytes exatos do restore (CRLF), com
  `**/packages.lock.json -text` no `.gitattributes` para nenhuma
  conversão reescrever o arquivo versionado.
- `nuget.config` na raiz: `<clear />` + fonte única `nuget.org`
  (`https://api.nuget.org/v3/index.json`). Fonte herdada da
  máquina/usuário não entra mais no restore; sem credencial e sem
  feed privado, porque os pacotes são públicos da Microsoft.
- **Restore travado nos gates**, não no restore comum:
  - os dois workflows (`validate-windows.yml`,
    `build-windows.yml`) rodam `dotnet restore --locked-mode` nos
    cinco projetos antes do validador/build;
  - `tools/build_desktop.py`, `tools/check_desktop_build.py`,
    `tools/check_service_lab_build.py` e o publish de
    `tools/package_desktop_private.py` passam
    `-p:RestoreLockedMode=true`; a cópia isolada do
    `check_desktop_build.copy_sources` leva
    `desktop/Directory.Build.props` e `nuget.config` junto, para a
    reprodutibilidade e o pacote restaurarem com as mesmas regras
    da árvore real.
  - Grafo divergente do lockfile falha com **NU1004** nesses
    gates, em vez de restaurar outra coisa em silêncio (provado na
    validação do bloco adulterando uma versão do lockfile).
- `tests/test_lockfile_nuget.py`: contrato amarrando props,
  `nuget.config`, os cinco lockfiles aos `PackageReference` dos
  `.csproj` (conjunto fechado de pacotes, `contentHash` consistente
  entre projetos), workflows e tools travados, e estes limites
  declarados.

## Como atualizar um pacote (caminho intencional)

1. Alterar a versão no `.csproj`.
2. Rodar o restore comum do projeto (`dotnet restore <projeto>`),
   que regenera o `packages.lock.json` — ou
   `dotnet restore <projeto> --force-evaluate`. O restore comum não
   é travado de propósito: é o caminho de regeneração.
3. Conferir o diff do lockfile (versão resolvida e `contentHash`
   novos), atualizar `docs/LICENCAS_TERCEIROS.md` e o inventário do
   empacotador se a versão mudou, e validar. Sem o passo 2, os
   gates falham com NU1004 — é o comportamento desejado.

## Limites honestos (o que isto não fecha)

- **Fonte NuGet**: fixada em `nuget.org`, mas continua sendo uma
  fonte externa de rede no primeiro restore de uma máquina sem
  cache. Com os pacotes no cache global do NuGet, o restore
  travado não precisa de rede; sem cache e sem rede, ele falha —
  como já falhava antes, agora sem trocar de fonte em silêncio. O
  `contentHash` prova que o pacote baixado é o mesmo do lockfile,
  não que a fonte é confiável em si.
- **Runtime pack / patch dentro de 10.0**: o lockfile trava
  `PackageReference`, não o runtime pack autocontido
  (Microsoft.NETCore.App / WindowsDesktop), cuja versão acompanha
  o SDK instalado na faixa do `global.json` (DESK-75). Se o patch
  do runtime mudar, o empacotador da DESK-72 continua recusando o
  pacote até textos e inventário serem conferidos.
- **Inno Setup**: nada aqui a fecha; versão/licença foram fixadas
  depois, na DESK-78 (6.7.3 oficial pinada; ver
  `docs/INNO_SETUP_PIN.md`).
- Restore direto fora dos gates (`dotnet build` avulso) não é
  travado: ele mantém o lockfile atualizado, e qualquer divergência
  aparece no diff e falha no próximo gate. A trava é dos gates
  (CI, validador, pacote), declarada como tal.
- Nada muda no produto, na coleta, no consentimento ou em ação
  real; janela única segue atrás da flag desligada, homologação
  interativa/elevada segue pendente, RC7 segue o download.
