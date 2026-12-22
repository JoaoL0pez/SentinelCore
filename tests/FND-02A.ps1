# Read-only unit tests with mocked results. Does not load the full application.
$ErrorActionPreference = 'Stop'
$ModoMotor = $true
$source = Join-Path $PSScriptRoot '..\src\06_tarefas.ps1'
# PowerShell 5.1 reads BOM-less files using ANSI; decode source explicitly.
. ([scriptblock]::Create([IO.File]::ReadAllText($source, [Text.Encoding]::UTF8)))
function Assert-Equal($actual, $expected, $name) {
    if ($actual -ne $expected) { throw "$name expected $expected, got $actual" }
    Write-Host "PASS: $name"
}
$ok = [pscustomobject]@{ Ok = $true; Resultado = 'OK' }
$bad = [pscustomobject]@{ Ok = $false; Resultado = 'FALHOU' }
$warn = [pscustomobject]@{ Ok = $true; Resultado = 'OK com avisos' }
Assert-Equal (Get-ResultadoExecucao 'corrigir' @{ correcoes = @($ok) }) 'sucesso' 'one success'
Assert-Equal (Get-ResultadoExecucao 'corrigir' @{ correcoes = @($ok,$bad) }) 'parcial' 'mixed corrections'
Assert-Equal (Get-ResultadoExecucao 'corrigir' @{ correcoes = @($bad) }) 'falha' 'all failed'
Assert-Equal (Get-ResultadoExecucao 'corrigir' @{ correcoes = @() }) 'falha' 'empty corrections'
Assert-Equal (Get-ResultadoExecucao 'atualizacoes-instalar' @{ itens = @($warn) }) 'parcial' 'update warning'
Assert-Equal (Get-ResultadoExecucao 'atualizacoes-instalar' @{ itens = @($bad,$bad) }) 'falha' 'failed updates'
Assert-Equal (Get-ResultadoExecucao 'diagnostico' @{ erros = 3; saude = 64 }) 'sucesso' 'health differs from execution'
Assert-Equal (Get-ResultadoExecucao 'diagnostico' $null) 'falha' 'missing result'
Write-Host 'FND-02A: 8 tests passed.'
