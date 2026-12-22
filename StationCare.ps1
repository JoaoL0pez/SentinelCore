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
try {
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

# =====================================================================
# 1. DIAGNÓSTICO + RELATÓRIO
# =====================================================================
function Add-ItemDiag($secao, $nome, $valor, $status = 'ok', [string]$regraScore = '') {
    [void]$Global:SC.Relatorio.Add([pscustomobject]@{ Secao = $secao; Nome = $nome; Valor = "$valor"; Status = $status; RegraScore = $regraScore })
    $nivel = switch ($status) { 'erro' { 'erro' } 'aviso' { 'aviso' } 'desconhecido' { 'aviso' } default { 'detalhe' } }
    Log ("  {0}: {1}" -f $nome, $valor) $nivel
}

# Coletas delimitadas: erro de consulta não equivale a ausência de proteção.
function Invoke-ColetaDiag([scriptblock]$consulta) {
    $ErrorActionPreference = 'Stop'
    try {
        $dados = @(& $consulta | Where-Object { $null -ne $_ })
        return @{ Ok = $true; Dados = $dados }
    } catch {
        return @{ Ok = $false; Dados = @() }
    }
}
function Coletar-SegurancaDiag {
    $s = 'Segurança'
    $q = Invoke-ColetaDiag { Get-CimInstance -Namespace root\SecurityCenter2 -ClassName AntiVirusProduct -ErrorAction Stop }
    if (-not $q.Ok) { Add-ItemDiag $s 'Antivírus' 'Consulta indisponível' 'desconhecido' }
    elseif (-not $q.Dados.Count) { Add-ItemDiag $s 'Antivírus' 'Nenhum produto retornado pelo Security Center; verificar proteção' 'desconhecido' }
    else {
        foreach ($av in $q.Dados) {
            $nome = "Antivírus: $($av.displayName)"
            [uint32]$estadoNumerico = 0
            if (-not [uint32]::TryParse("$($av.productState)", [ref]$estadoNumerico) -or $estadoNumerico -gt 16777215) {
                Add-ItemDiag $s $nome 'Estado indisponível ou inválido' 'desconhecido'; continue
            }
            $hex = '{0:X6}' -f $estadoNumerico
            $estado = $hex.Substring(2, 2); $assinatura = $hex.Substring(4, 2)
            if ($estado -notin '00','01','10','11' -or $assinatura -notin '00','10') {
                Add-ItemDiag $s $nome 'Estado não interpretado; verificar no produto' 'desconhecido'; continue
            }
            $ativo = $estado -in '10','11'; $atual = $assinatura -eq '00'
            $stAv = if ($ativo -and $atual) { 'ok' } elseif ($ativo) { 'aviso' } else { 'erro' }
            Add-ItemDiag $s $nome ("{0}, {1}" -f $(if ($ativo) { 'ativo' } else { 'DESATIVADO' }), $(if ($atual) { 'atualizado' } else { 'DESATUALIZADO' })) $stAv
        }
    }
    $q = Invoke-ColetaDiag { Get-NetFirewallProfile -ErrorAction Stop }
    foreach ($nome in 'Domain','Private','Public') {
        $fw = @($q.Dados | Where-Object Name -eq $nome)
        $enabled = if ($fw.Count -eq 1) { "$($fw[0].Enabled)" } else { '' }
        if (-not $q.Ok -or $enabled -notin 'True','False') { Add-ItemDiag $s "Firewall ($nome)" 'Estado indisponível' 'desconhecido' }
        elseif ($enabled -eq 'True') { Add-ItemDiag $s "Firewall ($nome)" 'ativo' 'ok' }
        else { Add-ItemDiag $s "Firewall ($nome)" 'DESATIVADO' 'erro' }
    }
    $q = Invoke-ColetaDiag { Get-BitLockerVolume -MountPoint $env:SystemDrive -ErrorAction Stop }
    $nome = "BitLocker ($env:SystemDrive)"
    $protecao = if ($q.Dados.Count -eq 1) { "$($q.Dados[0].ProtectionStatus)" } else { '' }
    if (-not $q.Ok -or $protecao -notin 'On','Off') { Add-ItemDiag $s $nome 'Estado indisponível' 'desconhecido' }
    elseif ($protecao -eq 'On') { Add-ItemDiag $s $nome 'proteção ativa' 'ok' }
    else { Add-ItemDiag $s $nome 'proteção desativada' 'aviso' }
    $q = Invoke-ColetaDiag { Get-ItemProperty 'HKLM:\SOFTWARE\Microsoft\Windows\CurrentVersion\Policies\System' -Name EnableLUA -ErrorAction Stop }
    $uac = if ($q.Dados.Count -eq 1) { "$($q.Dados[0].EnableLUA)" } else { '' }
    $nome = 'Controle de Conta de Usuário (UAC)'
    if (-not $q.Ok -or $uac -notin '0','1') { Add-ItemDiag $s $nome 'Estado indisponível' 'desconhecido' }
    elseif ($uac -eq '1') { Add-ItemDiag $s $nome 'ativo' 'ok' }
    else { Add-ItemDiag $s $nome 'DESATIVADO' 'erro' }
}
function Coletar-BateriaDiag {
    $q = Invoke-ColetaDiag { Get-CimInstance -ClassName Win32_Battery -ErrorAction Stop }
    if (-not $q.Ok) { Add-ItemDiag 'Hardware' 'Saúde da bateria' 'Consulta indisponível' 'desconhecido'; return }
    if (-not $q.Dados.Count) { Add-ItemDiag 'Hardware' 'Saúde da bateria' 'Nenhuma bateria retornada pelo provedor' 'nao_aplicavel'; return }
    $f = Invoke-ColetaDiag { Get-CimInstance -Namespace root\wmi -ClassName BatteryFullChargedCapacity -ErrorAction Stop }
    $p = Invoke-ColetaDiag { Get-CimInstance -Namespace root\wmi -ClassName BatteryStaticData -ErrorAction Stop }
    # Não combinar capacidades de baterias distintas.
    if (-not $f.Ok -or -not $p.Ok -or $q.Dados.Count -ne 1 -or $f.Dados.Count -ne 1 -or $p.Dados.Count -ne 1 -or
        -not $f.Dados[0].InstanceName -or $f.Dados[0].InstanceName -ne $p.Dados[0].InstanceName -or
        $f.Dados[0].FullChargedCapacity -le 0 -or -not $p.Dados[0].DesignedCapacity -or $p.Dados[0].DesignedCapacity -le 0) {
        Add-ItemDiag 'Hardware' 'Saúde da bateria' 'Capacidade não verificada' 'desconhecido'; return
    }
    $saude = [double]$f.Dados[0].FullChargedCapacity / $p.Dados[0].DesignedCapacity * 100
    Add-ItemDiag 'Hardware' 'Saúde da bateria' ("{0:N0}% da capacidade original" -f $saude) $(if ($saude -lt 60) { 'aviso' } else { 'ok' })
}

function Diagnostico($o) {
    $chamado = "$(Opt $o 'chamado' '')".Trim()
    $comAnalise = Opt $o 'analise' $true
    $Global:SC.Relatorio.Clear(); $Global:SC.Achados.Clear(); $Global:SC.Correcoes.Clear()
    $os   = Get-CimInstance Win32_OperatingSystem
    $cs   = Get-CimInstance Win32_ComputerSystem
    $bios = Get-CimInstance Win32_BIOS
    $cpu  = Get-CimInstance Win32_Processor | Select-Object -First 1

    # --- Identificação
    Etapa 'Identificação da estação' 5
    $s = 'Identificação'
    Add-ItemDiag $s 'Nome do computador' $env:COMPUTERNAME
    Add-ItemDiag $s 'Domínio / grupo de trabalho' $cs.Domain
    Add-ItemDiag $s 'Usuário logado' $cs.UserName
    Add-ItemDiag $s 'Fabricante / modelo' ("{0} {1}" -f $cs.Manufacturer, $cs.Model)
    Add-ItemDiag $s 'Número de série' $bios.SerialNumber
    Add-ItemDiag $s 'Sistema' ("{0} (build {1})" -f $os.Caption, $os.BuildNumber)
    $uptime = (Get-Date) - $os.LastBootUpTime
    Add-ItemDiag $s 'Ligado desde (último boot)' ("{0:dd/MM/yyyy HH:mm} - há {1} dia(s) e {2} h" -f $os.LastBootUpTime, $uptime.Days, $uptime.Hours) $(if ($uptime.TotalDays -gt 7) { 'aviso' } else { 'ok' }) -regraScore 'UPTIME-001'
    $desl = Get-UltimoDesligamento
    Add-ItemDiag $s 'Último desligamento' $desl.Texto $(if ($desl.Inesperado) { 'erro' } else { 'ok' })
    if ((Get-ItemProperty 'HKLM:\SYSTEM\CurrentControlSet\Control\Session Manager\Power').HiberbootEnabled -eq 1) {
        Add-ItemDiag $s 'Inicialização Rápida' 'ativa: "Desligar" não reinicia o Windows de verdade, só "Reiniciar" limpa a memória' 'info'
    }

    # --- Hardware
    Etapa 'Hardware: processador, memória, discos e bateria' 15
    $s = 'Hardware'
    Add-ItemDiag $s 'Processador' ("{0} ({1} núcleos / {2} threads)" -f $cpu.Name.Trim(), $cpu.NumberOfCores, $cpu.NumberOfLogicalProcessors)
    $cargaCpu = [double](Get-CimInstance Win32_PerfFormattedData_PerfOS_Processor -Filter "Name='_Total'").PercentProcessorTime
    Add-ItemDiag $s 'Uso de CPU agora' ("{0:N0}%" -f $cargaCpu) $(if ($cargaCpu -ge 85) { 'aviso' } else { 'ok' }) -regraScore 'CPU-001'
    $ramTotal = [double]$os.TotalVisibleMemorySize * 1KB; $ramLivre = [double]$os.FreePhysicalMemory * 1KB
    $usoRam = 100 - $ramLivre / $ramTotal * 100
    $stRam = 'ok'; if ($ramTotal -lt 7.5GB) { $stRam = 'aviso' }; if ($usoRam -ge 85) { $stRam = 'aviso' }
    Add-ItemDiag $s 'Memória RAM' ("{0:N0}% em uso - {1} de {2}, {3} livre" -f $usoRam, (FormatTam ($ramTotal - $ramLivre)), (FormatTam $ramTotal), (FormatTam $ramLivre)) $stRam -regraScore 'RAM-001'
    $pentes = @(Get-CimInstance Win32_PhysicalMemory)
    $velocidade = ($pentes | Measure-Object ConfiguredClockSpeed -Maximum).Maximum
    $slots = (Get-CimInstance Win32_PhysicalMemoryArray | Measure-Object MemoryDevices -Sum).Sum
    $txtPentes = "{0} pente(s): {1}{2}{3}" -f $pentes.Count, (($pentes | ForEach-Object { FormatTam $_.Capacity }) -join ' + '),
        $(if ($velocidade) { " a $velocidade MHz" } else { '' }), $(if ($slots) { " ($slots slots na placa)" } else { '' })
    $umPente = ($pentes.Count -eq 1)
    Add-ItemDiag $s 'Pentes de memória' ($txtPentes + $(if ($umPente) { ' - pente único: adicionar outro igual ativa o dual channel (mais rápido)' } else { '' })) $(if ($umPente) { 'aviso' } else { 'ok' })
    foreach ($d in Get-PhysicalDisk) {
        $rel = $d | Get-StorageReliabilityCounter
        $extra = ''
        if ($rel.Wear) { $extra += " | desgaste $($rel.Wear)%" }
        if ($rel.Temperature) { $extra += " | $($rel.Temperature) °C" }
        if ($rel.PowerOnHours) { $extra += " | $($rel.PowerOnHours) h ligado" }
        $stDisco = 'ok'
        if ($d.HealthStatus -ne 'Healthy' -or $rel.Wear -gt 80) { $stDisco = 'erro' } elseif ($d.MediaType -eq 'HDD') { $stDisco = 'aviso' }
        Add-ItemDiag $s ("Disco: {0}" -f $d.FriendlyName) ("{0} {1} - saúde: {2}{3}" -f $d.MediaType, (FormatTam $d.Size), $d.HealthStatus, $extra) $stDisco
    }
    foreach ($v in Get-Volume | Where-Object { $_.DriveLetter -and $_.Size -gt 0 -and $_.DriveType -eq 'Fixed' }) {
        $pct = $v.SizeRemaining / $v.Size * 100
        $stVol = 'ok'; if ($pct -lt 15) { $stVol = 'aviso' }; if ($pct -lt 5) { $stVol = 'erro' }
        Add-ItemDiag $s ("Unidade {0}:" -f $v.DriveLetter) ("{0} livres de {1} ({2:N0}%)" -f (FormatTam $v.SizeRemaining), (FormatTam $v.Size), $pct) $stVol -regraScore $(if ("$($v.DriveLetter):" -eq $env:SystemDrive) { 'DISK-SYSTEM-FREE-001' } else { '' })
    }
    Coletar-BateriaDiag

    # --- Segurança
    Etapa 'Segurança: antivírus, firewall e criptografia' 28
    $s = 'Segurança'
    Coletar-SegurancaDiag

    # --- Atualizações
    Etapa 'Atualizações e dispositivos' 38
    $s = 'Atualizações'
    $ultima = Get-HotFix | Where-Object InstalledOn | Sort-Object InstalledOn -Descending | Select-Object -First 1
    if ($ultima) {
        $dias = [int]((Get-Date) - $ultima.InstalledOn).TotalDays
        Add-ItemDiag $s 'Última atualização instalada' ("{0} em {1:dd/MM/yyyy} ({2} dias)" -f $ultima.HotFixID, $ultima.InstalledOn, $dias) $(if ($dias -gt 45) { 'erro' } elseif ($dias -gt 30) { 'aviso' } else { 'ok' })
    }
    $pend = (Test-Path 'HKLM:\SOFTWARE\Microsoft\Windows\CurrentVersion\Component Based Servicing\RebootPending') -or
            (Test-Path 'HKLM:\SOFTWARE\Microsoft\Windows\CurrentVersion\WindowsUpdate\Auto Update\RebootRequired')
    Add-ItemDiag $s 'Reinicialização pendente' $(if ($pend) { 'SIM - reinicie para concluir atualizações' } else { 'não' }) $(if ($pend) { 'aviso' } else { 'ok' }) -regraScore 'REBOOT-001'
    # 22 = desativado pelo usuário, 24/45 = dispositivo desconectado (não é problema)
    $prob = @(Get-CimInstance Win32_PnPEntity | Where-Object { $_.ConfigManagerErrorCode -and $_.ConfigManagerErrorCode -notin 22, 24, 45 })
    Add-ItemDiag $s 'Dispositivos com problema' $(if ($prob) { ($prob | ForEach-Object { $_.Name }) -join '; ' } else { 'nenhum' }) $(if ($prob) { 'aviso' } else { 'ok' }) -regraScore 'PNP-001'

    # --- Rede
    Etapa 'Rede e conectividade' 45
    $s = 'Rede'
    foreach ($n in Get-NetIPConfiguration | Where-Object { $_.IPv4DefaultGateway }) {
        Add-ItemDiag $s ("Adaptador: {0}" -f $n.InterfaceAlias) ("IP {0} | gateway {1} | DNS {2}" -f ($n.IPv4Address.IPAddress -join ', '), $n.IPv4DefaultGateway.NextHop, (($n.DNSServer.ServerAddresses | Select-Object -Unique) -join ', '))
    }
    $internet = Test-NetConnection -ComputerName 'www.microsoft.com' -Port 443 -InformationLevel Quiet -WarningAction SilentlyContinue
    Add-ItemDiag $s 'Acesso à internet (HTTPS)' $(if ($internet) { 'OK' } else { 'FALHOU' }) $(if ($internet) { 'ok' } else { 'erro' })

    # --- Desempenho
    Etapa 'Desempenho e inicialização' 52
    $s = 'Desempenho'
    $startup = @(Get-CimInstance Win32_StartupCommand)
    Add-ItemDiag $s 'Programas na inicialização' $startup.Count $(if ($startup.Count -gt 12) { 'aviso' } else { 'ok' }) -regraScore 'STARTUP-001'
    $plano = (powercfg /getactivescheme) -replace '.*\((.*)\).*', '$1'
    Add-ItemDiag $s 'Plano de energia' $plano
    $tempUsuarios = 0
    foreach ($p in Get-PerfisUsuarios) { $tempUsuarios += [double](Get-ChildItem (Join-Path $p.FullName 'AppData\Local\Temp') -Recurse -Force -File | Measure-Object Length -Sum).Sum }
    Add-ItemDiag $s 'Temporários (todos os usuários)' (FormatTam $tempUsuarios) $(if ($tempUsuarios -gt 2GB) { 'aviso' } else { 'ok' })
    $top = Get-Process | Sort-Object WorkingSet64 -Descending | Select-Object -First 5 | ForEach-Object { "{0} ({1})" -f $_.ProcessName, (FormatTam $_.WorkingSet64) }
    Add-ItemDiag $s 'Maiores consumidores de memória' ($top -join '; ')

    if ($comAnalise) { Analisar-Problemas 58 92 }

    Etapa 'Gerando relatório' 95
    $arq = Exportar-Relatorio $chamado
    $res = Resumo-Diagnostico
    Log ("Resumo: índice de saúde {0}/100 - {1} crítico(s), {2} aviso(s)" -f $res.saude, $res.erros, $res.avisos) $(if ($res.erros) { 'erro' } elseif ($res.avisos -or $res.desconhecidos) { 'aviso' } else { 'ok' })
    if ($res.desconhecidos) { Log "Coleta incompleta: $($res.desconhecidos) item(ns) não verificado(s)." 'aviso' }
    Log "Relatório salvo: $($arq.Html)" 'ok'
    $res.relatorio = $arq.Nome
    $res.itens = @($Global:SC.Relatorio)
    $res.achados = @($Global:SC.Achados)
    $res.correcoes = @($Global:SC.Correcoes)
    return $res
}

# Closed penalty groups. A group is a scoring policy, not a claim of common root cause.
function Get-SCPenalidadesDiag($relatorio, $achados) {
    $permitidos = @('UPTIME-001','CPU-001','RAM-001','REBOOT-001','PNP-001','STARTUP-001','DISK-SYSTEM-FREE-001')
    $grupos = @{}; $erros = 0; $avisos = 0
    foreach ($fonte in @(@{ Itens = $relatorio; Campo = 'Status' }, @{ Itens = $achados; Campo = 'Gravidade' })) {
        foreach ($item in $fonte.Itens) {
            $estado = $item.($fonte.Campo)
            if ($estado -cnotin 'erro','aviso') { continue }
            $id = $item.RegraScore
            if ($id -is [string] -and $id -cin $permitidos) {
                $peso = if ($estado -ceq 'erro') { 12 } else { 4 }
                if (-not $grupos.ContainsKey($id) -or $peso -gt $grupos[$id]) { $grupos[$id] = $peso }
            } elseif ($estado -ceq 'erro') { $erros++ }
            else { $avisos++ }
        }
    }
    foreach ($peso in $grupos.Values) {
        if ($peso -eq 12) { $erros++ } else { $avisos++ }
    }
    return @{ erros = $erros; avisos = $avisos }
}

# A numeric index is not an assertion of overall health. Severity remains visible.
function Get-SCRotuloScore($nivel, $desconhecidos) {
    $rotulo = switch -CaseSensitive ($nivel) {
        'critico' { 'Crítico' }
        'atencao' { 'Requer atenção' }
        'sem_penalidades' { if ($desconhecidos) { 'Coleta incompleta' } else { 'Sem penalidades conhecidas' } }
        default { 'Índice histórico (regra anterior ou não identificada)' }
    }
    if ($desconhecidos -and $nivel -cne 'sem_penalidades') { $rotulo += ' / coleta incompleta' }
    return $rotulo
}

function Resumo-Diagnostico {
    $penalidades = Get-SCPenalidadesDiag $Global:SC.Relatorio $Global:SC.Achados
    $erros = $penalidades.erros; $avisos = $penalidades.avisos
    $ok     = @($Global:SC.Relatorio | Where-Object Status -eq 'ok').Count
    $desconhecidos = @($Global:SC.Relatorio | Where-Object Status -eq 'desconhecido').Count + @($Global:SC.Achados | Where-Object Gravidade -eq 'desconhecido').Count
    $naoAplicaveis = @($Global:SC.Relatorio | Where-Object Status -eq 'nao_aplicavel').Count + @($Global:SC.Achados | Where-Object Gravidade -eq 'nao_aplicavel').Count
    $saude  = [math]::Max(0, 100 - 12 * $erros - 4 * $avisos)
    $nivel = if ($erros) { 'critico' } elseif ($avisos) { 'atencao' } else { 'sem_penalidades' }
    $rotulo = Get-SCRotuloScore $nivel $desconhecidos
    $Global:SC.Saude = @{ valor = $saude; rotulo = $rotulo; desconhecidos = $desconhecidos; nivelScore = $nivel; politicaScore = 'agrupado-v1'; data = (Get-Date -Format 'dd/MM/yyyy HH:mm') }
    if ($Global:Estado) { $Global:Estado.Saude = $Global:SC.Saude }
    return [ordered]@{ saude = $saude; rotulo = $rotulo; erros = $erros; avisos = $avisos; ok = $ok; desconhecidos = $desconhecidos; naoAplicaveis = $naoAplicaveis; nivelScore = $nivel; politicaScore = 'agrupado-v1'; relatorio = '' }
}

function Exportar-Relatorio([string]$chamado = '') {
    $base = "{0}_{1:yyyy-MM-dd_HH-mm}" -f $env:COMPUTERNAME, (Get-Date)
    $arq = Join-Path $Global:SCPastaRelatorio "$base.html"
    $arqJson = Join-Path $Global:SCPastaRelatorio "$base.json"
    $esc = { param($t) [System.Net.WebUtility]::HtmlEncode("$t") }
    $r = Resumo-Diagnostico
    $corSaude = if ($r.nivelScore -eq 'critico') { '#c0392b' } elseif ($r.desconhecidos -or $r.nivelScore -eq 'atencao') { '#c27c0e' } else { '#667085' }
    $empresaTxt = if ($Global:SCConfig.Empresa) { $Global:SCConfig.Empresa } else { 'Departamento de TI' }
    $tecnico = if ($Global:SCConfig.Tecnico) { $Global:SCConfig.Tecnico } else { $env:USERNAME }
    $sb = New-Object System.Text.StringBuilder
    [void]$sb.Append(@"
<!doctype html><html lang="pt-BR"><head><meta charset="utf-8"><meta name="viewport" content="width=device-width,initial-scale=1">
<title>Relatório técnico - $env:COMPUTERNAME</title><style>
:root{--navy:#0f2742;--ink:#1d2939;--mut:#667085;--line:#e4e7ec;--bg:#f2f4f7;--ok:#1f8a5b;--warn:#c27c0e;--err:#c0392b}
*{box-sizing:border-box}body{font-family:"Segoe UI",Arial,sans-serif;background:var(--bg);color:var(--ink);margin:0}
.top{background:var(--navy);color:#fff;padding:26px 40px;display:flex;justify-content:space-between;align-items:center;gap:20px}
.top small{opacity:.7;text-transform:uppercase;letter-spacing:.12em;font-size:11px}.top h1{margin:4px 0 0;font-size:22px;font-weight:600}
.marca{font-weight:700;letter-spacing:.04em;font-size:13px;opacity:.85;text-align:right}
.wrap{max-width:1000px;margin:0 auto;padding:28px 40px 48px}
.meta{display:grid;grid-template-columns:repeat(3,1fr);gap:1px;background:var(--line);border:1px solid var(--line);border-radius:10px;overflow:hidden;margin-bottom:22px}
.meta div{background:#fff;padding:12px 16px}.meta span{display:block;font-size:11px;color:var(--mut);text-transform:uppercase;letter-spacing:.06em}.meta b{font-weight:600;font-size:14px}
.resumo{display:grid;grid-template-columns:200px repeat(3,1fr);gap:14px;margin-bottom:26px}
.card{background:#fff;border:1px solid var(--line);border-radius:10px;padding:16px 18px}.card b{font-size:28px;display:block;line-height:1.1}.card span{color:var(--mut);font-size:13px}
.score{display:flex;align-items:center;gap:14px}.anel{width:72px;height:72px;border-radius:50%;background:conic-gradient($corSaude calc($($r.saude)*1%),#e4e7ec 0);display:grid;place-items:center}
.anel i{width:56px;height:56px;border-radius:50%;background:#fff;display:grid;place-items:center;font-style:normal;font-weight:700;font-size:18px;color:$corSaude}
h2{font-size:13px;text-transform:uppercase;letter-spacing:.1em;color:var(--mut);margin:28px 0 10px}
table{width:100%;border-collapse:collapse;background:#fff;border:1px solid var(--line);border-radius:10px;overflow:hidden}
td{padding:10px 14px;border-bottom:1px solid var(--line);vertical-align:top;font-size:13.5px}tr:last-child td{border-bottom:0}td:first-child{width:34%;color:var(--mut)}
.tag{display:inline-block;font-size:11px;font-weight:600;padding:2px 8px;border-radius:20px;margin-right:6px}
.t-ok{background:#e7f5ee;color:var(--ok)}.t-aviso{background:#fdf3e1;color:var(--warn)}.t-erro{background:#fbe9e7;color:var(--err)}.t-info,.t-nao_aplicavel{background:#eef2f6;color:#475467}.t-desconhecido{background:#fdf3e1;color:var(--warn)}
.achado{background:#fff;border:1px solid var(--line);border-left:4px solid var(--mut);border-radius:8px;padding:12px 16px;margin-bottom:10px}
.achado.erro{border-left-color:var(--err)}.achado.aviso{border-left-color:var(--warn)}.achado h3{margin:4px 0 6px;font-size:14.5px}.achado p{margin:4px 0;font-size:13px;color:#344054}
.rodape{margin-top:36px;font-size:12px;color:var(--mut);border-top:1px solid var(--line);padding-top:14px;display:flex;justify-content:space-between}
@media print{body{background:#fff}.top{-webkit-print-color-adjust:exact;print-color-adjust:exact}.achado,table{break-inside:avoid}}
</style></head><body>
<div class="top"><div><small>Relatório técnico de estação de trabalho</small><h1>$(& $esc $env:COMPUTERNAME)</h1></div>
<div class="marca">$(& $esc $empresaTxt)<br><span style="font-weight:400;opacity:.7">$Global:SCNome v$Global:SCVersao</span></div></div>
<div class="wrap">
<div class="meta">
<div><span>Gerado em</span><b>$(Get-Date -Format 'dd/MM/yyyy HH:mm')</b></div>
<div><span>Técnico responsável</span><b>$(& $esc $tecnico)</b></div>
<div><span>Chamado</span><b>$(if ($chamado) { & $esc $chamado } else { '—' })</b></div>
</div>
<p>Política agrupado-v1: índice heurístico, não comparável diretamente ao índice anterior; não certifica saúde integral.</p>
<div class="resumo">
<div class="card score"><div class="anel"><i>$($r.saude)</i></div><div><span>Índice heurístico (legado)</span><br><b style="font-size:16px;color:$corSaude">$($r.rotulo)</b></div></div>
<div class="card"><b style="color:var(--err)">$($r.erros)</b><span>penalidades críticas</span></div>
<div class="card"><b style="color:var(--warn)">$($r.avisos)</b><span>penalidades de atenção</span></div>
<div class="card"><b style="color:var(--ok)">$($r.ok)</b><span>itens verificados OK</span></div>
</div>
"@)
    if ($r.desconhecidos) { [void]$sb.Append("<p><b>Coleta incompleta:</b> $($r.desconhecidos) item(ns) não verificado(s). O índice considera os achados conhecidos, não comprova saúde integral.</p>") }
    if ($Global:SC.Achados.Count) {
        $ordem = @{ erro = 0; aviso = 1; info = 2 }
        $rot = @{ erro = 'Crítico'; aviso = 'Atenção'; info = 'Informativo'; desconhecido = 'Desconhecido'; nao_aplicavel = 'Não aplicável' }
        [void]$sb.Append("<h2>Problemas identificados e causas prováveis</h2>")
        foreach ($a in $Global:SC.Achados | Sort-Object { $ordem[$_.Gravidade] }) {
            [void]$sb.Append("<div class='achado $($a.Gravidade)'><span class='tag t-$($a.Gravidade)'>$($rot[$a.Gravidade])</span><span class='tag t-info'>$(& $esc $a.Categoria)</span>")
            [void]$sb.Append("<h3>$(& $esc $a.Problema)</h3><p><b>Evidência:</b> $(& $esc $a.Evidencia)</p><p><b>Recomendação:</b> $(& $esc $a.Solucao)</p></div>")
        }
    }
    $rotSt = @{ info = 'Informativo'; ok = 'OK'; aviso = 'Atenção'; erro = 'Crítico'; desconhecido = 'Desconhecido'; nao_aplicavel = 'Não aplicável' }
    foreach ($g in $Global:SC.Relatorio | Group-Object Secao) {
        [void]$sb.Append("<h2>$(& $esc $g.Name)</h2><table>")
        foreach ($i in $g.Group) {
            [void]$sb.Append("<tr><td>$(& $esc $i.Nome)</td><td><span class='tag t-$($i.Status)'>$($rotSt[$i.Status])</span>$(& $esc $i.Valor)</td></tr>")
        }
        [void]$sb.Append("</table>")
    }
    [void]$sb.Append("<div class='rodape'><span>Documento gerado automaticamente. Nenhum arquivo pessoal foi lido ou alterado.</span><span>$(& $esc $env:COMPUTERNAME) · $(Get-Date -Format 'dd/MM/yyyy')</span></div></div></body></html>")
    [IO.File]::WriteAllText($arq, $sb.ToString(), (New-Object Text.UTF8Encoding $true))

    # Versão estruturada (para painel central, planilha ou BI)
    $json = [ordered]@{
        estacao = $env:COMPUTERNAME; gerado = (Get-Date -Format 's'); empresa = $Global:SCConfig.Empresa; tecnico = $tecnico; chamado = $chamado
        versao = $Global:SCVersao; saude = $r.saude; rotulo = $r.rotulo; criticos = $r.erros; avisos = $r.avisos; desconhecidos = $r.desconhecidos; naoAplicaveis = $r.naoAplicaveis
        politicaScore = $r.politicaScore; nivelScore = $r.nivelScore
        itens = @($Global:SC.Relatorio); achados = @($Global:SC.Achados)
    }
    [IO.File]::WriteAllText($arqJson, (ConvertTo-Json -InputObject $json -Depth 6), (New-Object Text.UTF8Encoding $false))
    return @{ Html = $arq; Json = $arqJson; Nome = (Split-Path -Leaf $arq) }
}

# =====================================================================
# 2. ANÁLISE DE PROBLEMAS - identifica sintomas e aponta causas prováveis
# =====================================================================
# Correções são DADOS (tipo + parâmetro), executadas por um despachante fixo.
# Nada é montado como código a partir de nomes de dispositivos (corrige risco de injeção do original).
function Achado($categoria, $problema, $evidencia, $solucao, $gravidade = 'aviso', $tipo = $null, $param = $null, $descCorrecao = $null, [string]$regraScore = '') {
    [void]$Global:SC.Achados.Add([pscustomobject]@{
        Categoria = $categoria; Problema = $problema; Evidencia = "$evidencia"; Solucao = $solucao; Gravidade = $gravidade; Correcao = $descCorrecao; RegraScore = $regraScore })
    if ($tipo -and -not ($Global:SC.Correcoes | Where-Object Descricao -eq $descCorrecao)) {
        [void]$Global:SC.Correcoes.Add([pscustomobject]@{ Id = $Global:SC.Correcoes.Count + 1; Descricao = $descCorrecao; Tipo = $tipo; Param = $param
            Reinicia = ($tipo -eq 'reiniciar') })
    }
    $n = switch ($gravidade) { 'erro' { 'erro' } 'aviso' { 'aviso' } default { 'info' } }
    Log ("  [{0}] {1}" -f $categoria, $problema) $n
}

$Global:ProcessosConhecidos = @{
    'MsMpEng' = 'antivírus Defender verificando'; 'NisSrv' = 'antivírus Defender'
    'TiWorker' = 'Windows Update instalando'; 'TrustedInstaller' = 'Windows Update instalando'
    'MoUsoCoreWorker' = 'Windows Update procurando atualizações'; 'wuauserv' = 'Windows Update'
    'SearchIndexer' = 'indexação da pesquisa'; 'SearchProtocolHost' = 'indexação da pesquisa'
    'OneDrive' = 'OneDrive sincronizando'; 'ms-teams' = 'Microsoft Teams'; 'Teams' = 'Microsoft Teams'
    'chrome' = 'Chrome: muitas abas/extensões'; 'msedge' = 'Edge: muitas abas/extensões'; 'firefox' = 'Firefox: muitas abas/extensões'
    'OUTLOOK' = 'Outlook: caixa grande ou indexando'; 'CompatTelRunner' = 'telemetria do Windows'
    'WmiPrvSE' = 'consultas WMI de software de gestão/antivírus'; 'dwm' = 'gerenciador de janelas/driver de vídeo'
    'Memory Compression' = 'Windows comprimindo memória por falta de RAM'
}
function Nome-Amigavel($proc) { $d = $Global:ProcessosConhecidos[$proc]; if ($d) { "$proc ($d)" } else { $proc } }
function Eventos([hashtable]$filtro, [int]$dias) {
    $filtro.StartTime = (Get-Date).AddDays(-$dias)
    return @(Get-WinEvent -FilterHashtable $filtro -ErrorAction SilentlyContinue)
}
function DadoEvento($evento, $nome) {
    return (([xml]$evento.ToXml()).Event.EventData.Data | Where-Object { $_.Name -eq $nome } | Select-Object -First 1).'#text'
}

function Analisar-Problemas([int]$pctIni = 5, [int]$pctFim = 95) {
    $Global:SC.Achados.Clear(); $Global:SC.Correcoes.Clear()
    $passo = ($pctFim - $pctIni) / 6
    $os = Get-CimInstance Win32_OperatingSystem
    $nucleos = [Environment]::ProcessorCount

    # ---------- Medição em tempo real (5 s) ----------
    Etapa 'Análise: medindo CPU, memória e disco por 5 segundos' $pctIni
    $antes = @{}
    Get-Process | ForEach-Object { if ($_.TotalProcessorTime) { $antes[$_.Id] = $_.TotalProcessorTime.TotalMilliseconds } }
    $inicio = Get-Date
    $amostras = for ($i = 0; $i -lt 5; $i++) {
        Start-Sleep -Seconds 1
        $mem = Get-CimInstance Win32_PerfFormattedData_PerfOS_Memory
        $dsk = Get-CimInstance Win32_PerfFormattedData_PerfDisk_PhysicalDisk -Filter "Name='_Total'"
        $cpu = Get-CimInstance Win32_PerfFormattedData_Counters_ProcessorInformation -Filter "Name='_Total'"
        [pscustomobject]@{
            Cpu = [double]$cpu.PercentProcessorTime; Perf = [double]$cpu.PercentProcessorPerformance
            Pages = [double]$mem.PagesPersec; Commit = [double]$mem.PercentCommittedBytesInUse
            Ocioso = [double]$dsk.PercentIdleTime; Fila = [double]$dsk.CurrentDiskQueueLength
        }
    }
    $ms = ((Get-Date) - $inicio).TotalMilliseconds
    $media = { param($p) ($amostras | Measure-Object $p -Average).Average }
    $cpuMedia = & $media 'Cpu'; $perfMedia = & $media 'Perf'; $pages = & $media 'Pages'
    $commit = & $media 'Commit'; $ocioso = & $media 'Ocioso'; $fila = & $media 'Fila'
    Log ("  CPU média {0:N0}% | disco ocioso {1:N0}% | memória comprometida {2:N0}%" -f $cpuMedia, $ocioso, $commit) 'detalhe'

    $topCpu = Get-Process | Where-Object { $antes.ContainsKey($_.Id) -and $_.TotalProcessorTime -and $_.ProcessName -ne 'Idle' } | ForEach-Object {
        [pscustomobject]@{ Nome = $_.ProcessName; Cpu = ($_.TotalProcessorTime.TotalMilliseconds - $antes[$_.Id]) / $ms / $nucleos * 100 }
    } | Group-Object Nome | ForEach-Object { [pscustomobject]@{ Nome = $_.Name; Cpu = ($_.Group | Measure-Object Cpu -Sum).Sum } } |
        Sort-Object Cpu -Descending | Select-Object -First 4
    $txtCpu = ($topCpu | Where-Object { $_.Cpu -ge 2 } | ForEach-Object { "{0} {1:N0}%" -f (Nome-Amigavel $_.Nome), $_.Cpu }) -join '; '
    $topMem = Get-Process | Group-Object ProcessName | ForEach-Object {
        [pscustomobject]@{ Nome = $_.Name; Mem = ($_.Group | Measure-Object WorkingSet64 -Sum).Sum } } | Sort-Object Mem -Descending | Select-Object -First 4
    $txtMem = ($topMem | ForEach-Object { "{0} {1}" -f (Nome-Amigavel $_.Nome), (FormatTam $_.Mem) }) -join '; '

    # ---------- LENTIDÃO ----------
    Etapa 'Análise: causas de lentidão' ([int]($pctIni + $passo))
    $uptime = (Get-Date) - $os.LastBootUpTime
    $fastStartup = (Get-ItemProperty 'HKLM:\SYSTEM\CurrentControlSet\Control\Session Manager\Power').HiberbootEnabled -eq 1
    if ($uptime.TotalDays -ge 5) {
        $sol = 'Reiniciar o computador. Oriente o usuário a usar "Reiniciar" pelo menos 1x por semana'
        if ($fastStartup) { $sol += ' (a Inicialização Rápida está ativa: "Desligar" NÃO limpa a memória, só o "Reiniciar")' }
        Achado 'Lentidão' 'Computador sem reiniciar há muito tempo' ("Ligado há {0} dias" -f [int]$uptime.TotalDays) $sol `
            'aviso' 'reiniciar' $null 'Reiniciar o computador em 2 minutos (o usuário é avisado)' -regraScore 'UPTIME-001'
    }
    if ((Test-Path 'HKLM:\SOFTWARE\Microsoft\Windows\CurrentVersion\Component Based Servicing\RebootPending') -or
        (Test-Path 'HKLM:\SOFTWARE\Microsoft\Windows\CurrentVersion\WindowsUpdate\Auto Update\RebootRequired')) {
        Achado 'Lentidão' 'Atualizações aguardando reinicialização' 'O Windows instalou atualizações e precisa reiniciar para concluir' `
            'Reiniciar o computador; atualizações pendentes deixam o sistema mais lento e instável' 'aviso' 'reiniciar' $null 'Reiniciar o computador em 2 minutos (o usuário é avisado)' -regraScore 'REBOOT-001'
    }
    $ramTotal = [double]$os.TotalVisibleMemorySize * 1KB
    $ramUso = 100 - $os.FreePhysicalMemory / $os.TotalVisibleMemorySize * 100
    if ($ramUso -ge 85 -or $pages -gt 1500 -or $commit -gt 90) {
        Achado 'Lentidão' 'Memória RAM esgotada' ("{0:N0}% da RAM em uso, {1:N0} páginas/s gravadas em disco. Maiores consumidores: {2}" -f $ramUso, $pages, $txtMem) `
            'Fechar programas e abas que não estão em uso. Se acontecer todo dia, a máquina precisa de mais memória RAM' 'aviso' -regraScore 'RAM-001'
    }
    if ($ramTotal -lt 7.5GB) {
        Achado 'Lentidão' 'Pouca memória RAM instalada' ("{0} instalados" -f (FormatTam $ramTotal)) `
            'Para uso corporativo (navegador, Office, Teams) o mínimo é 8 GB; o ideal é 16 GB' 'aviso' -regraScore 'RAM-001'
    }
    if ($cpuMedia -ge 50) {
        Achado 'Lentidão' 'Processador sobrecarregado' ("Uso médio de {0:N0}% durante a medição. Maiores consumidores: {1}" -f $cpuMedia, $txtCpu) `
            'Verificar os programas listados. Se for antivírus ou Windows Update, é temporário: aguarde terminar' 'aviso' -regraScore 'CPU-001'
    }
    $limitacao = Eventos @{ LogName = 'System'; ProviderName = 'Microsoft-Windows-Kernel-Processor-Power'; Id = 37 } 7
    if ($limitacao.Count -gt 0 -or ($cpuMedia -ge 50 -and $perfMedia -gt 0 -and $perfMedia -lt 60)) {
        Achado 'Lentidão' 'Processador reduzindo a velocidade (superaquecimento ou energia)' `
            ("{0} avisos de velocidade limitada nos últimos 7 dias; desempenho atual {1:N0}% do nominal" -f $limitacao.Count, $perfMedia) `
            'Limpar poeira das ventoinhas, verificar pasta térmica e, em notebooks, usar o carregador original' 'aviso'
    }
    if ($ocioso -lt 10 -and $fila -ge 2) {
        Achado 'Lentidão' 'Disco sobrecarregado' ("Disco ocupado {0:N0}% do tempo, {1:N1} operações na fila" -f (100 - $ocioso), $fila) `
            'Normal por alguns minutos após ligar ou durante atualizações. Se for constante, o disco é o gargalo (ver troca por SSD)' 'aviso'
    }
    $partSistema = Get-Partition -DriveLetter $env:SystemDrive[0]
    $discoSistema = Get-PhysicalDisk | Where-Object { "$($_.DeviceId)" -eq "$($partSistema.DiskNumber)" }
    if ($discoSistema.MediaType -eq 'HDD') {
        Achado 'Lentidão' 'Windows instalado em HD mecânico' ("{0} ({1})" -f $discoSistema.FriendlyName, $discoSistema.MediaType) `
            'Trocar por SSD: é a melhoria de velocidade mais perceptível em computadores antigos' 'aviso'
    }
    $volSistema = Get-Volume -DriveLetter $env:SystemDrive[0]
    $livre = $volSistema.SizeRemaining / $volSistema.Size * 100
    if ($livre -lt 10) {
        Achado 'Lentidão' "Pouco espaço livre no disco $env:SystemDrive" ("{0} livres ({1:N0}%)" -f (FormatTam $volSistema.SizeRemaining), $livre) `
            'Rodar a limpeza e mover arquivos grandes para a rede/nuvem. Com menos de 10% livre o Windows fica lento' `
            $(if ($livre -lt 5) { 'erro' } else { 'aviso' }) 'limpeza' $null 'Executar a limpeza segura de arquivos' -regraScore 'DISK-SYSTEM-FREE-001'
    }
    $boots = Eventos @{ LogName = 'Microsoft-Windows-Diagnostics-Performance/Operational'; Id = 100 } 30 | Select-Object -First 5
    if ($boots) {
        $bootSeg = ($boots | ForEach-Object { [double](DadoEvento $_ 'BootTime') } | Measure-Object -Average).Average / 1000
        if ($bootSeg -gt 90) {
            $lentos = Eventos @{ LogName = 'Microsoft-Windows-Diagnostics-Performance/Operational'; Id = 101, 102, 103, 106, 109 } 30 | ForEach-Object {
                $n = DadoEvento $_ 'FriendlyName'; if (-not $n) { $n = DadoEvento $_ 'Name' }; $n
            } | Where-Object { $_ } | Group-Object | Sort-Object Count -Descending | Select-Object -First 5 | ForEach-Object { $_.Name }
            $ev = "Tempo médio para ligar: {0:N0} segundos" -f $bootSeg
            if ($lentos) { $ev += ". Itens que mais atrasam: " + ($lentos -join '; ') }
            Achado 'Lentidão' 'Windows demora para iniciar' $ev 'Desativar programas desnecessários no módulo Inicialização e atualizar os drivers listados' `
                $(if ($bootSeg -gt 180) { 'erro' } else { 'aviso' })
        }
    }
    $qtdStartup = @(Get-CimInstance Win32_StartupCommand).Count
    if ($qtdStartup -gt 12) {
        Achado 'Lentidão' 'Muitos programas abrindo com o Windows' "$qtdStartup programas na inicialização" `
            'Desativar os que não são necessários no módulo Inicialização (com backup e desfazer)' 'aviso' -regraScore 'STARTUP-001'
    }
    $plano = (powercfg /getactivescheme) -replace '.*\((.*)\).*', '$1'
    if ($plano -match 'Economia|Power saver') {
        Achado 'Lentidão' 'Plano de energia em modo Economia' "Plano ativo: $plano" 'Usar o plano Equilibrado ou Alto desempenho' 'aviso' `
            'plano-equilibrado' $null 'Ativar o plano de energia Equilibrado'
    }
    if (Test-Notebook) {
        $bat = Get-CimInstance Win32_Battery
        if ($bat.BatteryStatus -eq 1) {
            Achado 'Lentidão' 'Notebook funcionando na bateria' 'Fora da tomada o Windows reduz o desempenho para economizar energia' `
                'Ligar na tomada com o carregador original' 'info'
        }
        $cheia = (Get-CimInstance -Namespace root\wmi -ClassName BatteryFullChargedCapacity | Select-Object -First 1).FullChargedCapacity
        $projeto = (Get-CimInstance -Namespace root\wmi -ClassName BatteryStaticData | Select-Object -First 1).DesignedCapacity
        if ($cheia -and $projeto -and ($cheia / $projeto) -lt 0.6) {
            Achado 'Hardware' 'Bateria desgastada' ("Bateria segura {0:N0}% da carga original" -f ($cheia / $projeto * 100)) `
                'Solicitar troca da bateria; bateria fraca também limita o desempenho' 'aviso'
        }
    }
    $errosDisco = Eventos @{ LogName = 'System'; ProviderName = 'disk', 'Ntfs', 'stornvme', 'storahci', 'iaStorA', 'iaStorAC'; Level = 1, 2, 3 } 30
    if ($errosDisco.Count -gt 0) {
        Achado 'Hardware' 'Erros de leitura/gravação no disco' ("{0} erros registrados nos últimos 30 dias" -f $errosDisco.Count) `
            'FAZER BACKUP dos arquivos do usuário e verificar o disco (módulo Reparo). Erros de disco costumam piorar até a falha total' 'erro'
    }
    foreach ($d in Get-PhysicalDisk | Where-Object { $_.HealthStatus -ne 'Healthy' }) {
        Achado 'Hardware' "Disco com saúde comprometida: $($d.FriendlyName)" ("Status SMART: {0}" -f $d.HealthStatus) `
            'Fazer backup imediatamente e providenciar a troca do disco' 'erro'
    }

    # ---------- TRAVAMENTOS ----------
    Etapa 'Análise: travamentos e erros de hardware' ([int]($pctIni + 2 * $passo))
    $bsod = Eventos @{ LogName = 'System'; ProviderName = 'Microsoft-Windows-WER-SystemErrorReporting'; Id = 1001 } 30
    if ($bsod.Count) {
        $causasBsod = @{
            0x0A = 'IRQL_NOT_LESS_OR_EQUAL: driver com defeito ou memória RAM'
            0x1A = 'MEMORY_MANAGEMENT: provável problema na memória RAM'
            0x3B = 'SYSTEM_SERVICE_EXCEPTION: driver com defeito'
            0x50 = 'PAGE_FAULT_IN_NONPAGED_AREA: memória RAM ou driver'
            0x7A = 'KERNEL_DATA_INPAGE_ERROR: falha ao ler o disco (disco/cabo)'
            0x7E = 'SYSTEM_THREAD_EXCEPTION_NOT_HANDLED: driver com defeito'
            0x9F = 'DRIVER_POWER_STATE_FAILURE: driver falhou ao suspender/retomar'
            0xD1 = 'DRIVER_IRQL_NOT_LESS_OR_EQUAL: driver com defeito (comum em placa de rede)'
            0xEF = 'CRITICAL_PROCESS_DIED: arquivos do Windows corrompidos (rodar o módulo Reparo)'
            0xF4 = 'CRITICAL_OBJECT_TERMINATION: falha no disco/SSD'
            0x116 = 'VIDEO_TDR_FAILURE: driver ou placa de vídeo'
            0x124 = 'WHEA_UNCORRECTABLE_ERROR: falha de hardware (processador, fonte, superaquecimento)'
            0x133 = 'DPC_WATCHDOG_VIOLATION: driver travado (SSD/armazenamento, chipset ou rede; atualizar firmware e drivers)'
            0x139 = 'KERNEL_SECURITY_CHECK_FAILURE: driver incompatível ou memória RAM'
            0x154 = 'UNEXPECTED_STORE_EXCEPTION: falha no disco/SSD'
        }
        $codigos = $bsod | ForEach-Object {
            if ("$($_.Properties[0].Value)" -match '0x[0-9a-fA-F]+') { [Convert]::ToInt64($matches[0], 16) }
        } | Group-Object | Sort-Object Count -Descending | ForEach-Object {
            $cod = [int64]$_.Name
            $desc = $causasBsod[[int]$cod]; if (-not $desc) { $desc = 'código não catalogado' }
            "0x{0:X} ({1}x) = {2}" -f $cod, $_.Count, $desc
        }
        Achado 'Travamentos' 'Telas azuis (o Windows travou e reiniciou)' ("{0} nos últimos 30 dias. {1}" -f $bsod.Count, ($codigos -join ' | ')) `
            'Atualizar drivers e Windows (módulo Atualizações). Se continuar, testar a memória RAM com o Diagnóstico de Memória' 'erro' `
            'mdsched' $null 'Abrir o Diagnóstico de Memória do Windows (testa a RAM ao reiniciar)'
    }
    $quedas = Eventos @{ LogName = 'System'; ProviderName = 'Microsoft-Windows-Kernel-Power'; Id = 41 } 30
    if ($quedas.Count) {
        Achado 'Travamentos' 'Desligamentos inesperados' ("{0} vezes nos últimos 30 dias o PC desligou sem encerrar o Windows" -f $quedas.Count) `
            'Causas comuns: queda de energia, botão desligar pressionado, fonte de alimentação ou superaquecimento. Verificar nobreak, fonte e ventilação' `
            $(if ($quedas.Count -ge 3) { 'erro' } else { 'aviso' })
    }
    $whea = Eventos @{ LogName = 'System'; ProviderName = 'Microsoft-Windows-WHEA-Logger' } 30
    if ($whea.Count) {
        $graves = @($whea | Where-Object { $_.Level -le 2 }).Count
        Achado 'Hardware' 'Erros de hardware registrados pelo Windows' ("{0} eventos ({1} graves) nos últimos 30 dias" -f $whea.Count, $graves) `
            'Indica falha de processador, memória RAM ou placa-mãe. Testar a memória e acionar a garantia/fabricante se persistir' `
            $(if ($graves) { 'erro' } else { 'aviso' }) 'mdsched' $null 'Abrir o Diagnóstico de Memória do Windows (testa a RAM ao reiniciar)'
    }
    $falhasApp = Eventos @{ LogName = 'Application'; ProviderName = 'Application Error', 'Application Hang'; Id = 1000, 1002 } 7
    $piores = $falhasApp | ForEach-Object { "$($_.Properties[0].Value)" } | Group-Object | Where-Object Count -ge 3 | Sort-Object Count -Descending | Select-Object -First 4
    if ($piores) {
        Achado 'Travamentos' 'Programas travando ou fechando sozinhos' (($piores | ForEach-Object { "{0} ({1}x)" -f $_.Name, $_.Count }) -join '; ') `
            'Atualizar ou reparar o programa (Configurações > Aplicativos > Modificar/Reparar). No Office, usar "Reparo Rápido"' 'aviso'
    }

    # ---------- DISPOSITIVOS ----------
    Etapa 'Análise: dispositivos, câmera e áudio' ([int]($pctIni + 3 * $passo))
    $significado = @{
        1 = 'não configurado corretamente'; 3 = 'driver corrompido ou falta de memória'; 10 = 'o dispositivo não consegue iniciar'
        12 = 'conflito de recursos'; 14 = 'precisa reiniciar o computador'; 18 = 'driver precisa ser reinstalado'; 19 = 'configuração corrompida'
        28 = 'driver não instalado'; 31 = 'driver não carregou'; 32 = 'driver desativado'; 39 = 'driver corrompido ou ausente'
        43 = 'o dispositivo relatou falha (hardware ou driver)'; 48 = 'driver bloqueado por incompatibilidade'; 52 = 'driver sem assinatura válida'
    }
    $tipos = @{
        Camera = 'Câmera'; Image = 'Câmera'; AudioEndpoint = 'Áudio'; MEDIA = 'Áudio'; Net = 'Rede'; Bluetooth = 'Bluetooth'; USB = 'USB'
        Display = 'Vídeo'; Monitor = 'Monitor'; Printer = 'Impressora'; Keyboard = 'Teclado'; Mouse = 'Mouse'; HIDClass = 'Dispositivo USB'
        Biometric = 'Leitor biométrico'; SmartCardReader = 'Leitor de cartão/certificado'; DiskDrive = 'Disco'; Ports = 'Porta serial/USB'
    }
    foreach ($d in Get-CimInstance Win32_PnPEntity | Where-Object { $_.ConfigManagerErrorCode -and $_.ConfigManagerErrorCode -notin 22, 24, 45 }) {
        $cat = $tipos["$($d.PNPClass)"]; if (-not $cat) { $cat = 'Dispositivo' }
        $desc = $significado[[int]$d.ConfigManagerErrorCode]; if (-not $desc) { $desc = 'erro desconhecido' }
        $nome = if ($d.Name) { $d.Name } else { $d.PNPDeviceID }
        Achado $cat "$nome não está funcionando" ("Erro {0}: {1}" -f $d.ConfigManagerErrorCode, $desc) `
            'Reiniciar o dispositivo; se persistir, reinstalar o driver pelo site do fabricante ou pelo Windows Update' 'erro' `
            'reiniciar-dispositivo' "$($d.PNPDeviceID)" "Reiniciar o dispositivo: $nome" -regraScore 'PNP-001'
    }
    $cams = @(Get-CimInstance Win32_PnPEntity | Where-Object { $_.PNPClass -in 'Camera', 'Image' -and $_.Present })
    if (-not $cams) {
        Achado 'Câmera' 'Nenhuma câmera detectada' 'O Windows não encontrou nenhuma câmera conectada' `
            'Se a máquina deveria ter câmera: verificar cabo/porta USB, tampa ou tecla de privacidade do notebook e se não foi desativada na BIOS' 'info'
    }
    foreach ($c in $cams | Where-Object { $_.ConfigManagerErrorCode -eq 22 }) {
        Achado 'Câmera' "Câmera desativada: $($c.Name)" 'A câmera foi desativada no Gerenciador de Dispositivos' 'Reativar a câmera' 'erro' `
            'reativar-dispositivo' "$($c.PNPDeviceID)" "Reativar a câmera: $($c.Name)"
    }
    foreach ($rec in @(@{ Chave = 'webcam'; Nome = 'câmera'; Cat = 'Câmera'; Pol = 'Camera' }, @{ Chave = 'microphone'; Nome = 'microfone'; Cat = 'Áudio'; Pol = 'Microphone' })) {
        $politica = (Get-ItemProperty 'HKLM:\SOFTWARE\Policies\Microsoft\Windows\AppPrivacy')."LetAppsAccess$($rec.Pol)"
        if ($politica -eq 2) {
            Achado $rec.Cat "Acesso à $($rec.Nome) bloqueado por política" 'Uma política de grupo (GPO/Intune) impede os apps de usar o dispositivo' `
                'Verificar a política com a equipe de TI responsável pelo domínio' 'erro'
        }
        $userKey = $null
        try { $userKey = Resolve-CaminhoRegistro "HKCU:\Software\Microsoft\Windows\CurrentVersion\CapabilityAccessManager\ConsentStore\$($rec.Chave)" }
        catch { Log 'Privacidade por usuario: perfil nao confirmado; coleta omitida.' 'aviso' }
        foreach ($hive in 'HKLM', 'HKCU') {
            if ($hive -eq 'HKCU' -and -not $userKey) { continue }
            $chave = if ($hive -eq 'HKCU') { $userKey } else { "HKLM:\Software\Microsoft\Windows\CurrentVersion\CapabilityAccessManager\ConsentStore\$($rec.Chave)" }
            if ((Get-ItemProperty $chave).Value -eq 'Deny') {
                $escopo = if ($hive -eq 'HKLM') { 'para todos os usuários' } else { 'para este usuário' }
                Achado $rec.Cat "Acesso à $($rec.Nome) bloqueado nas configurações de privacidade" "Bloqueado $escopo em Configurações > Privacidade" `
                    "Liberar o acesso à $($rec.Nome)" 'erro' 'liberar-privacidade' $chave "Liberar o acesso à $($rec.Nome) ($escopo)"
            }
        }
        $emUso = @()
        if ($userKey) {
            $emUso = Get-ChildItem -LiteralPath $userKey -Recurse | ForEach-Object {
                $p = Get-ItemProperty $_.PSPath
                if ($p.LastUsedTimeStart -and $p.LastUsedTimeStop -eq 0) { Split-Path -Leaf ($_.PSChildName -replace '#', '\') }
            }
        }
        if ($emUso) {
            Achado $rec.Cat "A $($rec.Nome) está sendo usada por outro programa" ("Em uso agora por: {0}" -f (($emUso | Select-Object -Unique) -join ', ')) `
                "Se a $($rec.Nome) não funciona no Teams/Zoom/Meet, feche o programa listado: só um app por vez consegue usá-la" 'info'
        }
    }
    foreach ($svc in 'Audiosrv', 'AudioEndpointBuilder') {
        $sv = Get-Service $svc
        if ($sv -and $sv.Status -ne 'Running') {
            Achado 'Áudio' "Serviço de áudio parado ($svc)" 'Sem esse serviço não há som nem microfone' 'Iniciar o serviço' 'erro' `
                'iniciar-servico' $svc "Iniciar o serviço de áudio $svc"
        }
    }
    if (-not (Get-PnpDevice -Class AudioEndpoint -PresentOnly | Where-Object Status -eq 'OK')) {
        Achado 'Áudio' 'Nenhum dispositivo de som ativo' 'Não há alto-falante, fone ou microfone funcionando' `
            'Verificar se o fone/caixa está conectado e o driver de áudio instalado' 'aviso'
    }

    # ---------- REDE ----------
    Etapa 'Análise: rede' ([int]($pctIni + 4 * $passo))
    $conexoes = @(Get-NetIPConfiguration | Where-Object { $_.NetAdapter.Status -eq 'Up' })
    foreach ($n in $conexoes | Where-Object { $_.IPv4Address.IPAddress -like '169.254.*' }) {
        Achado 'Rede' "Sem endereço IP em $($n.InterfaceAlias)" 'O computador não recebeu IP do servidor DHCP (endereço 169.254.x.x)' `
            'Verificar cabo/Wi-Fi e o roteador/servidor DHCP' 'erro' 'renovar-ip' $null 'Renovar o endereço IP'
    }
    if (-not ($conexoes | Where-Object IPv4DefaultGateway)) {
        Achado 'Rede' 'Sem conexão de rede' 'Nenhum adaptador conectado com acesso a gateway' 'Verificar cabo de rede ou conexão Wi-Fi (módulo Rede para diagnóstico)' 'erro'
    } elseif (-not (Resolve-DnsName 'www.microsoft.com' -DnsOnly)) {
        Achado 'Rede' 'Falha na resolução de nomes (DNS)' 'Os sites não são encontrados pelo nome' `
            'Limpar o cache DNS; se persistir, verificar o servidor DNS da empresa' 'erro' 'limpar-dns' $null 'Limpar o cache DNS'
    }
    $sinal = (netsh wlan show interfaces) | Select-String '^\s*(Sinal|Signal)\s*:\s*(\d+)\s*%' | Select-Object -First 1
    if ($sinal -and [int]$sinal.Matches[0].Groups[2].Value -lt 50) {
        Achado 'Rede' 'Sinal de Wi-Fi fraco' ("Intensidade do sinal: {0}%" -f $sinal.Matches[0].Groups[2].Value) `
            'Aproximar do roteador, instalar repetidor/access point ou usar cabo de rede' 'aviso'
    }
    foreach ($a in Get-NetAdapter -Physical | Where-Object { $_.Status -eq 'Up' -and $_.MediaType -eq '802.3' -and $_.ReceiveLinkSpeed -gt 0 -and $_.ReceiveLinkSpeed -lt 1e9 }) {
        Achado 'Rede' "Rede cabeada lenta ($($a.LinkSpeed))" "O adaptador $($a.Name) conectou a $($a.LinkSpeed) em vez de 1 Gbps" `
            'Possível cabo danificado, conector ruim ou porta do switch limitada. Testar outro cabo/porta' 'aviso'
    }

    # ---------- IMPRESSÃO ----------
    Etapa 'Análise: impressão' ([int]($pctIni + 5 * $passo))
    $spooler = Get-Service Spooler
    if ($spooler.Status -ne 'Running') {
        Achado 'Impressora' 'Serviço de impressão parado' 'Nenhuma impressora vai funcionar' 'Iniciar o serviço de impressão' 'erro' `
            'iniciar-servico' 'Spooler' 'Iniciar o serviço de impressão'
    } else {
        $presos = @(Get-Printer | ForEach-Object { Get-PrintJob -PrinterName $_.Name } |
            Where-Object { "$($_.JobStatus)" -match 'Error|Blocked|Deleting' -or $_.SubmittedTime -lt (Get-Date).AddMinutes(-30) })
        if ($presos) {
            Achado 'Impressora' 'Fila de impressão travada' ("{0} documento(s) parado(s) na fila" -f $presos.Count) `
                'Reiniciar o serviço de impressão e reenviar os documentos' 'aviso' 'reiniciar-spooler' $null 'Reiniciar o serviço de impressão'
        }
        foreach ($p in Get-Printer | Where-Object { $_.Name -notmatch 'PDF|XPS|OneNote|Fax' -and "$($_.PrinterStatus)" -match 'Offline|Error|PaperJam|PaperOut|NoToner|TonerLow|DoorOpen' }) {
            Achado 'Impressora' "Impressora com problema: $($p.Name)" "Status: $($p.PrinterStatus)" `
                'Verificar se está ligada, conectada à rede e com papel/toner' 'aviso'
        }
    }
    if (-not $Global:SC.Achados.Count) { Log '  Nenhum problema encontrado.' 'ok' }
    if ($Global:Estado) { $Global:Estado.Correcoes = @($Global:SC.Correcoes) }
}

function AnaliseProblemas($o) {
    $Global:SC.Relatorio.Clear()
    Analisar-Problemas 5 90
    Etapa 'Gerando relatório da análise' 95
    $arq = Exportar-Relatorio "$(Opt $o 'chamado' '')"
    $res = Resumo-Diagnostico
    $res.relatorio = $arq.Nome
    $res.achados = @($Global:SC.Achados)
    $res.correcoes = @($Global:SC.Correcoes)
    return $res
}

function Executar-Correcoes($o) {
    $ids = @(Opt $o 'ids' @()) | ForEach-Object { [int]$_ }
    $lista = @($Global:SC.Correcoes | Where-Object { $_.Id -in $ids } | Sort-Object Reinicia)   # reinício sempre por último
    if (-not $lista) { throw 'Nenhuma correção selecionada (rode a análise novamente).' }
    $feitas = @(); $i = 0; $reinicioAgendado = $false
    foreach ($c in $lista) {
        $i++
        Etapa ("Corrigindo ({0}/{1}): {2}" -f $i, $lista.Count, $c.Descricao) ([int]($i / $lista.Count * 90))
        $ok = $true
        try {
            switch ($c.Tipo) {
                'reiniciar' {
                    $codigo = Executar-Nativo 'shutdown.exe' @('/r','/t','120','/c','Reinicio agendado pela equipe de TI (StationCare). Salve seus arquivos.')
                    if ($codigo -ne 0) { throw "Agendamento de reinicio falhou (codigo $codigo)." }
                    $reinicioAgendado = $true
                }
                'limpeza'               { [void](Limpeza ([pscustomobject]@{ navegadores = $true })) }
                'plano-equilibrado' {
                    Set-PlanoSeguro '381b4222-f694-41f0-9685-ff5bb260df2e'
                }
                'mdsched'               { Start-Process mdsched.exe -ErrorAction Stop }
                'reiniciar-dispositivo' {
                    $codigo = Executar-Nativo 'pnputil.exe' @('/restart-device', "$($c.Param)")
                    if ($codigo -ne 0) { throw "Reinicio de dispositivo: codigo $codigo." }
                }
                'reativar-dispositivo'  { Enable-PnpDevice -InstanceId "$($c.Param)" -Confirm:$false -ErrorAction Stop | Out-Null }
                'liberar-privacidade' {
                    if ("$($c.Param)" -notmatch '^(HKLM:|Registry::HKEY_USERS\\S-1-(?:\d+-)+\d+)\\Software\\Microsoft\\Windows\\CurrentVersion\\CapabilityAccessManager\\ConsentStore\\(webcam|microphone)$') { throw 'Caminho de registro nao permitido.' }
                    Set-RegSeguro $c.Param 'Value' 'Allow' 'String'
                }
                'iniciar-servico' {
                    if ("$($c.Param)" -notin 'Audiosrv', 'AudioEndpointBuilder', 'Spooler') { throw 'Servico nao permitido.' }
                    Start-Service -Name $c.Param -ErrorAction Stop
                }
                'renovar-ip' {
                    $release = Executar-Nativo 'ipconfig.exe' @('/release')
                    # Tentar renovar mesmo se release falhar, para recuperar a conectividade.
                    $renew = Executar-Nativo 'ipconfig.exe' @('/renew')
                    if ($release -ne 0 -or $renew -ne 0) { throw "Renovacao IP: release $release; renew $renew." }
                }
                'limpar-dns'            { Clear-DnsClientCache -ErrorAction Stop }
                'reiniciar-spooler'     { Restart-Service Spooler -Force -ErrorAction Stop }
                default                 { throw 'Tipo de correcao desconhecido.' }
            }
        } catch { $ok = $false; Log "  Falhou: $($_.Exception.Message)" 'erro' }
        if ($ok) { Log "  Comando concluido ou solicitado: $($c.Descricao) (sem verificacao pos-acao)" 'ok' }
        $feitas += [pscustomobject]@{ Descricao = $c.Descricao; Ok = $ok }
    }
    return @{ correcoes = $feitas; reinicio = $reinicioAgendado }
}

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

# ---------- Execução de comandos nativos com saída ao vivo no painel ----------
function Executar-Nativo([string]$exe, [string[]]$argumentos, [switch]$Unicode) {
    $encAnt = $null
    $codigo = -1 # Falha de invocacao ou codigo indisponivel; nunca reutilizar resultado anterior.
    $Global:SC.UltimaSaida = New-Object Collections.ArrayList
    $ultima = ''
    try {
        $app = Get-Command -Name $exe -CommandType Application -ErrorAction Stop | Select-Object -First 1
        if (-not $app -or -not $app.Path) { throw 'Executavel indisponivel.' }
        if ($Unicode) { try { $encAnt = [Console]::OutputEncoding; [Console]::OutputEncoding = [Text.Encoding]::Unicode } catch { } }
        # PS 5.1 pode emitir stderr nativo como ErrorRecord; preservar a coleta.
        # A preferencia e local a esta funcao; falhas de invocacao sem codigo sao erro.
        $ErrorActionPreference = 'Continue'
        $global:LASTEXITCODE = $null
        & $app.Path @argumentos 2>&1 | ForEach-Object {
            $l = ("$_" -split "`r" | Where-Object { $_.Trim() } | Select-Object -Last 1)
            if ($l) {
                $l = ($l -replace "`0", '').Trim()
                if ($l -and $l -ne $ultima) {
                    $ultima = $l
                    [void]$Global:SC.UltimaSaida.Add($l)
                    if ($l -match '(\d{1,3}(?:[\.,]\d)?)\s*%') {
                        if ($Global:Estado) { $Global:Estado.Detalhe = "$($matches[1])%" }
                    } else { Log "    $l" 'detalhe' }
                }
            }
        }
        if ($null -eq $global:LASTEXITCODE) { throw 'Comando sem codigo de saida verificavel.' }
        $codigo = [int]$global:LASTEXITCODE
        if ($codigo -ne 0) { Log "  $exe retornou codigo $codigo." 'aviso' }
    } catch {
        $codigo = -1
        Log "  Falha ao executar ${exe}: $($_.Exception.Message)" 'erro'
    } finally {
        if ($Global:Estado) { $Global:Estado.Detalhe = '' }
        if ($null -ne $encAnt) { try { [Console]::OutputEncoding = $encAnt } catch { } }
    }
    return $codigo
}

# =====================================================================
# 6. REDE
# =====================================================================
function Rede($o) {
    $testes = New-Object Collections.ArrayList
    $add = { param($t, $r, $s) [void]$testes.Add([pscustomobject]@{ Teste = $t; Resultado = "$r"; Status = $s }); Log "  ${t}: $r" $(if ($s -eq 'ok') { 'ok' } elseif ($s -eq 'aviso') { 'aviso' } else { 'erro' }) }

    Etapa 'Adaptadores, gateway e latência' 10
    $ups = @(Get-NetIPConfiguration | Where-Object { $_.NetAdapter.Status -eq 'Up' })
    if (-not $ups) { & $add 'Conexão de rede' 'nenhum adaptador conectado' 'erro' }
    foreach ($n in $ups) {
        $ip = ($n.IPv4Address.IPAddress -join ', ')
        & $add "Adaptador $($n.InterfaceAlias)" ("IP {0} | velocidade {1}" -f $ip, $n.NetAdapter.LinkSpeed) $(if ($ip -like '169.254.*') { 'erro' } else { 'ok' })
        if ($n.IPv4DefaultGateway) {
            $gw = $n.IPv4DefaultGateway.NextHop
            $pings = @(Test-Connection -ComputerName $gw -Count 4)
            if ($pings) {
                $lat = ($pings | Measure-Object ResponseTime -Average).Average
                & $add "Gateway $gw" ("responde ({0}/4) - latência média {1:N0} ms" -f $pings.Count, $lat) $(if ($pings.Count -lt 4 -or $lat -gt 30) { 'aviso' } else { 'ok' })
            } else { & $add "Gateway $gw" 'NÃO responde (pode bloquear ping por política)' 'erro' }
        }
        & $add "Servidores DNS ($($n.InterfaceAlias))" (($n.DNSServer.ServerAddresses | Select-Object -Unique) -join ', ') 'ok'
    }

    Etapa 'Resolução de nomes (DNS)' 35
    $tempo = [Diagnostics.Stopwatch]::StartNew()
    $dns = [bool](Resolve-DnsName 'www.microsoft.com' -DnsOnly -QuickTimeout)
    $tempo.Stop()
    $tempo = $tempo.Elapsed
    & $add 'Resolução de nomes (DNS)' $(if ($dns) { "OK ({0:N0} ms)" -f $tempo.TotalMilliseconds } else { 'FALHOU' }) $(if (-not $dns) { 'erro' } elseif ($tempo.TotalMilliseconds -gt 500) { 'aviso' } else { 'ok' })

    Etapa 'Acesso à internet (HTTPS)' 50
    $web = Test-NetConnection -ComputerName 'www.microsoft.com' -Port 443 -InformationLevel Quiet -WarningAction SilentlyContinue
    & $add 'Acesso à internet (HTTPS)' $(if ($web) { 'OK' } else { 'FALHOU' }) $(if ($web) { 'ok' } else { 'erro' })

    Etapa 'Proxy, horário e Wi-Fi' 65
    $proxy = (netsh winhttp show proxy) -join ' '
    $txtProxy = if ($proxy -match 'Direct access|Acesso direto') { 'acesso direto (sem proxy de sistema)' } elseif ($proxy -match '(Proxy Server\(s\)|Servidor\(es\) proxy)\s*:\s*(\S+)') { "proxy $($matches[2])" } else { 'não identificado' }
    & $add 'Proxy WinHTTP' $txtProxy 'ok'
    $fonte = (w32tm /query /status) | Select-String '^\s*(Source|Fonte)\s*:\s*(.+)$' | Select-Object -First 1
    if ($fonte) {
        $f = $fonte.Matches[0].Groups[2].Value.Trim()
        & $add 'Sincronização de horário' $f $(if ($f -match 'Local CMOS|Free-running|Relógio CMOS') { 'aviso' } else { 'ok' })
    }
    $sinal = (netsh wlan show interfaces) | Select-String '^\s*(Sinal|Signal)\s*:\s*(\d+)\s*%' | Select-Object -First 1
    if ($sinal) { $v = [int]$sinal.Matches[0].Groups[2].Value; & $add 'Sinal do Wi-Fi' "$v%" $(if ($v -lt 50) { 'aviso' } else { 'ok' }) }

    if (Opt $o 'limparDns' $true) { Etapa 'Limpando cache DNS' 80; Clear-DnsClientCache; Log '  Cache DNS limpo.' 'ok' }
    $reset = Opt $o 'resetPilha' $false
    if ($reset) {
        Etapa 'Resetando Winsock e pilha TCP/IP' 90
        netsh winsock reset | Out-Null
        netsh int ip reset | Out-Null
        Log 'Pilha de rede resetada. REINICIE o computador.' 'aviso'
    }
    return @{ testes = @($testes); reset = $reset }
}

# =====================================================================
# 7. REPARO DO WINDOWS
# =====================================================================
function Reparo($o) {
    $res = New-Object Collections.ArrayList
    $etapas = @()
    if (Opt $o 'dism' $true)   { $etapas += 'dism' }
    if (Opt $o 'sfc' $true)    { $etapas += 'sfc' }
    if (Opt $o 'chkdsk' $true) { $etapas += 'chkdsk' }
    $i = 0
    foreach ($e in $etapas) {
        $i++; $pct = [int](($i - 1) / $etapas.Count * 100)
        switch ($e) {
            'dism' {
                Etapa "Etapa $i/$($etapas.Count): DISM RestoreHealth (repara a imagem do Windows)" $pct
                $c = Executar-Nativo 'Dism.exe' @('/Online', '/Cleanup-Image', '/RestoreHealth')
                [void]$res.Add([pscustomobject]@{ Id = 'dism'; Etapa = 'DISM RestoreHealth'; Status = $(if ($c -eq 0) { 'ok' } else { 'erro' }); Resultado = $(if ($c -eq 0) { 'imagem do Windows íntegra/reparada' } else { "falhou (código $c) - verifique conexão com o servidor de atualizações" }) })
            }
            'sfc' {
                Etapa "Etapa $i/$($etapas.Count): SFC /scannow (verifica arquivos do sistema)" $pct
                $c = Executar-Nativo 'sfc.exe' @('/scannow') -Unicode
                $txt = ($Global:SC.UltimaSaida -join ' ')
                $r = if ($c -ne 0) { @('erro', "resultado não confirmado (código $c) - consulte a saída do SFC") }
                     elseif ($txt -match 'did not find any integrity|não encontrou nenhuma viola') { @('ok', 'nenhum arquivo corrompido') }
                     elseif ($txt -match 'successfully repaired|reparou-os com êxito|reparou com êxito') { @('aviso', 'arquivos corrompidos encontrados e REPARADOS - reinicie') }
                     elseif ($txt -match 'unable to fix|não conseguiu corrigir|não pôde reparar') { @('erro', 'arquivos corrompidos que NÃO puderam ser reparados - ver CBS.log') }
                     else { @('aviso', "resultado não identificado (código $c)") }
                [void]$res.Add([pscustomobject]@{ Id = 'sfc'; Etapa = 'SFC /scannow'; Status = $r[0]; Resultado = $r[1] })
            }
            'chkdsk' {
                Etapa "Etapa $i/$($etapas.Count): verificação online do disco $env:SystemDrive" $pct
                $c = Executar-Nativo 'chkdsk.exe' @($env:SystemDrive, '/scan')
                [void]$res.Add([pscustomobject]@{ Id = 'chkdsk'; Etapa = "CHKDSK $env:SystemDrive /scan"; Status = $(if ($c -eq 0) { 'ok' } elseif ($c -eq -1) { 'erro' } else { 'aviso' }); Resultado = $(if ($c -eq 0) { 'nenhum problema no sistema de arquivos' } elseif ($c -eq -1) { 'execução não confirmada' } else { "resultado requer revisão (código $c)" }) })
            }
        }
    }
    Log 'Etapas de reparo finalizadas; consulte os resultados individuais.' 'info'
    return @{ etapas = @($res) }
}

# =====================================================================
# 8. ATUALIZAÇÕES DO WINDOWS E DRIVERS
# =====================================================================
function Get-ServidorUpdates {
    $wsus = (Get-ItemProperty 'HKLM:\SOFTWARE\Policies\Microsoft\Windows\WindowsUpdate').WUServer
    if ($wsus) { return "WSUS da empresa ($wsus)" }
    return 'Windows Update / Intune'
}
function Buscar-Atualizacoes($o) {
    Etapa ("Consultando atualizações em: {0} (pode levar alguns minutos)" -f (Get-ServidorUpdates)) 20
    $sessao = New-Object -ComObject Microsoft.Update.Session
    $res = $sessao.CreateUpdateSearcher().Search("IsInstalled=0 and IsHidden=0")
    $lista = @()
    for ($i = 0; $i -lt $res.Updates.Count; $i++) {
        $u = $res.Updates.Item($i)
        $lista += [pscustomobject]@{
            Id = "$($u.Identity.UpdateID)"; Titulo = "$($u.Title)"
            Tipo = $(if ($u.Type -eq 2) { "Driver ($($u.DriverClass))" } else { 'Windows' })
            KB = (@($u.KBArticleIDs) | ForEach-Object { "KB$_" }) -join ', '
            Tamanho = (FormatTam ([double]$u.MaxDownloadSize)); Severidade = "$($u.MsrcSeverity)"
        }
        Log ("  [{0}] {1}" -f $lista[-1].Tipo, $u.Title) 'detalhe'
    }
    Log $(if ($lista) { "$($lista.Count) atualização(ões) disponível(is)." } else { 'O computador está em dia.' }) 'ok'
    return @{ servidor = (Get-ServidorUpdates); itens = @($lista) }
}
function Instalar-Atualizacoes($o) {
    $ids = @(Opt $o 'ids' @()) | ForEach-Object { "$_" }
    if (-not $ids) { throw 'Nenhuma atualização selecionada.' }
    if (Opt $o 'pontoRestauracao' $true) { Etapa 'Criando ponto de restauração' 5; [void](Novo-PontoRestauracao) }
    Etapa 'Localizando as atualizações selecionadas' 15
    $sessao = New-Object -ComObject Microsoft.Update.Session
    $res = $sessao.CreateUpdateSearcher().Search("IsInstalled=0 and IsHidden=0")
    $col = New-Object -ComObject Microsoft.Update.UpdateColl
    for ($i = 0; $i -lt $res.Updates.Count; $i++) {
        $u = $res.Updates.Item($i)
        if ("$($u.Identity.UpdateID)" -in $ids) { if (-not $u.EulaAccepted) { $u.AcceptEula() }; [void]$col.Add($u) }
    }
    if ($col.Count -eq 0) { throw 'As atualizações selecionadas não estão mais disponíveis.' }
    Etapa ("Baixando {0} atualização(ões)" -f $col.Count) 30
    $dl = $sessao.CreateUpdateDownloader(); $dl.Updates = $col; [void]$dl.Download()
    Etapa 'Instalando (não desligue o computador)' 60
    $inst = $sessao.CreateUpdateInstaller(); $inst.Updates = $col
    $r = $inst.Install()
    $saida = @()
    for ($i = 0; $i -lt $col.Count; $i++) {
        $cod = $r.GetUpdateResult($i).ResultCode
        $txt = switch ($cod) { 2 { 'OK' } 3 { 'OK com avisos' } 4 { 'FALHOU' } 5 { 'cancelado' } default { "código $cod" } }
        $saida += [pscustomobject]@{ Titulo = "$($col.Item($i).Title)"; Resultado = $txt; Ok = ($cod -in 2, 3) }
        Log ("  [{0}] {1}" -f $txt, $col.Item($i).Title) $(if ($cod -in 2, 3) { 'ok' } else { 'erro' })
    }
    if ($r.RebootRequired) { Log 'Reinicie o computador para concluir.' 'aviso' }
    return @{ itens = $saida; reinicio = [bool]$r.RebootRequired }
}

# =====================================================================
# NOVO: INVENTÁRIO DE SOFTWARE (exporta CSV para planilha/auditoria de licenças)
# =====================================================================
function Inventario($o) {
    Etapa 'Lendo programas instalados (máquina e usuários)' 30
    $fontes = @(
        @{ P = 'HKLM:\SOFTWARE\Microsoft\Windows\CurrentVersion\Uninstall\*'; E = 'Máquina (64 bits)' }
        @{ P = 'HKLM:\SOFTWARE\WOW6432Node\Microsoft\Windows\CurrentVersion\Uninstall\*'; E = 'Máquina (32 bits)' }
    )
    foreach ($sid in Get-ChildItem 'Registry::HKEY_USERS' | Where-Object { $_.PSChildName -match '^S-1-5-21-[\d-]+$' }) {
        $fontes += @{ P = "Registry::HKEY_USERS\$($sid.PSChildName)\Software\Microsoft\Windows\CurrentVersion\Uninstall\*"; E = 'Usuário' }
    }
    $vistos = @{}; $lista = @()
    foreach ($f in $fontes) {
        foreach ($p in Get-ItemProperty $f.P) {
            if (-not $p.DisplayName -or $p.SystemComponent -eq 1 -or $p.ParentKeyName) { continue }
            $chave = "$($p.DisplayName)|$($p.DisplayVersion)"
            if ($vistos[$chave]) { continue }; $vistos[$chave] = $true
            $data = ''
            if ("$($p.InstallDate)" -match '^(\d{4})(\d{2})(\d{2})$') { $data = "$($matches[3])/$($matches[2])/$($matches[1])" }
            $lista += [pscustomobject]@{
                Nome = "$($p.DisplayName)".Trim(); Versao = "$($p.DisplayVersion)"; Fabricante = "$($p.Publisher)"; Instalado = $data
                Tamanho = $(if ($p.EstimatedSize) { FormatTam ([double]$p.EstimatedSize * 1KB) } else { '' }); Escopo = $f.E
            }
        }
    }
    $lista = @($lista | Sort-Object Nome)
    Etapa 'Exportando CSV' 85
    $arq = Join-Path $Global:SCPastaRelatorio ("{0}_software_{1:yyyy-MM-dd_HH-mm}.csv" -f $env:COMPUTERNAME, (Get-Date))
    $lista | Export-Csv -Path $arq -Delimiter ';' -NoTypeInformation -Encoding UTF8 -ErrorAction Stop
    Log ("{0} programas inventariados. CSV: {1}" -f $lista.Count, $arq) 'ok'
    return @{ itens = $lista; arquivo = (Split-Path -Leaf $arq) }
}

# =====================================================================
# 9. MANUTENÇÃO COMPLETA   |   10. DESFAZER
# =====================================================================
function ManutencaoCompleta($o) {
    throw 'Manutencao completa bloqueada durante FND-05A; use diagnostico ou auditoria de limpeza separadamente.'
}
function Resumo-Backup {
    $ErrorActionPreference = 'Stop'
    $registro = Get-BackupEstado; $plano = Get-BackupPlanoEstado
    return @{
        itens = @($registro.Itens | ForEach-Object { [pscustomobject]@{ Chave = "$($_.Path)\$($_.Name)"; Existia = [bool]$_.Existed; Data = "$($_.Data)" } })
        plano = $plano.Existe
    }
}
# Compare raw typed values; missing value is distinct from an unreadable key.
function Test-RegistroRestaurado($b, [string]$Path) {
    $ErrorActionPreference = 'Stop'
    if (-not (Test-Path -LiteralPath $Path -ErrorAction Stop)) { return (-not $b.Existed) }
    $key = Get-Item -LiteralPath $Path -ErrorAction Stop
    $exists = $key.GetValueNames() -contains $b.Name
    if (-not $b.Existed) { return (-not $exists) }
    if (-not $exists -or $key.GetValueKind($b.Name).ToString() -ne $b.Type) { return $false }
    $actual = ConvertTo-ValorRegistro $b.Type ($key.GetValue($b.Name, $null, [Microsoft.Win32.RegistryValueOptions]::DoNotExpandEnvironmentNames))
    $expected = ConvertTo-ValorRegistro $b.Type $b.Value
    if ($expected -is [array]) {
        if ($actual -isnot [array] -or $actual.Length -ne $expected.Length) { return $false }
        for ($i=0; $i -lt $expected.Length; $i++) {
            if ($expected[$i] -is [string]) {
                if (-not [string]::Equals($actual[$i], $expected[$i], [StringComparison]::Ordinal)) { return $false }
            } elseif ($actual[$i] -ne $expected[$i]) { return $false }
        }
        return $true
    }
    if ($expected -is [string]) { return [string]::Equals($actual, $expected, [StringComparison]::Ordinal) }
    return ($actual -eq $expected)
}
function Restaurar-ValorRegistro($b) {
    $ErrorActionPreference = 'Stop'
    $path = Resolve-CaminhoRegistro $b.Path -Restaurar
    if (-not (Test-RegistroRestaurado $b $path)) {
        if ($b.Existed) {
            $valor = ConvertTo-ValorRegistro $b.Type $b.Value
            if (-not (Test-Path -LiteralPath $path -ErrorAction Stop)) { New-Item -Path $path -Force -ErrorAction Stop | Out-Null }
            New-ItemProperty -LiteralPath $path -Name $b.Name -Value $valor -PropertyType $b.Type -Force -ErrorAction Stop | Out-Null
        } else { Remove-ItemProperty -LiteralPath $path -Name $b.Name -Force -ErrorAction Stop }
    }
    $path = Resolve-CaminhoRegistro $b.Path -Restaurar
    if (-not (Test-RegistroRestaurado $b $path)) { throw 'Estado original do registro nao confirmado.' }
}
function Restaurar-PlanoOriginal($estado) {
    $ErrorActionPreference = 'Stop'
    $destino = ConvertTo-PlanoGuid $estado.Guid
    if ((Get-PlanoAtivo) -ne $destino) {
        Assert-BackupPlanoInalterado $estado
        $codigo = Executar-Nativo 'powercfg.exe' @('/setactive', $destino)
        if ($codigo -ne 0) { throw "Restauracao do plano falhou (codigo $codigo)." }
    }
    if ((Get-PlanoAtivo) -ne $destino) { throw 'Plano original nao confirmado.' }
}
# Archive only an unchanged snapshot, with a unique destination and no overwrite.
function Arquivar-BackupRestaurado($estado, [string]$Tipo) {
    $ErrorActionPreference = 'Stop'
    if (-not $estado.Existe) { return }
    if ($Tipo -eq 'registro') {
        Assert-BackupRegistroInalterado $estado
        $arquivo = $Global:SCBackupFile; $ext = '.json'
    } elseif ($Tipo -eq 'plano') {
        Assert-BackupPlanoInalterado $estado
        $arquivo = $Global:SCPlanoFile; $ext = '.txt'
    } else { throw 'Tipo de backup invalido.' }
    $destino = Join-Path ([IO.Path]::GetDirectoryName($arquivo)) ($Tipo + '_restaurado_' + (Get-Date -Format 'yyyyMMdd_HHmmss') + '_' + [guid]::NewGuid().ToString('N') + $ext)
    [IO.File]::Move($arquivo, $destino)
    $lido = [IO.File]::ReadAllText($destino, [Text.UTF8Encoding]::new($false, $true))
    if (-not [string]::Equals($lido, $estado.Texto, [StringComparison]::Ordinal) -or [IO.File]::Exists($arquivo)) { throw 'Arquivamento do backup nao confirmado; preserve os arquivos.' }
}
function Desfazer($o) {
    $ErrorActionPreference = 'Stop'
    $registro = Get-BackupEstado
    $backup = @($registro.Itens)
    # Conservative preflight: invalid/ambiguous identity or backup blocks all writes.
    Assert-BackupRegistroSemAmbiguidade $backup
    foreach ($b in $backup) { $null = Resolve-CaminhoRegistro $b.Path -Restaurar }
    $plano = Get-BackupPlanoEstado
    Assert-BackupRegistroInalterado $registro
    Assert-BackupPlanoInalterado $plano
    $itens = @(); $pendentes = @(); $n = 0; $planoOk = $false; $persistenciaOk = $true
    if ($backup.Count) { Etapa 'Restaurando valores originais do registro' 30 }
    foreach ($b in $backup) {
        Checar-Cancelamento
        $nome = "$($b.Path)\$($b.Name)"
        try {
            Assert-BackupRegistroInalterado $registro
            Assert-BackupPlanoInalterado $plano
            Restaurar-ValorRegistro $b
            $n++
            $itens += @{ Item = $nome; Ok = $true; Resultado = 'Estado original verificado' }
            Log "  restaurado: $nome" 'ok'
        } catch {
            $pendentes += $b
            $itens += @{ Item = $nome; Ok = $false; Resultado = "$($_.Exception.Message)" }
            Log "  falhou: $nome - $($_.Exception.Message)" 'erro'
        }
    }
    if ($plano.Existe) {
        Etapa 'Restaurando plano de energia' 80
        try {
            Assert-BackupRegistroInalterado $registro
            Assert-BackupPlanoInalterado $plano
            Restaurar-PlanoOriginal $plano
            $planoOk = $true
            $itens += @{ Item = 'Plano de energia'; Ok = $true; Resultado = 'Plano original verificado' }
            Log 'Plano original verificado.' 'ok'
        } catch {
            $itens += @{ Item = 'Plano de energia'; Ok = $false; Resultado = "$($_.Exception.Message)" }
            Log "Falha ao restaurar plano: $($_.Exception.Message)" 'erro'
        }
    }
    # Retire only verified entries, after all restoration attempts. If persistence
    # fails, the result must not promise that the pending set was updated.
    try {
        if ($n -gt 0) {
            if ($pendentes.Count) { Salvar-BackupRegistro $registro $pendentes }
            else { Arquivar-BackupRestaurado $registro 'registro' }
        }
    } catch { $persistenciaOk = $false; Log "Falha ao conciliar backup de registro: $($_.Exception.Message)" 'erro' }
    if ($planoOk) {
        try { Arquivar-BackupRestaurado $plano 'plano' }
        catch { $persistenciaOk = $false; Log "Falha ao arquivar backup de energia: $($_.Exception.Message)" 'erro' }
    }
    $falhas = @($itens | Where-Object { -not $_.Ok }).Count
    Log ("Restauracao: {0} item(ns) verificado(s), {1} falha(s)." -f ($itens.Count-$falhas), $falhas) 'info'
    return @{ restaurados = $n; planoRestaurado = $planoOk; itens = $itens; falhas = $falhas; persistenciaOk = $persistenciaOk }
}

# =====================================================================
# HISTÓRICO, ALERTAS E DESPACHANTE DE TAREFAS
# =====================================================================
$Global:SCTitulos = @{
    'diagnostico' = 'Diagnóstico completo'; 'analise' = 'Análise de problemas'; 'corrigir' = 'Aplicar correções'
    'limpeza' = 'Limpeza de arquivos'; 'otimizar' = 'Otimização para trabalho'; 'inicializacao' = 'Programas na inicialização'
    'inicializacao-alterar' = 'Alterar item de inicialização'; 'rede' = 'Diagnóstico e reparo de rede'; 'reparo' = 'Reparo do Windows'
    'atualizacoes-buscar' = 'Buscar atualizações'; 'atualizacoes-instalar' = 'Instalar atualizações'; 'inventario' = 'Inventário de software'
    'completa' = 'Manutenção completa'; 'desfazer' = 'Desfazer otimizações'
}
function Resumo-Tarefa($tarefa, $r) {
    if (-not $r) { return '' }
    switch ($tarefa) {
        { $_ -in 'diagnostico', 'analise' } { return ("Saúde {0}/100 · {1} crítico(s) · {2} aviso(s)" -f $r.saude, $r.erros, $r.avisos) + $(if ($r.desconhecidos) { " · $($r.desconhecidos) não verificado(s)" } else { '' }) }
        'completa'   { return ("Liberado {0} · Saúde {1}/100" -f $r.limpeza.ganhoDisco, $r.diagnostico.saude) + $(if ($r.diagnostico.desconhecidos) { " · $($r.diagnostico.desconhecidos) não verificado(s)" } else { '' }) }
        'limpeza'    { return $(if ($r.simulacao) { "Auditoria: {0} observado; cobertura {1}; nenhuma exclusao" -f $r.totalTexto,$r.cobertura } else { "Liberado {0}" -f $r.ganhoDisco }) }
        'corrigir'   { return ("{0} correção(ões) aplicada(s)" -f @($r.correcoes | Where-Object Ok).Count) }
        'inventario' { return ("{0} programas" -f @($r.itens).Count) }
        'atualizacoes-buscar' { return ("{0} disponível(is)" -f @($r.itens).Count) }
        'atualizacoes-instalar' { return ("{0} instalada(s)" -f @($r.itens | Where-Object Ok).Count) }
        'desfazer'   { return ("{0} valor(es) verificado(s); plano: {1}; {2} falha(s); backup: {3}" -f $r.restaurados, $(if ($r.planoRestaurado) { 'verificado' } else { 'nao confirmado/nao solicitado' }), $r.falhas, $(if ($r.persistenciaOk -eq $true) { 'conciliado' } else { 'revisar' })) }
        'rede'       { return ("{0} teste(s), {1} falha(s)" -f @($r.testes).Count, @($r.testes | Where-Object Status -eq 'erro').Count) }
        default      { return 'Concluído' }
    }
}
# Estado da execucao, distinto dos achados de saude da estacao.
function Get-ResultadoDiagnostico($r) {
    if ($null -eq $r -or $null -eq $r.saude -or $null -eq $r.erros) { return 'falha' }
    $saude = 0; $erros = 0; $desconhecidos = 0
    if (-not [int]::TryParse([string]$r.saude, [ref]$saude) -or $saude -lt 0 -or $saude -gt 100) { return 'falha' }
    if (-not [int]::TryParse([string]$r.erros, [ref]$erros) -or $erros -lt 0) { return 'falha' }
    if ($null -ne $r.desconhecidos) {
        if (-not [int]::TryParse([string]$r.desconhecidos, [ref]$desconhecidos) -or $desconhecidos -lt 0) { return 'falha' }
    }
    if ($desconhecidos -gt 0) { return 'parcial' }
    return 'sucesso'
}
function Get-ResultadoCompleto($r) {
    $estados = @(
        $(if ($null -ne $r.limpeza -and $null -ne $r.limpeza.ganhoDisco) { 'sucesso' } else { 'falha' })
        (Get-ResultadoDiagnostico $r.diagnostico)
    )
    if ($r.otimizacaoSolicitada -or $null -ne $r.otimizacao) {
        $estados += $(if ($null -ne $r.otimizacao -and $null -ne $r.otimizacao.feitas) { 'sucesso' } else { 'falha' })
    }
    if (@($estados | Where-Object { $_ -eq 'falha' }).Count -eq $estados.Count) { return 'falha' }
    if (@($estados | Where-Object { $_ -ne 'sucesso' }).Count) { return 'parcial' }
    return 'sucesso'
}
# Existing exit contract: 0 normal, 1 warnings, 2 critical, 3 technical failure/incomplete.
function Get-CodigoSaidaAutomatico([string]$status, $r) {
    if ($status -ne 'sucesso' -or (Get-ResultadoDiagnostico $r) -ne 'sucesso') { return 3 }
    if ($r.erros) { return 2 }
    if ($r.avisos) { return 1 }
    return 0
}
function Get-ResultadoExecucao([string]$tarefa, $resultado) {
    if ($null -eq $resultado) { return 'falha' }
    if ($tarefa -in 'diagnostico', 'analise') { return (Get-ResultadoDiagnostico $resultado) }
    if ($tarefa -eq 'completa') { return (Get-ResultadoCompleto $resultado) }
    if ($tarefa -eq 'limpeza') {
        if ($resultado.simulacao -isnot [bool] -or -not $resultado.simulacao -or $null -eq $resultado.excluidos -or $resultado.excluidos -ne 0) { return 'falha' }
        switch ($resultado.cobertura) { 'completa' { return 'sucesso' }; 'parcial' { return 'parcial' }; default { return 'falha' } }
    }
    if ($tarefa -eq 'desfazer') {
        if ($null -eq $resultado.itens -or $resultado.persistenciaOk -isnot [bool]) { return 'falha' }
        $itens = @($resultado.itens)
        $ok = @($itens | Where-Object { $_.Ok -is [bool] -and $_.Ok }).Count
        if ($ok -eq 0 -and ($itens.Count -gt 0 -or -not $resultado.persistenciaOk)) { return 'falha' }
        if ($ok -ne $itens.Count -or -not $resultado.persistenciaOk) { return 'parcial' }
        return 'sucesso'
    }
    if ($tarefa -eq 'reparo') {
        $etapas = @($resultado.etapas | Where-Object { $null -ne $_ })
        if ($etapas.Count -eq 0) { return 'falha' }
        $falhas = @($etapas | Where-Object { $_.Status -notin 'ok', 'aviso' }).Count
        if ($falhas -eq $etapas.Count) { return 'falha' }
        if ($falhas -gt 0 -or @($etapas | Where-Object Status -eq 'aviso').Count -gt 0) { return 'parcial' }
        return 'sucesso'
    }
    if ($tarefa -eq 'corrigir') { $itens = @($resultado.correcoes) }
    elseif ($tarefa -eq 'atualizacoes-instalar') { $itens = @($resultado.itens) }
    elseif ($tarefa -in 'inicializacao','inicializacao-alterar','inventario','atualizacoes-buscar') {
        if ($resultado.itens -isnot [array]) { return 'falha' }
        return 'sucesso'
    } elseif ($tarefa -eq 'rede') {
        if ($resultado.testes -isnot [array] -or $resultado.testes.Count -eq 0) { return 'falha' }
        return 'sucesso'
    } elseif ($tarefa -eq 'otimizar') {
        if ($resultado.feitas -isnot [array]) { return 'falha' }
        return 'sucesso'
    } else { return 'falha' }
    $itens = @($itens | Where-Object { $null -ne $_ })
    if ($itens.Count -eq 0) { return 'falha' }
    $falhas = @($itens | Where-Object { $_.Ok -ne $true }).Count
    if ($falhas -eq $itens.Count) { return 'falha' }
    if ($falhas -gt 0 -or @($itens | Where-Object { $_.Resultado -eq 'OK com avisos' }).Count -gt 0) { return 'parcial' }
    return 'sucesso'
}
function Get-SaudeHistorico($tarefa, $resultado) {
    $d = if ($tarefa -eq 'completa') { $resultado.diagnostico } elseif ($tarefa -in 'diagnostico', 'analise') { $resultado } else { $null }
    if ((Get-ResultadoDiagnostico $d) -eq 'falha') { return $null }
    return @{ valor = $d.saude; desconhecidos = $d.desconhecidos; nivelScore = $d.nivelScore; politicaScore = $d.politicaScore }
}
# FND-08A: only fixed metadata and validated diagnostic aggregates in new records.
function Get-SCHistoricoCount($valor) {
    if ($valor -isnot [int] -and $valor -isnot [long]) { return $null }
    if ($valor -lt 0 -or $valor -gt [int]::MaxValue) { return $null }
    return [int]$valor
}
# FND-08C: only the fixed repair catalog and returned statuses; no free text.
# Null is unavailable/not covered, not an assertion that no steps ran.
function Convert-SCRepairStages($tarefa, $status, $stages) {
    if ($tarefa -cne 'reparo' -or $status -cnotin 'sucesso','parcial','falha' -or
        $stages -isnot [array] -or $stages.Count -lt 1 -or $stages.Count -gt 3) { return $null }
    $seen = @{}; $items = @(); $errors = 0; $warnings = 0
    foreach ($step in $stages) {
        if ($step -isnot [pscustomobject] -or $step.Id -isnot [string] -or
            $step.Id -cnotin 'dism','sfc','chkdsk' -or $seen.ContainsKey($step.Id) -or
            $step.Status -isnot [string] -or $step.Status -cnotin 'ok','aviso','erro') { return $null }
        $seen[$step.Id] = $true
        if ($step.Status -ceq 'erro') { $errors++ }
        if ($step.Status -ceq 'aviso') { $warnings++ }
        $items += [ordered]@{ id = $step.Id; status = $step.Status }
    }
    # A partial pipeline may contain all OK steps. A failed pipeline supplies no result.
    if (($status -ceq 'sucesso' -and ($errors + $warnings) -gt 0) -or
        ($status -ceq 'falha' -and $errors -ne $items.Count) -or
        ($status -ceq 'parcial' -and $errors -eq $items.Count)) { return $null }
    return [ordered]@{ schema = 1; itens = $items }
}
function New-SCHistoricoRegistro($E, [string]$status) {
    $guid = [guid]::Empty
    if ($E.ExecucaoId -isnot [string] -or -not [guid]::TryParseExact($E.ExecucaoId, 'D', [ref]$guid) -or
        $guid -eq [guid]::Empty -or $E.ExecucaoId -cne $guid.ToString('D') -or
        $status -cnotin 'sucesso','parcial','falha','cancelado' -or
        $E.Tarefa -isnot [string] -or -not $Global:SCTitulos.ContainsKey($E.Tarefa) -or
        $E.Inicio -isnot [datetime] -or $E.Fim -isnot [datetime]) { throw 'Metadados de execucao invalidos.' }
    $inicio = $E.Inicio.ToUniversalTime(); $fim = $E.Fim.ToUniversalTime()
    $seg = [int][math]::Min([int]::MaxValue, [math]::Max(0, ($fim - $inicio).TotalSeconds))
    $saudeAtual = $null; $d = $null
    if ($status -in 'sucesso','parcial') {
        $saudeAtual = Get-SaudeHistorico $E.Tarefa $E.Resultado
        if ($saudeAtual) { $d = if ($E.Tarefa -eq 'completa') { $E.Resultado.diagnostico } else { $E.Resultado } }
    }
    $score = Get-SCHistoricoCount $saudeAtual.valor
    if ($null -ne $score -and $score -gt 100) { $score = $null }
    $criticos = Get-SCHistoricoCount $d.erros; $avisos = Get-SCHistoricoCount $d.avisos
    $desconhecidos = Get-SCHistoricoCount $saudeAtual.desconhecidos
    if ($null -eq $desconhecidos) { $score = $null }
    $naoAplicaveis = Get-SCHistoricoCount $d.naoAplicaveis
    $politica = $null; $nivel = $null
    if ($saudeAtual.politicaScore -ceq 'agrupado-v1' -and $saudeAtual.nivelScore -cin 'critico','atencao','sem_penalidades') {
        $politica = 'agrupado-v1'; $nivel = $saudeAtual.nivelScore
    }
    $resumo = switch ($status) {
        'sucesso' { 'Concluido' }; 'parcial' { 'Resultado parcial; consulte o log.' }
        'falha' { 'Falha na execucao; consulte o log.' }; 'cancelado' { 'Cancelado em checkpoint; sem resultado final.' }
    }
    if ($null -ne $score) {
        $resumo += (" | Saude {0}/100" -f $score)
        if ($null -ne $criticos) { $resumo += (" | {0} critico(s)" -f $criticos) }
        if ($null -ne $avisos) { $resumo += (" | {0} aviso(s)" -f $avisos) }
        if ($null -ne $desconhecidos) { $resumo += (" | {0} nao verificado(s)" -f $desconhecidos) }
    }
    $subetapas = $null
    if ($E.Tarefa -ceq 'reparo') { $subetapas = Convert-SCRepairStages $E.Tarefa $status $E.Resultado.etapas }
    return [ordered]@{
        subetapas = $subetapas
        schema = 1; execucao_id = $E.ExecucaoId; inicio_utc = $inicio.ToString('o'); fim_utc = $fim.ToString('o')
        relogio_recuou = ($fim -lt $inicio); data = $E.Fim.ToString('dd/MM/yyyy HH:mm'); tarefa = $E.Tarefa; titulo = $Global:SCTitulos[$E.Tarefa]
        ok = ($status -ceq 'sucesso'); status = $status; resumo = $resumo; duracao = $seg
        cancelamento_solicitado = [bool]$E.CancelamentoSolicitado; saude_desconhecidos = $desconhecidos; saude = $score
        saude_politica = $politica; saude_nivel = $nivel
        metricas = [ordered]@{ criticos = $criticos; avisos = $avisos; desconhecidos = $desconhecidos; nao_aplicaveis = $naoAplicaveis }
    }
}
function Add-Historico($E, [string]$status) {
    $linha = New-SCHistoricoRegistro $E $status
    Add-Content -LiteralPath (Join-Path $Global:SCHistDir 'historico.jsonl') -Value (ConvertTo-Json -InputObject $linha -Depth 5 -Compress) -Encoding UTF8 -ErrorAction Stop
}
function Get-Historico([int]$max = 60) {
    $arq = Join-Path $Global:SCHistDir 'historico.jsonl'
    if (-not (Test-Path $arq)) { return @() }
    $linhas = @(Get-Content $arq -Encoding UTF8 -Tail $max)
    [array]::Reverse($linhas)
    return @($linhas | ForEach-Object { try { $_ | ConvertFrom-Json } catch { } })
}
# FND-08B: separate allowlisted projection; never export raw JSONL or legacy free text.
function Convert-SCHistoryExportRow($row) {
    if ($row -isnot [pscustomobject] -or (Get-SCHistoricoCount $row.schema) -ne 1) { return $null }
    $id = [guid]::Empty
    if ($row.execucao_id -isnot [string] -or -not [guid]::TryParseExact($row.execucao_id,'D',[ref]$id) -or
        $id -eq [guid]::Empty -or $row.execucao_id -cne $id.ToString('D') -or
        $row.tarefa -isnot [string] -or $row.tarefa -cnotin @($Global:SCTitulos.Keys) -or
        $row.status -isnot [string] -or $row.status -cnotin 'sucesso','parcial','falha','cancelado' -or
        $row.cancelamento_solicitado -isnot [bool] -or $row.relogio_recuou -isnot [bool]) { return $null }
    $start = [datetime]::MinValue; $end = [datetime]::MinValue
    $culture = [Globalization.CultureInfo]::InvariantCulture; $style = [Globalization.DateTimeStyles]::RoundtripKind
    if ($row.inicio_utc -isnot [string] -or $row.fim_utc -isnot [string] -or
        $row.inicio_utc -cnotmatch '^[0-9]{4}-[0-9]{2}-[0-9]{2}T[0-9]{2}:[0-9]{2}:[0-9]{2}\.[0-9]{7}Z$' -or
        $row.fim_utc -cnotmatch '^[0-9]{4}-[0-9]{2}-[0-9]{2}T[0-9]{2}:[0-9]{2}:[0-9]{2}\.[0-9]{7}Z$' -or
        -not [datetime]::TryParseExact($row.inicio_utc,'o',$culture,$style,[ref]$start) -or
        -not [datetime]::TryParseExact($row.fim_utc,'o',$culture,$style,[ref]$end) -or
        $row.relogio_recuou -ne ($end -lt $start)) { return $null }
    $duration = Get-SCHistoricoCount $row.duracao
    $expected = [int][math]::Min([int]::MaxValue,[math]::Max(0,($end-$start).TotalSeconds))
    if ($null -eq $duration -or $duration -ne $expected) { return $null }
    $score = $null; $policy = $null; $level = $null
    $metrics = [ordered]@{ criticos=$null; avisos=$null; desconhecidos=$null; nao_aplicaveis=$null }
    if ($row.status -cin 'sucesso','parcial' -and $row.tarefa -cin 'diagnostico','analise','completa') {
        if ($row.metricas -is [pscustomobject]) {
            foreach ($key in @($metrics.Keys)) { $metrics[$key] = Get-SCHistoricoCount $row.metricas.$key }
        }
        $candidate = Get-SCHistoricoCount $row.saude
        if ($null -ne $candidate -and $candidate -le 100 -and $null -ne $metrics.desconhecidos -and
            (Get-SCHistoricoCount $row.saude_desconhecidos) -eq $metrics.desconhecidos -and
            $row.saude_politica -is [string] -and $row.saude_politica -ceq 'agrupado-v1' -and
            $row.saude_nivel -is [string] -and $row.saude_nivel -cin 'critico','atencao','sem_penalidades') {
            $score = $candidate; $policy = 'agrupado-v1'; $level = $row.saude_nivel
        }
    }
    $subetapas = $null
    if ($row.tarefa -ceq 'reparo' -and $row.subetapas -is [pscustomobject] -and
        (Get-SCHistoricoCount $row.subetapas.schema) -eq 1) {
        $subetapas = Convert-SCRepairStages $row.tarefa $row.status $row.subetapas.itens
    }
    return [ordered]@{ subetapas=$subetapas; execucao_id=$id.ToString('D'); inicio_utc=$start.ToString('o'); fim_utc=$end.ToString('o');
        relogio_recuou=$row.relogio_recuou; tarefa=$row.tarefa; status=$row.status; duracao=$duration;
        cancelamento_solicitado=$row.cancelamento_solicitado; saude=$score; saude_politica=$policy; saude_nivel=$level; metricas=$metrics }
}
function Get-SCHistoryExport {
    $path = Join-Path $Global:SCHistDir 'historico.jsonl'
    $lines = @()
    if (Test-Path -LiteralPath $path -ErrorAction Stop) {
        $lines = @(Get-Content -LiteralPath $path -Encoding UTF8 -Tail 60 -ErrorAction Stop)
    }
    [array]::Reverse($lines)
    $items = New-Object Collections.Generic.List[object]
    $seen = @{}; $legacy = 0; $invalid = 0; $duplicate = 0
    foreach ($line in $lines) {
        if ($line.Length -gt 16384) { $invalid++; continue }
        try { $row = ConvertFrom-Json -InputObject $line -ErrorAction Stop } catch { $invalid++; continue }
        if ($row -is [pscustomobject] -and $null -eq $row.schema) { $legacy++; continue }
        $item = Convert-SCHistoryExportRow $row
        if ($null -eq $item) { $invalid++; continue }
        if ($seen.ContainsKey($item.execucao_id)) { $duplicate++; continue }
        $seen[$item.execucao_id] = $true; $items.Add($item)
    }
    return [ordered]@{ schema=1; tipo='historico-minimizado'; janela_linhas=60; linhas_lidas=$lines.Count;
        exportados=$items.Count; omitidos_legados=$legacy; omitidos_invalidos=$invalid; omitidos_duplicados=$duplicate; itens=@($items.ToArray()) }
}
function Get-UltimaSaude {
    $h = Get-Historico 200 | Where-Object { $null -ne $_.saude } | Select-Object -First 1
    if ($h) {
        $v = [int]$h.saude; $n = [int]$h.saude_desconhecidos
        $nivel = if ($h.saude_politica -ceq 'agrupado-v1' -and $h.saude_nivel -cin 'critico','atencao','sem_penalidades') { $h.saude_nivel } else { 'historico' }
        return @{ valor = $v; rotulo = (Get-SCRotuloScore $nivel $n); desconhecidos = $n; nivelScore = $nivel; politicaScore = $h.saude_politica; data = $h.data }
    }
    return $null
}

function Enviar-Alerta($r, [switch]$Sempre) {
    $url = $Global:SCConfig.WebhookUrl
    if (-not $url -or (-not $Sempre -and $r.erros -eq 0 -and $r.saude -ge 85)) { return }
    try {
        [Net.ServicePointManager]::SecurityProtocol = [Net.SecurityProtocolType]::Tls12
        $principais = @($Global:SC.Achados | Where-Object { $_.Gravidade -ne 'info' } | Sort-Object { if ($_.Gravidade -eq 'erro') { 0 } else { 1 } } | Select-Object -First 5 |
            ForEach-Object { "- [$($_.Categoria)] $($_.Problema)" }) -join "`n"
        $card = @{
            type = 'message'
            attachments = @(@{
                contentType = 'application/vnd.microsoft.card.adaptive'
                content = @{
                    '$schema' = 'http://adaptivecards.io/schemas/adaptive-card.json'; type = 'AdaptiveCard'; version = '1.4'
                    body = @(
                        @{ type = 'TextBlock'; size = 'Medium'; weight = 'Bolder'; text = "StationCare · $env:COMPUTERNAME · $($r.rotulo) ($($r.saude)/100)" }
                        @{ type = 'FactSet'; facts = @(
                            @{ title = 'Empresa'; value = "$($Global:SCConfig.Empresa)" }
                            @{ title = 'Críticos'; value = "$($r.erros)" }
                            @{ title = 'Avisos'; value = "$($r.avisos)" }
                            @{ title = 'Relatório'; value = "$($r.relatorio)" }) }
                        @{ type = 'TextBlock'; wrap = $true; text = $(if ($principais) { $principais } else { 'Sem problemas relevantes.' }) }
                    )
                }
            })
        }
        $corpo = [Text.Encoding]::UTF8.GetBytes((ConvertTo-Json -InputObject $card -Depth 10))
        Invoke-RestMethod -Uri $url -Method Post -ContentType 'application/json; charset=utf-8' -Body $corpo -TimeoutSec 20 | Out-Null
        Log 'Alerta enviado ao webhook.' 'ok'
    } catch { Log "Falha ao enviar alerta: $($_.Exception.Message)" 'aviso' }
}

# FND-06C: the server publishes one terminal outcome only after EndInvoke.
function Complete-SCTaskState($E, [bool]$PipelineOk, [bool]$PipelineHadErrors) {
    if (-not $E.Rodando) { return }
    $status = $E.StatusExecucao
    if (-not $PipelineOk -or $status -cnotin 'sucesso','parcial','falha','cancelado' -or
        ($status -eq 'cancelado' -and ($E.CancelamentoObservado -ne $true -or $E.Cancelar -ne $true)) -or
        ($status -in 'sucesso','parcial' -and $null -eq $E.Resultado)) {
        $status = 'falha'; $E.Resultado = $null
        if (-not $E.Erro) { $E.Erro = 'Motor terminou sem resultado de execucao verificavel.' }
    } elseif ($status -eq 'sucesso' -and ($PipelineHadErrors -or $E.Erro)) {
        $status = 'parcial'
        Log 'Motor registrou erros; resultado integral nao confirmado.' 'aviso'
    }
    if ($status -eq 'cancelado') { $E.Resultado = $null; $E.Erro = $null }
    $E.CancelamentoSolicitado = [bool]$E.Cancelar
    if ($E.CancelamentoSolicitado -and $status -ne 'cancelado') {
        Log 'Cancelamento solicitado, mas interrupcao nao confirmada. Consulte o estado final.' 'aviso'
    }
    $E.Fim = Get-Date
    if ($E.Tarefa -notin 'inicializacao','atualizacoes-buscar') {
        try {
            Add-Historico $E $status
        } catch {
            if ($status -eq 'sucesso') { $status = 'parcial' }
            Log "Falha ao registrar historico: $($_.Exception.Message)" 'aviso'
        }
    }
    $E.StatusExecucao = $status
    $E.Pct = if ($status -eq 'sucesso') { 100 } else { [math]::Max(0, [math]::Min(99, [int]$E.Pct)) }
    $E.Etapa = switch ($status) { 'sucesso' { 'Concluido' }; 'parcial' { 'Resultado parcial' }; 'cancelado' { 'Cancelado' }; default { 'Falha na execucao' } }
    $E.Fase = ''; $E.Detalhe = ''; $E.Cancelar = $false
    $E.Rodando = $false
}

function Executar-Tarefa([string]$tarefa, $o) {
    $inicio = Get-Date; $status = 'falha'; $res = $null
    try {
        Log ("{0} - {1}" -f $Global:SCTitulos[$tarefa], $env:COMPUTERNAME) 'titulo'
        $saida = @(switch ($tarefa) {
            'diagnostico'           { Diagnostico $o }
            'analise'               { AnaliseProblemas $o }
            'corrigir'              { Executar-Correcoes $o }
            'limpeza'               { Limpeza $o }
            'otimizar'              { Otimizar $o }
            'inicializacao'         { Inicializacao $o }
            'inicializacao-alterar' { Alterar-Inicializacao $o }
            'rede'                  { Rede $o }
            'reparo'                { Reparo $o }
            'atualizacoes-buscar'   { Buscar-Atualizacoes $o }
            'atualizacoes-instalar' { Instalar-Atualizacoes $o }
            'inventario'            { Inventario $o }
            'completa'              { ManutencaoCompleta $o }
            'desfazer'              { Desfazer $o }
            default                 { throw "Tarefa desconhecida: $tarefa" }
        })
        # o valor de retorno é sempre o último objeto (protege contra saídas soltas de comandos)
        if ($saida.Count) { $res = $saida[-1] }
        $status = Get-ResultadoExecucao $tarefa $res
        if ($status -eq 'falha') { Log 'A tarefa retornou falha ou nenhum resultado verificável.' 'erro' }
        elseif ($status -eq 'parcial') { Log 'Tarefa concluída parcialmente. Consulte o resultado de cada item.' 'aviso' }
        if ($Global:Estado) { $Global:Estado.Resultado = $res }
    } catch [System.OperationCanceledException] {
        if ($Global:Estado -and $Global:Estado.CancelamentoObservado -eq $true) {
            $status = 'cancelado'
            $Global:Estado.Resultado = $null
            Log 'Cancelamento cooperativo observado; sem resultado final.' 'aviso'
        } else {
            $status = 'falha'
            if ($Global:Estado) { $Global:Estado.Erro = "$($_.Exception.Message)" }
            Log "ERRO: $($_.Exception.Message)" 'erro'
        }
    } catch {
        $status = 'falha'
        Log "ERRO: $($_.Exception.Message)" 'erro'
        if ($Global:Estado) { $Global:Estado.Erro = "$($_.Exception.Message)" }
    } finally {
        $seg = ((Get-Date) - $inicio).TotalSeconds
        Log ("Duração: {0:N0} s" -f $seg) 'detalhe'
        if ($Global:Estado) { $Global:Estado.StatusExecucao = $status }
    }
}

# Quando carregado pelo painel (runspace de tarefas), para aqui: só define as funções
if ($ModoMotor) { return }

# =====================================================================
# MODO AUTOMÁTICO (sem perguntas - tarefa agendada / GPO / RMM)
# =====================================================================
if ($Automatico) {
    Log 'Modo automatico suspenso durante FND-05A; nenhuma tarefa de manutencao iniciada.' 'aviso'
    exit 3
}

# =====================================================================
# INTERFACE DO PAINEL (HTML/CSS/JS embutidos - sem downloads externos)
# =====================================================================
$Global:SCHtml = @'
<!doctype html>
<html lang="pt-BR">
<head>
<meta charset="utf-8">
<meta name="viewport" content="width=device-width,initial-scale=1">
<title>SentinelCore — painel legado</title>
<style>
:root{
  --side:#0b1f36;--side2:#132c4a;--sideTxt:#c9d4e3;--bg:#f3f5f8;--card:#fff;--ink:#162132;--mut:#667085;--line:#e2e7ee;
  --pri:#1a5fd0;--pri2:#154ea9;--priSoft:#e9f0fc;--ok:#1f8a5b;--okSoft:#e6f4ed;--warn:#b7700b;--warnSoft:#fdf2df;--err:#c0392b;--errSoft:#fbe8e6;
  --r:12px;--sh:0 1px 2px rgba(16,24,40,.05),0 1px 3px rgba(16,24,40,.06)
}
*{box-sizing:border-box}
html,body{margin:0;height:100%}
body{font-family:"Segoe UI Variable Text","Segoe UI",system-ui,-apple-system,Arial,sans-serif;background:var(--bg);color:var(--ink);font-size:14px;line-height:1.45}
button,input{font:inherit}
.app{display:grid;grid-template-columns:248px 1fr;min-height:100vh}
/* ---------- Sidebar ---------- */
.side{background:var(--side);color:var(--sideTxt);display:flex;flex-direction:column;position:sticky;top:0;height:100vh}
.brand{padding:20px 20px 18px;border-bottom:1px solid rgba(255,255,255,.07);display:flex;gap:11px;align-items:center}
.logo{width:34px;height:34px;border-radius:9px;background:linear-gradient(140deg,#2f7df6,#0ea5a0);display:grid;place-items:center;flex:none}
.logo svg{width:19px;height:19px;stroke:#fff}
.brand b{display:block;color:#fff;font-size:15px;letter-spacing:.01em}
.brand span{font-size:10.5px;letter-spacing:.16em;text-transform:uppercase;color:#8fb3e8}
.nav{padding:10px 10px 20px;overflow:auto;flex:1}
.grp{font-size:10.5px;text-transform:uppercase;letter-spacing:.14em;color:#6f87a6;padding:16px 12px 6px}
.nav a{display:flex;align-items:center;gap:11px;padding:8px 12px;border-radius:8px;color:var(--sideTxt);text-decoration:none;cursor:pointer;font-size:13.5px}
.nav a svg{width:17px;height:17px;flex:none;stroke:currentColor;opacity:.85}
.nav a:hover{background:rgba(255,255,255,.05);color:#fff}
.nav a.on{background:var(--side2);color:#fff;box-shadow:inset 3px 0 0 #3d8bfd}
.side .rod{padding:14px 20px;border-top:1px solid rgba(255,255,255,.07);font-size:11.5px;color:#6f87a6}
/* ---------- Topbar ---------- */
.main{min-width:0;display:flex;flex-direction:column}
.top{height:62px;background:#fff;border-bottom:1px solid var(--line);display:flex;align-items:center;gap:16px;padding:0 28px;position:sticky;top:0;z-index:5}
.top .pc{display:flex;flex-direction:column;line-height:1.2}
.top .pc b{font-size:15px}.top .pc span{color:var(--mut);font-size:12px}
.sp{flex:1}
.pill{display:inline-flex;align-items:center;gap:7px;font-size:12px;font-weight:600;padding:5px 11px;border-radius:999px;background:#eef2f6;color:#475467;white-space:nowrap}
.pill i{width:8px;height:8px;border-radius:50%;background:currentColor}
.p-ok{background:var(--okSoft);color:var(--ok)}.p-warn{background:var(--warnSoft);color:var(--warn)}.p-err{background:var(--errSoft);color:var(--err)}.p-info{background:#eef2f6;color:#475467}.p-pri{background:var(--priSoft);color:var(--pri)}
.btn{display:inline-flex;align-items:center;gap:8px;border:1px solid var(--line);background:#fff;color:var(--ink);padding:8px 14px;border-radius:9px;cursor:pointer;font-weight:600;font-size:13px;text-decoration:none;white-space:nowrap}
.btn:hover{background:#f7f9fb}.btn svg{width:16px;height:16px;stroke:currentColor}
.btn.pri{background:var(--pri);border-color:var(--pri);color:#fff}.btn.pri:hover{background:var(--pri2)}
.btn.dan{color:var(--err);border-color:#f0c9c4}.btn.dan:hover{background:var(--errSoft)}
.btn.sm{padding:5px 10px;font-size:12px}
.btn:disabled{opacity:.5;cursor:not-allowed}
/* ---------- Content ---------- */
.content{padding:28px;max-width:1280px;width:100%}
.head{display:flex;align-items:flex-end;justify-content:space-between;gap:20px;margin-bottom:22px}
.eyebrow{font-size:11px;font-weight:700;letter-spacing:.14em;text-transform:uppercase;color:var(--pri)}
h1{font-size:24px;margin:4px 0 6px;letter-spacing:-.01em}
.head p{margin:0;color:var(--mut);max-width:760px}
.card{background:var(--card);border:1px solid var(--line);border-radius:var(--r);box-shadow:var(--sh);padding:20px}
.card h3{margin:0 0 14px;font-size:14px}
.g2{display:grid;grid-template-columns:1.25fr 1fr;gap:18px}
.g3{display:grid;grid-template-columns:repeat(3,1fr);gap:16px}
.g4{display:grid;grid-template-columns:repeat(4,1fr);gap:16px}
.mt{margin-top:18px}
.kpi .lab{color:var(--mut);font-size:12px;font-weight:600;text-transform:uppercase;letter-spacing:.06em}
.kpi .val{font-size:24px;font-weight:700;margin:6px 0 4px;letter-spacing:-.01em}
.kpi .sub{color:var(--mut);font-size:12.5px}
.bar{height:7px;border-radius:9px;background:#edf0f4;overflow:hidden;margin-top:10px}
.bar>i{display:block;height:100%;border-radius:9px;background:var(--pri);transition:width .5s}
.ring{--v:0;--c:var(--pri);width:96px;height:96px;border-radius:50%;background:conic-gradient(var(--c) calc(var(--v)*1%),#e8ecf1 0);display:grid;place-items:center;flex:none}
.ring b{width:76px;height:76px;border-radius:50%;background:#fff;display:grid;place-items:center;font-size:24px;color:var(--c)}
.health{display:flex;gap:18px;align-items:center}
.alertas{display:flex;flex-direction:column;gap:8px}
.alerta{display:flex;gap:10px;align-items:flex-start;padding:10px 12px;border-radius:9px;font-size:13px}
.alerta svg{width:17px;height:17px;flex:none;margin-top:1px;stroke:currentColor}
.a-warn{background:var(--warnSoft);color:#7a4a06}.a-err{background:var(--errSoft);color:#8a271c}.a-ok{background:var(--okSoft);color:#155f3e}.a-info{background:var(--priSoft);color:#1d3f7a}
.acoes{display:grid;grid-template-columns:repeat(4,1fr);gap:14px}
.acao{border:1px solid var(--line);border-radius:var(--r);padding:16px;background:#fff;cursor:pointer;text-align:left;transition:.15s;box-shadow:var(--sh)}
.acao:hover{border-color:#b9cdf3;transform:translateY(-1px)}
.acao .ic{width:36px;height:36px;border-radius:9px;background:var(--priSoft);display:grid;place-items:center;margin-bottom:12px}
.acao .ic svg{width:18px;height:18px;stroke:var(--pri)}
.acao b{display:block;font-size:14px;margin-bottom:3px}.acao span{color:var(--mut);font-size:12.5px}
/* opções */
.opt{display:flex;gap:14px;align-items:flex-start;padding:12px 0;border-top:1px solid var(--line)}
.opt:first-of-type{border-top:0;padding-top:2px}
.opt .tx{flex:1}.opt .tx b{display:block;font-weight:600;font-size:13.5px}.opt .tx span{color:var(--mut);font-size:12.5px}
.opt .tx em{display:block;font-style:normal;color:var(--warn);font-size:12px;margin-top:2px}
.sw{position:relative;display:inline-block;width:40px;min-width:40px;height:22px;flex:none;margin-top:2px}
.sw input{opacity:0;width:0;height:0}
.sw span{position:absolute;inset:0;background:#d0d6df;border-radius:22px;cursor:pointer;transition:.2s}
.sw span:before{content:"";position:absolute;width:16px;height:16px;left:3px;top:3px;background:#fff;border-radius:50%;transition:.2s;box-shadow:0 1px 2px rgba(0,0,0,.2)}
.sw input:checked+span{background:var(--pri)}.sw input:checked+span:before{transform:translateX(18px)}
.sw input:disabled+span{opacity:.45;cursor:not-allowed}
.campo{margin-bottom:14px}.campo label{display:block;font-weight:600;font-size:13px;margin-bottom:6px}
.campo input{width:100%;padding:9px 12px;border:1px solid var(--line);border-radius:9px;background:#fff;outline:none}
.campo input:focus{border-color:var(--pri);box-shadow:0 0 0 3px var(--priSoft)}
.campo small{color:var(--mut);font-size:12px}
.exec{display:flex;gap:10px;align-items:center;margin-top:16px;padding-top:16px;border-top:1px solid var(--line);flex-wrap:wrap}
.info .chips{display:flex;gap:8px;flex-wrap:wrap;margin-bottom:14px}
.info h4{margin:14px 0 6px;font-size:12px;text-transform:uppercase;letter-spacing:.08em;color:var(--mut)}
.info ul{margin:0;padding-left:0;list-style:none}
.info li{padding:4px 0 4px 22px;position:relative;font-size:13px}
.info li:before{content:"";position:absolute;left:4px;top:11px;width:7px;height:7px;border-radius:50%;background:var(--ok)}
.info ul.nao li:before{background:#c7cdd6}
/* tabelas */
.tbl{width:100%;border-collapse:collapse}
.tbl th{text-align:left;font-size:11.5px;text-transform:uppercase;letter-spacing:.06em;color:var(--mut);font-weight:600;padding:9px 12px;border-bottom:1px solid var(--line);background:#fafbfc}
.tbl td{padding:10px 12px;border-bottom:1px solid var(--line);vertical-align:top;font-size:13px}
.tbl tr:last-child td{border-bottom:0}
.tbl td.m{color:var(--mut)}.tbl .code{font-family:Consolas,monospace;font-size:11.5px;color:var(--mut);word-break:break-all}
.tblw{border:1px solid var(--line);border-radius:var(--r);overflow:hidden;background:#fff}
.tag{display:inline-block;font-size:11px;font-weight:700;padding:2px 8px;border-radius:20px;white-space:nowrap}
.t-ok{background:var(--okSoft);color:var(--ok)}.t-elevado{background:#fff7e0;color:#7a5b00}.t-aviso{background:var(--warnSoft);color:var(--warn)}.t-erro{background:var(--errSoft);color:var(--err)}.t-info{background:#eef2f6;color:#475467}.t-pri{background:var(--priSoft);color:var(--pri)}
.sec{font-size:12px;font-weight:700;text-transform:uppercase;letter-spacing:.1em;color:var(--mut);margin:24px 0 10px}
.achado{border:1px solid var(--line);border-left:4px solid #98a2b3;border-radius:10px;padding:14px 16px;background:#fff;margin-bottom:10px}
.achado.erro{border-left-color:var(--err)}.achado.aviso{border-left-color:var(--warn)}
.achado h5{margin:6px 0 6px;font-size:14.5px}.achado p{margin:3px 0;font-size:13px;color:#344054}
.resumo{display:grid;grid-template-columns:auto repeat(3,1fr);gap:16px;align-items:stretch}
.check{display:flex;gap:10px;align-items:flex-start;padding:10px 0;border-top:1px solid var(--line)}
.check:first-child{border-top:0}
.check input{width:16px;height:16px;margin-top:2px;accent-color:var(--pri)}
.vazio{color:var(--mut);text-align:center;padding:28px}
.busca{padding:8px 12px;border:1px solid var(--line);border-radius:9px;min-width:260px;outline:none}
.filtros{display:flex;gap:8px;flex-wrap:wrap;align-items:center;margin-bottom:12px}
.chip{border:1px solid var(--line);background:#fff;border-radius:20px;padding:4px 12px;font-size:12.5px;cursor:pointer}
.chip.on{background:var(--ink);color:#fff;border-color:var(--ink)}
.banner{display:flex;align-items:center;gap:12px;padding:14px 16px;border-radius:var(--r);margin-bottom:16px}
.banner svg{width:20px;height:20px;stroke:currentColor;flex:none}
/* ---------- Painel de atividade ---------- */
.ativ{position:fixed;top:0;right:0;width:440px;max-width:100%;height:100vh;background:#fff;border-left:1px solid var(--line);box-shadow:-12px 0 32px rgba(16,24,40,.12);transform:translateX(105%);transition:transform .25s;z-index:20;display:flex;flex-direction:column}
.ativ.on{transform:none}
.ativ header{padding:18px 20px;border-bottom:1px solid var(--line);display:flex;align-items:center;gap:10px}
.ativ header b{font-size:15px;flex:1}
.ativ .corpo{padding:18px 20px;display:flex;flex-direction:column;gap:12px;flex:1;min-height:0}
.prog{height:9px;border-radius:9px;background:#edf0f4;overflow:hidden}
.prog i{display:block;height:100%;background:linear-gradient(90deg,var(--pri),#22a6c8);width:0;transition:width .4s}
.prog.anim i{background-size:200% 100%;animation:mv 1.4s linear infinite;background-image:linear-gradient(90deg,var(--pri),#4fb3e0,var(--pri))}
@keyframes mv{to{background-position:-200% 0}}
.etapa{font-weight:600}.fase{font-size:12px;color:var(--pri);font-weight:700;text-transform:uppercase;letter-spacing:.08em}
.meta{display:flex;justify-content:space-between;color:var(--mut);font-size:12px}
.log{flex:1;min-height:0;overflow:auto;background:#0d1726;color:#c3cfdf;border-radius:10px;padding:12px 14px;font-family:Consolas,"Cascadia Mono",monospace;font-size:12px;line-height:1.6}
.log div{white-space:pre-wrap;word-break:break-word}.log .h{color:#5b6f8a;margin-right:8px}
.log .n-titulo{color:#fff;font-weight:700;margin-top:4px}.log .n-etapa{color:#7cb6ff}.log .n-ok{color:#5fd39b}.log .n-aviso{color:#f5c26b}.log .n-erro{color:#ff8a7a}.log .n-detalhe{color:#8494aa}.log .n-info{color:#c3cfdf}
.fab{position:fixed;right:24px;bottom:24px;z-index:15;display:none}
.fab.on{display:inline-flex;box-shadow:0 8px 24px rgba(26,95,208,.35)}
.spin{width:14px;height:14px;border:2px solid rgba(255,255,255,.4);border-top-color:#fff;border-radius:50%;animation:sp 1s linear infinite}
@keyframes sp{to{transform:rotate(360deg)}}
.toasts{position:fixed;left:50%;bottom:24px;transform:translateX(-50%);display:flex;flex-direction:column;gap:8px;z-index:30;align-items:center}
.toast{background:var(--ink);color:#fff;padding:11px 16px;border-radius:10px;font-size:13px;box-shadow:0 8px 24px rgba(0,0,0,.2);display:flex;gap:12px;align-items:center}
.toast a{color:#9cc3ff;cursor:pointer;font-weight:600}
.toast.erro{background:#8a271c}
.modal{position:fixed;inset:0;background:rgba(15,23,42,.45);display:none;place-items:center;z-index:40;padding:20px}
.modal.on{display:grid}
.modal .box{background:#fff;border-radius:14px;max-width:470px;width:100%;padding:22px;box-shadow:0 24px 60px rgba(0,0,0,.25)}
.modal h3{margin:0 0 8px;font-size:17px}.modal p{color:#475467;margin:0 0 18px;white-space:pre-line}
.modal .bt{display:flex;justify-content:flex-end;gap:10px}
.bloq{position:fixed;inset:0;background:rgba(11,31,54,.92);color:#fff;display:none;place-items:center;z-index:50;text-align:center;padding:30px}
.bloq.on{display:grid}
@media (max-width:1100px){.g4,.acoes{grid-template-columns:repeat(2,1fr)}.g2{grid-template-columns:1fr}.resumo{grid-template-columns:1fr 1fr}}
@media (max-width:820px){.app{grid-template-columns:1fr}.side{position:relative;height:auto}.nav{display:flex;flex-wrap:wrap;gap:4px}.grp{display:none}.side .rod{display:none}.content{padding:18px}.g3{grid-template-columns:1fr}}
@media print{.side,.top,.ativ,.fab,.exec,.btn{display:none!important}.app{display:block}}
</style>
</head>
<body>
<div class="app">
  <aside class="side">
    <div class="brand">
      <div class="logo"><svg viewBox="0 0 24 24" fill="none" stroke-width="2.2" stroke-linecap="round" stroke-linejoin="round"><path d="M12 2l8 4v6c0 5-3.4 8.6-8 10-4.6-1.4-8-5-8-10V6z"/><path d="M8.5 12l2.5 2.5 4.5-5"/></svg></div>
      <div><b>SentinelCore</b><span>Painel legado</span></div>
    </div>
    <nav class="nav" id="nav"></nav>
    <div class="rod" id="rodape">v2.0.0</div>
  </aside>
  <div class="main">
    <header class="top">
      <div class="pc"><b id="tpPc">Carregando…</b><span id="tpUser"></span></div>
      <span class="pill" id="tpSaude"><i></i>Sem diagnóstico</span>
      <div class="sp"></div>
      <span class="pill" id="tpLive" title="Status atualizado automaticamente"><i></i>Ao vivo</span>
      <button class="btn" onclick="abrirAtividade()"><svg viewBox="0 0 24 24" fill="none" stroke-width="2"><path d="M22 12h-4l-3 9L9 3l-3 9H2"/></svg>Atividade</button>
      <button class="btn dan" onclick="encerrar()"><svg viewBox="0 0 24 24" fill="none" stroke-width="2"><path d="M18.4 6.6a9 9 0 1 1-12.8 0"/><path d="M12 2v10"/></svg>Encerrar</button>
    </header>
    <main class="content" id="conteudo"></main>
  </div>
</div>

<aside class="ativ" id="ativ">
  <header>
    <b id="atTitulo">Atividade</b>
    <button class="btn sm" onclick="fecharAtividade()">Ocultar</button>
  </header>
  <div class="corpo">
    <div id="atEstado" class="alerta a-info" style="display:none"></div>
    <div class="fase" id="atFase"></div>
    <div class="etapa" id="atEtapa">Nenhuma tarefa em execução.</div>
    <div class="prog" id="atProg"><i id="atBar"></i></div>
    <div class="meta"><span id="atPct">0%</span><span id="atTempo"></span></div>
    <div class="log" id="atLog"></div>
    <div style="display:flex;gap:8px;justify-content:flex-end">
      <button class="btn sm" id="atVer" style="display:none" onclick="verResultado()">Ver resultado</button>
      <button class="btn sm dan" id="atCancel" style="display:none" onclick="cancelar()">Cancelar</button>
    </div>
  </div>
</aside>
<button class="btn pri fab" id="fab" onclick="abrirAtividade()"><span class="spin"></span><span id="fabTxt">Executando…</span></button>
<div class="toasts" id="toasts"></div>
<div class="modal" id="modal"><div class="box"><h3 id="mdT"></h3><p id="mdP"></p><div class="bt"><button class="btn" id="mdN">Cancelar</button><button class="btn pri" id="mdS">Confirmar</button></div></div></div>
<div class="bloq" id="bloq"><div><h2 id="bqT">Painel encerrado</h2><p id="bqP" style="opacity:.8">Você já pode fechar esta aba. Para abrir de novo, use o StationCare.bat.</p></div></div>

<script>
"use strict";
// Bootstrap only from the fragment; remove it before any request. No persistent storage.
const initialFragment = location.hash.slice(1);
const bootstrap = new URLSearchParams(initialFragment).get('t') || '';
const TOKEN = /^[0-9a-f]{64}$/.test(bootstrap) && bootstrap.length === 64 ? bootstrap : '';
if (bootstrap) history.replaceState(null, '', location.pathname);
const arr = x => Array.isArray(x) ? x : (x == null ? [] : [x]);
const esc = s => String(s == null ? '' : s).replace(/[&<>"']/g, c => ({'&':'&amp;','<':'&lt;','>':'&gt;','"':'&quot;',"'":'&#39;'}[c]));
const $ = id => document.getElementById(id);

const IC = {
  visao:'<rect x="3" y="3" width="7" height="9" rx="1.5"/><rect x="14" y="3" width="7" height="5" rx="1.5"/><rect x="14" y="12" width="7" height="9" rx="1.5"/><rect x="3" y="16" width="7" height="5" rx="1.5"/>',
  diagnostico:'<path d="M22 12h-4l-3 9L9 3l-3 9H2"/>',
  analise:'<circle cx="11" cy="11" r="7"/><path d="M21 21l-4.3-4.3"/><path d="M11 8v3l2 2"/>',
  limpeza:'<path d="M3 6h18"/><path d="M8 6V4h8v2"/><path d="M19 6l-1 14H6L5 6"/><path d="M10 11v6M14 11v6"/>',
  otimizacao:'<path d="M13 2L3 14h9l-1 8 10-12h-9z"/>',
  inicializacao:'<path d="M18.4 6.6a9 9 0 1 1-12.8 0"/><path d="M12 2v10"/>',
  completa:'<path d="M12 2l9 5-9 5-9-5z"/><path d="M3 12l9 5 9-5"/><path d="M3 17l9 5 9-5"/>',
  rede:'<path d="M5 12.5a10 10 0 0 1 14 0"/><path d="M8.5 16a5 5 0 0 1 7 0"/><path d="M1.5 9a15 15 0 0 1 21 0"/><circle cx="12" cy="19.5" r="1"/>',
  reparo:'<path d="M14.7 6.3a4 4 0 0 0-5.4 5.4L3 18l3 3 6.3-6.3a4 4 0 0 0 5.4-5.4l-2.5 2.5-2.4-.6-.6-2.4z"/>',
  atualizacoes:'<path d="M21 15v4a2 2 0 0 1-2 2H5a2 2 0 0 1-2-2v-4"/><path d="M7 10l5 5 5-5"/><path d="M12 15V3"/>',
  inventario:'<path d="M21 8l-9-5-9 5v8l9 5 9-5z"/><path d="M3 8l9 5 9-5"/><path d="M12 13v8"/>',
  relatorios:'<path d="M14 2H6a2 2 0 0 0-2 2v16a2 2 0 0 0 2 2h12a2 2 0 0 0 2-2V8z"/><path d="M14 2v6h6"/><path d="M8 13h8M8 17h6"/>',
  backups:'<path d="M3 12a9 9 0 1 0 3-6.7"/><path d="M3 3v6h6"/>',
  config:'<circle cx="12" cy="12" r="3"/><path d="M19.4 15a1.7 1.7 0 0 0 .3 1.8l.1.1a2 2 0 1 1-2.8 2.8l-.1-.1a1.7 1.7 0 0 0-1.8-.3 1.7 1.7 0 0 0-1 1.5V21a2 2 0 1 1-4 0v-.1a1.7 1.7 0 0 0-1.1-1.5 1.7 1.7 0 0 0-1.8.3l-.1.1a2 2 0 1 1-2.8-2.8l.1-.1a1.7 1.7 0 0 0 .3-1.8 1.7 1.7 0 0 0-1.5-1H3a2 2 0 1 1 0-4h.1a1.7 1.7 0 0 0 1.5-1.1 1.7 1.7 0 0 0-.3-1.8l-.1-.1a2 2 0 1 1 2.8-2.8l.1.1a1.7 1.7 0 0 0 1.8.3H9a1.7 1.7 0 0 0 1-1.5V3a2 2 0 1 1 4 0v.1a1.7 1.7 0 0 0 1 1.5 1.7 1.7 0 0 0 1.8-.3l.1-.1a2 2 0 1 1 2.8 2.8l-.1.1a1.7 1.7 0 0 0-.3 1.8V9a1.7 1.7 0 0 0 1.5 1H21a2 2 0 1 1 0 4h-.1a1.7 1.7 0 0 0-1.5 1z"/>',
  alerta:'<path d="M10.3 3.9L1.8 18a2 2 0 0 0 1.7 3h17a2 2 0 0 0 1.7-3L13.7 3.9a2 2 0 0 0-3.4 0z"/><path d="M12 9v4M12 17h.01"/>',
  ok:'<circle cx="12" cy="12" r="10"/><path d="M8 12l3 3 5-6"/>',
  xis:'<circle cx="12" cy="12" r="10"/><path d="M15 9l-6 6M9 9l6 6"/>',
  pasta:'<path d="M22 19a2 2 0 0 1-2 2H4a2 2 0 0 1-2-2V5a2 2 0 0 1 2-2h5l2 3h9a2 2 0 0 1 2 2z"/>',
  play:'<path d="M6 4l14 8-14 8z"/>'
};
const svg = (k, w) => `<svg viewBox="0 0 24 24" fill="none" stroke-width="${w||2}" stroke-linecap="round" stroke-linejoin="round">${IC[k]||''}</svg>`;

const RISCO = { leitura:['Somente leitura','t-ok'], baixo:['Baixo · reversível','t-pri'], moderado:['Moderado · requer atenção','t-aviso'] };

/* ======================= DEFINIÇÃO DOS MÓDULOS ======================= */
const MOD = {
  diagnostico:{grupo:'Diagnóstico', titulo:'Diagnóstico completo', tarefa:'diagnostico', risco:'leitura', tempo:'1 a 2 minutos',
    resumo:'Levanta identificação, hardware, segurança, atualizações, rede e desempenho da estação, aponta causas prováveis e gera o relatório técnico pronto para anexar ao chamado.',
    faz:['Identificação: modelo, série, Windows, último boot e desligamento','Hardware: CPU, RAM, pentes, saúde SMART dos discos, bateria','Segurança: antivírus, firewall, BitLocker e UAC','Atualizações, dispositivos com erro, rede e inicialização','Relatório HTML + JSON com índice de saúde (0–100)'],
    naoFaz:['Não altera nenhuma configuração','Não lê arquivos pessoais'],
    campos:[{id:'chamado',label:'Nº do chamado (opcional)',ph:'Ex.: INC-2026-0142',dica:'Aparece no cabeçalho do relatório'}],
    opcoes:[{id:'analise',label:'Incluir análise de causas prováveis',desc:'Mede CPU, memória e disco por 5 s e lê o histórico do Windows',padrao:true}],
    botao:'Executar diagnóstico'},
  analise:{grupo:'Diagnóstico', titulo:'Análise de problemas', tarefa:'analise', risco:'leitura', tempo:'20 a 40 segundos',
    resumo:'Investiga a queixa do usuário — lentidão, travamentos, câmera, microfone, áudio, rede e impressão — e mostra o problema, a evidência e o que fazer. Correções automáticas ficam disponíveis para você escolher.',
    faz:['Lentidão: reinício, RAM, CPU, superaquecimento, disco, boot, energia','Travamentos: telas azuis traduzidas, quedas, erros de hardware, apps','Câmera/microfone: ausente, desativado, bloqueado por política ou em uso','Áudio, rede (DHCP, DNS, Wi-Fi, cabo) e impressão (spooler, fila)'],
    naoFaz:['Nenhuma correção é aplicada sem você selecionar','Sem testes de estresse'],
    campos:[{id:'chamado',label:'Nº do chamado (opcional)',ph:'Ex.: INC-2026-0142'}], opcoes:[], botao:'Analisar agora'},
  limpeza:{grupo:'Manutenção', titulo:'Auditoria de limpeza', tarefa:'limpeza', risco:'leitura', tempo:'Coleta limitada',
    resumo:'Consulta somente o tamanho lógico observado de arquivos temporários antigos. Nenhuma exclusão é permitida nesta etapa.',
    faz:['Temporários do Windows e do perfil do processo, anteriores a um dia','Cobertura explícita e limites de coleta'],
    naoFaz:['Não apaga arquivos ou altera serviços','Não inclui outros perfis, navegadores, Windows Update, Lixeira, DISM ou evidências'],
    opcoes:[], botao:'Auditar temporários'},
  otimizacao:{grupo:'Manutenção', titulo:'Otimização para trabalho', tarefa:'otimizar', risco:'baixo', tempo:'1 a 3 minutos',
    resumo:'Ajusta o Windows para produtividade corporativa. Cada valor alterado é salvo antes e pode ser restaurado em Backups e desfazer.',
    faz:['Ponto de restauração do sistema antes de alterar','Alto desempenho em desktops (notebooks mantêm Equilibrado)','Remove sugestões, propagandas e apps patrocinados','Remove o atraso artificial de inicialização','TRIM em SSD / desfragmentação em HD'],
    naoFaz:['Não remove programas','Não altera políticas de domínio (GPO/Intune)'],
    opcoes:[
      {id:'pontoRestauracao',label:'Criar ponto de restauração',desc:'Recomendado (limite do Windows: 1 a cada 24 h)',padrao:true},
      {id:'planoEnergia',label:'Plano de energia de alto desempenho',desc:'Somente em desktops',padrao:true},
      {id:'sugestoes',label:'Desativar sugestões e apps patrocinados',padrao:true},
      {id:'atraso',label:'Remover atraso de inicialização',padrao:true},
      {id:'unidades',label:'Otimizar unidades (TRIM/desfragmentação)',padrao:true},
      {id:'animacoes',label:'Reduzir animações e transparência',desc:'Útil em máquinas modestas',padrao:false},
      {id:'segundoPlano',label:'Bloquear apps da Store em segundo plano',padrao:false}],
    botao:'Aplicar otimização'},
  inicializacao:{grupo:'Manutenção', titulo:'Programas na inicialização', tarefa:'inicializacao', risco:'baixo', tempo:'alguns segundos',
    resumo:'Lista o que abre com o Windows para cada usuário, com recomendação. Ative ou desative direto aqui — com backup e desfazer.',
    faz:['Mostra estado (ativo/desativado), local e usuário','Classifica: Manter, Avaliar ou Pode desativar','Desativa do mesmo jeito que o Gerenciador de Tarefas'],
    naoFaz:['Não desinstala programas','Mantenha antivírus, VPN e agentes de gestão'],
    opcoes:[], botao:'Carregar lista', auto:true},
  completa:{grupo:'Manutenção', titulo:'Manutenção completa (suspensa)', tarefa:'completa', risco:'leitura', tempo:'Indisponível',
    resumo:'Suspensa durante a revisão de segurança FND-05. Use diagnóstico ou auditoria separadamente.',
    faz:['Nenhuma manutenção composta nesta etapa'], naoFaz:['Não inicia limpeza ou otimização'],
    opcoes:[], botao:'Indisponível'},
  rede:{grupo:'Reparo', titulo:'Diagnóstico e reparo de rede', tarefa:'rede', risco:'moderado', tempo:'15 a 30 segundos',
    resumo:'Testa adaptadores, gateway (com latência), DNS, acesso à internet, proxy e sincronização de horário. O reset da pilha de rede é opcional.',
    faz:['IP, velocidade do link e latência do gateway','Tempo de resposta do DNS e acesso HTTPS','Proxy WinHTTP, fonte de horário e sinal do Wi-Fi','Limpeza do cache DNS'],
    naoFaz:['Sem reset, não redefine a pilha de rede'],
    opcoes:[
      {id:'limparDns',label:'Limpar cache DNS',padrao:true},
      {id:'resetPilha',label:'Resetar Winsock e pilha TCP/IP',desc:'Resolve "conectado sem internet". Exige reiniciar',padrao:false,aviso:'Derruba a conexão — não use em acesso remoto',confirmar:'O reset derruba a conexão de rede e exige reiniciar.\nSe você está em ACESSO REMOTO, vai perder a sessão.'}],
    botao:'Testar rede'},
  reparo:{grupo:'Reparo', titulo:'Reparo do Windows', tarefa:'reparo', risco:'baixo', tempo:'10 a 30 minutos',
    resumo:'Corrige arquivos de sistema corrompidos e verifica o disco sem reiniciar. A saída de cada ferramenta aparece ao vivo no painel de atividade.',
    faz:['DISM RestoreHealth: repara a imagem do Windows','SFC /scannow: verifica e restaura arquivos do sistema','CHKDSK /scan: verificação online do disco'],
    naoFaz:['Não reinicia o computador','Não apaga dados'],
    opcoes:[{id:'dism',label:'DISM RestoreHealth',padrao:true},{id:'sfc',label:'SFC /scannow',padrao:true},{id:'chkdsk',label:'CHKDSK /scan',padrao:true}],
    botao:'Iniciar reparo'},
  atualizacoes:{grupo:'Reparo', titulo:'Atualizações do Windows e drivers', tarefa:'atualizacoes-buscar', risco:'moderado', tempo:'1 a 30 minutos',
    resumo:'Consulta o servidor de atualizações configurado na empresa (WSUS, Intune ou Windows Update). Você escolhe o que instalar.',
    faz:['Lista atualizações do Windows e de drivers pendentes','Instala somente as selecionadas, com ponto de restauração'],
    naoFaz:['Não reinicia sozinho','Respeita as políticas da empresa'],
    opcoes:[], botao:'Procurar atualizações'},
  inventario:{grupo:'Gestão', titulo:'Inventário de software', tarefa:'inventario', risco:'leitura', tempo:'alguns segundos',
    resumo:'Lista os programas instalados na máquina e nos perfis de usuário, com versão e fabricante, e exporta em CSV para auditoria de licenças.',
    faz:['Programas 64 e 32 bits e instalações por usuário','Exporta CSV (abre no Excel)'], naoFaz:['Somente leitura'],
    opcoes:[], botao:'Gerar inventário'}
};
const NAV = [
  ['', [['visao','Visão geral']]],
  ['Diagnóstico', [['diagnostico','Diagnóstico completo'],['analise','Análise de problemas']]],
  ['Manutenção', [['limpeza','Limpeza'],['otimizacao','Otimização'],['inicializacao','Inicialização'],['completa','Manutenção completa']]],
  ['Reparo', [['rede','Rede'],['reparo','Reparo do Windows'],['atualizacoes','Atualizações']]],
  ['Gestão', [['inventario','Inventário de software'],['relatorios','Relatórios e histórico'],['backups','Backups e desfazer'],['config','Configurações']]]
];
const PAG_TAREFA = {diagnostico:'diagnostico',analise:'analise',limpeza:'limpeza',otimizar:'otimizacao',inicializacao:'inicializacao','inicializacao-alterar':'inicializacao',
  rede:'rede',reparo:'reparo','atualizacoes-buscar':'atualizacoes','atualizacoes-instalar':'atualizacoes',inventario:'inventario',completa:'completa',desfazer:'backups'};

/* ======================= ESTADO / API ======================= */
const S = { pag:'visao', st:null, res:{}, ex:{logId:-1, desde:0, rodando:false, visto:-1, origem:null, ultimo:null}, inv:{q:''}, ini:{f:'Todos'}, cache:{} };

async function api(path, body){
  const o = {headers:{'X-Token':TOKEN}, credentials:'omit', redirect:'error', cache:'no-store', referrerPolicy:'no-referrer'};
  if (body !== undefined){ o.method='POST'; o.headers['Content-Type']='application/json'; o.body=JSON.stringify(body); }
  const r = await fetch(path, o);
  let j = null; try { j = await r.json(); } catch(e) {}
  if (!r.ok) throw new Error((j && j.erro) || ('Erro HTTP ' + r.status));
  return j;
}
function toast(msg, tipo, acao){
  const t = document.createElement('div'); t.className='toast '+(tipo||'');
  t.innerHTML = esc(msg) + (acao ? ` <a>${esc(acao[0])}</a>` : '');
  if (acao) t.querySelector('a').onclick = () => { acao[1](); t.remove(); };
  $('toasts').appendChild(t); setTimeout(()=>t.remove(), acao ? 9000 : 4500);
}
function confirmar(titulo, texto, rotulo){
  if ($('modal').classList.contains('on')) return Promise.resolve(false);
  return new Promise(ok => {
    $('mdT').textContent = titulo; $('mdP').textContent = texto; $('mdS').textContent = rotulo || 'Confirmar';
    $('modal').classList.add('on');
    const fim = v => { $('modal').classList.remove('on'); ok(v); };
    $('mdS').onclick = () => fim(true); $('mdN').onclick = () => fim(false);
  });
}

/* ======================= NAVEGAÇÃO ======================= */
function montarNav(){
  $('nav').innerHTML = NAV.map(([g, itens]) => (g ? `<div class="grp">${g}</div>` : '') +
    itens.map(([id, nome]) => `<a data-p="${id}" class="${S.pag===id?'on':''}" onclick="ir('${id}')">${svg(id)}${nome}</a>`).join('')).join('');
}
function ir(p){
  S.pag = p; location.hash = p; montarNav(); render(); window.scrollTo(0,0);
  const m = MOD[p];
  if (m && m.auto && !S.res[p] && !S.ex.rodando) executar(m.tarefa, {}, p, true);
  if (p === 'relatorios') carregarRelatorios();
  if (p === 'backups') carregarBackups();
  if (p === 'config') carregarConfig();
}
function render(){
  const c = $('conteudo'); const p = S.pag;
  if (p === 'visao') c.innerHTML = pgVisao();
  else if (p === 'relatorios') c.innerHTML = pgRelatorios();
  else if (p === 'backups') c.innerHTML = pgBackups();
  else if (p === 'config') c.innerHTML = pgConfig();
  else if (MOD[p]) c.innerHTML = pgModulo(p);
}

/* ======================= STATUS AO VIVO ======================= */
async function atualizarStatus(){
  try {
    S.st = await api('/api/status');
    $('tpLive').className = 'pill p-ok'; $('tpLive').innerHTML = '<i></i>Ao vivo';
  } catch(e) {
    $('tpLive').className = 'pill p-err'; $('tpLive').innerHTML = '<i></i>Sem conexão';
    return;
  }
  const s = S.st;
  $('tpPc').textContent = s.estacao; $('tpUser').textContent = [s.usuario, s.modelo].filter(Boolean).join(' · ');
  $('rodape').textContent = (s.empresa ? s.empresa + ' · ' : '') + 'v' + s.versao;
  const sd = s.saude;
  if (sd && sd.valor != null) {
    const cl = scoreClass(sd);
    $('tpSaude').className = 'pill ' + cl; $('tpSaude').innerHTML = `<i></i>Índice ${sd.valor}/100 · ${esc(sd.rotulo)}`;
  }
  if (S.pag === 'visao') $('conteudo').innerHTML = pgVisao();
}
function scoreClass(d){ return d && d.politicaScore === 'agrupado-v1' && d.nivelScore === 'critico' ? 'p-err' : d && (d.desconhecidos || (d.politicaScore === 'agrupado-v1' && d.nivelScore === 'atencao')) ? 'p-warn' : 'p-info'; }
function scoreColor(d){ const cl=scoreClass(d); return cl==='p-err'?'var(--err)':cl==='p-warn'?'var(--warn)':'#667085'; }
function corPct(v, a, b){ return v >= b ? 'var(--err)' : v >= a ? 'var(--warn)' : 'var(--ok)'; }

function pgVisao(){
  const s = S.st;
  if (!s) return `<div class="vazio">Carregando status da estação…</div>`;
  const sd = s.saude;
  const v = sd && sd.valor != null ? sd.valor : null;
  const cor = v == null ? '#98a2b3' : scoreColor(sd);
  const al = [];
  if (s.inesperado) al.push(['a-err', 'Último desligamento inesperado', s.desligamento]);
  if (s.rebootPendente) al.push(['a-warn', 'Reinicialização pendente', 'O Windows instalou atualizações e precisa reiniciar para concluir.']);
  if (s.uptimeDias >= 7) al.push(['a-warn', `Ligado há ${s.uptimeTexto}`, 'Reiniciar ao menos 1x por semana evita lentidão acumulada.' + (s.fastStartup ? ' A Inicialização Rápida está ativa: "Desligar" não limpa a memória.' : '')]);
  if (s.ramPct >= 85) al.push(['a-warn', `Memória RAM em ${s.ramPct}%`, 'Rode a Análise de problemas para ver quem está consumindo.']);
  if (s.discoPctLivre < 10) al.push(['a-err', `Pouco espaço no disco do sistema (${s.discoPctLivre}% livre)`, 'Execute a Limpeza (comece pela simulação).']);
  if (!al.length) al.push(['a-ok', 'Nenhum alerta em tempo real', 'Para uma avaliação completa, execute o diagnóstico.']);
  const ultimos = arr(S.cache.hist).slice(0, 5);
  return `
  <div class="head"><div><div class="eyebrow">Visão geral</div><h1>Saúde da estação ${esc(s.estacao)}</h1>
    <p>${esc(s.windows)} · ${esc(s.dominio)} · ${s.notebook ? 'Notebook' : 'Desktop'}</p></div>
    <button class="btn pri" onclick="ir('completa')">${svg('play')}Manutenção completa</button></div>
  <div class="g4">
    <div class="card"><div class="health"><div class="ring" style="--v:${v||0};--c:${cor}"><b>${v == null ? '—' : v}</b></div>
      <div class="kpi"><div class="lab">Índice heurístico (legado)</div><div class="val" style="font-size:18px;color:${cor}">${v == null ? 'Sem diagnóstico' : esc(sd.rotulo)}</div>
      <div class="sub">${v == null ? '<a href="#" onclick="ir(\'diagnostico\');return false">Executar diagnóstico</a>' : 'em ' + esc(sd.data)}</div></div></div></div>
    <div class="card kpi"><div class="lab">Memória RAM</div><div class="val">${s.ramPct}%</div><div class="sub">${esc(s.ramTexto)} em uso</div>
      <div class="bar"><i style="width:${s.ramPct}%;background:${corPct(s.ramPct,70,85)}"></i></div></div>
    <div class="card kpi"><div class="lab">Processador</div><div class="val">${s.cpuPct}%</div><div class="sub">uso neste momento</div>
      <div class="bar"><i style="width:${s.cpuPct}%;background:${corPct(s.cpuPct,60,85)}"></i></div></div>
    <div class="card kpi"><div class="lab">Disco do sistema</div><div class="val">${s.discoPctLivre}% livre</div><div class="sub">${esc(s.discoTexto)}</div>
      <div class="bar"><i style="width:${100-s.discoPctLivre}%;background:${corPct(100-s.discoPctLivre,85,90)}"></i></div></div>
  </div>
  <div class="g2 mt">
    <div class="card"><h3>Alertas em tempo real</h3><div class="alertas">${al.map(a => `<div class="alerta ${a[0]}">${svg(a[0]==='a-ok'?'ok':'alerta')}<div><b>${esc(a[1])}</b><br>${esc(a[2])}</div></div>`).join('')}</div></div>
    <div class="card"><h3>Ciclo de energia</h3>
      <table class="tbl"><tr><td class="m">Ligado desde</td><td>${esc(s.ligadoDesde)} <span class="m">(há ${esc(s.uptimeTexto)})</span></td></tr>
      <tr><td class="m">Último desligamento</td><td>${s.inesperado ? '<span class="tag t-erro">Inesperado</span> ' : ''}${esc(s.desligamento)}</td></tr>
      <tr><td class="m">Inicialização Rápida</td><td>${s.fastStartup ? '<span class="tag t-aviso">Ativa</span>' : '<span class="tag t-ok">Desativada</span>'}</td></tr>
      <tr><td class="m">Backup de configurações</td><td>${s.backup ? '<span class="tag t-pri">Existe</span> <a href="#" onclick="ir(\'backups\');return false">ver</a>' : '<span class="m">nenhuma alteração feita</span>'}</td></tr></table></div>
  </div>
  <div class="sec">Ações rápidas</div>
  <div class="acoes">
    ${[['diagnostico','Diagnóstico completo','Relatório técnico para o chamado'],['analise','Análise de problemas','Lentidão, travamentos, câmera, rede…'],['limpeza','Limpeza','Simule antes de liberar espaço'],['inicializacao','Inicialização','Desative o que atrasa o boot']]
      .map(a => `<button class="acao" onclick="ir('${a[0]}')"><div class="ic">${svg(a[0])}</div><b>${a[1]}</b><span>${a[2]}</span></button>`).join('')}
  </div>
  <div class="sec">Últimas execuções nesta estação</div>
  ${ultimos.length ? tabHist(ultimos) : '<div class="card vazio">Nenhuma execução registrada ainda.</div>'}`;
}
function tabHist(lista){
  return `<div class="tblw"><table class="tbl"><tr><th>Data</th><th>Tarefa</th><th>Resultado</th><th>Duração</th><th>ID de execução</th></tr>
  ${lista.map(h => `<tr><td class="m">${esc(h.data)}</td><td><b>${esc(h.titulo||h.tarefa)}</b></td><td>${h.status === 'cancelado' ? '<span class="tag t-aviso">Cancelado</span> ' : h.status === 'parcial' ? '<span class="tag t-aviso">Parcial</span> ' : h.ok ? '' : '<span class="tag t-erro">Falhou</span> '}${esc(h.resumo)}</td><td class="m">${esc(h.duracao)} s</td><td class="m">${esc(h.execucao_id || 'Histórico sem ID')}</td></tr>`).join('')}</table></div>`;
}

/* ======================= PÁGINA DE MÓDULO ======================= */
function pgModulo(p){
  const m = MOD[p]; const r = RISCO[m.risco];
  const campos = arr(m.campos).map(f => `<div class="campo"><label>${esc(f.label)}</label><input data-campo="${f.id}" placeholder="${esc(f.ph||'')}" value="${esc((S.cache['f_'+p]||{})[f.id]||'')}">${f.dica?`<small>${esc(f.dica)}</small>`:''}</div>`).join('');
  const salvas = S.cache['opt_'+p] || {};
  const opcoes = arr(m.opcoes).map(o => `<div class="opt"><label class="sw"><input type="checkbox" data-opt="${o.id}" ${(o.id in salvas ? salvas[o.id] : o.padrao)?'checked':''} onchange="mudouOpt('${p}',this)"><span></span></label>
      <div class="tx"><b>${esc(o.label)}</b>${o.desc?`<span>${esc(o.desc)}</span>`:''}${o.aviso?`<em>⚠ ${esc(o.aviso)}</em>`:''}</div></div>`).join('');
  const temConfig = campos || opcoes;
  return `
  <div class="head"><div><div class="eyebrow">${esc(m.grupo)}</div><h1>${esc(m.titulo)}</h1><p>${esc(m.resumo)}</p></div></div>
  <div class="g2">
    <section class="card"><h3>${temConfig ? 'Configurar execução' : 'Executar'}</h3>${campos}${opcoes}
      ${!temConfig ? '<p class="m" style="margin:0;color:var(--mut)">Este módulo não tem opções. Clique para executar.</p>' : ''}
      <div class="exec"><button class="btn pri" id="btnExec" onclick="executarModulo('${p}')" ${S.ex.rodando?'disabled':''}>${svg('play')}<span id="btnTxt">${esc(rotuloBotao(p))}</span></button>
      ${p==='inicializacao' ? `<button class="btn" onclick="acao('taskmgr')">Abrir Gerenciador de Tarefas</button>` : ''}
      ${S.ex.rodando ? '<span class="m" style="color:var(--mut)">Aguarde a tarefa atual terminar.</span>' : ''}</div></section>
    <section class="card info"><h3>Antes de executar</h3>
      <div class="chips"><span class="tag ${r[1]}">${r[0]}</span><span class="tag t-info">⏱ ${esc(m.tempo)}</span></div>
      <h4>O que faz</h4><ul>${m.faz.map(x=>`<li>${esc(x)}</li>`).join('')}</ul>
      <h4>O que não faz</h4><ul class="nao">${m.naoFaz.map(x=>`<li>${esc(x)}</li>`).join('')}</ul></section>
  </div>
  <div id="resultado" class="mt">${renderResultado(p)}</div>`;
}
function rotuloBotao(p){
  return MOD[p].botao;
}
function mudouOpt(p, el){
  S.cache['opt_'+p] = coletar(p).opcoes;
  if (p === 'limpeza' && $('btnTxt')) $('btnTxt').textContent = rotuloBotao(p);
}
function coletar(p){
  const op = {}, cp = {};
  document.querySelectorAll('[data-opt]').forEach(i => op[i.dataset.opt] = i.checked);
  document.querySelectorAll('[data-campo]').forEach(i => cp[i.dataset.campo] = i.value.trim());
  return {opcoes: Object.assign(op, cp), campos: cp};
}
async function executarModulo(p){
  const m = MOD[p]; const c = coletar(p);
  if (p === 'completa') { toast('Manutenção completa suspensa durante FND-05.', 'erro'); return; }
  if (p === 'limpeza') c.opcoes.simular = true;
  S.cache['f_'+p] = c.campos; S.cache['opt_'+p] = c.opcoes;
  for (const o of arr(m.opcoes)) {
    if (o.confirmar && c.opcoes[o.id] && !(p==='limpeza' && c.opcoes.simular)) {
      if (!await confirmar('Confirmar opção', o.confirmar, 'Continuar')) return;
    }
  }
  executar(m.tarefa, c.opcoes, p);
}

/* ======================= EXECUÇÃO E ACOMPANHAMENTO ======================= */
const RISCO_LEGADO = Object.freeze({
  corrigir:'Correções podem reiniciar a estação ou dispositivos, interromper a rede, alterar serviços ou configurações.',
  otimizar:'Ajustes de energia, registro e unidades podem afetar o trabalho e o desempenho da estação.',
  'inicializacao-alterar':'Alterar a inicialização pode impedir que programas necessários sejam carregados no próximo logon.',
  rede:'Esta rotina pode limpar o DNS e, se selecionado, resetar a pilha TCP/IP, interromper a conexão remota e exigir reinício.',
  reparo:'As ferramentas podem alterar arquivos de sistema e ocupar recursos durante vários minutos.',
  'atualizacoes-buscar':'A consulta usa o mecanismo de atualização configurado na estação e pode consumir rede e recursos.',
  'atualizacoes-instalar':'A instalação altera o Windows, pode afetar a operação e exigir reinício posterior.',
  desfazer:'A restauração altera registro e plano de energia; não é rollback de todas as ações.',
  'cancelar-reinicio':'O cancelamento pode afetar um reinício pendente iniciado por outro processo; confirme que esta estação é o alvo autorizado.'
});
async function confirmarRisco(operacao, detalhe){
  if (!Object.prototype.hasOwnProperty.call(RISCO_LEGADO, operacao)) return null;
  const texto = RISCO_LEGADO[operacao] + (detalhe ? '\n\n' + detalhe : '') + (operacao === 'cancelar-reinicio' ? '\n\nConfirme a autorização para cancelar este reinício.' : '\n\nConfirme a autorização e a janela adequada. Não prossiga se puder interromper atendimento ou acesso remoto.');
  if (!await confirmar('Confirmar risco da operação', texto, 'Confirmar risco')) return null;
  return {operacao, aceito:true};
}
async function executar(tarefa, opcoes, origem, silencioso, detalheRisco){
  const pedido = {tarefa, opcoes: JSON.parse(JSON.stringify(opcoes || {}))};
  if (Object.prototype.hasOwnProperty.call(RISCO_LEGADO, tarefa)) {
    pedido.confirmacaoRisco = await confirmarRisco(tarefa, detalheRisco);
    if (!pedido.confirmacaoRisco) return false;
  }
  try { await api('/api/executar', pedido); }
  catch(e){ toast(e.message, 'erro'); return false; }
  $('atEstado').style.display = 'none'; $('atVer').style.display = 'none';
  S.ex.rodando = true; S.ex.origem = origem || PAG_TAREFA[tarefa]; S.ex.ultimo = tarefa;
  if (!silencioso) abrirAtividade();
  marcarRodando(true);
  poll();
  return true;
}
let pollT = null;
async function poll(){
  clearTimeout(pollT);
  let e;
  try { e = await api('/api/estado?desde=' + S.ex.desde); }
  catch(err){ pollT = setTimeout(poll, 2000); return; }
  if (e.id !== S.ex.logId) { const refaz = S.ex.desde > 0; S.ex.logId = e.id; S.ex.desde = 0; $('atLog').innerHTML = ''; if (refaz) return poll(); }
  const log = $('atLog'); const noFim = log.scrollHeight - log.scrollTop - log.clientHeight < 40;
  arr(e.log).forEach(l => { const d = document.createElement('div'); d.className = 'n-' + (l.n||'info'); d.innerHTML = `<span class="h">${esc(l.h)}</span>${esc(l.m)}`; log.appendChild(d); });
  S.ex.desde = e.total;
  if (noFim) log.scrollTop = log.scrollHeight;
  $('atTitulo').textContent = e.titulo || 'Atividade';
  $('atFase').textContent = e.fase || '';
  $('atEtapa').textContent = (e.etapa || '') + (e.detalhe ? ' · ' + e.detalhe : '');
  const pct = !e.rodando && e.statusExecucao === 'sucesso' && !e.erro ? 100 : Math.max(0, Math.min(99, Number.isFinite(e.pct) ? e.pct : 0));
  $('atBar').style.width = pct + '%';
  $('atProg').classList.toggle('anim', !!e.rodando);
  $('atPct').textContent = e.rodando ? (pct + '%') : !e.tarefa ? '0%' : e.statusExecucao === 'cancelado' ? 'Cancelado' : e.statusExecucao === 'parcial' ? 'Parcial' : e.statusExecucao === 'sucesso' && !e.erro ? 'Concluído' : e.statusExecucao === 'falha' || e.erro ? 'Falha' : 'Não confirmado';
  $('atTempo').textContent = e.segundos != null ? fmtTempo(e.segundos) : '';
  $('atCancel').style.display = e.rodando && e.cancelavel === true ? '' : 'none';
  $('atCancel').disabled = !!e.cancelando;
  $('atCancel').textContent = e.cancelando ? 'Cancelamento solicitado' : 'Cancelar';
  $('fabTxt').textContent = (e.titulo || 'Executando') + ' · ' + pct + '%';
  if (e.rodando) { S.ex.rodando = true; marcarRodando(true); pollT = setTimeout(poll, 700); }
  else concluir(e);
}
function fmtTempo(s){ const m = Math.floor(s/60); return (m ? m + ' min ' : '') + (s%60) + ' s'; }
function marcarRodando(v){
  $('fab').classList.toggle('on', v && !$('ativ').classList.contains('on'));
  const b = $('btnExec'); if (b) b.disabled = v;
}
function concluir(e){
  S.ex.rodando = false; marcarRodando(false);
  if (S.ex.visto === e.id || !e.tarefa) return;
  const primeiraCarga = S.ex.visto === -1 && !S.ex.ultimo;
  S.ex.visto = e.id;
  const est = $('atEstado'); est.style.display = '';
  if (e.statusExecucao === 'cancelado') { est.className = 'alerta a-warn'; est.innerHTML = svg('alerta') + '<div><b>Cancelado</b><br>Interrupção observada em checkpoint; sem resultado final.</div>'; }
  else if (e.erro && e.statusExecucao !== 'parcial') { est.className = 'alerta a-err'; est.innerHTML = svg('xis') + `<div><b>Não concluído</b><br>${esc(e.erro)}</div>`; }
  else if (e.statusExecucao === 'falha') { est.className = 'alerta a-err'; est.innerHTML = svg('xis') + '<div><b>Falha na execução</b><br>Consulte os resultados e o log.</div>'; }
  else if (e.statusExecucao === 'parcial') { est.className = 'alerta a-warn'; est.innerHTML = svg('alerta') + '<div><b>Concluído parcialmente</b><br>Consulte o resultado de cada item.</div>'; }
  else if (e.statusExecucao === 'sucesso') { est.className = 'alerta a-ok'; est.innerHTML = svg('ok') + `<div><b>Concluído com sucesso</b></div>`; }
  else { est.className = 'alerta a-warn'; est.innerHTML = svg('alerta') + '<div><b>Resultado não confirmado</b><br>Consulte o log.</div>'; }
  if (e.erro && e.statusExecucao === 'parcial') est.innerHTML += `<div>${esc(e.erro)}</div>`;
  if (e.cancelamentoSolicitado && e.statusExecucao !== 'cancelado') est.innerHTML += '<div>Cancelamento solicitado, mas interrupção não confirmada.</div>';
  let pag = PAG_TAREFA[e.tarefa] || S.ex.origem || 'analise';
  if (e.tarefa === 'corrigir') { pag = S.ex.origem && MOD[S.ex.origem] ? S.ex.origem : 'analise'; if (S.res[pag]) S.res[pag].correcoesAplicadas = e.resultado; }
  else if (e.resultado) S.res[pag] = {tarefa: e.tarefa, dados: e.resultado};
  else delete S.res[pag];
  S.ex.pagResultado = pag;
  $('atVer').style.display = e.resultado ? '' : 'none';
  if (S.pag === pag) render();
  if (!primeiraCarga) {
    if (e.statusExecucao === 'cancelado') toast(`${e.titulo}: cancelado.`);
    else if (e.erro && e.statusExecucao !== 'parcial') toast(`${e.titulo}: ${e.erro}`, 'erro');
    else if (e.statusExecucao === 'falha' || e.statusExecucao === 'parcial') toast(`${e.titulo}: ${e.statusExecucao === 'falha' ? 'falha' : 'resultado parcial'}.`, e.statusExecucao === 'falha' ? 'erro' : '', e.resultado ? ['Ver resultado', verResultado] : null);
    else if (e.statusExecucao !== 'sucesso') toast(`${e.titulo}: resultado não confirmado.`, '', e.resultado ? ['Ver resultado', verResultado] : null);
    else if (S.pag !== pag) toast(`${e.titulo} concluído.`, '', ['Ver resultado', verResultado]);
    else if (e.tarefa !== 'inicializacao') toast(`${e.titulo} concluído.`);
  }
  atualizarStatus(); carregarHist();
  if (e.tarefa === 'desfazer') carregarBackups();
}
function verResultado(){ fecharAtividade(); if (S.ex.pagResultado) ir(S.ex.pagResultado); setTimeout(()=>{ const r = $('resultado'); if (r) r.scrollIntoView({behavior:'smooth'}); }, 60); }
function abrirAtividade(){ $('ativ').classList.add('on'); $('fab').classList.remove('on'); }
function fecharAtividade(){ $('ativ').classList.remove('on'); marcarRodando(S.ex.rodando); }
async function cancelar(){
  if (!S.ex.rodando || $('atCancel').disabled || $('atCancel').style.display === 'none') return;
  const id = S.ex.logId;
  try { await api('/api/cancelar', {id, forcar:false}); toast('Cancelamento solicitado. Aguarde o resultado; a etapa atual pode terminar normalmente.'); } catch(e){ toast(e.message,'erro'); }
}
async function acao(a){
  const pedido = {acao:a};
  if (a === 'cancelar-reinicio') {
    pedido.confirmacaoRisco = await confirmarRisco(a);
    if (!pedido.confirmacaoRisco) return;
  }
  try {
    await api('/api/acao', pedido);
    if (a === 'cancelar-reinicio') toast('Comando de cancelamento aceito; verifique a estação.');
  } catch(e){ toast(e.message,'erro'); }
}
async function encerrar(){
  if (S.ex.rodando) { toast('Aguarde a tarefa em execução terminar antes de encerrar.', 'erro'); return; }
  if (!await confirmar('Encerrar o painel?', 'O SentinelCore será fechado nesta estação. Relatórios e backups continuam salvos na pasta do programa.', 'Encerrar')) return;
  try { await api('/api/acao', {acao:'encerrar'}); } catch(e){ toast(e.message,'erro'); return; }
  clearInterval(S.stT); $('bloq').classList.add('on');
}

/* ======================= RENDERIZAÇÃO DE RESULTADOS ======================= */
const ST = {ok:['OK','t-ok'], aviso:['Atenção','t-aviso'], erro:['Crítico','t-erro'], info:['Info','t-info'], desconhecido:['Desconhecido','t-aviso'], nao_aplicavel:['Não aplicável','t-info']};
const tagSt = s => { const x = ST[s] || ST.info; return `<span class="tag ${x[1]}">${x[0]}</span>`; };
// Files are fetched with the same header, never linked with a URL credential.
async function baixarArquivo(nome){ return baixarDownload(`/arquivo/${encodeURIComponent(nome)}`, nome); }
async function baixarDownload(path, nome){
  let url;
  try {
    const r = await fetch(path, {headers:{'X-Token':TOKEN}, credentials:'omit', redirect:'error', cache:'no-store', referrerPolicy:'no-referrer'});
    if (!r.ok) throw new Error('Erro HTTP ' + r.status);
    url = URL.createObjectURL(await r.blob());
    const a = document.createElement('a'); a.href=url; a.download=nome; a.rel='noopener noreferrer';
    document.body.appendChild(a); a.click(); a.remove();
    const temporario=url; setTimeout(()=>URL.revokeObjectURL(temporario),30000); url=null;
  } catch(e){ if(url) URL.revokeObjectURL(url); toast(e.message,'erro'); }
}
document.addEventListener('click', e => {
  const botao=e.target.closest('button[data-arquivo]');
  if(botao) baixarArquivo(botao.dataset.arquivo);
});

function renderResultado(p){
  const r = S.res[p];
  if (!r) return '';
  const d = r.dados || {};
  switch (r.tarefa) {
    case 'diagnostico': case 'analise': return resDiag(d, r, p);
    case 'completa': return resCompleta(d, r, p);
    case 'limpeza': return resLimpeza(d);
    case 'otimizar': return `<div class="sec">Alterações aplicadas</div>${tabela(arr(d.feitas), [['Item','Item'],['Detalhe','Detalhe']])}`;
    case 'inicializacao': case 'inicializacao-alterar': return resInicializacao(d);
    case 'rede': return `${d.reset ? '<div class="banner a-warn">'+svg('alerta')+'<div><b>Pilha de rede resetada.</b> Reinicie o computador para concluir.</div></div>' : ''}<div class="sec">Resultado dos testes</div>${tabela(arr(d.testes), [['Teste','Teste'],['Status',x=>tagSt(x.Status)],['Resultado','Resultado']])}`;
    case 'reparo': return `<div class="sec">Resultado do reparo</div>${tabela(arr(d.etapas), [['Etapa','Etapa'],['Status',x=>tagSt(x.Status)],['Resultado','Resultado']])}`;
    case 'atualizacoes-buscar': return resUpdates(d);
    case 'atualizacoes-instalar': return `${d.reinicio ? '<div class="banner a-warn">'+svg('alerta')+'<div><b>Reinicie o computador</b> para concluir a instalação.</div></div>' : ''}<div class="sec">Instalação</div>${tabela(arr(d.itens), [['Atualização','Titulo'],['Resultado',x=>`<span class="tag ${x.Ok?'t-ok':'t-erro'}">${esc(x.Resultado)}</span>`]])}`;
    case 'inventario': return resInventario(d);
    case 'desfazer': { const itens = arr(d.itens); const ok = itens.filter(x=>x.Ok===true).length; const falhas = itens.length-ok; const seguro = d.persistenciaOk===true && Array.isArray(d.itens);
      return `<div class="banner ${seguro&&!falhas?'a-ok':ok?'a-warn':'a-err'}">${svg(seguro&&!falhas?'ok':'alerta')}<div><b>${seguro&&!falhas?(itens.length?'Estados originais verificados':'Nada a restaurar'):'Restauração incompleta ou não confirmada'}</b> ${ok} verificado(s), ${falhas} falha(s). ${seguro?'Consulte os backups pendentes.':'Conciliação do backup não confirmada; revise o log e preserve os arquivos.'}</div></div>${tabela(itens,[['Item','Item'],['Resultado',x=>`<span class="tag ${x.Ok===true?'t-ok':'t-erro'}">${esc(x.Resultado)}</span>`]])}`; }
  }
  return '';
}
function tabela(lista, cols){
  if (!lista.length) return '<div class="card vazio">Nada a exibir.</div>';
  return `<div class="tblw"><table class="tbl"><tr>${cols.map(c=>`<th>${c[0]}</th>`).join('')}</tr>${lista.map(x => `<tr>${cols.map(c => `<td>${typeof c[1]==='function' ? c[1](x) : esc(x[c[1]])}</td>`).join('')}</tr>`).join('')}</table></div>`;
}
function resumoSaude(d){
  const v = d.saude; const cor = scoreColor(d);
  return `<div class="resumo">
    <div class="card health"><div class="ring" style="--v:${v};--c:${cor}"><b>${v}</b></div><div class="kpi"><div class="lab">Índice heurístico (legado)</div><div class="val" style="font-size:18px;color:${cor}">${esc(d.rotulo)}</div>${d.relatorio?`<button class="btn sm" data-arquivo="${esc(d.relatorio)}">${svg('relatorios')}Baixar relatório</button>`:''}</div></div>
    <div class="card kpi"><div class="lab">Críticos</div><div class="val" style="color:var(--err)">${d.erros}</div><div class="sub">penalidades agrupadas</div></div>
    <div class="card kpi"><div class="lab">Atenção</div><div class="val" style="color:var(--warn)">${d.avisos}</div><div class="sub">penalidades agrupadas</div></div>
    <div class="card kpi"><div class="lab">Itens OK</div><div class="val" style="color:var(--ok)">${d.ok}</div><div class="sub">itens verificados OK</div></div></div>`;
}
function resDiag(d, r, p){
  const ord = {erro:0, aviso:1, info:2};
  const ach = arr(d.achados).slice().sort((a,b) => ord[a.Gravidade]-ord[b.Gravidade]);
  const cor = arr(d.correcoes);
  let h = resumoSaude(d);
  h += `<p class="sub">Política ${esc(d.politicaScore || 'anterior/não identificada')}: índice heurístico, não certifica saúde integral nem é diretamente comparável à regra anterior.</p>`;
  if (d.desconhecidos) h += `<div class="banner a-warn">${svg('alerta')}<div><b>Coleta incompleta.</b> ${esc(d.desconhecidos)} item(ns) não verificado(s). O índice considera apenas os achados conhecidos.</div></div>`;
  h += `<div class="sec">Problemas identificados e causas prováveis (${ach.length})</div>`;
  h += ach.length ? ach.map(a => `<div class="achado ${a.Gravidade}">${tagSt(a.Gravidade)} <span class="tag t-info">${esc(a.Categoria)}</span>
      <h5>${esc(a.Problema)}</h5><p><b>Evidência:</b> ${esc(a.Evidencia)}</p><p><b>O que fazer:</b> ${esc(a.Solucao)}</p>${a.Correcao?`<p style="color:var(--pri)"><b>Correção automática disponível</b> abaixo.</p>`:''}</div>`).join('')
    : `<div class="banner ${d.desconhecidos || d.erros || d.avisos ? 'a-warn' : 'a-ok'}"><div><b>Nenhum achado adicional de análise.</b> Consulte os itens do diagnóstico.</div></div>`;
  if (cor.length) {
    const ap = arr(r.correcoesAplicadas && r.correcoesAplicadas.correcoes);
    h += `<div class="sec">Correções automáticas disponíveis</div><div class="card">
      ${cor.map(c => { const feito = ap.find(x => x.Descricao === c.Descricao);
        return `<label class="check"><input type="checkbox" data-cor="${c.Id}" ${feito?'disabled':''}><div><b>${esc(c.Descricao)}</b>${c.Reinicia?' <span class="tag t-aviso">reinicia em 2 min</span>':''}${feito?` <span class="tag ${feito.Ok?'t-ok':'t-erro'}">${feito.Ok?'Aplicada':'Falhou'}</span>`:''}</div></label>`; }).join('')}
      <div class="exec"><button class="btn pri" onclick="aplicarCorrecoes('${p}')" ${S.ex.rodando?'disabled':''}>Aplicar selecionadas</button>
      <button class="btn sm" onclick="document.querySelectorAll('[data-cor]:not(:disabled)').forEach(i=>i.checked=true)">Selecionar todas</button>
      ${r.correcoesAplicadas && r.correcoesAplicadas.reinicio ? `<button class="btn sm dan" onclick="acao('cancelar-reinicio')">Cancelar reinício agendado</button>` : ''}</div></div>`;
  }
  const itens = arr(d.itens);
  if (itens.length) {
    const grupos = {}; itens.forEach(i => (grupos[i.Secao] = grupos[i.Secao] || []).push(i));
    Object.keys(grupos).forEach(g => { h += `<div class="sec">${esc(g)}</div>` + tabela(grupos[g], [['Item', x => `<span class="m" style="color:var(--mut)">${esc(x.Nome)}</span>`],['Status', x => tagSt(x.Status)],['Valor','Valor']]); });
  }
  return h;
}
async function aplicarCorrecoes(p){
  const ids = [...document.querySelectorAll('[data-cor]:checked')].map(i => +i.dataset.cor);
  if (!ids.length) { toast('Selecione ao menos uma correção.'); return; }
  const r = S.res[p]; const lista = r.dados.correcoes || (r.dados.diagnostico && r.dados.diagnostico.correcoes);
  const reinicia = arr(lista).some(c => ids.includes(c.Id) && c.Reinicia);
  executar('corrigir', {ids}, p, false, `${ids.length} correção(ões) selecionadas.` + (reinicia ? '\n\nHá reinício previsto em 2 minutos; salve os arquivos e avise o usuário.' : ''));
}
function resCompleta(d, r, p){
  const l = d.limpeza || {}; const o = d.otimizacao;
  return `<div class="g3"><div class="card kpi"><div class="lab">Fase 1 · Limpeza</div><div class="val">${esc(l.ganhoDisco||'—')}</div><div class="sub">liberados no disco</div></div>
    <div class="card kpi"><div class="lab">Fase 2 · Otimização</div><div class="val">${o ? arr(o.feitas).length : '—'}</div><div class="sub">${o ? 'ajustes aplicados' : 'não executada'}</div></div>
    <div class="card kpi"><div class="lab">Fase 3 · Diagnóstico</div><div class="val">${d.diagnostico ? d.diagnostico.saude + '/100' : '—'}</div><div class="sub">índice heurístico</div></div></div>
    <div class="mt">${d.diagnostico ? resDiag(d.diagnostico, r, p) : ''}</div>`;
}
function resLimpeza(d){
  const itens = arr(d.itens);
  let h = d.simulacao
    ? `<div class="banner a-info">${svg('limpeza')}<div style="flex:1"><b>Auditoria: ${esc(d.totalTexto||'—')} observados.</b> Cobertura: ${esc(d.cobertura||'não verificada')}. Nada foi apagado; não é previsão de espaço recuperável.</div></div>`
    : `<div class="banner a-warn">${svg('alerta')}<div><b>Resultado anterior ou incompatível com a auditoria atual.</b></div></div>`;
  return h + tabela(itens, [['Local','Descricao'],['Tamanho', x => `<b>${esc(x.Texto)}</b>`],['Observação', x => x.Obs ? `<span class="tag t-aviso">${esc(x.Obs)}</span>` : '']]);
}
function resInicializacao(d){
  const todos = arr(d.itens); const f = S.ini.f;
  const lista = f === 'Todos' ? todos : f === 'Ativos' ? todos.filter(x => x.Ativo) : todos.filter(x => x.Recomendacao === f);
  const cnt = k => k === 'Todos' ? todos.length : k === 'Ativos' ? todos.filter(x=>x.Ativo).length : todos.filter(x=>x.Recomendacao===k).length;
  const corR = {'Manter':'t-ok','Avaliar':'t-info','Pode desativar':'t-aviso'};
  return `<div class="sec">${todos.filter(x=>x.Ativo).length} de ${todos.length} programas ativos na inicialização</div>
  <div class="filtros">${['Todos','Ativos','Pode desativar','Avaliar','Manter'].map(k => `<button class="chip ${f===k?'on':''}" onclick="S.ini.f='${k}';render()">${k} (${cnt(k)})</button>`).join('')}</div>
  ${tabela(lista, [['Programa', x => `<b>${esc(x.Nome)}</b><div class="code">${esc(x.Comando)}</div>`],
    ['Recomendação', x => `<span class="tag ${corR[x.Recomendacao]||'t-info'}">${esc(x.Recomendacao)}</span><div class="m" style="color:var(--mut);font-size:12px;margin-top:3px">${esc(x.Motivo)}</div>`],
    ['Usuário / local', x => `<span class="m" style="color:var(--mut);font-size:12px">${esc(x.Usuario)}<br>${esc(x.Local)}</span>`],
    ['Ativo', x => `<label class="sw" title="${x.Gerenciavel?'':'Gerencie pelo Gerenciador de Tarefas'}"><input type="checkbox" ${x.Ativo?'checked':''} ${(!x.Gerenciavel||S.ex.rodando)?'disabled':''} onchange="alternarIni(${x.Id},this.checked,this)"><span></span></label>`]])}`;
}
async function alternarIni(id, ativar, el){
  const x = arr((S.res.inicializacao||{}).dados && S.res.inicializacao.dados.itens).find(i => i.Id === id);
  if (!ativar && x && x.Recomendacao === 'Manter' && !await confirmar('Desativar item recomendado?', `"${x.Nome}" parece ser segurança, VPN, gestão ou driver. Desativar pode afetar a proteção ou o funcionamento da máquina.`, 'Desativar mesmo assim')) { el.checked = true; return; }
  if (!await executar('inicializacao-alterar', {id, ativar}, 'inicializacao', true, `${ativar ? 'Ativar' : 'Desativar'}: ${x ? x.Nome : 'item selecionado'}`)) el.checked = !ativar;
}
function resUpdates(d){
  const it = arr(d.itens);
  if (!it.length) return `<div class="banner a-ok">${svg('ok')}<div><b>O computador está em dia.</b> Fonte: ${esc(d.servidor)}</div></div>`;
  return `<div class="sec">${it.length} atualização(ões) disponível(is) · fonte: ${esc(d.servidor)}</div>
   <div class="card">${it.map(u => `<label class="check"><input type="checkbox" data-upd="${esc(u.Id)}" checked><div><b>${esc(u.Titulo)}</b><br><span class="tag t-info">${esc(u.Tipo)}</span> ${u.KB?`<span class="tag t-info">${esc(u.KB)}</span>`:''} <span style="color:var(--mut);font-size:12px">${esc(u.Tamanho)}${u.Severidade?' · '+esc(u.Severidade):''}</span></div></label>`).join('')}
   <div class="exec"><button class="btn pri" onclick="instalarUpdates()" ${S.ex.rodando?'disabled':''}>Instalar selecionadas</button><span style="color:var(--mut);font-size:12.5px">Um ponto de restauração é criado antes. O computador não reinicia sozinho.</span></div></div>`;
}
async function instalarUpdates(){
  const ids = [...document.querySelectorAll('[data-upd]:checked')].map(i => i.dataset.upd);
  if (!ids.length) { toast('Selecione ao menos uma atualização.'); return; }
  executar('atualizacoes-instalar', {ids, pontoRestauracao:true}, 'atualizacoes', false, `${ids.length} atualização(ões) selecionadas. Não desligue o computador durante o processo.`);
}
function resInventario(d){
  const q = S.inv.q.toLowerCase(); const todos = arr(d.itens);
  const l = q ? todos.filter(x => (x.Nome+' '+x.Fabricante).toLowerCase().includes(q)) : todos;
  return `<div class="filtros"><input class="busca" placeholder="Filtrar por nome ou fabricante…" value="${esc(S.inv.q)}" oninput="S.inv.q=this.value;filtrarInv()" id="invQ">
    <span style="color:var(--mut)" id="invN">${l.length} de ${todos.length} programas</span><div class="sp"></div>
    ${d.arquivo?`<button class="btn sm" data-arquivo="${esc(d.arquivo)}">${svg('atualizacoes')}Baixar CSV</button>`:''}</div>
    <div id="invT">${tabInv(l)}</div>`;
}
function tabInv(l){ return tabela(l, [['Programa', x => `<b>${esc(x.Nome)}</b>`],['Versão','Versao'],['Fabricante','Fabricante'],['Instalado em','Instalado'],['Tamanho','Tamanho'],['Escopo','Escopo']]); }
function filtrarInv(){
  const d = S.res.inventario.dados; const q = S.inv.q.toLowerCase(); const todos = arr(d.itens);
  const l = q ? todos.filter(x => (x.Nome+' '+x.Fabricante).toLowerCase().includes(q)) : todos;
  $('invT').innerHTML = tabInv(l); $('invN').textContent = `${l.length} de ${todos.length} programas`;
}

/* ======================= RELATÓRIOS, BACKUPS, CONFIG ======================= */
async function carregarHist(){ try { S.cache.hist = arr((await api('/api/historico')).itens); if (S.pag==='visao'||S.pag==='relatorios') render(); } catch(e){} }
async function carregarRelatorios(){ try { S.cache.rel = await api('/api/relatorios'); render(); } catch(e){ toast(e.message,'erro'); } carregarHist(); }
function pgRelatorios(){
  const r = S.cache.rel; const itens = r ? arr(r.itens) : [];
  return `<div class="head"><div><div class="eyebrow">Gestão</div><h1>Relatórios e histórico</h1><p>Relatórios técnicos (HTML para o chamado, com JSON ao lado para BI/painel central) e inventários gerados nesta estação.${r?`<br>Pasta: <span class="code">${esc(r.pasta)}</span>`:''}</p></div>
    <div style="display:flex;gap:8px"><button class="btn" onclick="acao('abrir-pasta')">${svg('pasta')}Abrir pasta</button><button class="btn" onclick="acao('abrir-logs')">Logs</button></div></div>
  <div class="sec">Arquivos gerados</div>
  ${!r ? '<div class="card vazio">Carregando…</div>' : tabela(itens, [['Arquivo', x => `<b>${esc(x.nome)}</b>`],['Tipo', x => `<span class="tag t-info">${esc(x.tipo)}</span>`],['Data','data'],['Tamanho','tamanho'],['', x => `<button class="btn sm" data-arquivo="${esc(x.nome)}">Baixar</button>`]])}
  <div class="sec">Histórico de execuções</div><div class="card"><p>Exportação minimizada (JSON): até as últimas 60 linhas, somente registros versionados válidos. UUID e horários permitem correlação; revise antes de compartilhar. Arquivos técnicos antigos não são sanitizados.</p><button class="btn" onclick="baixarDownload('/api/historico/exportar','historico-minimizado.json')">Baixar histórico minimizado</button></div>${arr(S.cache.hist).length ? tabHist(arr(S.cache.hist)) : '<div class="card vazio">Nenhuma execução registrada.</div>'}`;
}
async function carregarBackups(){ try { S.cache.bk = await api('/api/backup'); render(); } catch(e){ S.cache.bk = null; render(); toast(e.message,'erro'); } }
function pgBackups(){
  const b = S.cache.bk; const itens = b ? arr(b.itens) : [];
  const vazio = b && !itens.length && !b.plano;
  return `<div class="head"><div><div class="eyebrow">Gestão</div><h1>Backups e desfazer</h1><p>Antes de alterar qualquer valor do registro ou o plano de energia, o SentinelCore guarda o original. Aqui você tenta restaurar os valores e o plano guardados, com verificação do resultado.</p></div>
    <button class="btn dan" ${(vazio||!b||S.ex.rodando)?'disabled':''} onclick="desfazer()">${svg('backups')}Restaurar configurações originais</button></div>
  ${renderResultado('backups')}
  ${!b ? '<div class="card vazio">Carregando…</div>' : vazio ? `<div class="banner a-ok">${svg('ok')}<div><b>Nenhuma alteração pendente.</b> Nada a desfazer.</div></div>` :
   `${b.plano ? `<div class="banner a-info">${svg('otimizacao')}<div>O plano de energia original está guardado e será restaurado.</div></div>` : ''}
    <div class="sec">${itens.length} valor(es) de registro com backup</div>${tabela(itens, [['Chave','Chave'],['Situação anterior', x => x.Existia ? 'valor existente (será restaurado)' : 'não existia (será removido)'],['Alterado em','Data']])}`}
  <div class="banner a-info mt">${svg('alerta')}<div>Além disso, a otimização e a instalação de atualizações criam um <b>ponto de restauração do Windows</b> (Painel de Controle › Recuperação).</div></div>`;
}
async function desfazer(){
  executar('desfazer', {}, 'backups', false, 'Somente backups válidos; falhas permanecem pendentes.');
}
async function carregarConfig(){ try { S.cache.cfg = await api('/api/config'); render(); } catch(e){ toast(e.message,'erro'); } }
function pgConfig(){
  const c = S.cache.cfg; const g = c ? c.config : {};
  const campo = (id, rot, ph, dica) => `<div class="campo"><label>${rot}</label><input id="cf_${id}" value="${esc(g[id]||'')}" placeholder="${esc(ph)}">${dica?`<small>${dica}</small>`:''}</div>`;
  return `<div class="head"><div><div class="eyebrow">Gestão</div><h1>Configurações</h1><p>Personalize os relatórios para a sua empresa e integre com a rotina de manutenção automática.</p></div></div>
  <div class="g2"><section class="card"><h3>Identidade e destino</h3>
    ${campo('Empresa','Nome da empresa','Ex.: Minha Empresa Ltda.','Aparece no cabeçalho dos relatórios')}
    ${campo('Tecnico','Técnico responsável','Ex.: Equipe de Suporte N1','Se vazio, usa o usuário do Windows')}
    ${campo('PastaRelatorio','Pasta dos relatórios','Ex.: \\\\servidor\\ti\\relatorios','Vazio = pasta "relatorios" ao lado do programa' + (c?` · atual: <span class="code">${esc(c.pasta)}</span>`:''))}
    ${campo('WebhookUrl','Webhook de alerta (Teams / Power Automate)','https://…','Modo automático suspenso nesta etapa')}
    <div class="exec"><button class="btn pri" onclick="salvarConfig()">Salvar configurações</button></div></section>
  <section class="card info"><h3>Manutenção automática suspensa</h3>
    <p style="margin:0 0 10px;color:var(--mut)">O <b>StationCare_Automatico.bat</b> está suspenso durante FND-05A; retorna código 3 sem iniciar manutenção. Não agende.</p>
</section></div>`;
}
async function salvarConfig(){
  const v = {}; ['Empresa','Tecnico','PastaRelatorio','WebhookUrl'].forEach(k => v[k] = $('cf_'+k).value.trim());
  try { S.cache.cfg = await api('/api/config', v); toast('Configurações salvas.'); atualizarStatus(); render(); } catch(e){ toast(e.message,'erro'); }
}

/* ======================= INÍCIO ======================= */
(function(){
  if (!TOKEN) { $('bqT').textContent = 'Acesso não autorizado'; $('bqP').textContent = 'Encerre o painel anterior e abra novamente pelo StationCare.bat. A credencial não fica salva nesta aba.'; $('bloq').classList.add('on'); return; }
  const h = location.hash.replace('#','');
  S.pag = (h && (MOD[h] || ['visao','relatorios','backups','config'].includes(h))) ? h : 'visao';
  montarNav(); render();
  atualizarStatus(); carregarHist();
  let tick = 0;
  S.stT = setInterval(() => { tick++; if (!document.hidden || tick % 12 === 0) atualizarStatus(); }, 5000);
  poll();
  if (S.pag !== 'visao') ir(S.pag);
})();
</script>
</body>
</html>
'@

# =====================================================================
# PAINEL WEB LOCAL - servidor HTTP em localhost + runspace de tarefas
# =====================================================================
try { $Host.UI.RawUI.WindowTitle = "$Global:SCNome - painel em execução (não feche esta janela)" } catch { }
Clear-Host
Write-Host ""
Write-Host "  $Global:SCNome v$Global:SCVersao" -ForegroundColor Cyan
Write-Host "  Painel em execução nesta estação. Fechar esta janela encerra o painel." -ForegroundColor Gray
Write-Host "  Para abrir outra sessao, encerre este painel e use StationCare.bat." -ForegroundColor DarkGray
Write-Host ""

$Global:Estado = [hashtable]::Synchronized(@{
    Id = 0; ExecucaoId = $null; Rodando = $false; Tarefa = ''; Titulo = ''; Etapa = ''; Detalhe = ''; Fase = ''; Pct = 0; Inicio = (Get-Date); Fim = $null
    Log = [Collections.ArrayList]::Synchronized((New-Object Collections.ArrayList))
    Resultado = $null; Erro = $null; StatusExecucao = $null; Cancelar = $false; CancelamentoObservado = $false; CancelamentoSolicitado = $false; Correcoes = @(); Saude = (Get-UltimaSaude)
})

# Runspace único e persistente: guarda a última análise (correções) e a lista de inicialização entre tarefas
$Script:Motor = [runspacefactory]::CreateRunspace()
$Script:Motor.ApartmentState = 'STA'
$Script:Motor.ThreadOptions = 'ReuseThread'
$Script:Motor.Open()
$Script:Motor.SessionStateProxy.SetVariable('Estado', $Global:Estado)
$Script:Motor.SessionStateProxy.SetVariable('SCMutexPai', $scOwnedLease)
$Script:Motor.SessionStateProxy.SetVariable('SCMutexPaiPid', $PID)
$q = { param($t) "'" + ("$t" -replace "'", "''") + "'" }
$cmdMotor = ". $(& $q $PSCommandPath) -ModoMotor"
if ($PastaRelatorio) { $cmdMotor += " -PastaRelatorio $(& $q $PastaRelatorio)" }
if ($Empresa)        { $cmdMotor += " -Empresa $(& $q $Empresa)" }
if ($WebhookUrl)     { $cmdMotor += " -WebhookUrl $(& $q $WebhookUrl)" }
$ps0 = [powershell]::Create(); $ps0.Runspace = $Script:Motor
try {
    [void]$ps0.AddScript($cmdMotor + "; if (-not (Get-Command Executar-Tarefa -CommandType Function -ErrorAction SilentlyContinue)) { throw 'Motor interno indisponivel.' }; 'SC_MOTOR_OK'")
    $motorInit = @($ps0.Invoke())
    if ($ps0.HadErrors -or $motorInit.Count -ne 1 -or "$($motorInit[0])" -cne 'SC_MOTOR_OK') { throw 'Falha ao inicializar motor interno.' }
} finally { $ps0.Dispose() }
$Script:Job = $null

# FND-06A: only explicitly classified consultation tasks permit cooperative cancellation.
function Test-SCCancelavel([string]$Tarefa) {
    return ($Tarefa -cin 'diagnostico', 'analise', 'inicializacao', 'inventario')
}
function Get-SCCancelDecision($Estado, $Job, $Corpo) {
    if ($null -eq $Corpo -or $Corpo.forcar -isnot [bool] -or $Corpo.forcar -ne $false) { return 400 }
    if (($Corpo.id -isnot [int] -and $Corpo.id -isnot [long]) -or $Corpo.id -le 0) { return 400 }
    if (-not $Estado.Rodando -or $null -ne $Estado.StatusExecucao -or -not $Job -or -not $Job.H -or $Job.H.IsCompleted -ne $false) { return 409 }
    if ($Corpo.id -ne $Estado.Id -or -not (Test-SCCancelavel $Estado.Tarefa)) { return 409 }
    return 200
}
# FND-06B: acknowledgement is a request guard, not proof of identity or authorization.
function Test-SCRiskConfirmation($Ack, [string]$Operation) {
    if ($null -eq $Ack -or $Ack -isnot [pscustomobject]) { return $false }
    $names = @($Ack.PSObject.Properties.Name)
    return ($names.Count -eq 2 -and $names -ccontains 'operacao' -and $names -ccontains 'aceito' -and
        $Ack.operacao -is [string] -and $Ack.operacao -ceq $Operation -and $Ack.aceito -is [bool] -and $Ack.aceito -eq $true)
}
function Get-SCTaskRiskDecision($Corpo) {
    if ($null -eq $Corpo -or $Corpo -isnot [pscustomobject] -or $Corpo.tarefa -isnot [string]) { return 400 }
    $t = $Corpo.tarefa
    if ($t -cin 'diagnostico','analise','inicializacao','inventario') { return 200 }
    if ($t -ceq 'completa') { return 403 }
    if ($t -ceq 'limpeza') {
        if ($null -eq $Corpo.opcoes -or $Corpo.opcoes -isnot [pscustomobject] -or $Corpo.opcoes.simular -isnot [bool] -or -not $Corpo.opcoes.simular) { return 403 }
        foreach ($name in 'windowsUpdate','navegadores','fecharNavegadores','lixeira','dism') {
            if ($null -ne $Corpo.opcoes.$name -and ($Corpo.opcoes.$name -isnot [bool] -or $Corpo.opcoes.$name)) { return 403 }
        }
        return 200
    }
    # Rede is always guarded: omission of limparDns currently enables a mutation.
    if ($t -cin 'corrigir','otimizar','inicializacao-alterar','rede','reparo','atualizacoes-buscar','atualizacoes-instalar','desfazer') {
        if (Test-SCRiskConfirmation $Corpo.confirmacaoRisco $t) { return 200 }
        return 428
    }
    return 400
}
function Finalizar-Job {
    if ($Script:Job -and $Script:Job.H.IsCompleted) {
        $ok = $true; $hadErrors = $false
        try {
            [void]$Script:Job.PS.EndInvoke($Script:Job.H)
            $hadErrors = [bool]$Script:Job.PS.HadErrors
        } catch {
            $ok = $false
            if (-not $Global:Estado.Erro) { $Global:Estado.Erro = "$($_.Exception.Message)" }
        }
        try { $Script:Job.PS.Dispose() } catch { $ok = $false; Log 'Falha ao liberar pipeline concluido.' 'aviso' }
        $Script:Job = $null
        Complete-SCTaskState $Global:Estado $ok $hadErrors
    }
}
function Iniciar-Tarefa([string]$t, $op) {
    for ($i = 0; $i -lt 30 -and $Script:Job -and -not $Script:Job.H.IsCompleted -and -not $Global:Estado.Rodando; $i++) { Start-Sleep -Milliseconds 100 }
    Finalizar-Job
    if ($Global:Estado.Rodando -or $Script:Job) { return $false }
    $E = $Global:Estado
    $E.Id = [int]$E.Id + 1; $E.ExecucaoId = [guid]::NewGuid().ToString('D'); $E.Log.Clear(); $E.Tarefa = $t; $E.Titulo = $Global:SCTitulos[$t]
    $E.Etapa = 'Iniciando...'; $E.Detalhe = ''; $E.Fase = ''; $E.Pct = 0; $E.Resultado = $null; $E.Erro = $null; $E.StatusExecucao = $null
    $E.Cancelar = $false; $E.CancelamentoObservado = $false; $E.CancelamentoSolicitado = $false; $E.Inicio = Get-Date; $E.Fim = $null; $E.Rodando = $true
    $ps = $null
    try {
        $ps = [powershell]::Create(); $ps.Runspace = $Script:Motor
        [void]$ps.AddScript('param($t, $o) Aplicar-Config; Executar-Tarefa $t $o').AddArgument($t).AddArgument($op)
        $Script:Job = @{ PS = $ps; H = $ps.BeginInvoke() }
    } catch {
        $E.Erro = 'Falha ao iniciar pipeline da tarefa.'
        if ($ps) { try { $ps.Dispose() } catch { } }
        Complete-SCTaskState $E $false $false
        return $true # request accepted; snapshot carries the failure
    }
    Write-Host ("  [{0:HH:mm:ss}] Executando: {1}" -f (Get-Date), $E.Titulo) -ForegroundColor Gray
    return $true
}
function Get-Snapshot([int]$desde) {
    $E = $Global:Estado
    $n = $E.Log.Count
    if ($desde -gt $n -or $desde -lt 0) { $desde = 0 }
    $novos = if ($n -gt $desde) { @($E.Log.GetRange($desde, $n - $desde)) } else { @() }
    $fim = if ($E.Fim) { $E.Fim } else { Get-Date }
    $pct = if (-not $E.Rodando -and $E.StatusExecucao -ceq 'sucesso') { 100 } else { [math]::Max(0, [math]::Min(99, [int]$E.Pct)) }
    return [ordered]@{
        id = $E.Id; execucao_id = $E.ExecucaoId; rodando = [bool]$E.Rodando; tarefa = $E.Tarefa; titulo = $E.Titulo; etapa = $E.Etapa; detalhe = $E.Detalhe
        fase = $E.Fase; pct = $pct; segundos = $(if ($E.Id -gt 0) { [int][math]::Max(0, ($fim - $E.Inicio).TotalSeconds) } else { 0 }); log = $novos; total = $n
        erro = $(if (-not $E.Rodando) { $E.Erro }); statusExecucao = $(if (-not $E.Rodando) { $E.StatusExecucao }); cancelando = [bool]($E.Rodando -and $E.Cancelar); cancelamentoSolicitado = [bool]($E.Cancelar -or $E.CancelamentoSolicitado); cancelavel = [bool]($E.Rodando -and $null -eq $E.StatusExecucao -and $Script:Job -and -not $Script:Job.H.IsCompleted -and (Test-SCCancelavel $E.Tarefa)); resultado = $(if ($E.Rodando) { $null } else { $E.Resultado })
    }
}
function Enviar-Bytes($ctx, [byte[]]$bytes, [string]$tipo, [int]$status = 200, [string]$anexo = '') {
    $r = $ctx.Response
    $r.StatusCode = $status; $r.ContentType = $tipo
    $r.Headers.Add('Referrer-Policy', 'no-referrer'); $r.Headers.Add('Cache-Control', 'no-store'); $r.Headers.Add('X-Content-Type-Options', 'nosniff'); $r.Headers.Add('X-Frame-Options', 'DENY')
    if ($anexo) { $r.Headers.Add('Content-Disposition', "attachment; filename=`"$anexo`"") }
    $r.ContentLength64 = $bytes.Length
    $r.OutputStream.Write($bytes, 0, $bytes.Length); $r.OutputStream.Close()
}
function Responder($ctx, $obj, [int]$status = 200) {
    $json = ConvertTo-Json -InputObject $obj -Depth 8 -Compress
    if (-not $json) { $json = 'null' }
    Enviar-Bytes $ctx ([Text.Encoding]::UTF8.GetBytes($json)) 'application/json; charset=utf-8' $status
}
function Listar-Arquivos {
    @(Get-ChildItem $Global:SCPastaRelatorio -File | Where-Object { $_.Extension -in '.html', '.csv' } | Sort-Object LastWriteTime -Descending | Select-Object -First 80 | ForEach-Object {
        [pscustomobject]@{ nome = $_.Name; data = ('{0:dd/MM/yyyy HH:mm}' -f $_.LastWriteTime); tamanho = (FormatTam $_.Length); tipo = $(if ($_.Extension -eq '.csv') { 'Inventário (CSV)' } else { 'Relatório técnico' }) }
    })
}

# Host and optional browser Origin are checked even for public assets.
function Test-FronteiraLocal([Net.IPAddress]$remoto, [string]$hostRecebido, [string]$origem, [int]$porta) {
    if ($null -eq $remoto) { return $false }
    if ($remoto.IsIPv4MappedToIPv6) { $remoto = $remoto.MapToIPv4() }
    if (-not [Net.IPAddress]::IsLoopback($remoto)) { return $false }
    if ($hostRecebido -ine "localhost:$porta") { return $false }
    if ($origem -and $origem -cne "http://localhost:$porta") { return $false }
    return $true
}
function Test-AcessoLocal([string]$esperado, [string]$recebido, [bool]$tokenNaQuery) {
    if ($tokenNaQuery) { return $false }
    return (Test-TokenLocal $esperado $recebido)
}

function Tratar-Requisicao($ctx) {
    $req = $ctx.Request
    $caminho = $req.Url.AbsolutePath
    if (-not (Test-FronteiraLocal $req.RemoteEndPoint.Address $req.Headers['Host'] $req.Headers['Origin'] $Porta)) { Responder $ctx @{ erro = 'Acesso negado.' } 403; return }
    if ($req.QueryString.AllKeys -contains 't') { Responder $ctx @{ erro = 'Acesso negado.' } 403; return }
    if ($caminho -eq '/' -or $caminho -eq '/index.html') { Enviar-Bytes $ctx ([Text.Encoding]::UTF8.GetBytes($Global:SCHtml)) 'text/html; charset=utf-8'; return }
    if ($caminho -eq '/favicon.ico') { Enviar-Bytes $ctx ([byte[]]@()) 'image/x-icon' 204; return }
    # Only the header authorizes API and file requests; never accept a URL token.
    if (-not (Test-AcessoLocal $Token $req.Headers['X-Token'] ($req.QueryString.AllKeys -contains 't'))) { Responder $ctx @{ erro = 'Acesso negado.' } 403; return }
    if ($caminho -eq '/api/ping') { Responder $ctx @{ ok = $true }; return }
    $Script:UltimoAcesso = Get-Date
    if ($caminho -ceq '/api/historico/exportar') {
        if ($req.HttpMethod -cne 'GET') { Responder $ctx @{ erro = 'Use GET.' } 405; return }
        try { $json = ConvertTo-Json -InputObject (Get-SCHistoryExport) -Depth 6 -Compress -ErrorAction Stop }
        catch { Responder $ctx @{ erro = 'Historico indisponivel para exportacao.' } 500; return }
        Enviar-Bytes $ctx ([Text.Encoding]::UTF8.GetBytes($json)) 'application/json; charset=utf-8' 200 'historico-minimizado.json'; return
    }
    $corpo = $null
    if ($req.HttpMethod -eq 'POST') {
        $sr = New-Object IO.StreamReader($req.InputStream, [Text.Encoding]::UTF8); $txt = $sr.ReadToEnd(); $sr.Close()
        if ($txt) { $corpo = $txt | ConvertFrom-Json }
    }
    $post = ($req.HttpMethod -eq 'POST')
    switch -Regex ($caminho) {
        '^/api/status$'     { Responder $ctx (Get-StatusPC); return }
        '^/api/estado$'     { Finalizar-Job; Responder $ctx (Get-Snapshot ([int]$req.QueryString['desde'])); return }
        '^/api/historico$'  { Responder $ctx @{ itens = @(Get-Historico) }; return }
        '^/api/relatorios$' { Responder $ctx @{ itens = (Listar-Arquivos); pasta = $Global:SCPastaRelatorio }; return }
        '^/api/backup$'     { Responder $ctx (Resumo-Backup); return }
        '^/api/config$' {
            if ($post) { Save-Config $corpo }
            Responder $ctx @{ config = (Get-Config); pasta = $Global:SCPastaRelatorio; base = $Global:SCBase; script = $PSCommandPath }; return
        }
        '^/api/executar$' {
            if (-not $post) { Responder $ctx @{ erro = 'Use POST.' } 405; return }
            $risco = Get-SCTaskRiskDecision $corpo
            if ($risco -eq 428) { Responder $ctx @{ erro = 'Confirmacao explicita de risco obrigatoria para esta tarefa.' } 428; return }
            if ($risco -eq 403) { Responder $ctx @{ erro = 'Operacao bloqueada durante FND-05.' } 403; return }
            if ($risco -ne 200) { Responder $ctx @{ erro = 'Tarefa invalida.' } 400; return }
            $t = $corpo.tarefa
            if (-not $Global:SCTitulos.ContainsKey($t)) { Responder $ctx @{ erro = 'Tarefa inválida.' } 400; return }
            if (Iniciar-Tarefa $t $corpo.opcoes) { Responder $ctx @{ ok = $true; id = $Global:Estado.Id; execucao_id = $Global:Estado.ExecucaoId } }
            else { Responder $ctx @{ erro = 'Já existe uma tarefa em execução. Aguarde terminar.' } 409 }
            return
        }
        '^/api/cancelar$' {
            if (-not $post) { Responder $ctx @{ erro = 'Use POST.' } 405; return }
            Finalizar-Job
            $decisao = Get-SCCancelDecision $Global:Estado $Script:Job $corpo
            if ($decisao -eq 400) { Responder $ctx @{ erro = 'Informe ID numerico da tarefa e forcar=false. Parada forcada indisponivel.' } 400; return }
            if ($decisao -ne 200) { Responder $ctx @{ erro = 'Tarefa inativa, divergente ou protegida contra cancelamento.' } 409; return }
            $Global:Estado.Cancelar = $true
            Responder $ctx @{ ok = $true; solicitado = $true; id = $Global:Estado.Id }; return
        }
        '^/api/acao$' {
            if (-not $post) { Responder $ctx @{ erro = 'Use POST.' } 405; return }
            switch ("$($corpo.acao)") {
                'abrir-pasta'       { Start-Process explorer.exe -ArgumentList "`"$Global:SCPastaRelatorio`"" }
                'abrir-logs'        { Start-Process explorer.exe -ArgumentList "`"$Global:SCLogDir`"" }
                'taskmgr'           { Start-Process taskmgr.exe -ArgumentList '/0 /startup' }
                'cancelar-reinicio' {
                    if ($corpo.acao -isnot [string] -or $corpo.acao -cne 'cancelar-reinicio' -or -not (Test-SCRiskConfirmation $corpo.confirmacaoRisco 'cancelar-reinicio')) { Responder $ctx @{ erro = 'Confirmacao explicita de risco obrigatoria para cancelar reinicio.' } 428; return }
                    $global:LASTEXITCODE = $null
                    shutdown.exe /a | Out-Null
                    if ($null -eq $global:LASTEXITCODE -or $global:LASTEXITCODE -ne 0) { Responder $ctx @{ erro = 'Cancelamento do reinicio nao confirmado pelo comando.' } 409; return }
                }
                'encerrar'          {
                    Finalizar-Job
                    if ($Global:Estado.Rodando -or $Script:Job) { Responder $ctx @{ erro = 'Aguarde o termino da tarefa antes de encerrar.' } 409; return }
                    $Script:Sair = $true
                }
                default             { Responder $ctx @{ erro = 'Ação inválida.' } 400; return }
            }
            Responder $ctx @{ ok = $true }; return
        }
        '^/arquivo/(.+)$' {
            $nome = [Uri]::UnescapeDataString($matches[1])
            if ($nome -notmatch '^[\w\-\. ]+\.(html|csv)$' -or $nome -match '\.\.') { Responder $ctx @{ erro = 'Arquivo inválido.' } 400; return }
            $arq = Join-Path $Global:SCPastaRelatorio $nome
            if (-not (Test-Path -LiteralPath $arq)) { Responder $ctx @{ erro = 'Arquivo não encontrado.' } 404; return }
            $bytes = [IO.File]::ReadAllBytes($arq)
            if ($nome -like '*.csv') { Enviar-Bytes $ctx $bytes 'text/csv; charset=utf-8' 200 $nome } else { Enviar-Bytes $ctx $bytes 'text/html; charset=utf-8' 200 $nome }
            return
        }
    }
    Responder $ctx @{ erro = 'Não encontrado.' } 404
}

$listener = New-Object Net.HttpListener
$listener.Prefixes.Add("http://localhost:$Porta/")
try { $listener.Start() } catch { Write-Host "  Não foi possível abrir a porta $Porta : $($_.Exception.Message)" -ForegroundColor Red; Read-Host '  ENTER para sair' | Out-Null; exit 1 }
$Script:UltimoAcesso = Get-Date
$Script:Sair = $false
$ociosoMax = 30   # minutos sem o navegador aberto => painel encerra sozinho

while (-not $Script:Sair) {
    $async = $listener.BeginGetContext($null, $null)
    while (-not $async.AsyncWaitHandle.WaitOne(1000)) {
        Finalizar-Job
        if (-not $Global:Estado.Rodando -and ((Get-Date) - $Script:UltimoAcesso).TotalMinutes -gt $ociosoMax) {
            Write-Host "  Painel encerrado por inatividade ($ociosoMax min)." -ForegroundColor Yellow
            $Script:Sair = $true; break
        }
    }
    if ($Script:Sair) { break }
    try { $ctx = $listener.EndGetContext($async) } catch { continue }
    try { Tratar-Requisicao $ctx } catch { try { Responder $ctx @{ erro = "$($_.Exception.Message)" } 500 } catch { } }
}
# SC_INSTANCE_SCOPE_END: cleanup and exit are generated by build.py.

} finally {
    if ($scOwnedLease) {
        if (Close-SCServerResources $listener $Script:Job $Script:Motor) { Close-SCInstanceLease $scOwnedLease }
        else { throw 'Encerramento do motor nao confirmado.' }
    }
}
exit 0
