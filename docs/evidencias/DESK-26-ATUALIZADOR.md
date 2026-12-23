# DESK-26 — Atualizador real via GitHub Releases

Data: 23/12/2026. Autorização: Dev ("pode continuar então") após
recomendação do atualizador real como próximo passo.

## Escopo
- Botão "Verificar atualizações…" em Configurações abre janela nativa;
  nada roda ao abrir nem em segundo plano.
- Consentimento em duas etapas: (1) consultar a lista pública de
  releases de `JoaoL0pez/SentinelCore` na API do GitHub; (2) se houver
  versão estritamente maior, baixar o instalador oficial, conferir
  tamanho e SHA-256 contra `SHA256SUMS.txt` e o digest do asset da
  própria release, e só então abrir o instalador.
- Sem downgrade nem reinstalação da mesma versão; rascunhos ignorados;
  URL de download fora do repositório oficial recusada; divergência de
  hash/tamanho apaga o parcial e nada é executado.
- Versão instalada lida do `MANIFESTO.json` do pacote
  (`public_version`) ou da versão informacional beta do build de
  release; build de desenvolvimento não é versão pública.
- Sem token, sem telemetria, TLS do sistema, host final de download
  restrito a github.com/*.githubusercontent.com.
- Instalador segue não assinado (SmartScreen declarado na janela).

## Limites
- Assinatura Authenticode e manifesto assinado com chave própria
  seguem pendentes; a confiança é origem oficial + SHA-256 da release.
- Atualização aplicada fecha o aplicativo e abre o instalador
  interativo por usuário (sem elevação).
