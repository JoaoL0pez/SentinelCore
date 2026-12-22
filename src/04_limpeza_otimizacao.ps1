
# =====================================================================
# 3. AUDITORIA DE LIMPEZA - FND-05A (sem executor de exclusao)
# =====================================================================
# Rejeita caminhos nao locais, raiz de volume e componentes redirecionados.
# A verificacao e por caminho, nao por handle; nao autoriza exclusao futura.
function Get-EstadoPastaAuditoria([string]$Caminho) {
    try {
        if ($Caminho -notmatch '^[A-Za-z]:\\' -or $Caminho.Substring(2).Contains(':')) { return 'bloqueada' }
        $normal = [IO.Path]::GetFullPath($Caminho)
        if ($normal.TrimEnd('\') -ine $Caminho.TrimEnd('\')) { return 'bloqueada' }
        $raiz = [IO.Path]::GetPathRoot($normal)
        if ($normal.TrimEnd('\') -ieq $raiz.TrimEnd('\')) { return 'bloqueada' }
        if ([IO.DriveInfo]::new($raiz).DriveType -ne [IO.DriveType]::Fixed) { return 'bloqueada' }
        $atual = $raiz
        foreach ($parte in ($normal.Substring($raiz.Length).TrimEnd('\') -split '\\')) {
            if ($parte -in '', '.', '..' -or $parte.EndsWith('.') -or $parte.EndsWith(' ')) { return 'bloqueada' }
            $atual = [IO.Path]::Combine($atual, $parte)
            $item = Get-Item -LiteralPath $atual -Force -ErrorAction Stop
            if (-not $item.PSIsContainer -or ($item.Attributes -band [IO.FileAttributes]::ReparsePoint)) { return 'bloqueada' }
        }
        return 'ok'
    } catch [System.Management.Automation.ItemNotFoundException] { return 'ausente' }
      catch { return 'indisponivel' }
}
function Test-EvidenciaLimpeza([string]$Nome, [bool]$Diretorio) {
    if ($Diretorio) { return ($Nome -in 'Logs','Log','CrashDumps','Minidump','LiveKernelReports','WER','ReportArchive','ReportQueue','Backup','Backups','Historico','Relatorios') }
    return ([IO.Path]::GetExtension($Nome) -in '.log','.dmp','.mdmp','.hdmp','.evtx','.evt','.etl','.wer','.blg','.bak','.old','.zip','.7z','.cab')
}
function Get-AuditoriaPastaLimpeza([string]$Caminho, [datetime]$LimiteUtc, [int]$MaxEntradas = 10000, [int]$MaxProfundidade = 16, [int]$MaxSegundos = 10) {
    $ErrorActionPreference = 'Stop'
    Checar-Cancelamento
    if ($MaxEntradas -lt 1 -or $MaxEntradas -gt 10000 -or $MaxProfundidade -lt 0 -or $MaxProfundidade -gt 16 -or $MaxSegundos -lt 1 -or $MaxSegundos -gt 10) { throw 'Limites de auditoria invalidos.' }
    $estado = Get-EstadoPastaAuditoria $Caminho
    $r = [ordered]@{ Estado=$estado; Bytes=$null; Arquivos=0; Visitados=0; Evidencias=0; Reparse=0; Falhas=0; Limite=$false }
    if ($estado -eq 'ausente') { $r.Bytes = [long]0; return [pscustomobject]$r }
    if ($estado -ne 'ok') { return [pscustomobject]$r }
    $r.Bytes = [long]0
    $relogio = [Diagnostics.Stopwatch]::StartNew()
    $pendentes = New-Object 'System.Collections.Generic.Stack[object]'
    $pendentes.Push(@{ Pasta=$Caminho; Nivel=0 })
    while ($pendentes.Count -gt 0) {
        Checar-Cancelamento
        if ($r.Visitados -ge $MaxEntradas -or $relogio.Elapsed.TotalSeconds -ge $MaxSegundos) { $r.Limite=$true; break }
        $p = $pendentes.Pop()
        if ((Get-EstadoPastaAuditoria $p.Pasta) -ne 'ok') { $r.Falhas++; continue }
        $iter = $null
        try { $iter = [IO.Directory]::EnumerateFileSystemEntries($p.Pasta).GetEnumerator() }
        catch { $r.Falhas++; continue }
        try {
            while ($true) {
                Checar-Cancelamento
                if ($r.Visitados -ge $MaxEntradas -or $relogio.Elapsed.TotalSeconds -ge $MaxSegundos) { $r.Limite=$true; break }
                try { $mais = $iter.MoveNext() } catch { $r.Falhas++; break }
                if (-not $mais) { break }
                $r.Visitados++
                try { $item = Get-Item -LiteralPath ([string]$iter.Current) -Force -ErrorAction Stop }
                catch { $r.Falhas++; continue }
                if ($item.Attributes -band [IO.FileAttributes]::ReparsePoint) { $r.Reparse++; continue }
                if (Test-EvidenciaLimpeza $item.Name $item.PSIsContainer) { $r.Evidencias++; continue }
                if ($item.PSIsContainer) {
                    if ($p.Nivel -ge $MaxProfundidade) { $r.Limite=$true; continue }
                    $pendentes.Push(@{ Pasta=$item.FullName; Nivel=($p.Nivel+1) })
                } elseif ($item -is [IO.FileInfo] -and $item.LastWriteTimeUtc -lt $LimiteUtc) {
                    try { $r.Bytes += [long]$item.Length; $r.Arquivos++ } catch { $r.Falhas++ }
                }
            }
        } finally { if ($null -ne $iter) { $iter.Dispose() } }
    }
    if ($r.Falhas -gt 0 -and $r.Visitados -eq 0) { $r.Estado='indisponivel'; $r.Bytes=$null }
    elseif ($r.Falhas -or $r.Reparse -or $r.Limite) { $r.Estado='parcial' }
    return [pscustomobject]$r
}
function Limpeza($o) {
    # O cliente nao pode autorizar exclusao por omissao ou conversao de string.
    if ($null -eq $o -or $o.simular -isnot [bool] -or -not $o.simular) { throw 'Limpeza real bloqueada (FND-05A). Solicite auditoria com simular=true.' }
    foreach ($opcao in 'windowsUpdate','navegadores','fecharNavegadores','lixeira','dism') {
        if ($null -ne $o.$opcao -and ($o.$opcao -isnot [bool] -or $o.$opcao)) { throw 'Escopo de limpeza nao autorizado nesta etapa.' }
    }
    $limite = [datetime]::UtcNow.AddDays(-1)
    $lista = New-Object Collections.ArrayList
    $total = [long]0
    $incompleta = $false; $conhecida = $false
    # Raizes fixas do contexto do processo; nao aceita caminhos do cliente.
    $roots = @(
        @{ Nome='Temporarios do Windows'; Base=[Environment]::GetFolderPath([Environment+SpecialFolder]::Windows); Rel='Temp' },
        @{ Nome='Temporarios do perfil do processo'; Base=[Environment]::GetFolderPath([Environment+SpecialFolder]::LocalApplicationData); Rel='Temp' }
    )
    Etapa 'Auditoria de temporarios (somente metadados)' 20
    foreach ($root in $roots) {
        Checar-Cancelamento
        $caminho = if ($root.Base) { [IO.Path]::Combine($root.Base,$root.Rel) } else { '' }
        $r = Get-AuditoriaPastaLimpeza $caminho $limite
        if ($null -ne $r.Bytes) { $conhecida=$true; $total += $r.Bytes }
        if ($r.Estado -notin 'ok','ausente') { $incompleta=$true }
        $texto = if ($null -eq $r.Bytes) { 'Indisponivel' } else { FormatTam $r.Bytes }
        [void]$lista.Add([pscustomobject]@{ Descricao=$root.Nome; Bytes=$r.Bytes; Texto=$texto; Obs=("{0}; {1} arquivo(s); {2} evidencia(s) excluida(s); {3} redirecionamento(s); {4} falha(s); limite={5}" -f $r.Estado,$r.Arquivos,$r.Evidencias,$r.Reparse,$r.Falhas,$r.Limite); Estado=$r.Estado; Arquivos=$r.Arquivos; Visitados=$r.Visitados; Evidencias=$r.Evidencias; Reparse=$r.Reparse; Falhas=$r.Falhas; Limite=$r.Limite })
    }
    $cobertura = if (-not $conhecida) { 'indisponivel' } elseif ($incompleta) { 'parcial' } else { 'completa' }
    $textoTotal = if ($conhecida) { FormatTam $total } else { 'Indisponivel' }
    Log "Auditoria: $textoTotal em tamanho logico observado; cobertura $cobertura. Nenhum arquivo excluido." 'info'
    return [ordered]@{ simulacao=$true; cobertura=$cobertura; itens=@($lista); total=$(if ($conhecida) { $total } else { $null }); totalTexto=$textoTotal; ganhoDisco=(FormatTam 0); excluidos=0 }
}

# FND-05C: modelo isolado; apenas estados ficticios, sem SCM, disco ou executor.
# Nao conectar ao despachante. A restauracao e uma verificacao do modelo, nao do Windows.
function Invoke-SCLimpezaLaboratorio {
    param(
        [ValidateSet('Running','Stopped','Unknown','Pending')][string]$Bits = 'Unknown',
        [ValidateSet('Running','Stopped','Unknown','Pending')][string]$Update = 'Unknown',
        [ValidateSet('None','Before','StopSecond','Work','Cancel','RestoreFirst','VerifyFirst')][string]$Cenario = 'Before'
    )
    $original = [ordered]@{ BITS=$Bits; wuauserv=$Update }
    $atual = [ordered]@{ BITS=$Bits; wuauserv=$Update }
    $eventos = New-Object 'System.Collections.Generic.List[string]'
    $alterados = New-Object 'System.Collections.Generic.List[string]'
    $trabalho = $false; $resultado = 'bloqueado'; $restauracao = 'nao_necessaria'
    if (($Bits -in 'Running','Stopped') -and ($Update -in 'Running','Stopped') -and $Cenario -ne 'Before') {
        try {
            foreach ($nome in 'BITS','wuauserv') {
                if ($atual[$nome] -eq 'Stopped') { continue }
                if ($nome -eq 'wuauserv' -and $Cenario -eq 'StopSecond') { throw 'falha_ficticia_parada' }
                $atual[$nome] = 'Stopped'
                $alterados.Add($nome)
                $eventos.Add("parada_simulada:$nome")
            }
            if ($Cenario -eq 'Cancel') { $resultado='cancelado' }
            else {
                $trabalho=$true
                $eventos.Add('trabalho_simulado')
                if ($Cenario -eq 'Work') { throw 'falha_ficticia_trabalho' }
                $resultado='sucesso_simulado'
            }
        } catch { $resultado='falha_simulada' }
        finally {
            # Compensar somente transicoes efetuadas, em ordem inversa, sem parar na primeira falha.
            for ($i=$alterados.Count-1; $i -ge 0; $i--) {
                $nome=$alterados[$i]
                if ($nome -eq 'wuauserv' -and $Cenario -eq 'RestoreFirst') { $eventos.Add("falha_restauracao_simulada:$nome"); continue }
                $atual[$nome]=$original[$nome]
                $eventos.Add("restauracao_simulada:$nome")
                if ($nome -eq 'wuauserv' -and $Cenario -eq 'VerifyFirst') { $atual[$nome]='Unknown' }
            }
            if ($alterados.Count -gt 0) {
                $restauracao='verificada_simulada'
                foreach ($nome in 'BITS','wuauserv') {
                    if ($atual[$nome] -ne $original[$nome]) { $restauracao='nao_confirmada' }
                }
            }
            if ($restauracao -eq 'nao_confirmada') { $resultado='falha_restauracao_simulada' }
        }
    }
    return [pscustomobject]@{ Simulacao=$true; Resultado=$resultado; Restauracao=$restauracao; Original=$original; Final=$atual; TrabalhoSimulado=$trabalho; Eventos=@($eventos.ToArray()) }
}

# =====================================================================
# 4. OTIMIZAÇÃO PARA TRABALHO
# =====================================================================
function Otimizar($o) {
    $feitas = New-Object Collections.ArrayList
    $add = { param($i, $d) [void]$feitas.Add([pscustomobject]@{ Item = $i; Detalhe = $d }); Log "  $i - $d" 'ok' }
    if (Opt $o 'pontoRestauracao' $true) { Etapa 'Criando ponto de restauração' 5; $ok = Novo-PontoRestauracao; & $add 'Ponto de restauração' $(if ($ok) { 'criado' } else { 'não criado (limite de 24h ou bloqueado por política)' }) }
    $notebook = Test-Notebook

    if (Opt $o 'planoEnergia' $true) {
        Etapa 'Plano de energia' 20
        if ($notebook) { & $add 'Plano de energia' 'mantido (notebook: Equilibrado preserva a bateria)' }
        else {
            Set-PlanoSeguro '8c5e7fda-e8bf-4a96-9a85-a6e23a8c635c'
            & $add 'Plano de energia' 'Alto desempenho confirmado (backup preservado quando houve alteracao)'
        }
    }
    if (Opt $o 'sugestoes' $true) {
        Etapa 'Sugestões, propagandas e apps patrocinados' 35
        $cdm = 'HKCU:\Software\Microsoft\Windows\CurrentVersion\ContentDeliveryManager'
        foreach ($v in 'SilentInstalledAppsEnabled', 'SystemPaneSuggestionsEnabled', 'SoftLandingEnabled',
                       'SubscribedContent-338388Enabled', 'SubscribedContent-338389Enabled', 'SubscribedContent-353694Enabled', 'SubscribedContent-353696Enabled') {
            Set-RegSeguro $cdm $v 0
        }
        & $add 'Sugestões e apps patrocinados' 'dicas, sugestões e instalação automática desativadas'
    }
    if (Opt $o 'atraso' $true) {
        Etapa 'Atraso artificial de inicialização' 45
        Set-RegSeguro 'HKCU:\Software\Microsoft\Windows\CurrentVersion\Explorer\Serialize' 'StartupDelayInMSec' 0
        & $add 'Inicialização' 'atraso artificial removido'
    }
    if (Opt $o 'animacoes' $false) {
        Etapa 'Animações e transparência' 55
        Set-RegSeguro 'HKCU:\Control Panel\Desktop\WindowMetrics' 'MinAnimate' '0' 'String'
        Set-RegSeguro 'HKCU:\Software\Microsoft\Windows\CurrentVersion\Explorer\Advanced' 'TaskbarAnimations' 0
        Set-RegSeguro 'HKCU:\Control Panel\Desktop' 'MenuShowDelay' '50' 'String'
        Set-RegSeguro 'HKCU:\Software\Microsoft\Windows\CurrentVersion\Themes\Personalize' 'EnableTransparency' 0
        & $add 'Efeitos visuais' 'animações e transparência reduzidas'
    }
    if (Opt $o 'segundoPlano' $false) {
        Etapa 'Apps da Store em segundo plano' 65
        Set-RegSeguro 'HKCU:\Software\Microsoft\Windows\CurrentVersion\BackgroundAccessApplications' 'GlobalUserDisabled' 1
        Set-RegSeguro 'HKCU:\Software\Microsoft\Windows\CurrentVersion\Search' 'BackgroundAppGlobalToggle' 0
        & $add 'Apps em segundo plano' 'apps da Store bloqueados em segundo plano'
    }
    if (Opt $o 'unidades' $true) {
        Etapa 'Otimizando unidades (TRIM em SSD / desfragmentação em HD)' 75
        foreach ($v in Get-Volume | Where-Object { $_.DriveLetter -and $_.DriveType -eq 'Fixed' }) {
            Checar-Cancelamento
            Optimize-Volume -DriveLetter $v.DriveLetter
            & $add "Unidade $($v.DriveLetter):" 'otimizada'
        }
    }
    Log 'Concluído. Nem todas as ações são reversíveis. Consulte os backups antes de restaurar.' 'ok'
    return @{ feitas = @($feitas) }
}

# =====================================================================
# 5. PROGRAMAS NA INICIALIZAÇÃO - lista, recomenda e ativa/desativa com backup
# =====================================================================
function Classificar-Inicializacao([string]$texto) {
    $t = $texto.ToLower()
    if ($t -match 'defender|securityhealth|sophos|kaspersky|eset|ekrn|egui|bitdefender|symantec|norton|mcafee|trend ?micro|crowdstrike|sentinel|cylance|avast|avg|malwarebytes|forti|globalprotect|pangps|anyconnect|vpn|openvpn|wireguard|intune|ccmexec|sccm|kaseya|ninja|datto|n-able|solarwinds|lansweeper|glpi|ocs ?inventory|realtek|synaptics|elan|igfx|nvidia|radeon|conexant|waves|dolby|touchpad|bluetooth') {
        return @('Manter', 'Segurança, VPN, gestão corporativa ou driver de hardware')
    }
    if ($t -match 'updater|update\.exe|launcher|steam|epic ?games|discord|spotify|skype|itunes|adobe ?arm|ccleaner|torrent|whatsapp|telegram|opera|cortana|google ?update|java ?update|jusched') {
        return @('Pode desativar', 'Atualizador, launcher ou app pessoal: não é necessário ao ligar')
    }
    if ($t -match 'onedrive|teams|outlook|zoom|slack|webex|dropbox|google ?drive|teamviewer|anydesk|rustdesk|printer|epson|brother|canon|logitech|hp ') {
        return @('Avaliar', 'Manter se a empresa usa (sincronização, comunicação ou suporte remoto)')
    }
    return @('Avaliar', 'Não identificado: verificar se é necessário')
}
function Get-AprovacaoInicializacao($s) {
    $loc = "$($s.Location)"
    $sub = 'Software\Microsoft\Windows\CurrentVersion\Explorer\StartupApproved'
    if ($loc -match '^HKU\\(S-[\d-]+)\\SOFTWARE\\Microsoft\\Windows\\CurrentVersion\\Run$') { return @{ Path = "Registry::HKEY_USERS\$($matches[1])\$sub\Run"; Name = $s.Name } }
    if ($loc -match '^HKCU\\SOFTWARE\\Microsoft\\Windows\\CurrentVersion\\Run$') {
        try {
            if (-not $s.User) { return $null }
            $sid = (New-Object Security.Principal.NTAccount("$($s.User)")).Translate([Security.Principal.SecurityIdentifier]).Value
            return @{ Path = (Resolve-CaminhoRegistro "Registry::HKEY_USERS\$sid\$sub\Run"); Name = $s.Name }
        } catch { return $null }
    }
    if ($loc -match '^HKLM\\SOFTWARE\\Microsoft\\Windows\\CurrentVersion\\Run$') { return @{ Path = "HKLM:\$sub\Run"; Name = $s.Name } }
    if ($loc -match '^HKLM\\SOFTWARE\\Wow6432Node\\Microsoft\\Windows\\CurrentVersion\\Run$') { return @{ Path = "HKLM:\$sub\Run32"; Name = $s.Name } }
    $arquivo = if ("$($s.Command)" -match '\.lnk$') { Split-Path -Leaf "$($s.Command)" } else { "$($s.Name).lnk" }
    if ($loc -eq 'Common Startup') { return @{ Path = "HKLM:\$sub\StartupFolder"; Name = $arquivo } }
    if ($loc -eq 'Startup') {
        try {
            $sid = (New-Object Security.Principal.NTAccount("$($s.User)")).Translate([Security.Principal.SecurityIdentifier]).Value
            return @{ Path = "Registry::HKEY_USERS\$sid\$sub\StartupFolder"; Name = $arquivo }
        } catch { return $null }
    }
    return $null
}
function Get-ItensInicializacao {
    $lista = @(); $i = 0
    foreach ($s in Get-CimInstance Win32_StartupCommand | Sort-Object Name) {
        $i++
        $ap = Get-AprovacaoInicializacao $s
        if ($ap) {
            try { $ap.Path = Resolve-CaminhoRegistro $ap.Path }
            catch { $ap = $null }
        }
        $ativo = $true
        if ($ap) {
            $val = (Get-ItemProperty -Path $ap.Path -Name $ap.Name -ErrorAction SilentlyContinue).($ap.Name)
            if ($val -is [byte[]] -and $val.Length -gt 0 -and ($val[0] % 2) -eq 1) { $ativo = $false }
        }
        $cls = Classificar-Inicializacao ("{0} {1}" -f $s.Name, $s.Command)
        $lista += [pscustomobject]@{
            Id = $i; Nome = "$($s.Name)"; Comando = "$($s.Command)"; Local = "$($s.Location)"; Usuario = "$($s.User)"
            Ativo = $ativo; Recomendacao = $cls[0]; Motivo = $cls[1]; Gerenciavel = [bool]$ap
            AprPath = $(if ($ap) { $ap.Path } else { '' }); AprName = $(if ($ap) { $ap.Name } else { '' })
        }
    }
    $Global:SC.Inicializacao = $lista
    return $lista
}
function Inicializacao($o) {
    Etapa 'Lendo programas que abrem com o Windows' 30
    $lista = @(Get-ItensInicializacao)
    foreach ($x in $lista) { Log ("  {0} [{1}] - {2}" -f $x.Nome, $(if ($x.Ativo) { 'ativo' } else { 'desativado' }), $x.Recomendacao) $(if ($x.Recomendacao -eq 'Pode desativar' -and $x.Ativo) { 'aviso' } else { 'detalhe' }) }
    Log ("{0} itens, {1} ativos" -f $lista.Count, @($lista | Where-Object Ativo).Count) 'ok'
    return @{ itens = @($lista | Select-Object Id, Nome, Comando, Local, Usuario, Ativo, Recomendacao, Motivo, Gerenciavel) }
}
function Alterar-Inicializacao($o) {
    $id = [int](Opt $o 'id' 0); $ativar = Opt $o 'ativar' $true
    $x = $Global:SC.Inicializacao | Where-Object Id -eq $id | Select-Object -First 1
    if (-not $x) { throw 'Item não encontrado. Atualize a lista.' }
    if (-not $x.Gerenciavel) { throw 'Este item não pode ser alterado pelo painel (use o Gerenciador de Tarefas).' }
    Etapa ("{0}: {1}" -f $(if ($ativar) { 'Ativando' } else { 'Desativando' }), $x.Nome) 50
    if ($ativar) { $valor = [byte[]](2, 0, 0, 0, 0, 0, 0, 0, 0, 0, 0, 0) }
    else { $valor = [byte[]](@(3, 0, 0, 0) + [BitConverter]::GetBytes([DateTime]::Now.ToFileTime())) }
    Set-RegSeguro $x.AprPath $x.AprName $valor 'Binary'
    Log ("  {0} {1} na inicialização (reversível em Desfazer)" -f $x.Nome, $(if ($ativar) { 'ativado' } else { 'desativado' })) 'ok'
    return Inicializacao $null
}
