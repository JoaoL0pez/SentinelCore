# UPD-02B / DESK-07A / DOC-05 — evidência de candidato

## Checkpoint DOC-05 — 09/12/2026

UPD-02B/DESK-07A/DOC-05: validação Windows 09/12/2026, 1452 testes (325 PowerShell, 615 Python, 512 C#), 31/31 etapas, compilação sem erros/avisos, 27 caminhos e entradas estáveis, sem bypass de processo; base 4498b3acb2783b0fa706cc411d9ba3720368f47b; SHA-256 do relatório 3dc46615b1c732483d7d01859594cc113cf6bf864c94ad7bfd460e3d3267adf2; 9/9 critérios de regressão e relatório/contexto declarados pelo mantenedor. DOC-05 homologado no fluxo; HTTPS e empacotador aprovados com fixtures, sem consulta ou pacote real; integração pendente. Ver `docs/evidencias/DOC-05-CHECKPOINT.md`. Registros de candidato abaixo são históricos; não equivalem a aprovação de rede ou distribuição real.

Base original recebida: SentinelCore_base_4498b3a.zip, comentário 4498b3acb2783b0fa706cc411d9ba3720368f47b, contexto Windows main limpa, UPD-02/03 integrado e manifesto 9/9. O repositório temporário Linux foi reconstruído do ZIP, não reproduz o histórico Git original nem os artefatos Windows.

## Escopo

- UPD-02B: configuração do handler HTTPS sem chamada real, composição limitada com respostas fictícias; sem UI de rede, download, instalação, credenciais ou trust anchor de produção. O transporte não autoriza execução. A garantia de timeout depende de I/O cooperativo; TLS, proxy, rate limit e paginação reais não homologados. Estado antirrollback durável permanece pendente.
- DESK-07A: preparador de pacote privado com publish autocontido x64 em cópia descartável, opt-in para restore, inventário limitado e verificação do ZIP e hash. Testes usam arquivos e processo fictícios; não há publish real, assinatura, instalador, teste de arquitetura dos binários ou Windows limpo. WebView2 é requisito externo. A seleção de nomes não equivale a auditoria de segurança, dependências ou licença.
- DOC-05: relatório integral único, contagem em memória para contexto; não alterar ou apagar arquivos resumidos anteriores nem manifestos históricos. Preservar a revisão de dados sensíveis e os bytes para SHA-256.

## Evidencia local Linux

Suite Python: 615/615 aprovados; build.py --check: BUILD_CHECK_OK; pscheck.py: delimitadores balanceados. C# preparado, nao compilado nem executado neste ambiente. Previsao Windows: 1452 testes (325 PowerShell, 615 Python, 512 C#) e 31 etapas tecnicas, condicionada a execucao efetiva.

## Gates e aceite Windows pendente

1. Executar validação consolidada na branch de candidato; ledger inclui 8 novos testes C# de HTTPS com respostas falsas. Nenhum teste deve consultar GitHub, instalar runtime, executar atualização, elevar privilégios ou realizar manutenção.
2. Conferir `validacao.json` integral atualizado (schema 2, logs, SHA-256), ausência de novo `validacao_resumo.json` ou data/hash inalterados se já existir.
3. Conferir `python tools/gerar_contexto_ia.py --modo resumido` e contexto por tarefa UPD-02; contagens e reconhecimento do merge anterior. Regressão desktop: cenários offline de atualização, temas, diagnóstico/14 regras, inspeções e fechamento.
4. Não executar `package_desktop_private.py --permitir-restore` antes da revisão/autorização própria. Sem publicação, push ou remediação. REL-01 continua com manutenção elegível, instalador, recuperação, confiança persistente, direitos e homologação obrigatórios.

Aprovação automatizada e declarações funcionais serão registradas separadamente no checkpoint, sem inferir homologação de rede ou distribuição a partir dos testes de fixture.
