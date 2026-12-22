# DESK-19A — ZIP portátil local endurecido (candidato)

Base: cópia pós-18D (snapshot local 265c386, candidata não formalizada, não
validada no Windows). Endurece `tools/package_desktop_private.py`: diretórios
em lista fechada (raiz, runtimes/win-x64/native, satélites de cultura),
colisão com arquivos gerados recusada, `MANIFESTO.json` com inventário
fechado caminho/tamanho/SHA-256 por arquivo (autoexclusão declarada),
`LEIA-ME.txt` uso/remoção/SmartScreen honesto, WebView2 Evergreen declarado
como pré-requisito externo não baixado/instalado/verificado, ZIP reproduzível
(data fixa) e verificação pós-escrita do manifesto contra os bytes do ZIP.
Relatório inclui inventário, contagens e declaração WebView2. Sem publicar,
assinar, baixar, instalar ou rede; restore/publish continua exigindo
autorização explícita e Windows/SDK .NET 10.

Testes Linux reais: módulo do empacotador 13/13 (3 novos: manifesto
fechado/hashes/WebView2, reprodutibilidade apesar de mtime, diretório
inesperado/colisão gerada recusados). Suíte Python completa e build --check
na nota de entrega. Não executado: publish real win-x64, execução do ZIP em
pasta descartável sem SDK/admin/rede, validação Windows integral e
homologação visual/funcional. Previsão Windows na nota de entrega.
