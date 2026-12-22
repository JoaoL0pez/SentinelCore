# PROT-04H-CHECKPOINT — Metadados do primeiro signatario Authenticode

<!-- validacao:PROT-04H-CHECKPOINT -->
## Validacao registrada — PROT-04H-CHECKPOINT

**Data:** 2026-12-08\
**Estado:** 1333 testes e 5/5 criterios funcionais confirmados; integracao pendente\
**Branch e base antes do commit:** feature/certificado-signatario / a5710a4971001234fe3b72ed7af71ec0ab5e8bba\
**Origem:** resultados declarados pelo mantenedor; esta ferramenta nao executa testes.

**Resultados:**

- PROT-04G/H: PROT-04F integrado na main a5710a4 conforme contexto Windows; relatorio Windows UTC 2026-12-08T20:04:36.074358+00:00, SHA-256 7001b9b8f9df1ddbc19b780b87c708569952598cf79234d39bf2aa821cc39b46; branch feature/certificado-signatario, base a5710a4971001234fe3b72ed7af71ec0ab5e8bba. 1333 testes (325 PowerShell, 578 Python, 430 C#), 31/31 etapas, 6/6 novos casos C#, desktop sem erros/avisos, entradas e estado Git estaveis. Mantenedor confirmou 5/5 criterios funcionais; duas capturas benignas. Integracao PROT-04H pendente.
- Homologação 1/5: CONFIRMADO: A opção Authenticode permanece desmarcada por padrão e a verificação de TXT funciona corretamente, inclusive com o tratamento de formato fora do escopo.
- Homologação 2/5: CONFIRMADO: O executável assinado apresenta corretamente os dados do certificado.
- Homologação 3/5: CONFIRMADO: O executável sem assinatura localizada apresenta resultado coerente, sem classificação como malware.
- Homologação 4/5: CONFIRMADO: Alterar as entradas limpa os resultados anteriores.
- Homologação 5/5: CONFIRMADO: As 14 regras, revisão passiva, temas, navegação, atualização e fechamento continuam funcionando.
- Captura de executavel identificado pelo mantenedor como Chrome: 4264600 bytes, retorno 0x00000000, subject Google LLC, emissor DigiCert Trusted G4 Code Signing RSA4096 SHA384 2021 CA1, datas declaradas 2024-04-08 a 2027-04-10 UTC, SHA-256 do certificado exibido. Sem comparacao independente das propriedades do certificado documentada.
- Captura SentinelCore.exe: 192000 bytes, retorno 0x800B0100, detalhes indisponiveis, SHA-256 do arquivo igual ao relatorio; nenhuma classificacao de malware.
- Hashes do relatorio: sha256_tecnico 4745b1138e1ac72ebed213da6c03742e1ac06a319c2908f7b117c43869bfbc9f; sha256_stationcare 56f444df92745d5395f824c772deed4467917f3ad5c72311a7b21d7e775986c0; sha256_desktop 21825717138045b8a839625b3d728bc995254730058b420a1bfe415c9e7f80ee; sha256_desktop_bundle aa82cc5aa4c20b3b4f22ddf62fc0f290595ac4ef55211e53fd6ca06c73ccfd47; sha256_service_lab_bundle b2f103922e9e0adb5fb6eff2cefc387a16f475586df12aad5ee22b480ee57588; sha256_entradas_depois af5da2a9c7bf6814afc64e76b196b89f618fc41db4543d2f1ddb5b3225326032.
- Runner com bypass por processo registrado; homologacao funcional nao executada pelo runner, confirmada separadamente pelo mantenedor.

**Pendencias e limites:**

- Somente arquivo benigno local autorizado ate 16 MiB, EXE/DLL opt-in, prazo cooperativo 20 s; chamada nativa pode bloquear. Sem isolamento hostil, garantia contra corrida de caminho, medicao de trafego do SO ou de consumo de recursos.
- Primeiro signatario exposto pelo provedor apos retorno zero; subject e emissor declarados, sem prova de identidade juridica, cadeia independente, revogacao atual, carimbo de tempo, pesquisa explicita de catalogos ou todas as assinaturas. Aceite local nao garante ausencia de malware. Comparacao independente com propriedades do certificado nao documentada.
- Fingerprint da copia reconstruida divergiu anteriormente do Windows; vinculo integral precisa ser confirmado pelo registrador na maquina original. Sem VM, remediacao, instalacao, inteligencia ativa ou distribuicao; ADR-0009 permanece proposta.

**Proxima acao:** Conferir vinculo ao relatorio integral no Windows original; integrar PROT-04H na main local sem push e arquivar patches concluidos. Aplicar DOC-03D em branch propria apos conferir a base; priorizar fluxo operacional e contexto em todos os modos. Depois evoluir UX de seguranca simplificada e avancada, catalogo visual local com icones, resolucao conservadora de executaveis, inspecao individual e lote com limites; conciliar roadmap e gates. Sem remediacao, malware real, servico privilegiado, licenca ou publicacao sem autorizacao.
<!-- /validacao:PROT-04H-CHECKPOINT -->
