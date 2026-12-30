# DESK-66 — Startup protegido e prova de ação de reparos (AUD-54/56/58)

Candidato, não publicado. Sem release.

## Startup (AUD-54)

- Catálogo protegido (segurança/autenticação, driver/hardware,
  sincronização/backup) deixa de ser só recomendação: item HKCU
  protegido **não é desativável** no SentinelCore. O plano marca
  `protegido-catalogo`, ação `nenhuma`, e a sessão recusa plano
  forjado que tente desativar protegido (defesa em profundidade),
  sem escrever nada.
- **Reabilitar** item protegido já desabilitado continua permitido.
- Impacto passa a ser rotulado "impacto por categoria (não medido)":
  é categoria heurística por nome/publicador, nunca medição.
- Limite declarado: a heurística por substring pode proteger item
  comum com nome parecido (falso positivo bloqueia desativar aqui;
  o usuário pode usar Configurações do Windows) e pode não reconhecer
  proteção com nome incomum. Não é garantia de que tudo que é
  essencial está protegido.

## Reparos guiados (AUD-56/58)

- Exit code 0 sozinho nunca é "concluído": o resultado fechado é
  - `verificado` — pós-condição barata confirmada pelo host
    (fila/cache movidos + serviço que estava ativo de volta rodando;
    ou veredito conhecido da própria ferramenta SFC/DISM CheckHealth
    em EN/PT-BR);
  - `concluido-sem-prova` — comando terminou, correção não provada
    (DNS, horário, Store, SFC/DISM sem frase conhecida);
    `network-reset` declara `aguarda-reinicio`;
  - `falhou` — exit ≠ 0, SFC declarou não conseguir reparar, ou
    pós-condição não confirmada (serviço não voltou, fila restou).
- Serviços (wuauserv/BITS/Spooler): parar e religar são conferidos
  (exit + estado `sc.exe` por código numérico, sem depender de
  idioma) e aguardados até 30 s. Serviço que não para **aborta antes
  de mover qualquer coisa**; serviço que não volta é falha declarada,
  nunca sucesso. A tentativa de religar acontece mesmo após falha.
- O helper elevado devolve a distinção pelo código de saída
  (0 verificado, 2 concluído sem prova, 1 falhou/recusado); o pai
  mapeia de volta sem presumir.
- Consentimentos, catálogo fechado e UAC por item inalterados.
  Nenhum reparo novo, nenhum comando arbitrário.

## Não executado / limites

- Nenhum reparo real executado nesta frente; prova é por fixture
  (mapeamento puro) + validação Windows não elevada do validador.
- Homologação interativa/elevada real segue pendente — roteiro de
  fixture descartável em `docs/HOMOLOGACAO_INTERATIVA_ELEVADA.md`,
  execução só com gate específico do mantenedor.
- Backup datado de SoftwareDistribution/PRINTERS sem retenção
  automática permanece (reversão manual declarada); retenção é
  frente separada.
