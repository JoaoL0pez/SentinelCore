# Marca, ícone e capturas — proveniência e limites

Registro DESK-22-MARCA, sobre a base canônica `65b4030`. Este documento não
verifica disponibilidade/registro da marca SentinelCore, não concede direitos
sobre material herdado e não autoriza publicação (item 9 fechado).

## Ícone/marca atual

| Arquivo | Bytes | SHA-256 |
|---|---:|---|
| `desktop/SentinelCore.Desktop/Assets/sentinelcore.svg` | 2.205 | `36afa5efc90852c312e9194d9b7f490fdfcb9c295ca36c776260a1ebda78a544` |
| `desktop/SentinelCore.Desktop/Assets/sentinelcore.png` | 37.637 | `cc5f8beb918a08cf7d46def11a838c1cfcd75bc6b8238d8641f2fa2c087247ac` |
| `desktop/SentinelCore.Desktop/Assets/sentinelcore.ico` | 68.634 | `ee61468fb93df70e5f3d2d4f8c1f29614cb468f4d7df95f5536ee159de67f27e` |
| `desktop/SentinelCore.Desktop/Assets/readme-claro.png` | 62.387 | `27b0a74dbc7278cdc9ca0d4c5d31e37dd4f9691b7a55c266ba1f583f00d03bcf` |
| `desktop/SentinelCore.Desktop/Assets/readme-escuro.png` | 92.933 | `25a307e7a8a14c8bd15d62921c06ad2d1b94d5b101a7cddec5df7a49d427af05` |

- Identidade orbital aprovada pelo mantenedor em 2026-12-28 a partir de
  referência própria dele ("quero identico a este"; "Aprovo tudo"): cubo
  isométrico facetado em hexágono ciano, diamante luminoso central e órbita
  turquesa. SVG local sem script nem referência remota, incorporado ao
  painel com o nome SentinelCore adjacente em texto e efeito vivo discreto
  (respiro do diamante, giro lento da órbita; respeita efeitos reduzidos,
  movimento reduzido e alto contraste).
- PNG 256×256, ICO 16/20/24/32/40/48/64/128/256 (simplificado sem órbita
  até 64 px) e lockups de README claro/escuro foram gerados vetorialmente
  fora do repositório e integrados com script endurecido e idempotente.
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
