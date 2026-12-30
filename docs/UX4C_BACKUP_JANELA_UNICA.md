# UX-4c — Backup integrado na janela única (atrás de flag)

Estado: contrato de apresentação preparado, **desligada por padrão**, sem
mudança de comportamento e sem página virando padrão antes de homologação
interativa (teclado, Narrator, temas claro/escuro/alto contraste,
1280×800 e 820×600, DPI 100–200%). Os botões antigos de backup
permanecem como rollback por um ciclo, com a mesma regra de negócio nas
duas apresentações. Atualizações seguem UX-4d; nada volta para um
depósito.

## Escopo

A página `backup` (Backup) integra à janela principal as ações já
existentes de proteção ransomware, nenhuma regra nova:

| Ação | Contrato |
|---|---|
| Criar backup local | pasta por seletor nativo, snapshot versionado com manifesto SHA-256, limites atuais (512 arquivos, profundidade 8, 256 MiB por arquivo, 2 GiB no total, manter 5 snapshots) |
| Criar backup externo | destino por seletor nativo, subpasta dedicada, destino aninhado na pasta protegida recusado, mesmo disco declarado antes do consentimento |
| Verificar alterações | somente leitura contra o último snapshot; alteração em massa, extensão suspeita e nota de resgate declarados como sinais, nunca como certeza |
| Restaurar último (local/externo) | consentimento nativo quantificado, padrão seguro, arquivos atuais diferentes preservados antes de substituir, nada é excluído na restauração |

Uma ação principal por etapa, no máximo 3 cliques até a ação e 5 até o
consentimento. A página pede; o host seleciona, prepara o plano,
recalcula o resumo exato e executa pelas mesmas regras e controladores
atuais. Originais nunca são modificados por backup ou verificação e
nada é enviado para fora da máquina.

## Contrato de segurança

- O renderer nunca autoriza: nenhum caminho, nome de snapshot, entrada
  de manifesto, hash, script, comando, argumento ou flag "confirmado"
  vem da página; pasta protegida e destino externo vêm de seletores
  nativos e versões só por IDs opacos emitidos pelo host, de uso único
  e com expiração. Nome e caminho exibidos são detalhe formatado pelo
  host, nunca entrada.
- **Consentimento sempre nativo** para criar backup e para restaurar,
  com resumo quantificado recalculado pelo host e padrão seguro
  (Enter nunca confirma). Criar exige consentimento porque a retenção
  apaga snapshots antigos nossos além dos 5 mantidos — o resumo declara
  quantos seriam apagados; restaurar declara arquivos/bytes, idade da
  versão e que os atuais diferentes serão preservados. Verificar
  alterações é somente leitura e não exige consentimento. Nenhuma ação
  desta superfície eleva; UAC só onde o fluxo atual já exige, fora
  desta página.
- Estado honesto: snapshot existir não é proteção garantida. **Atual**
  só para snapshot completo, verificado e com idade conhecida coletado
  pelo host; parcial/truncado, não verificado, idade desconhecida ou
  sem backup é declarado como tal, nunca promovido pela página.
  Destino externo no mesmo disco não protege contra falha desse disco
  nem contra ransomware que o alcance — a página diz isso antes do
  consentimento. Truncamento declarado com contagens: arquivo além do
  limite não está no backup, nunca exibido como protegido.
- DESK-65: a restauração pode escolher a versão (local ou externa)
  por id opaco emitido pelo host, parcial declarada como parcial;
  retenção mantém 5 versões completas + a parcial mais recente, e
  versão parcial nunca apaga uma completa. O manifesto é registro de
  checksum, não autenticação — um atacante no mesmo usuário poderia
  alterar backup e manifesto juntos, e a página nunca afirma o
  contrário.
- Preparar → consentimento nativo → executar é one-shot: confirmação
  pendente de uso único, expirável e vinculada a geração+digest; troca
  de página/seleção ou expiração invalida; seleção restaurada nunca
  restaura autorização.
- Resultado estruturado honesto: parcial/recusado/cancelado declarados
  com contagens e motivo, sem `ex.Message` cru e sem sucesso por
  ausência de erro.
- Navegar não cancela snapshot ou restauração em andamento;
  cancelamento idempotente.
- Flag `SENTINELCORE_UX_JANELA_UNICA` por página habilita só
  apresentação; nunca relaxa consentimento, validação ou autorização.

## Critérios de fechamento

Validação Windows 5/5 na base exata, capturas antes/depois nos temas e
resoluções acima, foco/aria conferidos, consentimento nativo provado
com resumo exato (criar local/externo inclusive retenção e mesmo
disco, restaurar inclusive preservação dos atuais, padrão seguro),
estado Atual/Parcial/Sem backup provado com truncado e idade
desconhecida, revisão cruzada sem bloqueador. Sem isso, UX-4c não
integra na main nem vira padrão. Push/merge somente após revisão
cruzada sem bloqueador.
