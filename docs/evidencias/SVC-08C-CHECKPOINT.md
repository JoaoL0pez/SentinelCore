# SVC-08C-CHECKPOINT — Integridade e transferencia privada do ServiceLab

<!-- validacao:SVC-08C-CHECKPOINT -->
## Validacao registrada — SVC-08C-CHECKPOINT

**Data:** 2026-12-08\
**Estado:** Validacao tecnica Windows e verificacao independente do ZIP aprovadas; integracao Git pendente\
**Branch e base antes do commit:** feature/integracao-servico / e1f7c00c325c13fea6123d5cb23de4353d6146eb\
**Origem:** resultados declarados pelo mantenedor; esta ferramenta nao executa testes.

**Resultados:**

- Relatorio Windows UTC 2026-12-08T17:36:42.891047+00:00, SHA-256 d4703eee7d31c5359d842df84f4917d11c3095f91274811ceac1863385a25e8e: 1257 testes (325 PowerShell, 532 Python, 400 C#), 31/31 etapas aprovadas, 24 arquivos consistentes, entradas estaveis, build desktop sem avisos/erros; SDK 10.0.404. 27 testes adicionais desde SVC-05J.
- ZIP recebido e verificado independentemente com tools/service_lab_transfer.py verify: SERVICE_LAB_TRANSFER_OK, nove arquivos, CRC sem erro, manifesto vinculado ao relatorio e bundle; SHA-256 ZIP 0b900611e90f1fb1faff19b84f96066350479aa52f645770b00d6cd20b09d60b; bundle c43b439ba2874d9e14cb7e588197dff0141d9f6c2c704088c34246d05cc10894. Sem extracao ou execucao de binarios nesta verificacao.
- SHA-256 tecnico 61ca03910a385e58d330c2c952fa0cf940f5f6dadf7851b27ac94e0ed43de6f0; entradas 42951d59ac9e75f3fbb3cbcecafa2a192814b095c221c1c77ab4958389833358.
- Motor 56f444df92745d5395f824c772deed4467917f3ad5c72311a7b21d7e775986c0; apphost desktop 206c08d7eb59ea94886d76eb39b1926b38f1481e6ddb4bb88daffbe0246f9fb4; bundle desktop cd73a1071cbb8a59ed7f9aa07efd3ff4da6af6c9af7fdf6b7717de9016938809. Iguais ao SVC-01H/08A.
- SVC-01H/08A: 1242 testes e 31 etapas; SVC-08B/C: 1257 testes e 31 etapas; nao somar totais.

**Pendencias e limites:**

- Aprovacao restrita a build, testes e transferencia privada. Sem nova homologacao funcional, WMI real, LocalService, sessao 0, IPC de producao, ACL protegida, SCM, remediacao, assinatura ou publicacao. SVC-G02 a G07 permanecem abertos.
- Verificacao de ZIP nao comprova autenticidade ou seguranca de implantacao; extracao manual na VM e verify-extracted ainda nao realizados.
- Reproducibilidade avaliada no escopo de cada build; hashes isolados variam entre execucoes, sem causa confirmada.
- Copia reconstruida tem HEAD e fingerprint distintos do Windows; validar relatorio original com registrador na estacao.

**Proxima acao:** Registrar manifesto no Windows original, revisar diff e integrar na main local sem push. Preservar ZIP e hashes independentes. Retomar SVC-02G/H somente em VM isolada autorizada com snapshot e conta padrao; demais gates permanecem obrigatorios. Nenhum novo teste privilegiado na estacao.
<!-- /validacao:SVC-08C-CHECKPOINT -->
