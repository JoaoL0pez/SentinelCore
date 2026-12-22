# Isolated progress, terminal state and pipeline fixtures; no real operations.
$ErrorActionPreference='Stop'
$names=@('Checar-Cancelamento','Etapa','Get-ResultadoDiagnostico','Get-ResultadoCompleto','Get-ResultadoExecucao','Resumo-Tarefa','Complete-SCTaskState','Executar-Tarefa','Finalizar-Job','Get-Snapshot','Test-SCCancelavel','Get-SCCancelDecision')
foreach ($file in '01_base.ps1','06_tarefas.ps1','07_servidor.ps1') {
    $tokens=$null; $errors=$null
    $ast=[System.Management.Automation.Language.Parser]::ParseFile((Join-Path $PSScriptRoot "..\src\$file"),[ref]$tokens,[ref]$errors)
    if ($errors.Count) { throw "Cannot parse $file" }
    foreach ($name in $names) {
        $node=$ast.Find({param($n) $n -is [System.Management.Automation.Language.FunctionDefinitionAst] -and $n.Name -eq $name},$true)
        if ($node) { . ([scriptblock]::Create($node.Extent.Text)) }
    }
}
$script:passed=0
function Assert-True($ok,[string]$name) {
    if (-not $ok) { throw "FAIL: $name" }
    $script:passed++
    Write-Output ('PASS: {0:00}/20 {1}' -f $script:passed,$name)
}
$Global:SCTitulos=@{diagnostico='Fixture'}
function Reset-Fixture {
    $Global:Estado=@{Id=7;Rodando=$true;Tarefa='diagnostico';Titulo='Fixture';Inicio=(Get-Date).AddSeconds(-10);Fim=$null;Pct=0;Etapa='';Detalhe='detail';Fase='phase';Log=(New-Object Collections.ArrayList);Resultado=$null;Erro=$null;StatusExecucao=$null;Cancelar=$false;CancelamentoObservado=$false;CancelamentoSolicitado=$false}
    $Script:Job=$null; $script:records=@(); $script:historyFail=$false; $script:scenario='good'; $script:logs=@()
}
function Log($msg,$nivel) { $script:logs+=@("$nivel $msg") }
function Add-Historico($E,$status) {
    if ($script:historyFail) { throw 'fixture history write failed' }
    $script:records+=@(@{Status=$status;Ok=($status -ceq 'sucesso');Resultado=$E.Resultado})
}
function Diagnostico($o) {
    switch ($script:scenario) {
        'checkpoint' { Etapa 'first' 45; $Global:Estado.Cancelar=$true; Etapa 'second' 90; throw 'checkpoint failed to interrupt' }
        'late' { $Global:Estado.Cancelar=$true }
        'generic' { $Global:Estado.Cancelar=$true; throw 'fixture generic failure' }
        'foreign' { $Global:Estado.Cancelar=$true; throw [System.OperationCanceledException]::new('foreign cancellation') }
        'partial' { Etapa 'collect' 70; return @{saude=90;erros=0;desconhecidos=2} }
        'none' { return }
    }
    return @{saude=40;erros=3;desconhecidos=0}
}
function Invoke-Dispatch { Executar-Tarefa 'diagnostico' $null }
function Finish-Fixture([bool]$ok=$true,[bool]$errors=$false) { Complete-SCTaskState $Global:Estado $ok $errors }
Reset-Fixture
Etapa 'first' 45; Etapa 'lower' 10; $monotonic=$Global:Estado.Pct -eq 45; Etapa 'over' 200
Assert-True ($monotonic -and $Global:Estado.Pct -eq 99) 'running progress monotonic and below 100'
Reset-Fixture; $script:scenario='late'; Invoke-Dispatch; Finish-Fixture
Assert-True ($Global:Estado.StatusExecucao -ceq 'sucesso' -and $Global:Estado.CancelamentoSolicitado -and -not $Global:Estado.CancelamentoObservado -and $script:records[0].Ok) 'late request does not invent cancellation'
Reset-Fixture; $script:scenario='checkpoint'; Invoke-Dispatch
Assert-True ($Global:Estado.Rodando -and $Global:Estado.CancelamentoObservado -and $Global:Estado.StatusExecucao -ceq 'cancelado' -and $script:records.Count -eq 0) 'checkpoint observed; worker does not publish history'
Finish-Fixture
Assert-True ($Global:Estado.StatusExecucao -ceq 'cancelado' -and $null -eq $Global:Estado.Resultado -and $Global:Estado.Pct -eq 45 -and $script:records[0].Status -ceq 'cancelado' -and -not $script:records[0].Ok -and -not $Global:Estado.Rodando) 'cancelled terminal and history agree'
Reset-Fixture; $script:scenario='generic'; Invoke-Dispatch; Finish-Fixture
Assert-True ($Global:Estado.StatusExecucao -ceq 'falha' -and $Global:Estado.CancelamentoSolicitado -and $script:records[0].Status -ceq 'falha') 'pending request does not relabel a generic failure'
Reset-Fixture; $script:scenario='foreign'; Invoke-Dispatch; Finish-Fixture
Assert-True ($Global:Estado.StatusExecucao -ceq 'falha' -and -not $Global:Estado.CancelamentoObservado) 'foreign cancellation exception is not checkpoint evidence'
Reset-Fixture; $script:scenario='partial'; Invoke-Dispatch; Finish-Fixture
Assert-True ($Global:Estado.StatusExecucao -ceq 'parcial' -and $Global:Estado.Pct -eq 70 -and $script:records[0].Status -ceq 'parcial' -and -not $script:records[0].Ok) 'partial result retains progress and history'
Reset-Fixture; Invoke-Dispatch; Finish-Fixture
Assert-True ($Global:Estado.StatusExecucao -ceq 'sucesso' -and $Global:Estado.Pct -eq 100 -and $Global:Estado.Resultado.saude -eq 40 -and $script:records[0].Ok) 'successful execution is distinct from adverse health'
Reset-Fixture; Invoke-Dispatch; $script:historyFail=$true; Finish-Fixture
Assert-True ($Global:Estado.StatusExecucao -ceq 'parcial' -and $Global:Estado.Pct -lt 100 -and $script:records.Count -eq 0 -and @($script:logs | Where-Object { $_ -match 'Falha ao registrar historico' }).Count -eq 1) 'history failure cannot publish success'
Reset-Fixture; $script:scenario='none'; Invoke-Dispatch; Finish-Fixture
Assert-True ($Global:Estado.StatusExecucao -ceq 'falha' -and $Global:Estado.Pct -lt 100) 'missing dispatch result fails'
Reset-Fixture; $Global:Estado.StatusExecucao='SUCESSO'; $Global:Estado.Resultado=@{saude=100}; Finish-Fixture
Assert-True ($Global:Estado.StatusExecucao -ceq 'falha' -and $null -eq $Global:Estado.Resultado) 'invalid terminal status rejected'
Reset-Fixture; Invoke-Dispatch; Finish-Fixture $false $false
Assert-True ($Global:Estado.StatusExecucao -ceq 'falha' -and $null -eq $Global:Estado.Resultado -and $script:records[0].Status -ceq 'falha') 'pipeline failure overrides provisional success'
Reset-Fixture; Invoke-Dispatch; Finish-Fixture $true $true
Assert-True ($Global:Estado.StatusExecucao -ceq 'parcial' -and $script:records[0].Status -ceq 'parcial' -and $Global:Estado.Pct -lt 100) 'nonterminating pipeline errors downgrade success'
Reset-Fixture; Invoke-Dispatch; $Global:Estado.Pct=100; $Global:Estado.Erro='provisional'; $snap=Get-Snapshot 0
Assert-True ($snap.rodando -and $null -eq $snap.statusExecucao -and $null -eq $snap.resultado -and $null -eq $snap.erro -and $snap.pct -eq 99) 'active snapshot hides terminal fields and clamps progress'
Reset-Fixture; Invoke-Dispatch; Finish-Fixture; $Global:Estado.Fim=$Global:Estado.Inicio.AddSeconds(6); $snap=Get-Snapshot 0
Assert-True ($snap.segundos -eq 6 -and -not $snap.rodando -and -not $snap.cancelando -and $snap.pct -eq 100 -and $snap.fase -ceq '' -and $snap.detalhe -ceq '') 'terminal time frozen and execution indicators cleared'
function New-FakePipeline([bool]$fail=$false) {
    $p=[pscustomobject]@{HadErrors=$false;Fail=$fail;Calls=0;Disposed=$false}
    $p | Add-Member ScriptMethod EndInvoke { param($h) $this.Calls++; if ($this.Fail) { throw 'fixture EndInvoke failure' } }
    $p | Add-Member ScriptMethod Dispose { $this.Disposed=$true }
    return $p
}
Reset-Fixture; Invoke-Dispatch; $p=New-FakePipeline; $Script:Job=@{PS=$p;H=@{IsCompleted=$false}}; Finalizar-Job
$pending=$Global:Estado.Rodando -and $p.Calls -eq 0 -and $script:records.Count -eq 0
$Script:Job.H.IsCompleted=$true; Finalizar-Job; Finalizar-Job
Assert-True ($pending -and $p.Calls -eq 1 -and $p.Disposed -and $null -eq $Script:Job -and $script:records.Count -eq 1 -and $Global:Estado.StatusExecucao -ceq 'sucesso') 'EndInvoke barrier and one terminal publication'
Reset-Fixture; Invoke-Dispatch; $p=New-FakePipeline $true; $Script:Job=@{PS=$p;H=@{IsCompleted=$true}}; Finalizar-Job
Assert-True ($p.Disposed -and $null -eq $Script:Job -and $Global:Estado.StatusExecucao -ceq 'falha' -and $script:records[0].Status -ceq 'falha' -and -not $Global:Estado.Rodando) 'EndInvoke exception is final failure'
Reset-Fixture; Invoke-Dispatch; $Script:Job=@{H=@{IsCompleted=$false}}
Assert-True ((Get-SCCancelDecision $Global:Estado $Script:Job @{id=7;forcar=$false}) -eq 409) 'no new cancellation after worker stages outcome'
Assert-True ((Get-ResultadoExecucao 'inventario' @{itens=@()}) -ceq 'sucesso' -and (Get-ResultadoExecucao 'inventario' @{}) -ceq 'falha' -and (Get-ResultadoExecucao 'rede' @{testes=@()}) -ceq 'falha' -and (Get-ResultadoExecucao 'unknown' @{}) -ceq 'falha') 'empty known collection distinct from missing or unknown result'
Reset-Fixture; $Global:Estado.Tarefa='inicializacao'; $Global:Estado.StatusExecucao='sucesso'; $Global:Estado.Resultado=@{itens=@()}; Finish-Fixture
Assert-True ($script:records.Count -eq 0 -and $Global:Estado.StatusExecucao -ceq 'sucesso' -and $script:passed -eq 19) 'historical exemption preserved'
Write-Output 'FND-06C: 20 tests passed.'
