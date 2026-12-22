# PROT-04G/H — candidato de detalhes do signatário

Base a5710a4971001234fe3b72ed7af71ec0ab5e8bba, PROT-04F integrado na main segundo Git/contexto do mantenedor (1325 testes e 5/5 critérios históricos). PROT-04G mantém a política local Authenticode e usa WTD_STATEACTION_VERIFY, WTHelperProvDataFromStateData, WTHelperGetProvSignerFromChain (primeiro signatário, não countersigner) e WTHelperGetProvCertFromChain (certificado índice zero). Extrai apenas após retorno zero; ponteiros emprestados consumidos enquanto o estado permanece aberto; WTD_STATEACTION_CLOSE em finally antes de liberar o caminho e handle. Falha de fechamento recusa a leitura; auxiliares ausentes ou certificado indisponível não mudam o código de confiança. PROT-04H copia DER limitado a 64 KiB e exibe subject e emissor declarados (256 caracteres mais marcador de corte, controles e caracteres de formatação removidos), datas declaradas UTC e SHA-256 do certificado, distinto do hash do arquivo. Sem consulta independente de cadeia, revogação atual, carimbo de tempo, pesquisa explícita de catálogos ou todas as assinaturas; o subject não comprova identidade jurídica nem ausência de malware. Escopo anterior preservado: EXE/DLL opt-in, arquivo benigno local até 16 MiB, mesmo handle de leitura, prazo cooperativo 20 s, modal volátil e sem remediação, rede intencional, instalação ou persistência. Não garante isolamento de arquivos hostis, ausência de corrida de caminho ou tráfego do SO. APIs auxiliares podem variar por versão do Windows; chamadas nativas e compatibilidade ainda precisam de homologação. 578 testes Python locais aprovados (213 desktop, 90 validador), build legado --check e pscheck aprovados; 6 novos casos C# preparados, não executados. Previsão Windows: 1333 testes (325 PS, 578 Python, 430 C#), 31 etapas. Sem SDK .NET ou Windows neste ambiente. Impressão técnica do ZIP reconstruído 445516f00506617b1d5279761525615e6de7aa4b3ea4b4d405c8d0626b604ecc diverge da impressão Windows 301dbdbcd44ff054aaed530a9a39a93645cc366902779b8e3d88e188a5d6869f; motivo não comprovado. Conferir aplicação e validação no repositório Windows original. ADR-0009 permanece proposta. Ver docs/evidencias/PROT-04G_H.md.

## Homologação Windows pendente

1. Na janela de Integridade, opção Authenticode desmarcada por padrão; TXT benigno exibe SHA-256; com opção marcada, formato fora do escopo, sem detalhes do certificado.
2. Executável benigno local conhecido com assinatura incorporada (por exemplo, o chrome.exe já aprovado em PROT-04F, se ainda disponível e dentro do limite): retorno zero, subject, emissor, datas UTC e SHA-256 do certificado de 64 hex. Comparar subject, emissor e datas com Propriedades > Assinaturas Digitais > Detalhes > Exibir Certificado. O thumbprint padrão do Windows pode ser SHA-1, não comparar diretamente com SHA-256. Não alterar arquivo ou proteções. Se dados indisponíveis, registrar como pendência, não aprovar este critério.
3. Executável benigno conhecido não assinado (por exemplo SentinelCore.exe sem assinatura): resultado coerente, detalhes indisponíveis, sem veredito de malware. Não usar arquivo hostil nem adulterar binário.
4. Repetir alternando arquivo assinado e não assinado e marcar/desmarcar a opção: não conservar detalhes anteriores; janela fecha normalmente após retorno; hash do arquivo distinto do certificado; limites continuam explícitos.
5. Regredir as 14 regras, revisão passiva, atualização, temas, navegação e fechamento. Sem alteração de proteção, serviço ou privilégio. Não provocar travamento ou forçar cancelamento de chamada nativa em produção.

## Referências de desenho

- https://learn.microsoft.com/en-us/windows/win32/api/wintrust/ns-wintrust-wintrust_data
- https://learn.microsoft.com/en-us/windows/win32/api/wintrust/nf-wintrust-wthelperprovdatafromstatedata
- https://learn.microsoft.com/en-us/windows/win32/api/wintrust/nf-wintrust-wthelpergetprovsignerfromchain
- https://learn.microsoft.com/en-us/windows/win32/api/wintrust/nf-wintrust-wthelpergetprovcertfromchain
- https://learn.microsoft.com/en-us/windows/win32/api/wintrust/ns-wintrust-crypt_provider_cert
- https://learn.microsoft.com/en-us/windows/win32/api/wincrypt/ns-wincrypt-cert_context

Nenhum manifesto ativo de aprovação criado. Após relatório integral e homologação, registrar checkpoint no Windows original.
