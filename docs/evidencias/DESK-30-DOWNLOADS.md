# DESK-30 — Monitoramento opcional de Downloads

Monitoramento em tempo real opcional, desligado por padrão, ligado apenas por gesto explícito na janela do antivírus e encerrado ao desligar ou fechar a janela. Observa somente o primeiro nível da pasta Downloads do usuário atual; subpastas e downloads parciais (`.crdownload`, `.part`, `.partial`, `.download`, `.opdownload`) são ignorados. Arquivo novo/alterado com extensão de risco/documento é vistoriado com as regras e assinaturas locais após estabilizar; sinalizado gera apenas alerta. Quarentena reversível exige consentimento separado no alerta, com Desfazer; cancelar mantém o arquivo no lugar. Nada é executado, enviado ou excluído. Complementa o Defender; ausência de alerta não é garantia de arquivo limpo e não é proteção em tempo real completa do sistema.

Testes: ledger C# DESK-30 com 8 casos sobre fixtures descartáveis; suíte Python local 731/731. Validação Windows integral e pacote beta7 na sequência desta entrega.
