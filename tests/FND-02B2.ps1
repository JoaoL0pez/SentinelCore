# Fixtures only: shadow every mutating command reachable from Executar-Correcoes.
$ErrorActionPreference = 'Stop'
foreach ($file in '03_analise.ps1', '06_tarefas.ps1') {
    $source = Join-Path (Join-Path $PSScriptRoot '..\src') $file
    . ([scriptblock]::Create([IO.File]::ReadAllText($source, [Text.Encoding]::UTF8)))
}
function Log($msg, $nivel) { }
function Etapa($texto, $pct) { }
function Opt($o, $nome, $padrao) { if ($o.ContainsKey($nome)) { return $o[$nome] }; return $padrao }
function Assert-Equal($actual, $expected, $name) {
    if ($actual -ne $expected) { throw "$name expected $expected, got $actual" }
    Write-Host "PASS: $name"
}
$script:calls = New-Object Collections.ArrayList
$script:codes = New-Object Collections.Queue
$script:direct = 0
$script:cmdletFails = $true
function Clear-DnsClientCache { [CmdletBinding()] param(); [void]$script:calls.Add('dns'); if ($script:cmdletFails) { Write-Error 'fixture' } }
function Start-Process { [CmdletBinding()] param([string]$FilePath); [void]$script:calls.Add('mdsched'); Write-Error 'fixture' }
function Start-Service { [CmdletBinding()] param([string]$Name); [void]$script:calls.Add('service'); Write-Error 'fixture' }
function Restart-Service { [CmdletBinding()] param([string]$Name,[switch]$Force); [void]$script:calls.Add('spooler'); Write-Error 'fixture' }
function Enable-PnpDevice { [CmdletBinding(SupportsShouldProcess=$true)] param([string]$InstanceId); [void]$script:calls.Add('pnp'); Write-Error 'fixture' }
function Set-RegSeguro { $script:direct++; throw 'Unexpected registry operation' }
function Limpeza { $script:direct++; throw 'Unexpected cleanup operation' }
function shutdown.exe { $script:direct++; throw 'Direct native invocation forbidden in test' }
function powercfg.exe { $script:direct++; throw 'Direct native invocation forbidden in test' }
function powercfg { $script:direct++; throw 'Direct native invocation forbidden in test' }
function pnputil.exe { $script:direct++; throw 'Direct native invocation forbidden in test' }
function ipconfig { $script:direct++; throw 'Direct native invocation forbidden in test' }
function ipconfig.exe { $script:direct++; throw 'Direct native invocation forbidden in test' }
function Executar-Nativo($exe, $argumentos) {
    [void]$script:calls.Add("$exe $($argumentos[0])")
    if ($script:codes.Count -eq 0) { $script:direct++; throw 'Missing fixture code' }
    return $script:codes.Dequeue()
}
function Set-PlanoSeguro($plano) {
    $codigo = Executar-Nativo 'powercfg.exe' @('/setactive',$plano)
    if ($codigo -ne 0) { throw 'Fixture protected power plan failure' }
}
function Run-Correction($tipo, $param = '', [int[]]$codes = @()) {
    $script:calls.Clear(); $script:codes.Clear()
    foreach ($code in $codes) { $script:codes.Enqueue($code) }
    $Global:SC = @{ Correcoes = @([pscustomobject]@{Id=1; Descricao='fixture'; Tipo=$tipo; Param=$param; Reinicia=($tipo -eq 'reiniciar')}) }
    return Executar-Correcoes @{ids=@(1)}
}
# The original engine runs with this preference; explicit Stop must still catch errors.
$ErrorActionPreference = 'SilentlyContinue'
$r = Run-Correction 'limpar-dns'
Assert-Equal ((Get-ResultadoExecucao 'corrigir' $r) -eq 'falha' -and $script:calls.Count -eq 1) $true 'dns failure caught under SilentlyContinue'
$script:cmdletFails = $false
$r = Run-Correction 'limpar-dns'
Assert-Equal (Get-ResultadoExecucao 'corrigir' $r) 'sucesso' 'dns successful invocation'
$r = Run-Correction 'mdsched'
Assert-Equal ($r.correcoes[0].Ok -eq $false -and $script:calls -contains 'mdsched') $true 'memory diagnostic launch failure'
$r = Run-Correction 'iniciar-servico' 'Spooler'
Assert-Equal ($r.correcoes[0].Ok -eq $false -and $script:calls -contains 'service') $true 'allowed service failure'
$r = Run-Correction 'iniciar-servico' 'UnapprovedFixture'
Assert-Equal ($r.correcoes[0].Ok -eq $false -and $script:calls.Count -eq 0) $true 'invalid service rejected'
$r = Run-Correction 'liberar-privacidade' 'HKLM:\UnexpectedFixture'
Assert-Equal ($r.correcoes[0].Ok -eq $false -and $script:direct -eq 0) $true 'invalid registry path rejected'
$r = Run-Correction 'unknown-fixture'
Assert-Equal $r.correcoes[0].Ok $false 'unknown correction rejected'
$r = Run-Correction 'reativar-dispositivo' 'fixture-device'
Assert-Equal ($r.correcoes[0].Ok -eq $false -and $script:calls -contains 'pnp') $true 'device cmdlet failure'
$r = Run-Correction 'reiniciar-spooler'
Assert-Equal ($r.correcoes[0].Ok -eq $false -and $script:calls -contains 'spooler') $true 'spooler failure'
$r = Run-Correction 'plano-equilibrado' '' @(5)
Assert-Equal ($r.correcoes[0].Ok -eq $false -and $script:calls -contains 'powercfg.exe /setactive') $true 'native power plan failure'
$r = Run-Correction 'reiniciar-dispositivo' 'fixture-device' @(-1)
Assert-Equal ($r.correcoes[0].Ok -eq $false -and $script:calls -contains 'pnputil.exe /restart-device') $true 'native device failure'
$r = Run-Correction 'renovar-ip' '' @(1,0)
Assert-Equal ($r.correcoes[0].Ok -eq $false -and ($script:calls -join ',') -eq 'ipconfig.exe /release,ipconfig.exe /renew') $true 'renew attempted after release failure'
$r = Run-Correction 'reiniciar' '' @(1)
Assert-Equal ($r.correcoes[0].Ok -eq $false -and -not $r.reinicio -and $script:calls -contains 'shutdown.exe /r') $true 'failed restart not scheduled'
$r = Run-Correction 'reiniciar' '' @(0)
Assert-Equal ($r.correcoes[0].Ok -eq $true -and $r.reinicio -and $script:direct -eq 0 -and $ErrorActionPreference -eq 'SilentlyContinue') $true 'restart accepted without actual reboot; preference preserved'
Write-Host 'FND-02B2: 14 tests passed.'
