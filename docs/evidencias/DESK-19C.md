# DESK-19C — Desinstalação só manifesto/atualização sem downgrade, fixture/local (candidato)

Base: cópia pós-19B (snapshot local 8861fbf, candidata não formalizada, não
validada no Windows). Novo `tools/install_lifecycle.py`: valida o manifesto
fechado do instalador e planeja desinstalação removendo somente arquivos do
manifesto íntegros (tamanho/SHA-256); modificado e fora do manifesto (dados
do usuário) preservados e relatados, ausentes relatados, atalhos/entrada
HKCU removidos, dados em %LOCALAPPDATA%\SentinelCore preservados. Aplicação
só em fixture local marcada com flag explícita; sem marcador recusa.
Atualização por versões fechadas vX.Y.Z[-beta.N]: maior atualiza com diff só
via manifesto, igual sem-ação declarada, menor downgrade recusado nunca
silencioso, desconhecida/não atribuída recusa. Manifesto do 19B ganha
version null e política lifecycle; script Inno declara a política. Sem
download, instalação real, assinatura, publicação ou rede. Limitação: Inno
sozinho não confere hash de modificado; prova é o planejador fixture.

Testes Linux reais: módulo novo 5/5 (desinstalação preserva
modificado/dados, completa só manifesto e marcador exigido, atualização
forward-only sem downgrade silencioso, manifesto/versão fechados, política
declarada e gate CLI) mais regressão do instalador 5/5. Suíte Python
completa e build --check na nota de entrega. Não executado: compilar o
instalador, instalar/atualizar/desinstalar em usuário Windows descartável
sem admin, C#/PowerShell/WPF, validação Windows integral e homologação
visual/funcional. Previsão Windows na nota de entrega.
