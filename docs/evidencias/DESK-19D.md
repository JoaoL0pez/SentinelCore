# DESK-19D — Homologação integrada limitada e regressão (candidato)

Base: candidato DESK-19C sobre 19B/19A, cópia pós-DESK-19C
(snapshot local `34646f5`, base candidata não formalizada, **não
validada no Windows**, sem reconciliação com HEAD canônico).
Nenhum gate aberto nesta consolidação documental/regressão;
nenhum código de produção alterado.

## A — Homologável gerado/testado localmente (fixture/local)

- [x] 19A: ZIP portátil local endurecido — inventário fechado
  (raiz, `runtimes/win-x64/native`, satélites de cultura; sem
  dados pessoais, cache, logs, `.pdb` nem executáveis de
  laboratório), `MANIFESTO.json` com caminho/tamanho/SHA-256 por
  arquivo (exclui a si mesmo, declarado), `LEIA-ME.txt`
  uso/remoção, bytes reproduzíveis para a mesma entrada,
  WebView2 Evergreen como pré-requisito externo declarado não
  baixado/instalado/verificado, "editor desconhecido"/SmartScreen
  documentado sem instruir desativar proteções, hash como
  integridade e não identidade, restore/publish só com
  autorização explícita em Windows com SDK .NET 10.
- [x] 19B: instalador por usuário sem admin gerado localmente —
  ZIP do 19A verificado contra o manifesto fechado (inventário
  exato, tamanho e SHA-256; adulteração ou extra recusados),
  diretório novo descartável, `MANIFESTO-INSTALADOR.json` fechado
  (destino `%LOCALAPPDATA%\Programs\SentinelCore`, atalhos,
  entrada HKCU, proibições declaradas falsas: admin, serviço,
  tarefa agendada, elevação, download, assinatura, publicação,
  PATH, associações), `SentinelCore.iss` Inno Setup
  `PrivilegesRequired=lowest` com lista fechada do manifesto,
  MSIX inviável sem certificado registrado, sem compilar,
  instalar, assinar, publicar, rede ou subprocesso; geração só
  com `--gerar-local` e sem sobrescrever a saída.
- [x] 19C: desinstalação só manifesto e atualização sem
  downgrade (fixture/local) — remove somente arquivos do
  manifesto com tamanho/SHA-256 íntegros, modificado e fora do
  manifesto (dados do usuário) preservados e relatados, ausentes
  relatados, atalhos/entrada HKCU removidos pelo desinstalador,
  dados em `%LOCALAPPDATA%\SentinelCore` preservados, aplicação
  só em fixture local marcada com flag explícita, versões
  fechadas `vX.Y.Z[-beta.N]` com maior atualizando via diff do
  manifesto, igual sem-ação declarada, menor downgrade recusado
  nunca silencioso, desconhecida/não atribuída (`version: null`)
  recusada; limitação declarada de que o Inno sozinho não confere
  hash de arquivo modificado.
- [ ] Execução real no Windows: compilar o instalador e
  instalar/atualizar/desinstalar em usuário descartável sem
  admin, abrir o portátil e conferir WebView2/SmartScreen —
  **não executada** nesta consolidação; requer Windows e
  inspeção visual (temas claro/escuro/alto contraste e
  larguras). Homologação visual não executada nem declarada aqui.

## B — Fora da homologação (gates, nunca declarar)

- Assinatura Authenticode, certificado, publicação, push,
  release, distribuição pública e atribuição de versão pública:
  gates do mantenedor, fora deste bloco; pacote privado de teste
  não é release.
- Instalador para todos os usuários, serviço, tarefa agendada,
  elevação, PATH, associações de arquivo, download de runtime
  (incluindo WebView2) e auto-update aplicado: não existem neste
  bloco.
- Licença/direitos herdados (SEC-01): pendentes antes de
  qualquer distribuição pública.
- Conclusão de instalação/desinstalação real a partir de
  geração local ou fixture: proibida; gerado/testado localmente
  não é instalado nem homologado no Windows.

## C — Regressão obrigatória

- Testes reais desta consolidação (Linux): ver nota de entrega
  DESK-19D (Python e build check com contagens reais), incluindo
  os módulos de empacotamento, instalador e ciclo de vida do
  bloco.
- Não executado aqui: C#/PowerShell/WPF (sem SDK no Linux);
  compilar/instalar/atualizar/desinstalar e validação Windows
  integral do conjunto DESK-19 pendentes na base exata aplicada,
  terminal não elevado. Previsão Windows: 1.956 testes (325
  PowerShell + 710 Python + 921 C#), 31 etapas — previsão, não
  resultado.

## D — Aceite (declaração limitada)

Declaração permitida após validação Windows integral do conjunto
DESK-19 e revisão cruzada sem bloqueador: **"pacote portátil e
instalador por usuário gerados e testados localmente, não
assinados e não publicados"** homologada no escopo do DESK-19
(19A+19B+19C+19D integrados).

Nunca declarar: instalador homologado, instalação/desinstalação
real funcionando, pacote assinado ou publicado, release, versão
pública atribuída, homologação visual sem inspeção, ou qualquer
item da seção B. Homologação visual/funcional não executada nesta
entrega.

## Riscos sem VM descartável

Sem VM descartável (máquina principal e segunda máquina pessoal).
Mitigações: branch dedicada, validação não elevada, somente
fixtures/diretórios descartáveis locais, nenhum arquivo pessoal
preexistente como alvo, nenhuma instalação real, assinatura ou
publicação neste bloco e merge reversível registrado.
