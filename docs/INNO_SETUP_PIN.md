# Pin do Inno Setup 6.7.3 (DESK-78)

Fecha a lacuna declarada na DESK-72 e reafirmada na DESK-75/76/77:
versão e licença do Inno Setup usado para compilar o instalador não
estavam registradas em lugar nenhum do repositório. O executável
gerado carrega o runtime do Inno Setup, então compilar com "o Inno
que estiver na máquina" não é identidade conferível.

## O que está pinado

Somente a edição oficial **Inno Setup 6.7.3** (a mesma usada na
compilação da RC7) pode compilar o `SentinelCore.iss`. Fonte oficial:
jrsoftware.org, instalador `innosetup-6.7.3.exe`, também distribuído
pelo winget como `JRSoftware.InnoSetup --version 6.7.3`. O registro
fechado vive em `tools/inno_setup_pin.py` e a identidade abaixo foi
medida na instalação oficial por usuário da máquina de validação
(notebook) em 2027-01-02 — nada inferido de página ou de memória:

| Arquivo da instalação | Bytes | SHA-256 |
|---|---:|---|
| `ISCC.exe` | 1456272 | `0a8757031b33777e4c9cbffee40f11a5062b36d25cbe144c1db73b6102b80ad7` |
| `ISCmplr.dll` | 1524880 | `85a1e3090d3a5b85319f001b7c8f9ecfad45f37eff030a67bbe29ef58b7aa2c3` |
| `Setup.e32` | 4427264 | `a80d75ba8d8c336050c37f7707de8bb017cc93597329e0ea18d474156b3e0da5` |
| `SetupCustomStyle.e32` | 5810688 | `9675a2a5c78c66b691cc80270031da42bebad5725fbf60853cb4e5f90251bd5e` |
| `SetupLdr.e32` | 950272 | `5475964893adbb33ccc420ad4d88bbdff27dfaaca7580cd6058ea2798893490d` |
| `islzma.dll` | 139408 | `8af307ce3738ab1d37cc7e76b2f76615e2045597d4367c3e40d52b5f2fbd353d` |
| `islzma32.exe` | 203408 | `fd977c3ac44c56997d2b4fd6647e97e2457c43991a6ae26a4b2252c0eabdfebb` |
| `islzma64.exe` | 226448 | `87a50495aff580b78cad57906a765d3cf28ca508cfa95c24c1247c286ddf71b2` |
| `Default.isl` | 21993 | `42a5f6f7dbbddf26cc278f67db5d894235ce1d126a6856702e31bd02023a1316` |
| `license.txt` | 1521 | `2e5346868c2a18434489824e11d65c3031620f792fefc415d05f19cd441abf5c` |

São os arquivos que participam da compilação do nosso script:
compilador e sua DLL, runtime embutido no instalador (clássico e o
custom style do `WizardStyle=modern`), loader, helpers LZMA
(`Compression=lzma2`), idioma padrão e licença da edição.

Metadados reais do `ISCC.exe` (VERSIONINFO lido do executável, não
string solta): `FileVersion` e `ProductVersion` são **`0.0.0.0`** — o
compilador não carrega a versão no VERSIONINFO —, `CompanyName` é
`Jordan Russell`, `ProductName` é `Inno Setup` e `FileDescription` é
`Inno Setup Command-Line Compiler`. A versão 6.7.3 é provada pelo
conjunto: hash/tamanho de cada arquivo acima, esses metadados, a
assinatura Authenticode **válida** do publicador
(`CN=Pyrsys B.V., O=Pyrsys B.V., S=Noord-Holland, C=NL`, thumbprint
`E0AB19C8D38CBF9C44709925122A7A02F8C70CB7`, emissor Sectigo Public
Code Signing CA R36) e o `license.txt` da edição. A entrada de
desinstalação da instalação medida declara `DisplayVersion` 6.7.3,
mas registro não é prova e não entra na verificação.

## Licença

Texto integral da edição usada vendorizado byte a byte (CRLF, sem
newline final, como instalado) em
`docs/licencas-terceiros/inno-setup-6.7.3-license.txt` — 1521 bytes,
SHA-256 `2e5346868c2a18434489824e11d65c3031620f792fefc415d05f19cd441abf5c`,
idêntico ao `license.txt` da instalação pinada (a verificação confere
o arquivo instalado contra esse hash). É a licença própria permissiva
do Inno Setup (© 1997-2026 Jordan Russell, porções © 2000-2026
Martijn Laan): uso para qualquer propósito, inclusive comercial, com
as condições de retenção de avisos e não deturpação da origem. Desde
a 6.5 o projeto também oferece licença comercial e pede a compra a
quem usa comercialmente; o SentinelCore é open source e não comercial
hoje — se isso mudar, a decisão de licença comercial é do mantenedor
antes do uso comercial, não presumida aqui. Ver
`docs/LICENCAS_TERCEIROS.md`.

## Verificação fail-closed (sem download)

Antes de compilar, a etapa de compilação roda:

```text
python tools/inno_setup_pin.py --verificar-iscc [--iscc <caminho>]
```

Ordem determinística de procura: caminho explícito, variável
`SENTINELCORE_ISCC`, instalação por usuário
(`%LOCALAPPDATA%\Programs\Inno Setup 6\ISCC.exe`, forma do winget),
`Program Files (x86)`, `Program Files`. O `PATH` não é consultado. O
primeiro candidato existente é o julgado — divergência **não** cai
para o próximo candidato nem procura outra versão. Recusa
determinística (exit 1) se: nenhum candidato existe, o caminho é link
ou nome divergente, qualquer arquivo pinado está ausente/divergente
em tamanho ou SHA-256, qualquer campo do VERSIONINFO diverge, ou a
assinatura Authenticode não está válida/com o assinante e thumbprint
pinados. Sem `--verificar-iscc`, exit 2. **Nada é baixado, instalado
ou atualizado automaticamente** em nenhum caminho: instalar a edição
oficial pinada é ato manual do mantenedor, fora do repositório.

## Script, idioma e plugins

O `.iss` gerado por `tools/installer_user.py` declara o pin no
cabeçalho e no `MANIFESTO-INSTALADOR.json` (campo `inno_setup`:
versão, fonte, hash do ISCC, assinante, licença, idioma, plugins e
gate). Compatibilidade com a 6.7.3: só diretivas da linha 6
(`PrivilegesRequired=lowest`, `WizardStyle=modern`,
`Compression=lzma2`, `{localappdata}`, `{autoprograms}`,
`{autodesktop}`, `[Tasks]`/`[Files]`/`[Icons]`), sem seção
`[Languages]` — vale o `Default.isl` em inglês pinado acima; o
`BrazilianPortuguese.isl` da instalação **não** é usado hoje, e
adotá-lo exige pin próprio do arquivo e decisão de UX. Nenhum plugin,
ISPP ou diretiva de pré-processador é usado; `ISPP.dll` e demais
`.isl`/helpers fora da tabela não participam e não estão pinados.

## Gates separados

Gerar o `.iss` ≠ compilar ≠ publicar. Gerar
(`tools/installer_user.py --gerar-local`, inclusive no pipeline de
build) não exige ISCC presente e não compila nada — só declara o pin.
Compilar é etapa Windows própria: exige esta verificação verde sobre
a instalação real e autorização do mantenedor para a compilação da
release. Publicar continua gate próprio (assinatura SignPath
pendente, nada assinado hoje). Este pin não homologa o instalador,
não instala nada e não muda coleta, consentimento ou ação real.

## Como atualizar a versão pinada

1. Instalar manualmente a nova edição oficial e medir, na máquina de
   validação: tamanho/SHA-256 de cada arquivo da tabela,
   VERSIONINFO e Authenticode do `ISCC.exe`, e o `license.txt` novo
   byte a byte.
2. Atualizar `tools/inno_setup_pin.py`, o texto vendorizado, esta
   página, `docs/LICENCAS_TERCEIROS.md` e o `CHANGELOG.md` no mesmo
   bloco; o contrato `tests/test_inno_setup_pin.py` quebra se algo
   ficar para trás.
3. Recompilar um instalador de fixture e validar antes de qualquer
   release com a nova edição. Versão nova sem esse passo é recusa,
   não chute.
