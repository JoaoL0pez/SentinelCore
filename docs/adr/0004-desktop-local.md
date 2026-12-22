# ADR-0004 — Aplicativo desktop local e separação de privilégios

Status: Direção desktop aprovada pelo mantenedor em 30/11/2026; arquitetura técnica proposta para validação incremental. Substitui a direção de interface web do ADR-0002 quando a migração for homologada; preserva operação offline e ADR-0001/0003.

## Contexto
O mantenedor deseja uma janela própria para Windows, semelhante à experiência de um software instalado, sem navegador externo. A referência visual é um dashboard escuro com cards, curvas abstratas, gradientes e brilho discreto; acabamento visual foi explicitamente adiado para o final. FND-04A está integrada na main (4a4c9f9), com 242 testes automatizados e 15 verificações funcionais anteriores. Não há homologação real do rollback (FND-03E adiada). O servidor HTTP atual continua funcional e não será removido até o substituto ser validado.

## Alternativas
- WPF + WebView2: reaproveita HTML/CSS/JS, permite janela própria e troca gradual do transporte. Exige runtime WebView2, distribuição de componentes e controle de conteúdo.
- WPF nativo: reimplementa a interface em XAML; maior custo inicial, opção futura.
- Electron ou outro shell: viável, porém introduz outra plataforma de distribuição. Não priorizado.
- Apenas encapsular o servidor HTTP: migração rápida, mas conserva a fronteira HTTP elevada e seus riscos. Não é a arquitetura final desejada.

## Decisão e limites
Adotar como alvo C# / WPF / WebView2 com interface sem elevação e conteúdo local empacotado. O motor permanece Windows PowerShell 5.1, incluindo diagnóstico, backups, relatórios e modo automático. A versão do SDK .NET, arquitetura de publicação e estratégia do runtime WebView2 serão escolhidas e verificadas em DESK-02; operação offline não implica ausência de dependências de instalação.

Separar a janela, um adaptador de mensagens tipadas e o motor. O protótipo inicial usa apenas dados fictícios e nenhuma elevação. Depois, o adaptador fará chamadas por um contrato versionado de operações permitidas; não receberá scripts PowerShell, comandos arbitrários nem caminhos livres. Reutilizar o estado e despachante atuais após separar sua dependência de HttpListener. Eventos de progresso, resultado, erros, identidade de execução e cancelamento preservam seus significados. Relatórios são dados/arquivos, não conteúdo privilegiado executável dentro do WebView.

Fronteira proposta para operações reais: processo auxiliar separado, com elevação UAC sob demanda, e IPC local autenticado, preferencialmente named pipes Windows. A implementação só será aprovada após verificar ACL explícita, identidade do cliente e servidor, isolamento por instância/sessão, proteção contra conexão indevida, limites de mensagens, rejeição de operações não autorizadas, revogação e encerramento seguro. Não confiar apenas no nome do pipe, no SID informado pelo cliente ou em um segredo na linha de comando. Elevação com outra conta não autoriza mutação do HKCU incorreto. O desenho final do bootstrap seguro será definido antes de habilitar o motor elevado. A interface não será executada como administrador.

WebView2: aceitar mensagens apenas da origem de conteúdo local esperada; bloquear navegação externa, pop-ups e acesso a recursos não autorizados; não expor objetos privilegiados genéricos. Desabilitar capacidades desnecessárias no produto distribuído. Nenhum dado de relatório será interpretado como código. Testar essas proteções antes de disponibilizar funções reais.

## Relação com Foundation
- FND-04A preservada como baseline web, inclusive seus testes; não confundir aceite anterior com segurança integral.
- FND-04B HTTP suspensa: expiração, revogação e fechamento de sessão continuam requisitos do canal desktop; polling não renova autorização. Nenhuma tarefa em curso será interrompida à força só porque a janela fechou ou a autorização expirou.
- FND-04C/D/E continuam necessárias: contrato/entradas, privilégios, ACLs, armazenamento, identidade, concorrência e testes negativos. Adaptar ao IPC; não eliminar controles apenas por não haver HTTP.
- FND-05 a FND-10 e DOC-04 permanecem no planejamento; FND-03E adiada sem aprovação de rollback real.
- A interface web e o modo automático continuam disponíveis durante a migração, com riscos residuais já documentados. Não publicar sem licença/autorização, nem habilitar remediação real nova sem teste e autorização.

## Critérios de migração
1. Shell desktop abre sem navegador externo e sem administrador, com conteúdo offline e mock; falha de dependência é explícita.
2. Contrato de mensagens e adaptador testados com simulador e motor de leitura, preservando status, progresso e relatórios.
3. Fronteira privilegiada validada com testes negativos de identidade, autorização, origem, parâmetros, sessão, desconexão e armazenamento; sem aceitar comandos arbitrários.
4. Paridade de funcionalidades e regressões de leitura; ações reais somente em laboratório ou estação reserva isolada e autorizada, com recuperação comprovada.
5. Só então remover HTTP da distribuição desktop. Preservar histórico Git e baseline web; redefinir escopo de testes antigos sem apagá-los silenciosamente. Design premium, identidade final, distribuição e licença são entregas próprias.

## Consequências e revisão
A migração troca a segurança HTTP por uma fronteira IPC e traz novos custos de build, dependências, instalação e manutenção. Não há promessa de redução líquida de esforço ou consumo de RAM. Reavaliar WPF/WebView2 e IPC após protótipo e testes em Windows; manter alternativa nativa caso os requisitos de desempenho, suporte ou distribuição não sejam atendidos.
