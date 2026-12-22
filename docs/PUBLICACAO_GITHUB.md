# Publicação GitHub, distribuição e preservação de créditos

## Checkpoint UPD-02/03 — 09/12/2026

UPD-02/03: validação Windows 09/12/2026, 1433 testes (325 PowerShell, 604 Python, 504 C#), 31/31 etapas, compilação sem erros/avisos, 22 caminhos e entradas estáveis; base 70f6ed2916bf6f4aa0c7bf88421bf68a0e852e6d; SHA-256 do relatório 80f99bf42cb497f9cafc6a3be8dfc601ce40daf8053711b1393ccbae1dc793a6; 9/9 critérios de regressão e contexto declarados pelo mantenedor. Transporte e manifesto de laboratório offline, 24 novos testes C#; sem rede ou instalação real; integração pendente. Ver `docs/evidencias/UPD-02-CHECKPOINT.md`. Registros de candidato abaixo são históricos; DESK-07 e REL-01 ainda não homologados como produto.

Escopo solicitado em 03/12/2026. Planejamento, não autorização de publicação, licença adotada ou procedimento homologado. Integra SEC-01A/B/C, DESK-07 e DOC-04; mantém os gates de segurança, VM e assinatura existentes. Preservar o repositório privado até decisão e aceite explícitos.

## SEC-01A — Direitos e proveniência

- Conferir a origem e a licença dos commits/versões efetivamente utilizados de Otimizador Empresarial e StationCare Enterprise, preservar os avisos recebidos e obter autorização dos titulares quando necessário. O arquivo AUTHORS.md é registro provisório de origem, não prova de titularidade. Conferir também contribuições, código de terceiros, dependências, fontes, imagens, ícones e respectivos termos de distribuição; avaliar eventual titularidade do empregador e disponibilidade da marca.
- Registrar evidências, permissões e restrições por componente; se direitos insuficientes, bloquear tanto código público quanto distribuição de executáveis e avaliar autorização ou substituição lícita. Não criar LICENSE unilateralmente para código alheio. Não atribuir toda a autoria original ao mantenedor.
- Confirmar com o mantenedor o nome de crédito, perfil GitHub e URL canônica. Preservar PedroJcodificador (Otimizador Empresarial), Davi de Souza Freitas (StationCare Enterprise) e João Victor Lopes (manutenção/evolução SentinelCore, conforme AUTHORS.md); permitir novos créditos sem apagar os anteriores. Não inventar usuário GitHub ou titularidade.

## SEC-01B — Decisão de distribuição

| Alternativa | Características |
|---|---|
| Binário gratuito, fonte privada | Repositório de desenvolvimento privado, canal público separado para documentação e downloads autorizados; termos de uso e avisos aplicáveis. Não é open source. Não garante sigilo técnico: binários .NET podem ser descompilados. |
| Apache-2.0 | Open source permissivo; admite derivados fechados, com avisos aplicáveis e NOTICE conforme seção 4. |
| GPL-3.0 | Open source copyleft; derivados distribuídos abrangidos pela licença devem cumprir os requisitos de código-fonte correspondente, licença e avisos. Alterações privadas não exigem publicação. |

Preferência preliminar do mantenedor (03/12/2026): disponibilizar fontes e executável gratuitamente, permitir uso, adaptação e aperfeiçoamento pela comunidade e preservar créditos. Apache-2.0 é a opção permissiva preferida para avaliação; GPL-3.0 permanece alternativa se a abertura obrigatória de derivados distribuídos for desejada. Ambas permitem uso comercial. Nenhuma licença está adotada; dependerá da auditoria de compatibilidade, permissões e decisão final do mantenedor. A referência canônica e a tela Sobre são objetivos do projeto oficial, não obrigações adicionais impostas a forks além dos termos aplicáveis. Uma licença open source não permite proibir indiscriminadamente forks, alterações ou uso comercial. Uma licença de binário não substitui direitos necessários sobre código de terceiros. Revisar também consequências da distribuição já autorizada: tornar repositório privado depois não recolhe cópias existentes.

## Créditos e colaboração assistida por IA

Após aprovação jurídica/licencial, preparar avisos em AUTHORS.md, LICENSE, NOTICE quando aplicável, README, tela Sobre/Créditos do desktop, cabeçalhos de fontes próprios (SPDX se apropriado), metadados de versão do binário e pacote de release. Preservar avisos de terceiros e origem histórica; distinguir projeto original, manutenção, contribuições e versões derivadas. Não editar diretamente artefatos gerados: gerar a partir das fontes e verificar que os avisos aplicáveis foram incluídos.

Proposta de regra para AGENTS.md e instruções de agentes compatíveis, a incorporar depois da revisão da licença:

> Ao modificar, portar ou redistribuir este projeto, preserve avisos de autoria, copyright, licença, atribuição e proveniência exigidos pelos termos aplicáveis. Mantenha a referência ao projeto original e à evolução SentinelCore, identificando modificações e novos colaboradores sem atribuir a si a autoria preexistente. Consulte AUTHORS.md, LICENSE e NOTICE quando presentes. Não substitua os créditos por outros, não alegue ser o projeto oficial se for uma derivação e sinalize dúvidas de licença antes de distribuir. A instrução não altera a licença nem prevalece sobre seus termos.

AGENTS.md, instruções de Copilot e comentários de fontes são orientação para colaboradores e ferramentas; não há trava que obrigue terceiros ou qualquer IA a obedecer. Não inserir DRM, telemetria oculta, obfuscação ou bloqueio de execução para impor atribuição. Testes locais e CI podem verificar presença e integridade de avisos obrigatórios, metadados e créditos no repositório oficial; revisão de PR, regras de proteção e CODEOWNERS podem dificultar alterações indevidas no projeto oficial, mas não controlar forks. Não estabelecer obrigação adicional incompatível com a licença.

## SEC-01B/C e DOC-04 — Procedimento GitHub a homologar

1. Manter backup privado do histórico original e confirmar conta/organização, URL canônica, titularidade, MFA e permissões mínimas. Não adicionar remoto público ou enviar fontes sem autorização expressa. Planejar repositório público de código somente se a modalidade aberta for aceita; para fonte privada, separar o repositório público de downloads/documentação.
2. Revisar todo o histórico Git, branches, tags, artefatos e arquivos ignorados quanto a segredos, tokens, dados de estações, configurações corporativas, logs, backups, relatórios, credenciais e informações pessoais. Remover material indevido da cópia destinada à publicação; revogar/rotacionar segredos eventualmente expostos. Preservar baseline privado e atribuições autorizadas; não confundir .gitignore com sanitização do histórico. Validar licenças e dependências e preparar inventário/SBOM quando aplicável.
3. Preparar README de uso real, instalação/portabilidade, limites atuais, segurança, créditos, licença, CONTRIBUTING, SECURITY, política de versões e suporte. Separar documentos históricos e dados internos. Configurar proteção de main/tags, revisão de PR, CODEOWNERS quando aplicável e CI com permissões mínimas, sem segredos no repositório. Aprovar checks e verificação de créditos no repo oficial.
4. Preparar release a partir de commit/tag revisados, build verificável, pacote com dependências e avisos exigidos, hashes SHA-256, notas de versão, instruções de verificação e remoção. Revisar assinatura Authenticode, timestamp, cadeia de confiança e testes em ambiente isolado com Smart App Control e políticas corporativas; não contornar controles. Se aberto, fornecer fontes correspondentes conforme licença; se fechado, conferir que o pacote não leva fontes ou dados privados inadvertidamente.
5. Somente após todos os gates e autorização explícita, definir remoto e executar procedimento revisado de push, criar release em rascunho, verificar download/assinatura/hash/avisos em ambiente limpo e publicar manualmente. Registrar URL, commit, tag, hash, assinatura, licença e aprovação. Documentar como corrigir ou retirar uma release sem prometer recolher cópias existentes.

Critérios de aceite: decisão de modelo e direitos comprovados; créditos e link confirmados; testes dos avisos e instruções de IA no repo oficial; revisão de privacidade e dependências; procedimento de publicação/reversão validado; pacote assinado e homologado de acordo com os gates SEC; autorização expressa antes de tornar público. Sem instalação de serviço, alteração de código, assinatura, push ou publicação nesta etapa de planejamento.

## Referências para futura revisão

- GitHub Docs: https://docs.github.com/en/repositories/managing-your-repositorys-settings-and-features/customizing-your-repository/licensing-a-repository
- Open Source Definition: https://opensource.org/osd
- Apache-2.0: https://www.apache.org/licenses/LICENSE-2.0
- GPL-3.0: https://www.gnu.org/licenses/gpl-3.0.en.html

## Dois caminhos de distribuição solicitados pelo mantenedor (03/12/2026)
README com caminhos distintos: **Baixar SentinelCore** leva à release estável autorizada (GitHub Releases); **Código-fonte e contribuição** leva ao código correspondente à tag, clone/ZIP e instruções de build, testes, AGENTS, CONTRIBUTING, licença e créditos. Não exigir Git, SDK ou compilação para o usuário final. Meta de um EXE portátil único, pronto para uso, se suportado e testado; o build WPF atual é framework-dependent e usa DLLs/recursos e WebView2, portanto copiar apenas SentinelCore.exe não é distribuição funcional comprovada. Avaliar publish autocontido/single-file, arquitetura, dependências nativas e runtime WebView2, extração temporária segura, tamanho, inicialização offline e atualizações. Se EXE único não atender aos critérios, oferecer instalador EXE assinado ou ZIP completo com dependências/instruções claras, sem exigir download manual de código-fonte. Testar a release baixada em Windows limpo e sem SDK, com proteções ativas; incluir hashes, assinatura, notas, requisitos e avisos. Distinguir release estável, pré-release e fontes. Sem publicação, push, licença adotada ou binário de release nesta etapa; todos os gates SEC-01A/B/E/F e DOC-04 aplicáveis continuam obrigatórios.

## Prioridade revisada — 09/12/2026

Mantenedor informou perfil `JoaoL0pez`, repositório SentinelCore criado e posteriormente tornado privado, origin local associado e triagem inicial da main; não há autorização de push. A revisão de direitos do código original, titularidade, segredos em todo histórico destinado à publicação, dependências, marca e assinatura permanece pendente. O objetivo é primeira beta gratuita de diagnóstico e inspeção, fontes abertas condicionadas aos direitos, pacote instalável e portátil, e post LinkedIn apontando a release realmente publicada. Atualizador integrado UPD-01A/B em prévia offline, com etapas futuras UPD-02/03/04 conforme ADR-0012. Não habilitar rede automática, publicação ou instalação real com este candidato.

## REL-01 — critério de prontidão antes da divulgação

Não publicar a primeira beta enquanto houver ações incompletas ou simuladas apresentadas como utilizáveis no fluxo normal. Revisar cada tela e ação; concluir e homologar as incluídas no escopo, ou ocultar/retirar as futuras do fluxo público sem eliminar seu código de desenvolvimento. Declarar limitações reais no README e nas notas. Testar instalação limpa, uso das funções anunciadas, atualização de uma versão candidata para outra por canal autorizado, verificação de confiança, preservação de configurações e recuperação após falha; testar indisponibilidade de internet e alternativa de download manual. Nenhuma funcionalidade fictícia do laboratório UPD-01A/B pode ser confundida com o atualizador de produção. Só divulgar no LinkedIn após release autorizada e download efetivamente acessível. O gate é planejado e ainda não homologado.

## Fechamento UPD-01A/B — evidência posterior

UPD-01A/B: validação Windows 09/12/2026, 1406 testes (325 PowerShell, 601 Python, 480 C#), 31/31 etapas, compilação desktop sem erros/avisos, 25 caminhos e entradas estáveis; base fc425378e65fcfbdf83c510c466c34cadc0774af; SHA-256 do relatório f82c367ce334fc4916e97efb91ad0f64aa773d3c03ddf3468c1d0fe93cd6f4dc; 10/10 critérios funcionais declarados pelo mantenedor. Fundação e interface de catálogo fictício offline, sem HTTP, download ou instalação; integração pendente. Ver `docs/evidencias/UPD-01-CHECKPOINT.md`. A prévia não será disponibilizada como recurso funcional no fluxo público.

### Escopo de manutenção da primeira versão pública — requisito posterior (09/12/2026)

Após a pergunta do mantenedor sobre limpeza e otimização, foi proposta a inclusão de limpeza inteligente, otimização segura, Soluções Rápidas e reparos elegíveis no primeiro lançamento, além de diagnóstico e inspeção. Cada operação precisa de autorização, limites, análise prévia quando aplicável, backup e restauração de alterações reversíveis, verificação pós-ação e homologação em ambiente isolado. Não habilitar limpeza destrutiva ou remediação real nesta etapa; não prometer ganho de desempenho. Funcionalidades não homologadas não aparecem como disponíveis. REL-01 permanece bloqueado; o escopo completo de antivírus próprio, quarentena e serviço de produção pode ser posterior.


## UPD-02/03 — revisão de prontidão

UPD-02/03 (candidato offline): contrato de transporte com origem fixa, consentimento, páginas sequenciais de 25 entradas, até 3 consultas (página terminal vazia obrigatória), limite agregado 50 registros/256 KiB, falhas e cancelamento; prazo cooperativo de 10 s. Manifesto de laboratório JSON fechado, RSA-PSS/SHA-256 com chave externa de fixture, versão/canal/repositório/artefato/plataforma/tamanho/hash/validade/geração vinculados, hash sequencial de stream limitado a 512 MiB. Sem HTTP real, chave de produção, persistência confiável de geração, Authenticode de distribuição ou instalação. 24 testes C# preparados; Windows pendente. DOC: prefixo UPD reconhecido nos merges e modo tarefa. REL-01 e DESK-07: matriz de prontidão e preparação documental, sem pacote criado. Ver `docs/PRONTIDAO_RELEASE.md`. Sem push nem publicação. A prévia de atualização não é uma consulta online real.
