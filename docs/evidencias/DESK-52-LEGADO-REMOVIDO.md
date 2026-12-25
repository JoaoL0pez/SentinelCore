# DESK-52 — remoção do painel legado (SEC-01A)

Removidos da árvore: `src/` (7 arquivos), `StationCare.ps1/.bat/_Automatico.bat`,
`tools/build.py`, `tools/mock_server.py`, `mock.js`/`overview.js` do desktop,
21 arquivos de testes PowerShell (325 testes) e testes Python do build/mock legado.
`render_mock` (fixture derivada do `ui.html` legado) saiu de `tools/build_desktop.py`;
o dashboard distribuído já era próprio. Validador redesenhado: 5 etapas
(python_tests, desktop_build, desktop_reproducibility, service_lab_build,
desktop_read_tests). Créditos Pedro/Davi preservados em AUTHORS/NOTICE.
Histórico Git anterior mantém o material; contatos SEC-01A aguardando resposta.
Perfil residual `C:\Users\SC21BTest`: reconferido 2026-12-25, Loaded=True,
notebook sem reiniciar desde 2026-12-22 — remoção só após reinício.
SignPath: preparado, nada submetido; pré-requisitos restantes MFA/aprovador
e decisão do mantenedor.
