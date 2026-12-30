# Homologação interativa/elevada — roteiro de fixture descartável

Preparação somente. **Nenhuma execução real autorizada por este
documento.** Executar exige gate específico do mantenedor nomeando
máquina, contas descartáveis e janela. Sem arquivos pessoais como
alvo, sem conta real de usuário comum/admin do mantenedor.

## Objetivo

Provar o que fixture não elevada não prova:
1. Janela única interativa: foco/teclado, alto contraste ao vivo,
   Narrator, DPI 100/150/200, temas, texto grande, movimento
   reduzido, 1280×800 e 820×600.
2. Elevado real (QA-009): usuário comum + admin distinto + UAC —
   quarentena de sistema/Desfazer (junction recusada com ACL/dono do
   alvo intactos, árvore plantada recusada sem adoção/mutação, sessão
   schema2 legítima restaura, legada/parcial honestas), expurgo
   elevado DESK-64, reparos elevados DESK-66 (serviço não para →
   nada movido; serviço não volta → falha declarada).

## Fixture (descartável, criada só no gate)

- VM ou máquina de teste restaurável (snapshot antes), Windows
  10/11 declarado, sem dados pessoais.
- Conta comum descartável `SC-Homolog-User` e admin distinto
  descartável `SC-Homolog-Admin`, senhas só no cofre do mantenedor,
  removidas ao fim com perfil.
- Build candidato identificado por commit/tree/hash do instalador;
  nunca a versão de uso diário do mantenedor.
- Rede desligada salvo onde o caso exige; nenhum segredo em log.

## Roteiro interativo (sem elevação)

Para cada página da janela única (flag ligada só na fixture):
- [ ] Tab/Shift+Tab percorre ações na ordem visual, foco visível,
      Esc fecha detalhe sem cancelar operação nem mudar consentimento.
- [ ] Narrator anuncia página, ação principal, progresso início/fim
      e resultado (verificado × concluído sem prova × falhou).
- [ ] Alto contraste ao vivo: sem LED competindo, texto/bordas do
      sistema, anel sem cor como único sinal.
- [ ] DPI 100/150/200 e 820×600: sem corte de ação principal.
- [ ] Tema claro/escuro, texto grande, movimento reduzido: anel e
      logo param; progresso continua honesto X/14.
- Evidência: captura por estado + nota do observador; captura não é
  homologação sozinha.

## Roteiro elevado (UAC, contas descartáveis)

- [ ] Limpeza de sistema com item fixture conhecido → quarentena
      ProgramData com ACL exata; Desfazer com admin distinto restaura.
- [ ] Junction plantada em cada nível da árvore → recusa, alvo com
      ACL/dono/conteúdo intactos (hash antes/depois).
- [ ] Árvore pré-plantada por usuário comum → recusa sem adoção nem
      mutação.
- [ ] Sessão legada sem hash → Desfazer elevado recusado; expurgo
      elevado apaga só o verificado, parcial preserva manifesto.
- [ ] Reparo fila de impressão com trabalho fixture: Spooler para,
      move, religa, resultado `verificado`; repetir com Spooler
      impedido de parar → nada movido, `falhou`.
- [ ] Cancelar UAC → estado recusado honesto, nada executado.
- Evidência: console/JSON do validador, hashes antes/depois, SDDL
  da árvore, sem hostname/usuário real nos artefatos publicados.

## Abort/rollback

- Qualquer divergência de ACL/dono/hash: parar, preservar evidência,
  restaurar snapshot da fixture; não "corrigir na mão" para passar.
- Fim: remover contas/perfis descartáveis, conferir remoção, apagar
  fixture; registrar o que não foi executado.

## Critério de saída

Flag da janela única só vira padrão e operação elevada só é
declarada homologada com este roteiro executado e evidência
revisada sem bloqueador. Até lá: integrado ≠ validado ≠ homologado.
