# FND-05C: pure service-state fixtures; no SCM, actual services, or cleanup.
$ErrorActionPreference='Stop'
$tokens=$null; $errors=$null
$ast=[System.Management.Automation.Language.Parser]::ParseFile((Join-Path $PSScriptRoot '..\src\04_limpeza_otimizacao.ps1'),[ref]$tokens,[ref]$errors)
if ($errors.Count) { throw 'Cannot parse cleanup module.' }
$node=$ast.Find({param($n) $n -is [System.Management.Automation.Language.FunctionDefinitionAst] -and $n.Name -eq 'Invoke-SCLimpezaLaboratorio'},$true)
if (-not $node) { throw 'Missing laboratory model.' }
. ([scriptblock]::Create($node.Extent.Text))
$script:passed=0
function Assert-True($condition,[string]$name) {
    if (-not $condition) { throw "FAIL: $name" }
    $script:passed++
    Write-Output ('PASS: {0:00}/12 {1}' -f $script:passed,$name)
}
$r=Invoke-SCLimpezaLaboratorio
Assert-True ($r.Simulacao -and $r.Resultado -eq 'bloqueado' -and $r.Eventos.Count -eq 0) 'default fails closed'
$r=Invoke-SCLimpezaLaboratorio Running Pending None
Assert-True ($r.Resultado -eq 'bloqueado' -and -not $r.TrabalhoSimulado -and $r.Final.BITS -eq 'Running') 'unstable state blocked before transitions'
$r=Invoke-SCLimpezaLaboratorio Running Running Before
Assert-True ($r.Resultado -eq 'bloqueado' -and $r.Eventos.Count -eq 0) 'before work cancellation blocks transitions'
$r=Invoke-SCLimpezaLaboratorio Running Stopped None
Assert-True ($r.Resultado -eq 'sucesso_simulado' -and $r.Final.BITS -eq 'Running' -and $r.Final.wuauserv -eq 'Stopped' -and $r.Eventos.Count -eq 3) 'initially stopped service stays stopped'
$r=Invoke-SCLimpezaLaboratorio Stopped Stopped None
Assert-True ($r.TrabalhoSimulado -and $r.Restauracao -eq 'nao_necessaria' -and $r.Eventos.Count -eq 1) 'no unnecessary transitions'
$r=Invoke-SCLimpezaLaboratorio Running Running None
Assert-True ($r.Restauracao -eq 'verificada_simulada' -and ($r.Eventos -join ',') -eq 'parada_simulada:BITS,parada_simulada:wuauserv,trabalho_simulado,restauracao_simulada:wuauserv,restauracao_simulada:BITS') 'reverse compensation order'
$r=Invoke-SCLimpezaLaboratorio Running Running StopSecond
Assert-True ($r.Resultado -eq 'falha_simulada' -and -not $r.TrabalhoSimulado -and $r.Final.BITS -eq 'Running' -and $r.Final.wuauserv -eq 'Running' -and $r.Restauracao -eq 'verificada_simulada') 'partial stop failure compensated'
$r=Invoke-SCLimpezaLaboratorio Running Running Work
Assert-True ($r.Resultado -eq 'falha_simulada' -and $r.TrabalhoSimulado -and $r.Restauracao -eq 'verificada_simulada') 'work failure not converted into success'
$r=Invoke-SCLimpezaLaboratorio Running Running Cancel
Assert-True ($r.Resultado -eq 'cancelado' -and -not $r.TrabalhoSimulado -and $r.Restauracao -eq 'verificada_simulada') 'cancel still compensates'
$r=Invoke-SCLimpezaLaboratorio Running Running RestoreFirst
Assert-True ($r.Resultado -eq 'falha_restauracao_simulada' -and $r.Restauracao -eq 'nao_confirmada' -and $r.Final.BITS -eq 'Running' -and $r.Final.wuauserv -eq 'Stopped') 'restore failure does not prevent remaining compensation'
$r=Invoke-SCLimpezaLaboratorio Running Running VerifyFirst
Assert-True ($r.Resultado -eq 'falha_restauracao_simulada' -and $r.Final.wuauserv -eq 'Unknown' -and $r.Final.BITS -eq 'Running' -and $r.Restauracao -eq 'nao_confirmada') 'unconfirmed restoration not healthy'
$invalid=$false; try { Invoke-SCLimpezaLaboratorio Running Running arbitrary | Out-Null } catch { $invalid=$true }
Assert-True ($invalid -and $script:passed -eq 11) 'closed scenario catalog'
Write-Output 'FND-05C: 12 tests passed.'
