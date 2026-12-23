# DESK-22-FIX2 — LICENSE/NOTICE no pacote final

Achado ao regenerar o pacote da base REL-01: o ZIP continha
`AVISOS-DE-TERCEIROS.txt`, `LEIA-ME.txt` e `MANIFESTO.json`, mas não
`LICENSE` nem `NOTICE`, apesar da Apache-2.0 aplicada no repositório.

Correção: o empacotador privado inclui `LICENSE` e `NOTICE` da raiz,
declara `license`/`notice` no manifesto fechado, recusa ausência, link ou
colisão com o publish e lista os três arquivos de aviso no relatório. O
LEIA-ME declara que LICENSE/NOTICE não autorizam distribuição pública das
porções herdadas antes da confirmação de direitos (SEC-01A).

Limites: pacote continua privado, não assinado e não publicado; item 9
fechado. Prova pendente: revalidação Windows e regeneração reprodutível do
pacote/instalador na nova base exata.
