# SDK fixado em 10.0 — `global.json` (DESK-75)

Estabilização pequena sobre a DESK-74, fechando a lacuna declarada na
DESK-72: não havia `global.json` nem lockfile, e sem `global.json` o
host `dotnet` seleciona o SDK mais novo instalado na máquina. Foi o
defeito DESK-45: o runner do CI tinha .NET 11 pré-instalado e
restore/publish rodaram no 11, fora do que projeto e empacotador
exigem (estável 10). O contorno da época — instalar o SDK 10 em
diretório isolado com `DOTNET_MULTILEVEL_LOOKUP=0` — continua nos
workflows como defesa em profundidade, mas não protegia uma estação
de desenvolvimento com dois SDKs nem o workflow de validação, que
não verificava o SDK selecionado.

## O que entrou

- `global.json` na raiz: `sdk.version` `10.0.100`,
  `rollForward` `latestFeature`, `allowPrerelease` `false`. Pela
  semântica do host, isso seleciona a maior feature band `10.0.x`
  instalada (ex.: 10.0.405 na máquina de validação), nunca sobe para
  11 e nunca aceita prerelease. Se nenhum SDK 10.0 estiver
  instalado, o comando falha em vez de compilar com outro major.
- `.github/workflows/validate-windows.yml` ganha a etapa
  "Verify .NET 10 SDK selected" (fail-fast idêntico ao do
  `build-windows.yml`, dentro e fora do workspace) antes do
  validador consolidado. Antes, só o build verificava; a validação
  poderia rodar com SDK fora da faixa em silêncio.
- `tests/test_sdk_global_json.py`: contrato do `global.json`
  (chaves fechadas, faixa 10.0), fixture da regra `latestFeature`
  (cenário DESK-45 com 11 ao lado do 10), `TargetFramework` dos
  cinco projetos na faixa e os dois workflows instalando `10.0.x`,
  com multilevel lookup desligado e verificação antes de validar.
- `docs/LICENCAS_TERCEIROS.md` atualizado: a lacuna "sem
  `global.json`" vira faixa fixada com limites declarados abaixo.

## Limites honestos (o que isto não fecha)

- O **patch** dentro de 10.0 flutua de propósito: fixar o patch
  exato quebraria CI e outras estações a cada atualização do SDK.
  O runtime pack acompanha o SDK instalado; se o patch do runtime
  mudar, o empacotador da DESK-72 recusa o pacote até textos e
  inventário serem conferidos — comportamento desejado, passo
  manual declarado.
- **Lockfile NuGet fechado na DESK-77**: `packages.lock.json` por
  projeto gerado por restore real, fonte única `nuget.org` e
  restore travado nos gates (NU1004 em divergência). O lockfile
  trava `PackageReference`, não o runtime pack — o patch dentro de
  10.0 acima continua flutuando. Ver `docs/LOCKFILE_NUGET.md`.
- Versão/licença do **Inno Setup** foram fixadas na DESK-78 (6.7.3
  oficial pinada por hash/Authenticode, licença vendorizada; ver
  `docs/INNO_SETUP_PIN.md`). Node no CI foi
  fixado em 22 na DESK-76 (`.nvmrc` + fail-fast nos dois
  workflows).
- A fixture da regra de seleção espelha a semântica documentada do
  host; a prova real é o `dotnet --version` dentro do clone na
  validação Windows do bloco. A máquina de validação só tem SDK
  10.0 instalado, então a exclusão do 11 ao vivo não foi exercitada
  nela — está provada pela fixture e pelo fail-fast dos workflows.
- Nada muda no produto, na coleta, no consentimento ou em ação
  real; janela única segue atrás da flag desligada, homologação
  interativa/elevada segue pendente, RC7 segue o download.
