# DESK-25-FIX1 — Dependentes de serviço

Data: 23/12/2026.

## Bug
`StopOne`/`StartOne` de dependentes em execução (ex.: PrintNotify
dependente do Spooler) passavam pela trava de catálogo fechado
(`CheckName`: só Spooler/Audiosrv) e lançavam `ArgumentException`;
reiniciar/parar serviço com dependente em execução falhava antes de
agir. Além disso, falha de enumeração de dependentes podia ser lida
como "nenhum dependente" e dependências duplicadas do WMI tornavam o
item inelegível.

## Correção
- Serviço principal continua restrito ao catálogo fechado; helper
  elevado continua aceitando só Spooler/Audiosrv e ação fechada.
- Dependentes só vêm de `EnumDependentServices` sobre o serviço do
  catálogo, com guarda de formato do nome retornado pelo SCM,
  deduplicação e exclusão do próprio serviço.
- Erro de enumeração diferente de ERROR_MORE_DATA (234) propaga como
  falha, nunca como ausência de dependentes.
- Falha no meio de parar/reiniciar tenta rollback: religar o serviço
  principal (se parado) e os dependentes já parados.
- Coleta WMI de dependentes deduplica e marca desconhecido quando uma
  linha do serviço não pode ser interpretada.
- Ledger DESK-25 de 8 para 9 casos.

## Prova
Validação Windows integral e teste real descartável (HKCU/serviços,
sem arquivos pessoais) no notebook são a prova deste corretivo.
