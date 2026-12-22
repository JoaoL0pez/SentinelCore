# DESK-01 — Arquitetura desktop e continuidade

## Escopo
Direção desktop confirmada pelo mantenedor; acabamento visual explicitamente adiado para a fase final em 30/11/2026. ADR-0004 registra decisões, alternativas, fronteira de privilégios e critérios de migração. O motor e a interface web não são alterados. A FND-04A foi integrada em 4a4c9f9 (implementação 34dd76c) e tem 242 testes automatizados e 15 verificações funcionais anteriores. A automação de contexto passa a reconhecer a mensagem de merge efetivamente usada e IDs DESK.

## Limites e aceite
Revisar ADR e roadmap; validar novamente a automação de contexto e registrar os resultados reais antes do commit. WPF/WebView2 e IPC ainda não foram implementados; nenhuma alteração real em estações ou nova homologação funcional foi executada. FND-03E permanece adiada. A próxima implementação é o shell desktop com mock, sem elevação.

<!-- validacao:DESK-01 -->
## Validacao registrada — DESK-01

**Data:** 2026-11-30  
**Estado:** Decisão de arquitetura registrada; validação técnica aprovada no Windows; evidência pré-commit, sem nova homologação funcional  
**Branch e base antes do commit:** feature/desk-01-arquitetura / 4a4c9f94df05856de32aa97cf45cbc27f72efa9f  
**Origem:** resultados declarados pelo mantenedor; esta ferramenta nao executa testes.

**Resultados:**

- Fontes: relatório de validação 2026-11-30T19:04:56.859565+00:00 e contexto de 2026-11-30T19:05:03.705997+00:00, fornecidos pelo mantenedor; decisão de adiar o acabamento visual confirmada na conversa.
- Quinze etapas técnicas com saída 0: build (3.093 linhas), PSCheck, Windows PowerShell 5.1, parser oficial, dez suítes PowerShell (183 verificações individuais) e Python (61 testes, 35,598 s), total 244. Dois testes Python adicionais em relação à FND-04A.
- Branch feature/desk-01-arquitetura; HEAD pré-commit 4a4c9f94df05856de32aa97cf45cbc27f72efa9f; dez entradas alteradas, sem alterações em src ou no script consolidado. FND-04A reconhecida no merge 4a4c9f9.
- SHA-256 técnico f09cf52f46d5fa70f3c1ca25c99635c89adbc3c302da9297e4c4b4754076dcca; StationCare.ps1 580271742d5b18cb515557f51b222a0784a8ff7b4e88e91ab3a6c4538515c532 (idêntico ao relatório FND-04A). Entradas antes e depois iguais: a5829ed4d95549430543dd6049439a4eb697ed6f2b46df91dc72b8870011b950. Contexto confirma impressões digitais iguais.
- ADR-0004 define WPF/WebView2 sem elevação para interface, mock inicial, contrato tipado de operações e IPC local autenticado como alvo a validar; preservação da versão web até homologação do substituto. Roadmap mantém requisitos de segurança, rollback pendente e acabamento visual ao final.
- Bypass limitado ao processo conforme relatório. Nenhuma nova homologação funcional executada; evidências de leitura da FND-04A permanecem históricas.

**Pendencias e limites:**

- Confirmar integração DESK-01 à main após commit e merge; não declarar executável ou IPC implementados.
- DESK-02: verificar SDK .NET, disponibilidade do WebView2 Runtime, build Windows, shell local e mock sem privilégios. Não habilitar remediação.
- DESK-03 e DESK-04: integração do motor, contrato tipado, autenticação e autorização IPC, ACL, identidade das partes, revogação, expiração e encerramento seguro; proteger arquivos e NTFS. Não presumir segurança pelo uso de named pipes.
- FND-04B HTTP suspensa, não homologada; limitações de segurança da versão web permanecem até substituição validada.
- FND-03E adiada pelo mantenedor: rollback real pendente; testar futuramente em estação reserva isolada com recuperação comprovada e autorização.
- DESK-05, Foundation restantes, DESK-06 visual, DESK-07 e DOC-04 pendentes; licença/autorização e disponibilidade do nome não comprovadas; nenhuma release oficial.

**Proxima acao:** Revisar o ADR-0004 e o registro DESK-01, efetuar commit e merge e confirmar integração pelo Git. Iniciar DESK-02 (shell WPF/WebView2, conteúdo local e mock sem elevação), escolher SDK .NET e estratégia de runtime. FND-04B HTTP suspensa; requisitos FND-04B a E adaptados em DESK-04. FND-03E adiada; FND-05 a FND-10 e DOC-04 pendentes; acabamento visual premium em DESK-06 e distribuição em DESK-07.
<!-- /validacao:DESK-01 -->
