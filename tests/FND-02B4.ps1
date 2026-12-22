# Pure result fixtures. No real maintenance, services, network or reboot.
$ErrorActionPreference = 'Stop'
$ModoMotor = $true
. ([scriptblock]::Create([IO.File]::ReadAllText((Join-Path $PSScriptRoot '..\src\06_tarefas.ps1'), [Text.Encoding]::UTF8)))
function Assert-Equal($actual, $expected, $name) {
    if ($actual -ne $expected) { throw "$name expected $expected, got $actual" }
    Write-Host "PASS: $name"
}
$healthy = @{saude=100; erros=0; avisos=0; desconhecidos=0}
$critical = @{saude=40; erros=2; avisos=1; desconhecidos=0}
$warning = @{saude=90; erros=0; avisos=1; desconhecidos=0}
$unknown = @{saude=100; erros=0; avisos=0; desconhecidos=2}
$clean = @{ganhoDisco='0 KB'}
Assert-Equal (Get-ResultadoExecucao 'diagnostico' $critical) 'sucesso' 'critical finding is not execution failure'
Assert-Equal (Get-ResultadoExecucao 'diagnostico' $unknown) 'parcial' 'incomplete diagnostic'
Assert-Equal (Get-ResultadoExecucao 'analise' $unknown) 'parcial' 'incomplete analysis'
Assert-Equal (Get-ResultadoExecucao 'diagnostico' @{saude=101; erros=0}) 'falha' 'invalid health rejected'
Assert-Equal (Get-ResultadoExecucao 'diagnostico' @{saude=100; erros=0; desconhecidos=-1}) 'falha' 'invalid unknown count rejected'
Assert-Equal (Get-ResultadoExecucao 'completa' @{limpeza=$clean; diagnostico=$healthy}) 'sucesso' 'complete without optional optimization'
Assert-Equal (Get-ResultadoExecucao 'completa' @{limpeza=$clean; diagnostico=$unknown}) 'parcial' 'complete with incomplete diagnostic'
Assert-Equal (Get-ResultadoExecucao 'completa' @{limpeza=$clean; diagnostico=$null}) 'parcial' 'missing diagnostic result'
Assert-Equal (Get-ResultadoExecucao 'completa' @{}) 'falha' 'all required results absent'
Assert-Equal (Get-ResultadoExecucao 'completa' @{limpeza=$clean; diagnostico=$healthy; otimizacaoSolicitada=$true}) 'parcial' 'requested optimization missing'
Assert-Equal (Get-CodigoSaidaAutomatico 'sucesso' $healthy) 0 'automatic normal code'
Assert-Equal (Get-CodigoSaidaAutomatico 'sucesso' $warning) 1 'automatic warning code'
Assert-Equal (Get-CodigoSaidaAutomatico 'sucesso' $critical) 2 'automatic critical code'
Assert-Equal (Get-CodigoSaidaAutomatico 'parcial' $unknown) 3 'automatic incomplete code'
$Global:SC = @{Saude=@{valor=10; desconhecidos=99}}
Assert-Equal ($null -eq (Get-SaudeHistorico 'diagnostico' $null)) $true 'failed diagnostic does not reuse stale health'
$h = Get-SaudeHistorico 'completa' @{diagnostico=$unknown}
Assert-Equal ($h.valor -eq 100 -and $h.desconhecidos -eq 2) $true 'history uses current composite diagnostic'
# Exercise dispatcher without loading the engine or calling real operations.
function Log($msg, $nivel) { }
function Diagnostico($o) { return $unknown }
function Add-Historico($E, $status) { $script:historicoStatus = $status }
$Global:Estado = @{ Resultado=$null; Erro=$null; StatusExecucao=$null; Pct=95; Fase=''; Rodando=$true; Tarefa='diagnostico'; Inicio=(Get-Date) }
Executar-Tarefa 'diagnostico' $null
Complete-SCTaskState $Global:Estado $true $false
Assert-Equal ($Global:Estado.StatusExecucao -eq 'parcial' -and $script:historicoStatus -eq 'parcial') $true 'dispatcher and history agree'
function Diagnostico($o) { return $healthy }
function Add-Historico { throw 'fixture history write failure' }
$Global:Estado.Rodando=$true
Executar-Tarefa 'diagnostico' $null
Complete-SCTaskState $Global:Estado $true $false
Assert-Equal ($Global:Estado.StatusExecucao -eq 'parcial' -and $Global:Estado.Pct -eq 95) $true 'history write failure cannot finish as success'
Write-Host 'FND-02B4: 18 tests passed.'
