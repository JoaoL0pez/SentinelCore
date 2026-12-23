# DESK-20A — Auditoria de direitos, licenciamento e proveniência

**Estado:** auditoria documental por leitura. Sem escolha de licença, sem
LICENSE/NOTICE criados, sem publicação, sem push. A escolha Apache-2.0 vs
GPL-3.0 é gate do mantenedor (Dev); este documento só prepara a decisão.
Base declarada: cópia `work-desk14` pós-DESK-20-FIX1 (snapshot local
`7641da3`, candidata não formalizada, não validada integralmente no
Windows). Plano: `AUDITORIA_PLANO.md` §20A; registro vigente:
`AUTHORS.md` (provisório) e `docs/PUBLICACAO_GITHUB.md` (SEC-01A/B).

## 1. Matriz por componente

| Componente | Origem / titular declarado | Licença/termos na cópia | Evidência | Ação |
|---|---|---|---|---|
| Otimizador Empresarial (código herdado) | PedroJcodificador (GitHub declarado em AUTHORS.md) | **Nenhuma** — sem LICENSE do projeto anterior na cópia | AUTHORS.md, registro provisório | **Bloqueador:** confirmar licença do repositório de origem na versão efetivamente usada ou obter autorização escrita; sem isso, não publicar fonte nem binário derivado |
| StationCare Enterprise (motor/legado `src/`, `StationCare.ps1`, BATs) | Davi de Souza Freitas, conforme README recebido | **Nenhuma** — sem LICENSE na cópia | AUTHORS.md | **Bloqueador:** idem; preservar nomes físicos/avisos até decisão |
| SentinelCore (evolução DESK-*, desktop) | João Victor Lopes, mantenedor proposto | Nenhuma adotada | AUTHORS.md; PUBLICACAO_GITHUB SEC-01B | Decisão do mantenedor após direitos herdados resolvidos |
| Contribuições assistidas por IA (Muses) | Sessões registradas nas evidências | Sem cessão formal registrada | docs/evidencias/* | Registrar regra de contribuição (DCO/CLA leve ou declaração no CONTRIBUTING) antes de aceitar PRs externos |
| Microsoft.Web.WebView2 1.0.4314.35 (desktop) | Microsoft, NuGet | Termos Microsoft do SDK/runtime WebView2 | Plano §2.2; csproj | Preservar avisos; runtime é pré-requisito do usuário final, declarar no README |
| System.Management 10.0.15 (desktop/ReadTests/ServiceLab) | Microsoft/.NET, NuGet | MIT (ecossistema .NET) — **conferir no pacote resolvido** | Plano §2.2 | Incluir LICENSE/THIRD-PARTY-NOTICES do publish autocontido; inventariar transitivas (20B/SBOM) |
| Runtime .NET autocontido (se empacotado) | Microsoft | MIT + avisos de terceiros | Plano §2.2 | Preservar LICENSE/THIRD-PARTY-NOTICES no ZIP/instalador; conferir no pacote real (20C) |
| Inno Setup (ferramenta de build do instalador DESK-19) | Jordan Russell / Martijn Laan | Licença própria permissiva da ferramenta | Plano §20A | Ferramenta de build não contamina o produto; registrar versão usada e preservar aviso se redistribuir o compilador (não previsto) |
| Ícone/PNG do desktop (`Assets/`) | **Sem proveniência registrada** | Desconhecida | Plano §2.3 | Registrar origem/autor ou substituir por ativo próprio antes da beta |
| Capturas `docs/img/` (7) | Dados de demonstração declarados | Sem registro de direitos | Plano §2.3 | Confirmar que só contêm dados fictícios e autoria própria, ou refazer |
| Fontes tipográficas | Nenhuma fonte empacotada identificada na leitura | — | Inventário do plano | Confirmar no SBOM 20B; se houver, registrar licença (ex.: OFL) |
| Marca/nome "SentinelCore" | Identidade escolhida (AGENTS.md) | Disponibilidade **não verificada** | AUTHORS.md | Verificar disponibilidade (INPI/GitHub/nuget) antes de divulgar; não é aconselhamento jurídico |

## 2. Bloqueadores explícitos

1. **SEC-01A (principal):** sem LICENSE dos projetos anteriores e sem
   autorização comprovada, não se cria licença unilateral sobre código de
   terceiros e não se publica fonte nem binário. Caminhos lícitos, em
   ordem de preferência: (a) confirmar licença permissiva/copyleft no
   repositório de origem e cumprir seus termos; (b) autorização escrita
   dos titulares para relicenciar; (c) substituir/remover o código herdado
   e publicar só o código novo; (d) manter privado.
2. Ativos (ícone/capturas) sem proveniência: substituir ou documentar.
3. Dependências transitivas e avisos do publish ainda não conferidos no
   pacote real (20B/20C); SDK não fixado (`global.json`/lockfile ausentes).
4. Marca não verificada; URL canônica e créditos a confirmar com o
   mantenedor (perfil `JoaoL0pez` declarado em PUBLICACAO_GITHUB,
   repositório privado, sem autorização de push).

## 3. Decisão preparada para o mantenedor: Apache-2.0 vs GPL-3.0

Pré-condição comum: só vale para o que o mantenedor tem direito de
licenciar; código herdado entra nos termos da licença/autorização de
origem, que pode **impor** a escolha (ex.: origem GPL ⇒ derivado GPL).

| Critério | Apache-2.0 (permissiva) | GPL-3.0 (copyleft) |
|---|---|---|
| Uso comercial por terceiros | Sim | Sim |
| Derivados fechados/proprietários | **Permitidos** (com avisos/NOTICE) | **Não** para derivados distribuídos abrangidos: fonte correspondente obrigatória |
| Créditos/NOTICE | Preservar avisos; NOTICE se existir (§4) | Preservar avisos e texto da licença |
| Patentes | Concessão expressa + retaliação (§3) | Concessão expressa (§11) |
| Compatibilidade | Código Apache pode entrar em projeto GPL-3.0; inverso não | Absorve Apache-2.0/MIT; incompatível com permissivas que exijam termos extras |
| Adoção corporativa | Maior (sem obrigação de abrir derivados) | Menor onde há política anti-copyleft |
| Controle sobre forks | Nenhum além de marca/avisos | Abertura obrigatória dos derivados distribuídos; forks continuam permitidos |
| Irreversibilidade | Cópias já distribuídas mantêm a licença; fechar depois não recolhe | Idem |

Leitura preparada (não decisão): a preferência preliminar registrada em
03/12/2026 (uso/adaptação/aperfeiçoamento pela comunidade, créditos
preservados, Apache-2.0 preferida para avaliação) aponta para
**Apache-2.0**, se os direitos herdados permitirem e se derivados fechados
forem aceitáveis. **GPL-3.0** é a escolha se a abertura obrigatória de
derivados distribuídos for requisito. Em ambos: uso comercial permitido,
forks permitidos, nenhuma trava anti-fork/DRM/telemetria para impor
atribuição (PUBLICACAO_GITHUB), e a decisão é irreversível para cópias já
distribuídas.

**Pergunta única ao mantenedor (gate):** resolvidos os direitos herdados,
Apache-2.0 ou GPL-3.0? Até a resposta: nenhum LICENSE/NOTICE criado,
nenhuma publicação.

## 4. Não executado / limites desta auditoria

- Leitura documental apenas; nenhuma verificação externa (repositórios de
  origem, INPI, NuGet) foi feita nesta etapa — são os próximos passos de
  evidência, com registro de URL/data/hash do texto da licença encontrado.
- Não é parecer jurídico; titularidade de empregador e marca exigem
  confirmação do mantenedor/assessoria se houver dúvida.
- Incorporada à cópia com teste de fronteira; testes Linux executados
  nesta entrega (contagem na nota DESK-20A_ENTREGA.md); previsão Windows
  1.958 testes/31 etapas (325 PowerShell + 712 Python + 921 C#) —
  previsão, não resultado; validação Windows não executada.
