# PROT-04F-CHECKPOINT — Avaliacao Authenticode e classificacao de confianca local

<!-- validacao:PROT-04F-CHECKPOINT -->
## Validacao registrada — PROT-04F-CHECKPOINT

**Data:** 2026-12-08\
**Estado:** 1325 testes e 5/5 criterios funcionais; integracao pendente\
**Branch e base antes do commit:** feature/assinatura-authenticode / 6de250ce074c69d75d3425b07684195965bbd559\
**Origem:** resultados declarados pelo mantenedor; esta ferramenta nao executa testes.

**Resultados:**

- PROT-04E/F: relatorio Windows UTC 2026-12-08T19:40:30.722267+00:00, SHA-256 dc132324c1f93db5ddf9ddeb07a7d83586f44b631e84a9392d33f6768b14ab91; branch feature/assinatura-authenticode, base 6de250ce074c69d75d3425b07684195965bbd559. 1325 testes (325 PowerShell, 576 Python, 424 C#), 31/31 etapas, 23 caminhos conferidos e consistentes, entradas estaveis, compilacao desktop sem erros/avisos. Mantenedor confirmou 5/5 criterios funcionais e enviou tres capturas de consultas benignas. Integracao pendente. PROT-04D integrado na main 6de250c segundo contexto Windows.
- Homologação 1/5: CONFIRMADO pelo mantenedor: A opção Authenticode aparece desmarcada por padrão e o TXT continua apresentando o SHA-256 corretamente.
- Homologação 2/5: CONFIRMADO pelo mantenedor: Ao ativar a opção para um TXT, o aplicativo informa formato fora do escopo.
- Homologação 3/5: CONFIRMADO pelo mantenedor: Um executável benigno com assinatura incorporada conhecida apresenta estado e código de avaliação.
- Homologação 4/5: CONFIRMADO pelo mantenedor: Um executável benigno conhecido como não assinado apresenta resultado coerente, sem classificação automática como malware.
- Homologação 5/5: CONFIRMADO pelo mantenedor: Alterar as entradas limpa o resultado anterior; as 14 regras, revisão passiva, temas, navegação, atualização e fechamento continuam funcionando.
- Captura SentinelCore.exe: 192000 bytes, SHA-256 d60611041e138acea874320a4e60e857579eca3e2fac504a1f742c669a1351af igual ao executavel do relatorio, assinatura nao localizada 0x800B0100.
- Captura notepad.exe: 360448 bytes, assinatura nao localizada 0x800B0100; existencia de assinatura por catalogo nao determinada, nao constitui falha nem prova de adulteracao.
- Captura chrome.exe: 4264600 bytes, aceita pela politica local do Windows 0x00000000; sem referencia SHA-256, sem verificacao atual de revogacao. Nao comprova publicador, cadeia independente ou assinatura incorporada por verificacao separada.
- sha256_tecnico 301dbdbcd44ff054aaed530a9a39a93645cc366902779b8e3d88e188a5d6869f; sha256_stationcare 56f444df92745d5395f824c772deed4467917f3ad5c72311a7b21d7e775986c0; sha256_desktop d60611041e138acea874320a4e60e857579eca3e2fac504a1f742c669a1351af; sha256_desktop_bundle 5d2241237a1cd72e4bae81ba9e32071808f0b299fcc6c89db147825503d194a2; sha256_service_lab_bundle ed64dda83321a1b8282b6c1f72918ffd08b9dd4c424f451646c564180f5fa662; sha256_entradas_depois 1890f248502b5a2f3058ca2bdc6bcf8069b3c156ba50beee490d59c0869a815e. SDK 10.0.404; builds reproduziveis aprovados no relatorio.
- Motor legado igual ao PROT-04D; homologacao funcional nao executada pelo runner, declarada separadamente.

**Pendencias e limites:**

- Escopo benigno: um arquivo local, EXE/DLL opt-in, 16 MiB, prazo cooperativo 20 s. WinVerifyTrust pode bloquear ate retornar; nao foi medido trafego do SO ou testado cancelamento real separadamente. Sem garantia de identidade contra corridas de caminho ou isolamento hostil.
- ADR-0009 permanece proposta. Sem revogacao atual, pesquisa explicita de catalogos, extracao de publicador/certificado, avaliacao independente de cadeia, timestamp individual ou todas as assinaturas. Aceite local nao e veredito de seguranca. Sem inteligencia ativa, comportamento real, perfis efetivos, quarentena, remediacao, VM ou distribuicao. Nenhuma nova medicao de CPU/RAM/I/O.
- Fingerprint tecnico da copia reconstruida d5b0c6953f0ae959a789e58ba4bb18dae6d2b4a885b59def456204cbc565aa22 difere do Windows; registrador deve conferir relatorio integral e bundles no Windows original. Hash do ServiceLab mudou desde PROT-04D sem fontes ServiceLab no diff; causa nao comprovada. Transferencia anterior permanece historica.

**Proxima acao:** Conferir manifesto e hashes no Windows original; integrar PROT-04F na main local sem push. Gerar ZIP e CONTEXTO_IA completos. Revisar extracao do publicador a partir do mesmo estado de confianca, vida util dos handles e dados de certificado, limites de revogacao, cadeia e catalogos; evoluir inteligencia apenas com fontes autorizadas e gates aplicaveis. Nao executar malware, remediacao, instalacao de servico ou testes privilegiados fora da VM autorizada.
<!-- /validacao:PROT-04F-CHECKPOINT -->
