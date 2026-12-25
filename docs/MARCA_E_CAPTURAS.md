# Marca, ícone e capturas — proveniência e limites

Registro DESK-22-MARCA, sobre a base canônica `65b4030`. Este documento não
verifica disponibilidade/registro da marca SentinelCore, não concede direitos
sobre material herdado e não autoriza publicação (item 9 fechado).

## Ícone/marca atual

| Arquivo | Bytes | SHA-256 |
|---|---:|---|
| `desktop/SentinelCore.Desktop/Assets/sentinelcore.svg` | 446 | `c17e903c70df004ae3e1ee4fb2fa9c7d8750d78e271a0d436fbe825b712f2a04` |
| `desktop/SentinelCore.Desktop/Assets/sentinelcore.png` | 2.633 | `b5680de0520f524a0ec38b3fbd4587ec1769cc52315d07e13e4e8b6f68767ba0` |
| `desktop/SentinelCore.Desktop/Assets/sentinelcore.ico` | 17.641 | `50a26450269b59658396291fe448e278728f04af797716dc62fbe46c25e35cec` |

- A matriz DESK-54 é o SVG local de geometria fechada (placa fosca de canto cortado, escudo, núcleo e barra de assinatura âmbar em quatro caminhos,
  sem script, metadados, fonte ou referência remota), incorporado ao painel
  com o nome SentinelCore adjacente em texto.
- PNG 256×256 e ICO 16/24/32/48/64/128/256 foram rasterizados no DESK-54 com
  Pillow, sem dependência de build/runtime, conforme
  `docs/LAYOUT_DESKTOP.md` (DESK-06D).
- WPF e `ApplicationIcon` usam o mesmo ICO; testes de fronteira conferem
  geometria, tamanhos e referências. Aceite visual da marca 7/7 foi declarado
  no histórico do projeto; isso não é verificação de marca registrada.
- O PNG não contém chunks de texto nem EXIF. Disponibilidade do nome/marca,
  semelhança com marcas de terceiros e registro continuam não verificados.

## Capturas históricas `docs/img/`

As sete PNGs 1440×900 são do painel legado StationCare, com dados declarados
de demonstração no README histórico. Inspeção visual em 23/12/2026 confirmou
nome StationCare, estação fictícia de demonstração, índice de saúde,
correções automáticas, limpeza/inicialização gerenciável e configurações
empresariais/agendamento. Não contêm chunks de texto nem EXIF, mas:

1. não representam a interface nem o escopo somente leitura da beta atual;
2. exibem alegações/ações que a beta não entrega;
3. a autoria/direitos das capturas não têm registro suficiente para tratá-las
   como material público do SentinelCore.

Disposição: quarentena documental até o DESK-51, quando a auditoria de
proveniência confirmou cópia exata do repositório de origem e os arquivos
foram removidos do HEAD. Remover do HEAD não apaga o histórico Git nem
resolve direitos sobre o material histórico. Registro dos hashes removidos:

| Arquivo | Bytes | SHA-256 |
|---|---:|---|
| `docs/img/01-visao-geral.png` | 235.756 | `a92ff2970e58e6740e7d06384337c14284f5fd6a7dbd19319a1c2e0a9726bd01` |
| `docs/img/02-execucao-ao-vivo.png` | 204.736 | `fb9846b97ce7a108e85ece17131b86b74e329cbb856a2888d94d195467a2d1d3` |
| `docs/img/03-diagnostico-resultado.png` | 214.517 | `c69d58b778f03bc28aad3c6e05326d75944f0b3b420b84de2c93c1c056730a96` |
| `docs/img/04-correcoes-automaticas.png` | 184.780 | `e2fd6bc59fc54b7a4e6624e4362d6496a04d0fefcf3a0f9d5c49d5dd91d3f748` |
| `docs/img/05-limpeza-simulacao.png` | 218.245 | `246b75aeef3b8e9db0dffa4fc8876ebac93cb8986086e07a870b8546fabb922a` |
| `docs/img/06-inicializacao.png` | 234.979 | `e4dc3b60d657e26e49183464e4d550539e611ca0f1481d5021e12284a72b9891` |
| `docs/img/07-configuracoes.png` | 205.511 | `750f28b4a2d952d2e94bb1082fbef37aa38437bdce586d1576ce3c94c560a32a` |

## Capturas atuais de homologação

Capturas DESK-22A/complementos são evidência interna de homologação e podem
mostrar estado real da máquina de teste. Não devem virar material público sem
sanitização e revisão. Capturas públicas futuras exigem dados sintéticos ou
sanitizados, textos honestos da beta somente leitura e registro de
proveniência/hash neste documento.
