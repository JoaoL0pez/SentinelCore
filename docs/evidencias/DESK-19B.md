# DESK-19B — Instalador por usuário sem admin, local/fixture (candidato)

Base: cópia pós-19A (snapshot local c1a43bb, candidata não formalizada, não
validada no Windows). Novo `tools/installer_user.py`: verifica o ZIP portátil
contra o manifesto fechado do 19A (inventário exato, tamanho/SHA-256,
declarações de status/WebView2; adulteração e arquivo extra recusados) e gera
em diretório novo/descartável payload, `MANIFESTO-INSTALADOR.json` fechado,
`SentinelCore.iss` Inno Setup `PrivilegesRequired=lowest` com destino
`%LOCALAPPDATA%\Programs\SentinelCore`, página de diretório desabilitada,
atalho Menu Iniciar, área de trabalho opcional desmarcada e entrada HKCU de
Aplicativos instalados pelo próprio Inno, mais LEIA-ME WebView2/SmartScreen
honesto. Sem serviço, tarefa agendada, elevação, download, PATH, associações,
compilação, assinatura, publicação, rede ou subprocesso; MSIX inviável sem
certificado registrado. Geração exige `--gerar-local` e recusa sobrescrever.

Testes Linux reais: módulo novo 5/5 (manifesto/script fechados, proibições
ausentes no script e na ferramenta, determinismo, ZIP adulterado/não fechado
recusado, sem sobrescrever e gate de consentimento). Suíte Python completa e
build --check na nota de entrega. Não executado: compilar o instalador,
instalar/desinstalar em usuário Windows descartável sem admin, C#/PowerShell/
WPF, validação Windows integral e homologação visual/funcional. Previsão
Windows na nota de entrega.
