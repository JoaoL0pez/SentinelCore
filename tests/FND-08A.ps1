# Fictitious execution metadata and a disposable history directory; no machine operations.
$ErrorActionPreference = 'Stop'
$names = @('Get-ResultadoDiagnostico','Get-SaudeHistorico','Get-SCHistoricoCount','New-SCHistoricoRegistro','Add-Historico','Get-Historico','Complete-SCTaskState','Get-Snapshot','Get-SCRotuloScore','Get-UltimaSaude')
foreach ($file in '02_diagnostico.ps1','06_tarefas.ps1','07_servidor.ps1') {
    $tokens=$null; $errors=$null
    $ast=[System.Management.Automation.Language.Parser]::ParseFile((Join-Path $PSScriptRoot "..\src\$file"),[ref]$tokens,[ref]$errors)
    if ($errors.Count) { throw "Cannot parse $file" }
    foreach ($name in $names) {
        $node=$ast.Find({param($n) $n -is [System.Management.Automation.Language.FunctionDefinitionAst] -and $n.Name -eq $name},$true)
        if ($node) { . ([scriptblock]::Create($node.Extent.Text)) }
    }
}
$Global:SCTitulos=@{diagnostico='Fixture'; inventario='Inventory fixture'}
$script:passed=0
function Assert-True($ok,[string]$name) {
    if (-not $ok) { throw "FAIL: $name" }
    $script:passed++
    Write-Output ('PASS: {0:00}/12 {1}' -f $script:passed,$name)
}
function Log($msg,$nivel) { }
function New-Fixture {
    $inicio=[datetime]::new(2026,1,2,12,0,0,[DateTimeKind]::Utc)
    return @{ Id=1; ExecucaoId=[guid]::NewGuid().ToString('D'); Rodando=$true; Tarefa='diagnostico'; Titulo='Fixture'; Inicio=$inicio; Fim=$inicio.AddSeconds(12); Pct=20; Etapa=''; Detalhe=''; Fase=''; Log=(New-Object Collections.ArrayList); Erro=$null; StatusExecucao='sucesso'; Cancelar=$false; CancelamentoObservado=$false; CancelamentoSolicitado=$false; Resultado=@{saude=88;erros=1;avisos=0;desconhecidos=0;naoAplicaveis=1;nivelScore='critico';politicaScore='agrupado-v1';privado='fixture-secret'} }
}
$e=New-Fixture; $r=New-SCHistoricoRegistro $e 'sucesso'; $other=New-Fixture
Assert-True ($r.schema -eq 1 -and $r.execucao_id -ceq $e.ExecucaoId -and $e.ExecucaoId -cne $other.ExecucaoId -and $r.status -ceq 'sucesso' -and $r.ok) 'versioned metadata and independent execution identifiers'
Assert-True ($r.inicio_utc -ceq '2026-01-02T12:00:00.0000000Z' -and $r.fim_utc -ceq '2026-01-02T12:00:12.0000000Z' -and $r.duracao -eq 12 -and -not $r.relogio_recuou) 'UTC boundaries and duration'
$e.Fim=$e.Inicio.AddSeconds(-10); $r=New-SCHistoricoRegistro $e 'sucesso'
Assert-True ($r.duracao -eq 0 -and $r.relogio_recuou) 'clock reversal identified'
$e=New-Fixture; $r=New-SCHistoricoRegistro $e 'parcial'
Assert-True (-not $r.ok -and $r.saude -eq 88 -and $r.metricas.criticos -eq 1 -and $r.metricas.avisos -eq 0 -and $r.metricas.desconhecidos -eq 0 -and $r.metricas.nao_aplicaveis -eq 1 -and $r.saude_nivel -ceq 'critico') 'structured aggregates preserve zero and adverse severity'
$e.Resultado.avisos='0'; $e.Resultado.naoAplicaveis=-1; $e.Resultado.desconhecidos=$null; $r=New-SCHistoricoRegistro $e 'parcial'
Assert-True ($null -eq $r.saude -and $null -eq $r.metricas.avisos -and $null -eq $r.metricas.desconhecidos -and $null -eq $r.metricas.nao_aplicaveis) 'invalid or missing aggregates not converted to zero or healthy'
$e=New-Fixture; $r=New-SCHistoricoRegistro $e 'falha'
Assert-True ($null -eq $r.saude -and $null -eq $r.metricas.criticos -and -not $r.ok) 'failed execution cannot publish stale health'
$e.CancelamentoSolicitado=$true; $r=New-SCHistoricoRegistro $e 'cancelado'
Assert-True ($r.cancelamento_solicitado -and $r.status -ceq 'cancelado' -and $null -eq $r.saude) 'cancellation request and terminal status separate'
$e=New-Fixture; $e.Resultado.politicaScore='fixture-secret'; $e.Resultado.nivelScore='fixture-secret'; $r=New-SCHistoricoRegistro $e 'sucesso'; $json=ConvertTo-Json -InputObject $r -Depth 5 -Compress
Assert-True (-not $r.Contains('usuario') -and -not $r.Contains('estacao') -and $json -notmatch 'fixture-secret' -and $null -eq $r.saude_politica) 'no raw identifiers, result text or unrecognized policy stored'
$e.ExecucaoId='bad'; $rejected=$false; try { New-SCHistoricoRegistro $e 'sucesso' | Out-Null } catch { $rejected=$true }
Assert-True $rejected 'invalid execution metadata denied'
$Global:SCHistDir=Join-Path ([IO.Path]::GetTempPath()) ('SC-FND08A-'+[guid]::NewGuid().ToString('N'))
try {
    New-Item -ItemType Directory -Path $Global:SCHistDir | Out-Null
    $path=Join-Path $Global:SCHistDir 'historico.jsonl'; $legacy='{"data":"old","saude":64,"usuario":"fixture-old","ok":true}'; Set-Content -LiteralPath $path -Value $legacy -Encoding UTF8
    $e=New-Fixture; Add-Historico $e 'sucesso'; $rows=@(Get-Historico)
    Assert-True ($rows.Count -eq 2 -and $rows[0].execucao_id -ceq $e.ExecucaoId -and $rows[0].metricas.criticos -eq 1 -and $rows[1].usuario -ceq 'fixture-old' -and $null -eq $rows[1].execucao_id -and (Get-Content -LiteralPath $path -Encoding UTF8 -TotalCount 1) -ceq $legacy) 'append roundtrip preserves historical line'
    Add-Content -LiteralPath $path -Value '{invalid' -Encoding UTF8; $rows=@(Get-Historico)
    Assert-True ($rows.Count -eq 2 -and (Get-UltimaSaude).valor -eq 88) 'malformed line skipped; last valid health available'
    $Global:Estado=New-Fixture; $Global:Estado.Inicio=(Get-Date).AddSeconds(-5); $Global:Estado.Fim=$null; $before=Get-Snapshot 0
    Complete-SCTaskState $Global:Estado $true $false; Complete-SCTaskState $Global:Estado $true $false; $after=Get-Snapshot 0; $rows=@(Get-Historico)
    Assert-True ($rows.Count -eq 3 -and $rows[0].execucao_id -ceq $before.execucao_id -and $before.execucao_id -ceq $after.execucao_id -and $after.id -eq 1 -and $after.statusExecucao -ceq $rows[0].status) 'one terminal append correlated with snapshot and existing numeric ID'
} finally {
    if (Test-Path -LiteralPath $Global:SCHistDir) { Remove-Item -LiteralPath $Global:SCHistDir -Recurse -Force }
}
Write-Output 'FND-08A: 12 tests passed.'
