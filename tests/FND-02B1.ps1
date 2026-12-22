# Harmless cmd.exe fixtures and simulated repair results only.
$ErrorActionPreference = 'Stop'
$ModoMotor = $true
foreach ($file in '05_rede_reparo_updates.ps1', '06_tarefas.ps1') {
    $source = Join-Path (Join-Path $PSScriptRoot '..\src') $file
    . ([scriptblock]::Create([IO.File]::ReadAllText($source, [Text.Encoding]::UTF8)))
}
function Log([string]$msg, [string]$nivel) { }
function Etapa($texto, $pct) { }
function Opt($o, $nome, $padrao) { if ($o.ContainsKey($nome)) { return $o[$nome] }; return $padrao }
function Assert-Equal($actual, $expected, $name) {
    if ($actual -ne $expected) { throw "$name expected $expected, got $actual" }
    Write-Host "PASS: $name"
}
$Global:SC = @{}
$Global:Estado = @{ Detalhe = 'old' }
$cmd = Join-Path $env:SystemRoot 'System32\cmd.exe'
Assert-Equal (Executar-Nativo $cmd @('/d','/c','exit','0')) 0 'native zero'
Assert-Equal (Executar-Nativo $cmd @('/d','/c','exit','7')) 7 'native nonzero'
$global:LASTEXITCODE = 0
Assert-Equal (Executar-Nativo 'SentinelCore-test-no-such-executable-6d34.exe' @()) -1 'missing executable after zero'
Assert-Equal $Global:Estado.Detalhe '' 'progress cleared after failure'
$code = Executar-Nativo $cmd @('/d','/c','echo','SC_FIXTURE')
Assert-Equal ($code -eq 0 -and $Global:SC.UltimaSaida -contains 'SC_FIXTURE') $true 'native stdout captured'
Assert-Equal $ErrorActionPreference 'Stop' 'caller preference preserved'
# Replace executor before testing Reparo; DISM, SFC and CHKDSK never run.
function Executar-Nativo($exe, $argumentos, [switch]$Unicode) {
    $Global:SC.UltimaSaida = @('did not find any integrity')
    return -1
}
$r = Reparo @{ dism=$true; sfc=$true; chkdsk=$true }
Assert-Equal @($r.etapas | Where-Object Status -eq 'erro').Count 3 'unconfirmed native repairs fail'
Assert-Equal (Get-ResultadoExecucao 'reparo' $r) 'falha' 'all repair steps fail'
$ok = [pscustomobject]@{ Status = 'ok' }
$bad = [pscustomobject]@{ Status = 'erro' }
$warn = [pscustomobject]@{ Status = 'aviso' }
Assert-Equal (Get-ResultadoExecucao 'reparo' @{ etapas=@($ok,$bad) }) 'parcial' 'mixed repair results'
Assert-Equal (Get-ResultadoExecucao 'reparo' @{ etapas=@($warn) }) 'parcial' 'repair warning'
Assert-Equal (Get-ResultadoExecucao 'reparo' @{ etapas=@($ok) }) 'sucesso' 'all repair steps succeed'
Assert-Equal (Get-ResultadoExecucao 'reparo' @{ etapas=@() }) 'falha' 'no repair selected'
Write-Host 'FND-02B1: 12 tests passed.'
