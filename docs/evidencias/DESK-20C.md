# DESK-20C — Preparação do repositório e do pacote (sem publicar)

**Estado:** preparação documental. Sem push, sem publicação, sem release,
sem assinatura, sem LICENSE/NOTICE criados e sem abertura de gate.
Base declarada: cópia local `work-desk14` pós-DESK-20-FIX2 (snapshot local
`9f8f3e1`, candidata não formalizada, não validada integralmente no
Windows). Plano: `AUDITORIA_PLANO.md` §20C. Pré-requisitos herdados:
20A (bloqueador SEC-01A de direitos herdados; decisão Apache-2.0 vs
GPL-3.0 preparada, não escolhida) e 20B (matriz REL-01; nenhuma tela
homologada nesta cópia; legado HTTP elevado recomendado fora do pacote
público da beta; varredura definitiva e SBOM canônico pendentes).

Integrado ≠ validado ≠ autorizado para execução real/publicação.

## 1. Documentos públicos — estado e ação preparada

| Documento | Estado nesta cópia | Ação antes da beta (gate quando indicado) |
|---|---|---|
| README.md | Histórico do painel legado elevado; topo já avisa, corpo pode induzir uso real | Substituir pelo rascunho `docs/README_BETA_RASCUNHO.md` após validação/homologação; histórico vai para docs, fora do fluxo de instalação |
| LICENSE | Ausente (correto enquanto SEC-01A aberto) | Criar só após direitos comprovados + escolha do mantenedor (gate) |
| NOTICE | Ausente | Criar junto da licença, preservando avisos de terceiros e créditos |
| AUTHORS.md | Registro provisório dos três projetos | Confirmar créditos/URL canônica com titulares (20A) |
| CONTRIBUTING.md | Ausente | Rascunho preparado na §5; publicar junto do repositório |
| SECURITY.md | Ausente | Rascunho preparado na §5; canal privado de relato definido pelo mantenedor |
| Política de versões/suporte | Implícita (`vX.Y.Z[-beta.N]`, versão pública não atribuída) | Formalizar na §4; atribuir versão é gate |
| Notas de release | CHANGELOG interno detalhado | Modelo na §6; nota pública só com release autorizada |

Nenhum documento acima autoriza, por si só, baixar/instalar/executar:
enquanto não houver release autorizada, o README público não deve conter
link de download nem instrução de instalação do legado.

## 2. Proteção do repositório — preparada, não aplicada

Aplicar somente no repositório oficial, após autorização de push/tornar
público (gate). Nada disto controla forks nem impõe obrigação
incompatível com a licença escolhida:

- Branch protection na `main`: PR obrigatório, revisão de pelo menos um
  mantenedor, checks de CI verdes, sem force-push, sem deleção.
- Tag protection para `v*`: só mantenedor cria tag de release.
- CODEOWNERS: mantenedor para `docs/`, empacotamento, CI e arquivos de
  licença/avisos.
- CI com permissões mínimas (`contents: read` por padrão), sem segredos
  em PR de fork, actions fixadas por SHA, sem `pull_request_target`
  executando código do PR.
- Checks de presença/integridade: LICENSE/NOTICE/AUTHORS presentes e
  coerentes, avisos de terceiros no pacote, manifesto SHA-256 gerado e
  conferido, varredura de segredos no histórico destinado à publicação.
- Issues/PR templates com aviso: não anexar relatórios com dados
  pessoais; revisar exportação minimizada antes de compartilhar.

## 3. Pacote candidato — receita preparada (não gerado para publicação)

A partir de commit/tag revisados e validados no Windows na base exata:

1. ZIP portátil autocontido (19A) e/ou instalador por usuário sem admin
   (19B), gerados localmente com inventário fechado.
2. `MANIFESTO.json` com SHA-256 por arquivo + SHA-256 do ZIP/instalador
   publicado ao lado (integridade, não identidade nem segurança).
3. Avisos de terceiros incluídos e conferidos no pacote real
   (runtime .NET, WebView2, System.Management e transitivas do SBOM 20B).
4. Fora do pacote: PDB, fontes, logs, relatórios, credenciais,
   laboratório de operações, legado HTTP elevado (recomendação 20B) e
   qualquer arquivo pessoal/cache.
5. WebView2 Evergreen declarado como pré-requisito externo, nunca
   baixado/instalado silenciosamente.
6. Remoção documentada: portátil = apagar a pasta; instalador =
   desinstalar preservando dados do usuário por padrão (19C).
7. Reproduzibilidade: mesmo commit + mesmo SDK fixado ⇒ mesmo hash;
   SDK/`global.json`/lockfile a fixar na base canônica (pendência 20B).

Gerar o pacote candidato local é permitido; publicá-lo é gate.

## 4. Política de versões e suporte (preparada)

- Esquema fechado já existente: `vX.Y.Z` estável acima de
  `vX.Y.Z-beta.N`; downgrade nunca silencioso (19C/18A).
- Versão pública ainda não atribuída (`version: null`); atribuir é gate
  do mantenedor e deve coincidir em tag, binário, manifesto, notas e
  verificador de versão.
- Beta: suporte de melhor esforço via issues do GitHub; sem SLA, sem
  telemetria, sem canal de atualização automática (verificação somente
  leitura com fixtures até gate de rede/download).
- Correção/retirada: publicar nota, marcar release como retirada,
  oferecer versão corrigida; sem prometer recolher cópias distribuídas.

## 5. Rascunhos CONTRIBUTING / SECURITY (para publicar com o repositório)

CONTRIBUTING (essência): contribuições sob a licença do projeto (após
decisão 20A); PR pequeno e revisável; testes acompanham a mudança;
nenhuma ação real/destrutiva sem gate; textos públicos honestos (sem
"limpo/protegido", sem score, sem promessa de desempenho); não incluir
dados pessoais, segredos ou relatórios reais em issue/PR/fixture.

SECURITY (essência): relatar vulnerabilidade por canal privado definido
pelo mantenedor (não em issue pública); incluir versão, passos e impacto
sem anexar dados pessoais; sem promessa de prazo na beta; assinatura/hash
não são garantia de segurança; o SentinelCore complementa o Defender,
não o substitui, e não remove/quarentena malware nesta beta.

## 6. Modelo de notas de release (preenchimento só com release autorizada)

```
SentinelCore vX.Y.Z-beta.N — beta pública (data)
O que é: diagnóstico e vistoria de segurança somente leitura,
complementar ao Windows Defender.
O que não é: antivírus; não remove/quarentena malware; limpeza,
otimização e reparos reais não estão habilitados nesta beta
(fluxos com fixtures e produção recusada).
Requisitos: Windows 10/11 64-bit, WebView2 Evergreen.
Pacote: ZIP portátil / instalador por usuário (sem admin).
SHA-256: <hash> (integridade do arquivo, não identidade do editor).
Assinatura: <não assinado — o SmartScreen pode avisar "editor
desconhecido"; não desative proteções para instalar> ou
<assinado por <publicador esperado>, com timestamp>.
Limitações conhecidas: <lista honesta da matriz REL-01>.
Remoção: <portátil/instalador, dados preservados>.
Licença e créditos: LICENSE / NOTICE / AUTHORS.
```

## 7. Decisão de assinatura Authenticode — preparada, não decidida

| Opção | Efeito prático | Custo/processo | Risco/limite |
|---|---|---|---|
| A. Beta não assinada, comunicação honesta | SmartScreen avisa "editor desconhecido", pode bloquear conforme política; hash SHA-256 publicado prova integridade | Zero custo de certificado; texto de aviso no README/notas (19A já faz) | Fricção de instalação; usuário pode desistir; nunca instruir desativar SmartScreen/Defender |
| B. Certificado OV (validação de organização) | Editor identificado; reputação SmartScreen construída com downloads/tempo, sem garantia imediata | Custo anual, validação de identidade, custódia da chave (HSM/token ou serviço), timestamp RFC 3161 | Chave vazada = revogação e perda de reputação; processo de assinatura vira etapa de release |
| C. Certificado EV / Azure Trusted Signing | Reputação SmartScreen mais rápida (EV) ou assinatura gerenciada em nuvem | Custo maior/elegibilidade regional a confirmar; custódia delegada | Dependência de provedor; elegibilidade e preço mudam — confirmar antes de decidir |

Regras em qualquer opção: assinar é gate expresso do mantenedor;
assinatura prova origem/integridade do binário assinado, **não** que o
software é seguro; publicador esperado deve ser declarado no README e
conferido pelo usuário; chave privada nunca no repositório/CI sem
proteção e aprovação; timestamp para a assinatura sobreviver ao
certificado; instalador e executável assinados de forma coerente.
Leitura preparada: para beta open source inicial, a opção A é viável e
honesta se comunicada; B/C fazem sentido quando houver distribuição
ampla ou exigência corporativa. A escolha é do mantenedor.

## 8. Não executado / pendências

- Incorporado à cópia como esta evidência e
  `docs/README_BETA_RASCUNHO.md` (rascunho marcado "não publicar", não
  substitui o README histórico); não publicados: README beta,
  CONTRIBUTING/SECURITY, proteção de branch/tag/CI, pacote candidato.
- Não criados: LICENSE/NOTICE (SEC-01A + escolha do mantenedor).
- Não decidido: assinatura (opções A/B/C acima), versão pública,
  licença, legado no pacote (recomendação 20B: fora).
- Pendências canônicas herdadas: validação Windows integral na base
  exata, varredura definitiva do histórico, SBOM/avisos no pacote real,
  proveniência de ativos, marca/URL.
- Homologação visual/funcional não executada (20D).
