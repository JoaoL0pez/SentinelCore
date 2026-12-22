#Requires -Version 5.1
<#
    SENTINELCORE (motor legado StationCare Enterprise) - Central de saúde e manutenção de estações Windows
    Baseado no conceito do "Otimizador Empresarial", com painel web local interativo.

    Uso:
      1 clique    : StationCare.bat  (abre o painel no navegador; pede permissão de administrador)
      Automático  : suspenso durante FND-05A (código 3)
      Parâmetros  : -Automatico  -PastaRelatorio "\\servidor\ti\relatorios"  -Empresa "Minha Empresa"
                    -WebhookUrl "https://..."  (alerta Teams/Power Automate no modo automático)

    Modo automático: código 3 durante FND-05A; contrato histórico 0/1/2 preservado para retomada.
#>
param(
    [switch]$Automatico,
    [string]$PastaRelatorio,
    [string]$Empresa,
    [string]$WebhookUrl,
    [int]$Porta = 0,
    [string]$Token,
    [switch]$Servidor,
    [switch]$ModoMotor
)

# Fail closed before elevation, configuration, network, logging or task execution.
if ($Automatico) { Write-Host 'Modo automatico suspenso durante FND-05A.'; exit 3 }

$Global:SCVersao = '2.0.0'
$Global:SCNome   = 'SentinelCore'

function Test-Admin {
    $p = New-Object Security.Principal.WindowsPrincipal([Security.Principal.WindowsIdentity]::GetCurrent())
    return $p.IsInRole([Security.Principal.WindowsBuiltInRole]::Administrator)
}
function Montar-Argumentos([hashtable]$extra) {
    $a = "-NoProfile -ExecutionPolicy Bypass -File `"$PSCommandPath`""
    if ($PastaRelatorio) { $a += " -PastaRelatorio `"$PastaRelatorio`"" }
    if ($Empresa)        { $a += " -Empresa `"$Empresa`"" }
    if ($WebhookUrl)     { $a += " -WebhookUrl `"$WebhookUrl`"" }
    foreach ($k in $extra.Keys) { if ($extra[$k] -is [bool]) { if ($extra[$k]) { $a += " -$k" } } else { $a += " -$k `"$($extra[$k])`"" } }
    return $a
}

# Local API credentials: cryptographic random bytes; exact lowercase hexadecimal.
function New-TokenLocal {
    $ErrorActionPreference = 'Stop'
    $bytes = New-Object byte[] 32
    $rng = [Security.Cryptography.RandomNumberGenerator]::Create()
    try { $rng.GetBytes($bytes); return [BitConverter]::ToString($bytes).Replace('-', '').ToLowerInvariant() }
    finally { $rng.Dispose() }
}
function Test-FormatoTokenLocal([string]$valor) {
    return ($valor -cmatch '\A[0-9a-f]{64}\z')
}
function Test-TokenLocal([string]$esperado, [string]$recebido) {
    if (-not (Test-FormatoTokenLocal $esperado) -or -not (Test-FormatoTokenLocal $recebido)) { return $false }
    $diff = 0
    for ($i = 0; $i -lt 64; $i++) { $diff = $diff -bor ([int][char]$esperado[$i] -bxor [int][char]$recebido[$i]) }
    return ($diff -eq 0)
}

# One cooperative legacy server per machine, including separate sessions/copies.
# No waiting or adoption of pre-existing objects (including abandoned ones).
function New-SCInstanceSecurity([Security.Principal.SecurityIdentifier[]]$Sids) {
    $ErrorActionPreference = 'Stop'
    if (-not $Sids -or @($Sids | Where-Object { $null -eq $_ }).Count) { throw 'Identidades do mutex invalidas.' }
    $security = [Security.AccessControl.MutexSecurity]::new()
    $security.SetAccessRuleProtection($true, $false)
    foreach ($sid in $Sids) {
        $rule = [Security.AccessControl.MutexAccessRule]::new($sid, [Security.AccessControl.MutexRights]::FullControl, [Security.AccessControl.AccessControlType]::Allow)
        $security.AddAccessRule($rule)
    }
    return $security
}
function New-SCInstanceLease([string]$Name, [Security.AccessControl.MutexSecurity]$Security) {
    $ErrorActionPreference = 'Stop'
    if ($Name -cnotmatch '\A(?:Global|Local)\\SentinelCore\.[A-Za-z0-9.-]{1,120}\z' -or $null -eq $Security) { throw 'Parametros do mutex invalidos.' }
    $created = $false
    $lease = [Threading.Mutex]::new($true, $Name, [ref]$created, $Security)
    if (-not $created) {
        $lease.Dispose()
        throw 'Instancia legada existente ou mutex reservado; nenhuma tarefa iniciada.'
    }
    return $lease
}
function Close-SCInstanceLease([Threading.Mutex]$Lease) {
    $ErrorActionPreference = 'Stop'
    if ($null -eq $Lease) { return }
    try { $Lease.ReleaseMutex() } finally { $Lease.Dispose() }
}
function Test-SCParentLease($Lease, $OwnerPid) {
    if ($Lease -isnot [Threading.Mutex] -or $OwnerPid -ne $PID) { return $false }
    try { return (-not $Lease.SafeWaitHandle.IsClosed -and -not $Lease.SafeWaitHandle.IsInvalid) }
    catch { return $false }
}
function Close-SCServerResources($Listener, $Job, $Motor) {
    $ErrorActionPreference = 'Stop'
    # Stop accepting requests before stopping the task and disposing its runspace.
    if ($Listener) {
        try { $Listener.Stop() } catch { }
        try { $Listener.Close() } catch { }
    }
    if ($Job -and $Job.PS) {
        try { $Job.PS.Stop() } catch { }
        try { $Job.PS.Dispose() } catch { }
    }
    if ($Motor) {
        # If Close fails, do not explicitly release the lease while the host is alive.
        try { $Motor.Close(); $Motor.Dispose() } catch { return $false }
    }
    return $true
}

# =====================================================================
# LANÇADOR (1 clique): eleva, sobe o painel e abre o navegador como usuário comum
# =====================================================================
if (-not $ModoMotor -and -not $Servidor -and -not $Automatico) {
    $tcp = New-Object Net.Sockets.TcpListener([Net.IPAddress]::Loopback, 0); $tcp.Start()
    $portaLivre = $tcp.LocalEndpoint.Port; $tcp.Stop()
    try {
        $tok = New-TokenLocal
        if (-not (Test-FormatoTokenLocal $tok)) { throw 'Credencial invalida.' }
    } catch { Write-Host 'Falha ao gerar credencial local.' -ForegroundColor Red; exit 1 }
    Write-Host ""
    Write-Host "  $Global:SCNome v$Global:SCVersao" -ForegroundColor Cyan
    Write-Host "  Solicitando permissão de administrador..." -ForegroundColor Gray
    try {
        $servidorProcesso = Start-Process powershell.exe -Verb RunAs -WindowStyle Minimized -ErrorAction Stop -PassThru `
            -ArgumentList (Montar-Argumentos @{ Servidor = $true; Porta = $portaLivre; Token = $tok })
    } catch {
        Write-Host "  Permissão de administrador negada. O painel precisa dela para diagnosticar e corrigir a estação." -ForegroundColor Red
        Read-Host "  Pressione ENTER para sair" | Out-Null
        exit 1
    }
    Write-Host "  Iniciando o painel..." -ForegroundColor Gray
    $pronto = $false
    for ($i = 0; $i -lt 60 -and -not $pronto; $i++) {
        Start-Sleep -Milliseconds 500
        if ($servidorProcesso.HasExited) { break }
        $resposta = $null
        try {
            $probe = [Net.HttpWebRequest]::Create("http://localhost:$portaLivre/api/ping")
            $probe.Proxy = $null; $probe.AllowAutoRedirect = $false; $probe.Timeout = 1000
            $probe.Headers.Add('X-Token', $tok)
            $resposta = $probe.GetResponse(); $pronto = ([int]$resposta.StatusCode -eq 200)
        } catch { if ($_.Exception.Response) { $_.Exception.Response.Dispose() } }
        finally { if ($resposta) { $resposta.Dispose() } }
    }
    if ($pronto) {
        Start-Process "http://localhost:$portaLivre/#t=$tok"
        Write-Host "  Painel aberto no navegador. Esta janela pode ser fechada." -ForegroundColor Green
        Start-Sleep -Seconds 2
        exit 0
    }
    if ($servidorProcesso.HasExited -and $servidorProcesso.ExitCode -eq 3) {
        Write-Host "  Outra instancia legada ativa ou exclusividade indisponivel." -ForegroundColor Yellow
        exit 3
    }
    Write-Host "  O painel não respondeu. Verifique a janela minimizada do SentinelCore." -ForegroundColor Red
    Read-Host "  Pressione ENTER para sair" | Out-Null
    exit 1
}

if (($Servidor -or $ModoMotor) -and -not (Test-Admin)) { Write-Host "Execute pelo StationCare.bat (requer administrador)." -ForegroundColor Red; exit 1 }

if ($Servidor -and ($Porta -lt 1 -or $Porta -gt 65535 -or -not (Test-FormatoTokenLocal $Token))) {
    Write-Host 'Credencial ou porta do servidor invalida. Abra pelo StationCare.bat.' -ForegroundColor Red; exit 1
}

# SC_INSTANCE_SCOPE_BEGIN: build.py wraps the remaining generated script in try/finally.
$scOwnedLease = $null
if ($ModoMotor) {
    # Internal runspace borrows the live parent reference; it never owns/releases it.
    if ($Servidor -or -not (Test-SCParentLease $SCMutexPai $SCMutexPaiPid)) { throw 'ModoMotor reservado ao runspace interno do servidor.' }
} else {
    try {
        $security = New-SCInstanceSecurity @([Security.Principal.SecurityIdentifier]::new('S-1-5-32-544'), [Security.Principal.SecurityIdentifier]::new('S-1-5-18'))
        $scOwnedLease = New-SCInstanceLease 'Global\SentinelCore.Legacy.Server.v1' $security
    } catch {
        Write-Host 'Instancia legada existente ou exclusividade indisponivel. Nenhuma tarefa iniciada.' -ForegroundColor Red
        exit 3
    }
}

# =====================================================================
# INICIALIZAÇÃO DO MOTOR
# =====================================================================
$ErrorActionPreference = 'SilentlyContinue'
$Global:SCBase       = Split-Path -Parent $PSCommandPath
$Global:SCConfigFile = Join-Path $Global:SCBase 'config.json'

function Get-Config {
    $cfg = [ordered]@{ Empresa = ''; Tecnico = ''; PastaRelatorio = ''; WebhookUrl = '' }
    if (Test-Path $Global:SCConfigFile) {
        try {
            $j = Get-Content $Global:SCConfigFile -Raw -Encoding UTF8 | ConvertFrom-Json
            foreach ($k in @($cfg.Keys)) { if ($j.$k) { $cfg[$k] = "$($j.$k)" } }
        } catch { }
    }
    return $cfg
}
function Save-Config($cfg) {
    $limpo = [ordered]@{}
    foreach ($k in 'Empresa', 'Tecnico', 'PastaRelatorio', 'WebhookUrl') { $limpo[$k] = "$($cfg.$k)".Trim() }
    ConvertTo-Json -InputObject $limpo | Set-Content $Global:SCConfigFile -Encoding UTF8
    Aplicar-Config
}
function Aplicar-Config {
    $Global:SCConfig = Get-Config
    if ($Empresa)    { $Global:SCConfig.Empresa = $Empresa }
    if ($WebhookUrl) { $Global:SCConfig.WebhookUrl = $WebhookUrl }
    $pasta = if ($PastaRelatorio) { $PastaRelatorio } elseif ($Global:SCConfig.PastaRelatorio) { $Global:SCConfig.PastaRelatorio } else { Join-Path $Global:SCBase 'relatorios' }
    $Global:SCPastaRelatorio = $pasta
    $Global:SCBackupDir  = Join-Path $Global:SCBase 'backup'
    $Global:SCLogDir     = Join-Path $Global:SCBase 'logs'
    $Global:SCHistDir    = Join-Path $Global:SCBase 'historico'
    $Global:SCBackupFile = Join-Path $Global:SCBackupDir 'registro.json'
    $Global:SCPlanoFile  = Join-Path $Global:SCBackupDir 'plano_energia.txt'
    New-Item -ItemType Directory -Force -Path $Global:SCBackupDir, $Global:SCLogDir, $Global:SCHistDir, $Global:SCPastaRelatorio | Out-Null
}
Aplicar-Config
$Global:SCLogFile = Join-Path $Global:SCLogDir ("{0}_{1:yyyy-MM-dd_HH-mm}.txt" -f $env:COMPUTERNAME, (Get-Date))
if (-not $Global:SC) { $Global:SC = @{ Relatorio = New-Object Collections.ArrayList; Achados = New-Object Collections.ArrayList; Correcoes = New-Object Collections.ArrayList; Simular = $false; Inicializacao = @(); Saude = $null } }

# ---------- Utilitários ----------
function Log([string]$msg, [string]$nivel = 'info') {
    try { Add-Content -Path $Global:SCLogFile -Value ("[{0:HH:mm:ss}] {1}" -f (Get-Date), $msg) -Encoding UTF8 } catch { }
    if ($Global:Estado) { [void]$Global:Estado.Log.Add(@{ h = (Get-Date -Format 'HH:mm:ss'); m = $msg; n = $nivel }) }
}
function Checar-Cancelamento {
    if ($Global:Estado -and $Global:Estado.Cancelar) {
        $Global:Estado.CancelamentoObservado = $true
        throw [System.OperationCanceledException]::new('Execucao cancelada em checkpoint cooperativo.')
    }
}
function Etapa([string]$texto, [int]$pct) {
    Checar-Cancelamento
    if ($Global:Estado) { $Global:Estado.Etapa = $texto; $Global:Estado.Pct = [math]::Max([int]$Global:Estado.Pct, [math]::Max(0, [math]::Min(99, $pct))) }
    Log $texto 'etapa'
}
function FormatTam([double]$b) {
    if ($b -ge 1GB) { return "{0:N2} GB" -f ($b / 1GB) }
    if ($b -ge 1MB) { return "{0:N1} MB" -f ($b / 1MB) }
    return "{0:N0} KB" -f ($b / 1KB)
}
# Lê uma opção vinda do painel (objeto JSON) com valor padrão
function Opt($o, [string]$nome, $padrao) {
    if ($null -ne $o -and $o.PSObject.Properties[$nome] -and $null -ne $o.$nome) {
        if ($padrao -is [bool]) { return [bool]$o.$nome }
        return $o.$nome
    }
    return $padrao
}
function Get-PerfisUsuarios {
    Get-ChildItem "$env:SystemDrive\Users" -Directory -Force |
        Where-Object { $_.Name -notin 'Public', 'Default', 'Default User', 'All Users', 'defaultuser0' -and (Test-Path (Join-Path $_.FullName 'AppData')) }
}
function Test-Notebook { return [bool](Get-CimInstance Win32_Battery) }

# ---------- Registro com backup ----------
# O formato legado permanece um array JSON. Arquivo ausente e arquivo invalido
# sao estados distintos; nunca sobrescrever um backup que nao foi compreendido.
# HKCU is never a stable backup identity. Only a verified shell owner in the
# same interactive session, matching the elevated token, may authorize a user path.
function Confirmar-SidSessaoRegistro([int]$Sessao, [string]$SidToken, [string[]]$SidsShell) {
    if ($Sessao -le 0 -or $SidToken -notmatch '^S-1-(?:\d+-)+\d+$' -or $SidToken -in 'S-1-5-18','S-1-5-19','S-1-5-20') {
        throw 'Perfil de usuario: sessao ou identidade nao interativa.'
    }
    if (-not $SidsShell -or @($SidsShell | Where-Object { $_ -ne $SidToken }).Count -gt 0) {
        throw 'Perfil de usuario: identidade da sessao nao corresponde ao processo. Alteracao bloqueada.'
    }
    return $SidToken
}
function Get-PerfilRegistroSid {
    $ErrorActionPreference = 'Stop'
    $identidade = [Security.Principal.WindowsIdentity]::GetCurrent()
    try { $sid = $identidade.User.Value } finally { $identidade.Dispose() }
    $processo = [Diagnostics.Process]::GetCurrentProcess()
    try { $sessao = $processo.SessionId } finally { $processo.Dispose() }
    if ($sessao -le 0) { throw 'Perfil de usuario: sessao nao interativa.' }
    $sids = @(
        foreach ($shell in @(Get-CimInstance Win32_Process -Filter "Name = 'explorer.exe' AND SessionId = $sessao" -ErrorAction Stop)) {
            $owner = Invoke-CimMethod -InputObject $shell -MethodName GetOwnerSid -ErrorAction Stop
            if ($null -eq $owner.ReturnValue -or $owner.ReturnValue -ne 0 -or -not $owner.Sid) { throw 'Perfil de usuario: proprietario da sessao nao confirmado.' }
            [string]$owner.Sid
        }
    )
    $confirmado = Confirmar-SidSessaoRegistro $sessao $sid $sids
    if (-not (Test-Path -LiteralPath "Registry::HKEY_USERS\$confirmado" -ErrorAction Stop)) { throw 'Perfil de usuario: hive nao carregado.' }
    return $confirmado
}
function Get-IdentidadeCaminhoRegistro([string]$Path) {
    $sid = $null; $sub = $null; $escopo = $null
    if ($Path -match '^HKLM:\\(.+)$') { $escopo = 'maquina'; $sub = $Matches[1] }
    elseif ($Path -match '^HKCU:\\(.+)$') { $escopo = 'usuario-legado'; $sub = $Matches[1] }
    elseif ($Path -match '^Registry::HKEY_USERS\\(S-1-(?:\d+-)+\d+)\\(.+)$') { $escopo = 'usuario'; $sid = $Matches[1].ToUpperInvariant(); $sub = $Matches[2] }
    else { throw 'Caminho de registro nao suportado.' }
    if ($sub -match '[*?\[\]/\x00-\x1f]' -or @($sub.Split('\') | Where-Object { $_ -in '','.','..' }).Count -gt 0) { throw 'Caminho de registro invalido.' }
    return @{ Escopo = $escopo; Sid = $sid; Sub = $sub }
}
function Resolve-CaminhoRegistro([string]$Path, [switch]$Restaurar) {
    $ErrorActionPreference = 'Stop'
    $info = Get-IdentidadeCaminhoRegistro $Path
    if ($info.Escopo -eq 'maquina') { return "HKLM:\$($info.Sub)" }
    if ($Restaurar -and $info.Escopo -eq 'usuario-legado') { throw 'Backup HKCU legado sem SID: restauracao bloqueada; preserve o arquivo.' }
    $sid = Get-PerfilRegistroSid
    if ($info.Sid -and $info.Sid -ne $sid) { throw 'Perfil de usuario: SID alvo diferente da sessao confirmada.' }
    return "Registry::HKEY_USERS\$sid\$($info.Sub)"
}
function Assert-NomeValorRegistro([string]$Name) {
    if ([string]::IsNullOrWhiteSpace($Name) -or $Name -match '[*?\[\]\x00-\x1f]') { throw 'Nome de valor de registro invalido ou nao suportado.' }
}
# JSON numbers are normally Int32 or Int64 in PS5.1. Do not coerce strings,
# booleans, decimals or nulls into valid registry data. Arrays must not unroll.
function ConvertTo-ValorRegistro([string]$Type, $Value) {
    switch ($Type) {
        'DWord' {
            if (($Value -isnot [int] -and $Value -isnot [long]) -or $Value -lt [int]::MinValue -or $Value -gt 4294967295L) { throw 'DWORD invalido.' }
            if ($Value -gt [int]::MaxValue) { return [int]([long]$Value - 4294967296L) }
            return [int]$Value
        }
        'QWord' {
            if ($Value -isnot [int] -and $Value -isnot [long]) { throw 'QWORD invalido.' }
            return [long]$Value
        }
        'Binary' {
            if ($Value -isnot [array]) { throw 'Binary exige array.' }
            foreach ($v in $Value) {
                if (($v -isnot [byte] -and $v -isnot [int] -and $v -isnot [long]) -or $v -lt 0 -or $v -gt 255) { throw 'Byte de registro invalido.' }
            }
            return ,([byte[]]$Value)
        }
        'MultiString' {
            if ($Value -isnot [array]) { throw 'MultiString exige array.' }
            foreach ($v in $Value) { if ($v -isnot [string]) { throw 'Elemento MultiString invalido.' } }
            return ,([string[]]$Value)
        }
        { $_ -in 'String','ExpandString' } {
            if ($Value -isnot [string]) { throw 'String de registro invalida.' }
            return $Value
        }
        default { throw 'Tipo de registro nao suportado.' }
    }
}
function Assert-BackupRegistroSemAmbiguidade($Itens) {
    foreach ($item in $Itens) {
        $info = Get-IdentidadeCaminhoRegistro $item.Path
        if ($info.Escopo -eq 'usuario-legado' -or ($item.Existed -and $item.Type -eq 'ExpandString' -and $item.Schema -ne 2)) {
            throw 'Backup legado sem identidade ou valor bruto verificavel. Preserve o arquivo; operacao bloqueada.'
        }
    }
}
function ConvertFrom-BackupRegistro([string]$Texto) {
    if ($Texto -notmatch '(?s)^\s*\[.*\]\s*$') { throw 'Backup de registro: esperado array JSON.' }
    if ($Texto -match '^\s*\[\s*\]\s*$') { return }
    $j = ConvertFrom-Json -InputObject $Texto -ErrorAction Stop
    $itens = @($j)
    if ($itens.Count -eq 0) { throw 'Backup de registro: array invalido.' }
    $vistos = @{}
    foreach ($item in $itens) {
        if ($null -eq $item -or $item -is [array] -or $item -isnot [pscustomobject]) { throw 'Backup de registro: entrada invalida.' }
        foreach ($campo in 'Path','Name','Existed','Value','Type','Data') {
            if (-not $item.PSObject.Properties[$campo]) { throw "Backup de registro: campo ausente ($campo)." }
        }
        if ($item.Path -isnot [string] -or [string]::IsNullOrWhiteSpace($item.Path) -or
            $item.Name -isnot [string] -or [string]::IsNullOrWhiteSpace($item.Name) -or
            $item.Existed -isnot [bool] -or $item.Data -isnot [string] -or [string]::IsNullOrWhiteSpace($item.Data)) {
            throw 'Backup de registro: identificacao invalida.'
        }
        $info = Get-IdentidadeCaminhoRegistro $item.Path
        Assert-NomeValorRegistro $item.Name
        if ($item.PSObject.Properties['Schema']) {
            if (($item.Schema -isnot [int] -and $item.Schema -isnot [long]) -or $item.Schema -ne 2 -or $info.Escopo -eq 'usuario-legado') {
                throw 'Backup de registro: versao ou identidade invalida.'
            }
        }
        if ($item.Existed) {
            if ($item.Type -isnot [string] -or $item.Type -notin 'DWord','QWord','String','ExpandString','Binary','MultiString' -or $null -eq $item.Value) {
                throw 'Backup de registro: tipo ou valor original invalido.'
            }
            $null = ConvertTo-ValorRegistro $item.Type $item.Value
        } elseif ($null -ne $item.Type -or $null -ne $item.Value) { throw 'Backup de registro: ausencia original inconsistente.' }
        $chave = "$($item.Path.Length):$($item.Path)$($item.Name)"
        if ($vistos.ContainsKey($chave)) { throw 'Backup de registro: entrada duplicada.' }
        $vistos[$chave] = $true
    }
    return $itens
}
function Get-BackupEstado {
    $ErrorActionPreference = 'Stop'
    $arquivo = $Global:SCBackupFile
    $pasta = Get-Item -LiteralPath ([IO.Path]::GetDirectoryName($arquivo)) -Force -ErrorAction Stop
    if ($pasta -isnot [IO.DirectoryInfo] -or ($pasta.Attributes -band [IO.FileAttributes]::ReparsePoint)) {
        throw 'Pasta de backup invalida ou redirecionada.'
    }
    try { $item = Get-Item -LiteralPath $arquivo -Force -ErrorAction Stop }
    catch [System.Management.Automation.ItemNotFoundException] {
        return @{ Existe = $false; Texto = $null; Itens = @() }
    }
    if ($item -isnot [IO.FileInfo] -or ($item.Attributes -band [IO.FileAttributes]::ReparsePoint)) {
        throw 'Arquivo de backup invalido ou redirecionado.'
    }
    $texto = [IO.File]::ReadAllText($arquivo, [Text.UTF8Encoding]::new($false, $true))
    $itens = @(ConvertFrom-BackupRegistro $texto)
    return @{ Existe = $true; Texto = $texto; Itens = $itens }
}
function Get-Backup { return (Get-BackupEstado).Itens }
function Assert-BackupRegistroInalterado($Anterior) {
    $atual = Get-BackupEstado
    if ($atual.Existe -ne $Anterior.Existe -or -not [string]::Equals($atual.Texto, $Anterior.Texto, [StringComparison]::Ordinal)) {
        throw 'Backup de registro mudou durante a operacao. Tente novamente.'
    }
}
function Salvar-BackupRegistro($Anterior, [object[]]$Itens) {
    $ErrorActionPreference = 'Stop'
    Assert-BackupRegistroInalterado $Anterior
    $arquivo = $Global:SCBackupFile
    $texto = ConvertTo-Json -InputObject @($Itens) -Depth 5 -ErrorAction Stop
    $validado = @(ConvertFrom-BackupRegistro $texto)
    if ($validado.Count -ne $Itens.Count) { throw 'Backup de registro: quantidade serializada divergente.' }
    $temp = Join-Path ([IO.Path]::GetDirectoryName($arquivo)) ('.registro_' + [guid]::NewGuid().ToString('N') + '.tmp')
    $criado = $false
    try {
        $bytes = [Text.UTF8Encoding]::new($false, $true).GetBytes($texto)
        $stream = [IO.File]::Open($temp, [IO.FileMode]::CreateNew, [IO.FileAccess]::Write, [IO.FileShare]::None)
        $criado = $true
        try { $stream.Write($bytes, 0, $bytes.Length); $stream.Flush($true) } finally { $stream.Dispose() }
        $lido = [IO.File]::ReadAllText($temp, [Text.UTF8Encoding]::new($false, $true))
        if (-not [string]::Equals($lido, $texto, [StringComparison]::Ordinal)) { throw 'Backup de registro: leitura de verificacao divergente.' }
        $null = @(ConvertFrom-BackupRegistro $lido)
        Assert-BackupRegistroInalterado $Anterior
        if ($Anterior.Existe) { [IO.File]::Replace($temp, $arquivo, [NullString]::Value) }
        else { [IO.File]::Move($temp, $arquivo) }
        $publicado = Get-BackupEstado
        if (-not $publicado.Existe -or -not [string]::Equals($publicado.Texto, $texto, [StringComparison]::Ordinal)) {
            throw 'Backup de registro: verificacao apos publicacao falhou.'
        }
    } finally {
        if ($criado -and [IO.File]::Exists($temp)) {
            try { [IO.File]::Delete($temp) } catch { Log 'Nao foi possivel remover arquivo temporario de backup.' 'aviso' }
        }
    }
}
function Set-RegSeguro($Path, $Name, $Value, $Type = 'DWord') {
    $ErrorActionPreference = 'Stop'
    $estadoBackup = Get-BackupEstado
    $backup = @($estadoBackup.Itens)
    Assert-BackupRegistroSemAmbiguidade $backup
    $Path = Resolve-CaminhoRegistro $Path
    Assert-NomeValorRegistro $Name
    $Value = ConvertTo-ValorRegistro $Type $Value
    if (-not ($backup | Where-Object { $_.Path -eq $Path -and $_.Name -eq $Name })) {
        $existe = $false; $antigo = $null; $tipoAntigo = $null
        if (Test-Path -LiteralPath $Path -ErrorAction Stop) {
            $item = Get-Item -LiteralPath $Path -ErrorAction Stop
            if ($item.GetValueNames() -contains $Name) {
                $existe = $true
                $tipoAntigo = $item.GetValueKind($Name).ToString()
                $antigo = $item.GetValue($Name, $null, [Microsoft.Win32.RegistryValueOptions]::DoNotExpandEnvironmentNames)
                $null = ConvertTo-ValorRegistro $tipoAntigo $antigo
            }
        }
        $backup += [pscustomobject]@{ Schema = 2; Path = $Path; Name = $Name; Existed = $existe; Value = $antigo; Type = $tipoAntigo; Data = (Get-Date -Format 'dd/MM/yyyy HH:mm') }
        Salvar-BackupRegistro $estadoBackup $backup
    } else { Assert-BackupRegistroInalterado $estadoBackup }
    # Revalidate the explicit SID immediately before registry access.
    $Path = Resolve-CaminhoRegistro $Path
    if (-not (Test-Path -LiteralPath $Path -ErrorAction Stop)) { New-Item -Path $Path -Force -ErrorAction Stop | Out-Null }
    New-ItemProperty -LiteralPath $Path -Name $Name -Value $Value -PropertyType $Type -Force -ErrorAction Stop | Out-Null
    $mostrar = if ($Value -is [byte[]]) { 'binário' } else { "$Value" }
    Log "  [registro] $Path\$Name = $mostrar" 'detalhe'
}
# ---------- Plano de energia com backup verificado ----------
function ConvertTo-PlanoGuid([string]$Texto) {
    $id = [guid]::Empty
    if (-not [guid]::TryParseExact($Texto.Trim(), 'D', [ref]$id) -or $id -eq [guid]::Empty) { throw 'GUID de plano de energia invalido.' }
    return $id.ToString('D')
}
function Get-PlanoAtivo {
    $codigo = Executar-Nativo 'powercfg.exe' @('/getactivescheme')
    if ($codigo -ne 0) { throw "Consulta do plano de energia falhou (codigo $codigo)." }
    $ids = [regex]::Matches(($Global:SC.UltimaSaida -join "`n"), '(?i)(?<![0-9a-f-])[0-9a-f]{8}-[0-9a-f]{4}-[0-9a-f]{4}-[0-9a-f]{4}-[0-9a-f]{12}(?![0-9a-f-])')
    if ($ids.Count -ne 1) { throw 'Consulta do plano de energia sem GUID inequivoco.' }
    return (ConvertTo-PlanoGuid $ids[0].Value)
}
function Get-BackupPlanoEstado {
    $ErrorActionPreference = 'Stop'
    $arquivo = $Global:SCPlanoFile
    $pasta = Get-Item -LiteralPath ([IO.Path]::GetDirectoryName($arquivo)) -Force -ErrorAction Stop
    if ($pasta -isnot [IO.DirectoryInfo] -or ($pasta.Attributes -band [IO.FileAttributes]::ReparsePoint)) { throw 'Pasta de backup de energia invalida ou redirecionada.' }
    try { $item = Get-Item -LiteralPath $arquivo -Force -ErrorAction Stop }
    catch [System.Management.Automation.ItemNotFoundException] { return @{ Existe = $false; Texto = $null; Guid = $null } }
    if ($item -isnot [IO.FileInfo] -or ($item.Attributes -band [IO.FileAttributes]::ReparsePoint)) { throw 'Arquivo de backup de energia invalido ou redirecionado.' }
    $texto = [IO.File]::ReadAllText($arquivo, [Text.UTF8Encoding]::new($false, $true))
    return @{ Existe = $true; Texto = $texto; Guid = (ConvertTo-PlanoGuid $texto) }
}
function Assert-BackupPlanoInalterado($Anterior) {
    $atual = Get-BackupPlanoEstado
    if ($atual.Existe -ne $Anterior.Existe -or -not [string]::Equals($atual.Texto, $Anterior.Texto, [StringComparison]::Ordinal)) { throw 'Backup de energia mudou durante a operacao.' }
}
function Salvar-BackupPlano($Anterior, [string]$Plano) {
    $ErrorActionPreference = 'Stop'
    $id = ConvertTo-PlanoGuid $Plano
    Assert-BackupPlanoInalterado $Anterior
    if ($Anterior.Existe) { return $Anterior }
    $arquivo = $Global:SCPlanoFile
    $temp = Join-Path ([IO.Path]::GetDirectoryName($arquivo)) ('.plano_' + [guid]::NewGuid().ToString('N') + '.tmp')
    $criado = $false
    try {
        $bytes = [Text.Encoding]::ASCII.GetBytes($id)
        $stream = [IO.File]::Open($temp, [IO.FileMode]::CreateNew, [IO.FileAccess]::Write, [IO.FileShare]::None)
        $criado = $true
        try { $stream.Write($bytes, 0, $bytes.Length); $stream.Flush($true) } finally { $stream.Dispose() }
        if ([IO.File]::ReadAllText($temp) -cne $id) { throw 'Verificacao do backup de energia falhou.' }
        Assert-BackupPlanoInalterado $Anterior
        [IO.File]::Move($temp, $arquivo) # nunca substitui o original
        $publicado = Get-BackupPlanoEstado
        if (-not $publicado.Existe -or $publicado.Texto -cne $id) { throw 'Backup de energia publicado diverge do candidato.' }
        return $publicado
    } finally {
        if ($criado -and [IO.File]::Exists($temp)) {
            try { [IO.File]::Delete($temp) } catch { Log 'Nao foi possivel remover temporario de energia.' 'aviso' }
        }
    }
}
function Set-PlanoSeguro([string]$Plano) {
    $ErrorActionPreference = 'Stop'
    $destino = ConvertTo-PlanoGuid $Plano
    $backup = Get-BackupPlanoEstado
    $atual = Get-PlanoAtivo
    if ($atual -eq $destino) { Log 'Plano solicitado ja esta ativo; nenhuma alteracao.' 'info'; return }
    $protegido = Salvar-BackupPlano $backup $atual
    if ((Get-PlanoAtivo) -ne $atual) { throw 'Plano ativo mudou antes da alteracao.' }
    Assert-BackupPlanoInalterado $protegido
    $codigo = Executar-Nativo 'powercfg.exe' @('/setactive', $destino)
    if ($codigo -ne 0) { throw "Alteracao do plano falhou (codigo $codigo). Backup preservado." }
    if ((Get-PlanoAtivo) -ne $destino) { throw 'Plano solicitado nao confirmado. Backup preservado.' }
}
function Novo-PontoRestauracao {
    Log "Criando ponto de restauração do sistema..." 'info'
    # Nao habilitar a protecao do sistema implicitamente; respeitar a configuracao vigente.
    try {
        Checkpoint-Computer -Description "StationCare Enterprise" -RestorePointType MODIFY_SETTINGS -ErrorAction Stop
        Log "  Ponto de restauração criado." 'ok'; return $true
    } catch {
        Log "  Não foi possível criar agora (limite de 1 a cada 24h ou proteção desativada por política)." 'aviso'; return $false
    }
}

# ---------- Status ao vivo ----------
function Get-UltimoDesligamento {
    # 1074 = desligar/reiniciar por usuário/programa, 6008 = inesperado, 6006 = normal
    $ultUsuario = Get-WinEvent -FilterHashtable @{ LogName = 'System'; Id = 1074 } -MaxEvents 1 -ErrorAction SilentlyContinue
    $ultInesp   = Get-WinEvent -FilterHashtable @{ LogName = 'System'; Id = 6008 } -MaxEvents 1 -ErrorAction SilentlyContinue
    $ultNormal  = Get-WinEvent -FilterHashtable @{ LogName = 'System'; Id = 6006 } -MaxEvents 1 -ErrorAction SilentlyContinue
    $txt = 'sem registro'; $inesp = $false
    if ($ultInesp -and (-not $ultUsuario -or $ultInesp.TimeCreated -gt $ultUsuario.TimeCreated)) {
        $txt = "{0:dd/MM/yyyy HH:mm} - INESPERADO (queda de energia, botão ou travamento)" -f $ultInesp.TimeCreated; $inesp = $true
    } elseif ($ultUsuario) {
        $tipo = "$($ultUsuario.Properties[4].Value)".ToLower()
        $quem = "$($ultUsuario.Properties[6].Value)"
        $prog = (Split-Path -Leaf "$($ultUsuario.Properties[0].Value)") -replace '\s*\(.*$', ''
        $txt = "{0:dd/MM/yyyy HH:mm} - {1} por {2} ({3})" -f $ultUsuario.TimeCreated, $tipo, $quem, $prog
    } elseif ($ultNormal) {
        $txt = "{0:dd/MM/yyyy HH:mm} - desligamento normal" -f $ultNormal.TimeCreated
    }
    return @{ Texto = $txt; Inesperado = $inesp }
}

function Get-StatusPC {
    $os = Get-CimInstance Win32_OperatingSystem
    $cs = Get-CimInstance Win32_ComputerSystem
    $uptime = (Get-Date) - $os.LastBootUpTime
    if (-not $Global:SCCacheStatus -or ((Get-Date) - $Global:SCCacheStatus.Quando).TotalSeconds -gt 120) {
        $Global:SCCacheStatus = @{
            Quando = Get-Date; Desl = Get-UltimoDesligamento; Notebook = Test-Notebook
            FastStartup = (Get-ItemProperty 'HKLM:\SYSTEM\CurrentControlSet\Control\Session Manager\Power').HiberbootEnabled -eq 1
        }
    }
    $c = $Global:SCCacheStatus
    $ramTotal = [double]$os.TotalVisibleMemorySize * 1KB
    $ramLivre = [double]$os.FreePhysicalMemory * 1KB
    $cpu = [double](Get-CimInstance Win32_PerfFormattedData_PerfOS_Processor -Filter "Name='_Total'").PercentProcessorTime
    $disco = Get-CimInstance Win32_LogicalDisk -Filter "DeviceID='$env:SystemDrive'"
    $pend = (Test-Path 'HKLM:\SOFTWARE\Microsoft\Windows\CurrentVersion\Component Based Servicing\RebootPending') -or
            (Test-Path 'HKLM:\SOFTWARE\Microsoft\Windows\CurrentVersion\WindowsUpdate\Auto Update\RebootRequired')
    return [ordered]@{
        estacao       = $env:COMPUTERNAME
        usuario       = "$($cs.UserName)"
        dominio       = "$($cs.Domain)"
        modelo        = ("{0} {1}" -f $cs.Manufacturer, $cs.Model).Trim()
        windows       = ("{0} (build {1})" -f $os.Caption, $os.BuildNumber)
        ligadoDesde   = ("{0:dd/MM/yyyy HH:mm}" -f $os.LastBootUpTime)
        uptimeDias    = [math]::Round($uptime.TotalDays, 1)
        uptimeTexto   = ("{0} dia(s) e {1} h" -f $uptime.Days, $uptime.Hours)
        desligamento  = $c.Desl.Texto
        inesperado    = [bool]$c.Desl.Inesperado
        fastStartup   = [bool]$c.FastStartup
        notebook      = [bool]$c.Notebook
        rebootPendente = [bool]$pend
        ramTotal      = $ramTotal
        ramUsada      = $ramTotal - $ramLivre
        ramPct        = [math]::Round(($ramTotal - $ramLivre) / $ramTotal * 100, 0)
        ramTexto      = ("{0} de {1}" -f (FormatTam ($ramTotal - $ramLivre)), (FormatTam $ramTotal))
        cpuPct        = [math]::Round($cpu, 0)
        discoPctLivre = if ($disco.Size) { [math]::Round($disco.FreeSpace / $disco.Size * 100, 0) } else { 0 }
        discoTexto    = if ($disco.Size) { ("{0} livres de {1}" -f (FormatTam $disco.FreeSpace), (FormatTam $disco.Size)) } else { '' }
        backup        = [bool]((Test-Path $Global:SCBackupFile) -or (Test-Path $Global:SCPlanoFile))
        saude         = if ($Global:Estado) { $Global:Estado.Saude } else { $Global:SC.Saude }
        versao        = $Global:SCVersao
        empresa       = $Global:SCConfig.Empresa
    }
}
