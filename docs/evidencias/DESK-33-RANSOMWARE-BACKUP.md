# DESK-33 — Proteção ransomware: backup versionado opcional

- Pastas escolhidas pelo usuário ganham snapshots versionados locais em `%LOCALAPPDATA%\SentinelCore\BackupRansomware`, com manifesto SHA-256 por arquivo; originais nunca alterados pelo backup/verificação e backup dentro da pasta protegida é recusado.
- Limites declarados: até 512 arquivos, profundidade 8, 256 MiB por arquivo e 2 GiB por snapshot, truncamento declarado como parcial; reparse points ignorados. Retenção mantém os 5 snapshots mais recentes e remove somente snapshots próprios antigos com manifesto.
- Verificação de alterações contra o último snapshot: alterados/excluídos/novos, extensões típicas de ransomware, nomes de nota de resgate e alteração em massa geram sinal suspeito; nada é movido ou excluído nessa verificação.
- Restauração somente com confirmação explícita, após verificar hashes do backup; arquivos atuais diferentes são preservados em `pre-restore-<data>` antes de substituir. Sem consentimento, nada muda.
- Limites honestos: desligado até gesto explícito, backup no mesmo computador não garante recuperação se o disco de backup também for atingido (recomenda-se cópia externa/offline), não é antivírus completo nem tempo real de todo o sistema; Defender continua proteção principal.
