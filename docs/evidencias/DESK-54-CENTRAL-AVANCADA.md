# DESK-54 — Central avançada completa e efetiva

Base: RC3 `ef15c6e`. Objetivo: completar e fortalecer as opções
existentes com UX simples, ação primeiro e limites honestos.

## Entregue no código

- Limpeza profunda do usuário: recursiva, somente raízes fechadas de
  caches conhecidos (Chrome/Edge/Brave/Firefox somente fechados,
  Teams/Discord/Slack/VS Code/Spotify/Adobe, npm/pip/NuGet/Gradle/Yarn,
  Temp/logs antigos), estimativa e seleção por categoria, progresso,
  cancelamento, até 5.000 arquivos/4 GiB por sessão, quarentena
  reversível com manifesto e Desfazer. Executáveis/scripts e arquivos
  recentes nunca são candidatos.
- Limpeza do sistema separada com confirmação e UAC: Temp do Windows,
  cache do Windows Update, Delivery Optimization, logs CBS/DISM, WER e
  minidumps antigos para quarentena em ProgramData, com Desfazer.
  Lixeira e Windows.old são somente relatório nesta tela.
- Espaço: analisador somente revisão de maiores arquivos/pastas e
  duplicados exatos por tamanho + SHA-256, com limites declarados.
  Quarentena no mesmo volume não libera espaço até exclusão
  permanente; retenção de 30+ dias é explícita e consentida.
- Inicialização inteligente: HKCU/HKLM Run, pastas Inicializar, tarefas
  e serviços automáticos em inventário somente leitura onde sensível;
  publicador local quando derivável, categoria, impacto estimado e
  recomendação explicada. Segurança, drivers e sincronização/backup são
  protegidos. Desativação reversível continua só HKCU pelo fluxo
  existente; atraso global do Explorer é opcional e reversível.
- Diagnóstico/auditoria somente leitura com cobertura por item:
  discos/SSD, temperatura/desgaste quando expostos, bateria,
  dispositivos com erro, update/reinício pendente, firewall, UAC,
  SMBv1, RDP, compartilhamentos, administradores locais, extensões de
  navegador e autoruns clássicos. Desconhecido nunca é saudável.
- Reparos guiados de catálogo fechado: DNS, horário, Store, SFC, DISM
  Check/Restore, cache do Windows Update com backup datado, Winsock/
  TCP-IP e fila de impressão com backup datado. Confirmação por item,
  UAC só no item elevado, log local e código de saída; concluir não
  prova correção.
- Antivírus: menu do Explorador para arquivo/pasta (HKCU, removível),
  exclusões por hash (preferida) ou caminho com expiração de 30 dias e
  registro local, inspeção ZIP limitada sem extrair, extensões de risco
  ampliadas, pasta até 2.048 arquivos e sistema até 20.000 arquivos/
  500.000 entradas/8 GiB com truncamento declarado, agendamento
  diário/semanal para pasta ou sistema somente relatório.
- Visual: identidade fosca própria registrada no roadmap e executada —
  superfícies sólidas grafite/papel quente, sem gradiente azul-petróleo,
  feixes/low-poly/glass/glow neon, acento âmbar só como assinatura,
  raios variados, logo placa de canto cortado + escudo + núcleo (sem
  hexágono/olho), ações rápidas em linguagem simples, hierarquia
  tipográfica consistente e tema claro quente com contraste reforçado.

## Limites

Não é antivírus completo nem substitui o Defender; tempo real não
intercepta execução. Feed assinado continua pequeno. Reparos de rede e
imagem do Windows podem exigir reinício e têm avisos próprios.
Exclusão por caminho pode esconder malware colocado na pasta; hash é a
opção preferida. Homologação visual e validação Windows integral são
evidências separadas deste documento.

## Validação e homologação visual

- Windows integral não elevado no notebook: 5/5 etapas aprovadas
  (Python 684, build desktop, reprodutibilidade, ServiceLab e C#
  1.140; total 1.824 testes nas etapas aprovadas). Relatório
  preservado fora do repositório: `validacao-desk54.json`, 75.994
  bytes, SHA-256
  `461cc56eb4dd294d4431d7c9623030af1100c1197da72c8cb295da1d6b7fb100`.
- Homologação visual interativa não elevada: 28/28 passos, dashboard
  escuro 1280×800/1024×720/820×600, Central avançada aberta com as
  sete seções presentes, configurações e dashboard em tema claro,
  retorno ao escuro e fechamento normal. Nenhuma limpeza, reparo,
  quarentena ou ação destrutiva foi executada para as capturas.
  Resultado preservado fora do repositório: `homolog54/resultado.json`,
  SHA-256
  `928843891a5b38fd8e49145514d5610484b6bf91e20c440fc97d9b73396467d2`;
  seis capturas com hashes no próprio resultado.
- Inspeção das capturas confirmou superfícies sólidas foscas, sem
  gradiente/feixes/glass/glow neon, ações rápidas legíveis e tema
  claro quente. Isso não homologa cada ação real nem SmartScreen.
