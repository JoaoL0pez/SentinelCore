# Pure scoring fixtures. No machine queries, reports on disk or administrative operations.
$ErrorActionPreference = 'Stop'
$names = @('Add-ItemDiag','Achado','Get-SCPenalidadesDiag','Get-SCRotuloScore','Resumo-Diagnostico','Get-ResultadoDiagnostico','Get-SaudeHistorico','Get-UltimaSaude')
foreach ($file in '02_diagnostico.ps1','03_analise.ps1','06_tarefas.ps1') {
    $tokens=$null; $errors=$null
    $ast=[System.Management.Automation.Language.Parser]::ParseFile((Join-Path $PSScriptRoot "..\src\$file"),[ref]$tokens,[ref]$errors)
    if ($errors.Count) { throw "Cannot parse $file" }
    foreach ($name in $names) {
        $node=$ast.Find({param($n) $n -is [System.Management.Automation.Language.FunctionDefinitionAst] -and $n.Name -eq $name},$true)
        if ($node) { . ([scriptblock]::Create($node.Extent.Text)) }
    }
}
function Log($msg,$nivel) { }
$script:passed=0
function Assert-True($ok,[string]$name) {
    if (-not $ok) { throw "FAIL: $name" }
    $script:passed++
    Write-Output ('PASS: {0:00}/14 {1}' -f $script:passed,$name)
}
function Reset-Fixture {
    $Global:SC=@{Relatorio=(New-Object Collections.ArrayList);Achados=(New-Object Collections.ArrayList);Correcoes=(New-Object Collections.ArrayList)}
    $Global:Estado=$null; $script:history=@()
}
function D($status,$id='') { Add-ItemDiag 'fixture' 'same display name' 'fixture' $status -regraScore $id }
function A($status,$id='') { Achado 'fixture' 'different display name' 'fixture' 'fixture' $status -regraScore $id }
function Get-Historico($max) { return $script:history }
Reset-Fixture; D 'aviso' 'CPU-001'; A 'aviso' 'CPU-001'; $r=Resumo-Diagnostico
Assert-True ($r.avisos -eq 1 -and $r.saude -eq 96 -and $r.nivelScore -ceq 'atencao') 'same group counted once across sources'
Reset-Fixture; D 'aviso' 'DISK-SYSTEM-FREE-001'; A 'erro' 'DISK-SYSTEM-FREE-001'; $r=Resumo-Diagnostico
Assert-True ($r.erros -eq 1 -and $r.avisos -eq 0 -and $r.saude -eq 88 -and $r.nivelScore -ceq 'critico') 'highest severity wins and high score is not healthy'
Reset-Fixture; D 'erro' 'PNP-001'; A 'aviso' 'PNP-001'; A 'erro' 'PNP-001'; $r=Resumo-Diagnostico
Assert-True ($r.erros -eq 1 -and $r.avisos -eq 0) 'order independent group maximum'
Reset-Fixture; foreach ($id in 'UPTIME-001','CPU-001','RAM-001','REBOOT-001','PNP-001','STARTUP-001','DISK-SYSTEM-FREE-001') { D 'aviso' $id; A 'aviso' $id }; $r=Resumo-Diagnostico
Assert-True ($r.avisos -eq 7 -and $r.saude -eq 72 -and $Global:SC.Relatorio.Count -eq 7 -and $Global:SC.Achados.Count -eq 7) 'seven independent groups preserve evidence'
Reset-Fixture; D 'aviso'; A 'aviso'; $r=Resumo-Diagnostico
Assert-True ($r.avisos -eq 2 -and $r.saude -eq 92) 'untagged findings do not merge by label'
Reset-Fixture; D 'erro' 'UNKNOWN'; A 'erro' 'UNKNOWN'; $r=Resumo-Diagnostico
Assert-True ($r.erros -eq 2 -and $r.saude -eq 76) 'unrecognized group does not suppress penalty'
Reset-Fixture; D 'aviso' 'cpu-001'; A 'aviso' 'CPU-001'; $r=Resumo-Diagnostico
Assert-True ($r.avisos -eq 2) 'noncanonical group not merged'
Reset-Fixture; D 'desconhecido' 'CPU-001'; A 'aviso' 'CPU-001'; D 'nao_aplicavel'; A 'nao_aplicavel'; A 'desconhecido'; $r=Resumo-Diagnostico
Assert-True ($r.avisos -eq 1 -and $r.desconhecidos -eq 2 -and $r.naoAplicaveis -eq 2 -and $r.ok -eq 0 -and (Get-ResultadoDiagnostico $r) -ceq 'parcial') 'unknown and not applicable remain separate evidence'
Reset-Fixture; D 'info'; A 'info'; D 'ok'; A 'ok' 'CPU-001'; $r=Resumo-Diagnostico
Assert-True ($r.saude -eq 100 -and $r.ok -eq 1 -and $r.nivelScore -ceq 'sem_penalidades' -and $r.politicaScore -ceq 'agrupado-v1') 'informative and OK not penalized'
Reset-Fixture; 1..10 | ForEach-Object { D 'erro' }; $r=Resumo-Diagnostico
Assert-True ($r.saude -eq 0 -and $r.erros -eq 10) 'score floor preserved'
Reset-Fixture; D 'desconhecido'; D 'nao_aplicavel'; $r=Resumo-Diagnostico
Assert-True ($r.saude -eq 100 -and $r.rotulo -ceq 'Coleta incompleta' -and $r.ok -eq 0) 'unknown not claimed healthy'
Reset-Fixture; D 'erro' 'PNP-001'; D 'desconhecido'; $Global:Estado=@{}; $Global:Estado['fixture']=$true; $r=Resumo-Diagnostico; $h=Get-SaudeHistorico 'diagnostico' $r
Assert-True ($h.valor -eq 88 -and $h.nivelScore -ceq 'critico' -and $h.politicaScore -ceq 'agrupado-v1' -and $h.desconhecidos -eq 1 -and $Global:Estado.Saude.nivelScore -ceq 'critico') 'current snapshot and history projection retain severity'
$script:history=@([pscustomobject]@{saude=88;saude_desconhecidos=1;saude_politica='agrupado-v1';saude_nivel='critico';data='fixture'}); $h=Get-UltimaSaude
Assert-True ($h.valor -eq 88 -and $h.nivelScore -ceq 'critico' -and $h.rotulo -like '*coleta incompleta') 'versioned history retains adverse and incomplete state'
$script:history=@([pscustomobject]@{saude=100;saude_desconhecidos=0;data='fixture'}); $h=Get-UltimaSaude
Assert-True ($h.valor -eq 100 -and $h.nivelScore -ceq 'historico' -and $null -eq $h.politicaScore) 'old history retained without claiming current policy'
Write-Output 'FND-07B: 14 tests passed.'
