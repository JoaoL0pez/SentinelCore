# Fixed repair results from fake native calls only. No real repair or listener.
$ErrorActionPreference = 'Stop'
$names = @('Reparo','Get-ResultadoExecucao','Get-ResultadoDiagnostico','Get-SaudeHistorico','Get-SCHistoricoCount','Convert-SCRepairStages','New-SCHistoricoRegistro','Add-Historico','Get-SCHistoryExport','Convert-SCHistoryExportRow','Complete-SCTaskState')
foreach ($file in '05_rede_reparo_updates.ps1','06_tarefas.ps1') {
    $tokens=$null; $errors=$null
    $ast=[System.Management.Automation.Language.Parser]::ParseFile((Join-Path $PSScriptRoot "..\src\$file"),[ref]$tokens,[ref]$errors)
    if ($errors.Count) { throw "Cannot parse $file" }
    foreach ($name in $names) {
        $node=$ast.Find({param($n) $n -is [System.Management.Automation.Language.FunctionDefinitionAst] -and $n.Name -eq $name},$true)
        if ($node) { . ([scriptblock]::Create($node.Extent.Text)) }
    }
}
$Global:SCTitulos=@{reparo='Fixture repair';diagnostico='Fixture diagnosis'}
$Global:SC=@{}; $script:passed=0; $script:calls=@()
function Assert-True($ok,[string]$name) {
    if (-not $ok) { throw "FAIL: $name" }
    $script:passed++; Write-Output ('PASS: {0:00}/12 {1}' -f $script:passed,$name)
}
function Log($msg,$nivel) { }
function Etapa($texto,$pct) { }
function Opt($o,$nome,$padrao) { if ($o.ContainsKey($nome)) { return $o[$nome] }; return $padrao }
function Executar-Nativo($exe,$argumentos,[switch]$Unicode) {
    $script:calls += $exe
    switch ($exe) {
        'Dism.exe' { return 0 }
        'sfc.exe' { $Global:SC.UltimaSaida=@('successfully repaired'); return 0 }
        'chkdsk.exe' { return -1 }
        default { throw 'Unexpected fixture command' }
    }
}
function New-Step($id,$status) { [pscustomobject]@{Id=$id; Status=$status; Etapa='fixture-private'; Resultado='fixture-private'} }
function New-Execution($stages) {
    $start=[datetime]::new(2026,1,2,12,0,0,[DateTimeKind]::Utc)
    return @{Id=1; ExecucaoId=[guid]::NewGuid().ToString('D'); Rodando=$true; Tarefa='reparo'; Inicio=$start; Fim=$start.AddSeconds(12); Pct=50; StatusExecucao='parcial'; Cancelar=$false; CancelamentoObservado=$false; CancelamentoSolicitado=$false; Resultado=@{etapas=$stages} }
}
function As-JsonRow($record) { ConvertFrom-Json -InputObject (ConvertTo-Json -InputObject $record -Depth 8 -Compress) }
$r=Reparo @{dism=$true;sfc=$true;chkdsk=$true}; $p=Convert-SCRepairStages 'reparo' 'parcial' $r.etapas
Assert-True ($script:calls.Count -eq 3 -and ($p.itens.id -join ',') -ceq 'dism,sfc,chkdsk' -and ($p.itens.status -join ',') -ceq 'ok,aviso,erro' -and (Get-ResultadoExecucao 'reparo' $r) -ceq 'parcial') 'fake producer returns fixed IDs and existing classifications'
$script:calls=@(); $r=Reparo @{dism=$true;sfc=$false;chkdsk=$false}; $p=Convert-SCRepairStages 'reparo' 'sucesso' $r.etapas
Assert-True ($script:calls.Count -eq 1 -and $p.itens.Count -eq 1 -and $p.itens[0].id -ceq 'dism') 'only returned selected stage; no invented omissions'
$step=New-Step 'dism' 'ok'; $p=Convert-SCRepairStages 'reparo' 'sucesso' @($step); $json=ConvertTo-Json -InputObject $p -Depth 6 -Compress
Assert-True ($p.schema -eq 1 -and $p.itens[0].Count -eq 2 -and $json -notmatch 'fixture-private|Resultado|Etapa') 'versioned allowlist excludes free text'
Assert-True ($null -eq (Convert-SCRepairStages 'reparo' 'sucesso' @(New-Step 'other' 'ok')) -and $null -eq (Convert-SCRepairStages 'reparo' 'sucesso' @(New-Step 'DISM' 'ok')) -and $null -eq (Convert-SCRepairStages 'reparo' 'sucesso' @(New-Step 'dism' @('ok')))) 'unknown noncanonical or wrongly typed IDs and statuses denied'
Assert-True ($null -eq (Convert-SCRepairStages 'reparo' 'sucesso' @($step,$step)) -and $null -eq (Convert-SCRepairStages 'reparo' 'sucesso' @($step,$step,$step,$step))) 'duplicate and oversized catalog denied'
Assert-True ($null -eq (Convert-SCRepairStages 'reparo' 'sucesso' $step) -and $null -eq (Convert-SCRepairStages 'reparo' 'falha' @()) -and $null -eq (Convert-SCRepairStages 'diagnostico' 'sucesso' @($step)) -and $null -eq (Convert-SCRepairStages 'reparo' 'cancelado' @($step))) 'missing malformed unsupported and cancelled evidence stays null'
$bad=New-Step 'sfc' 'erro'; $warn=New-Step 'chkdsk' 'aviso'
Assert-True ($null -eq (Convert-SCRepairStages 'reparo' 'sucesso' @($warn)) -and $null -eq (Convert-SCRepairStages 'reparo' 'falha' @($step,$bad)) -and $null -eq (Convert-SCRepairStages 'reparo' 'parcial' @($bad))) 'contradictory terminal states do not publish stages'
$p=Convert-SCRepairStages 'reparo' 'parcial' @($step); $f=Convert-SCRepairStages 'reparo' 'falha' @($bad)
Assert-True ($p.itens[0].status -ceq 'ok' -and $f.itens[0].status -ceq 'erro') 'partial pipeline can retain OK; all failed returned stages retained'
$e=New-Execution @($step,$bad,$warn); $r=New-SCHistoricoRegistro $e 'parcial'; $row=As-JsonRow $r; $p=Convert-SCHistoryExportRow $row
Assert-True ($p.execucao_id -ceq $e.ExecucaoId -and $p.status -ceq 'parcial' -and $p.subetapas.itens.Count -eq 3 -and (ConvertTo-Json -InputObject $p -Depth 8) -notmatch 'fixture-private') 'history and export correlated with execution ID'
$row.subetapas.itens[0].id='fixture-private'; $p=Convert-SCHistoryExportRow $row; $row=As-JsonRow $r; $row.subetapas.schema=2; $q=Convert-SCHistoryExportRow $row
Assert-True ($p.execucao_id -ceq $e.ExecucaoId -and $null -eq $p.subetapas -and $null -eq $q.subetapas) 'export validates untrusted extension and preserves valid parent'
$row=As-JsonRow $r; $row.PSObject.Properties.Remove('subetapas'); $p=Convert-SCHistoryExportRow $row
Assert-True ($p.execucao_id -ceq $e.ExecucaoId -and $null -eq $p.subetapas) 'previous schema one without extension remains exportable'
$Global:SCHistDir=Join-Path ([IO.Path]::GetTempPath()) ('SC-FND08C-'+[guid]::NewGuid().ToString('N'))
try {
    New-Item -ItemType Directory -Path $Global:SCHistDir | Out-Null
    $path=Join-Path $Global:SCHistDir 'historico.jsonl'; $legacy='{"data":"fixture-old"}'; Set-Content -LiteralPath $path -Value $legacy -Encoding UTF8
    $e=New-Execution @($step,$bad); Complete-SCTaskState $e $true $false
    $lost=New-Execution @($step); Complete-SCTaskState $lost $false $false
    $p=Get-SCHistoryExport
    Assert-True ($p.exportados -eq 2 -and $p.omitidos_legados -eq 1 -and $p.itens[0].execucao_id -ceq $lost.ExecucaoId -and $null -eq $p.itens[0].subetapas -and $p.itens[1].execucao_id -ceq $e.ExecucaoId -and $p.itens[1].subetapas.itens.Count -eq 2 -and (Get-Content -LiteralPath $path -Encoding UTF8 -TotalCount 1) -ceq $legacy) 'terminal append and export preserve old lines; pipeline loss publishes no stages'
} finally {
    if (Test-Path -LiteralPath $Global:SCHistDir) { Remove-Item -LiteralPath $Global:SCHistDir -Recurse -Force }
}
Write-Output 'FND-08C: 12 tests passed.'
