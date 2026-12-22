# Isolated FND-06A tests; no listener, service or runtime task.
$ErrorActionPreference='Stop'
$names=@('Test-SCCancelavel','Get-SCCancelDecision','Test-FronteiraLocal','Test-AcessoLocal','Tratar-Requisicao','Get-Snapshot')
foreach ($file in '01_base.ps1','07_servidor.ps1') {
    $tokens=$null; $errors=$null
    $ast=[System.Management.Automation.Language.Parser]::ParseFile((Join-Path $PSScriptRoot "..\src\$file"),[ref]$tokens,[ref]$errors)
    if ($errors.Count) { throw "Cannot parse $file" }
    foreach ($name in ($names + @('Test-TokenLocal','Test-FormatoTokenLocal'))) {
        $node=$ast.Find({param($n) $n -is [System.Management.Automation.Language.FunctionDefinitionAst] -and $n.Name -eq $name},$true)
        if ($node) { . ([scriptblock]::Create($node.Extent.Text)) }
    }
}
$script:passed=0
function Assert-True($ok,[string]$name) {
    if (-not $ok) { throw "FAIL: $name" }
    $script:passed++
    Write-Output ('PASS: {0:00}/14 {1}' -f $script:passed,$name)
}
$Global:Estado=@{ Id=7; Rodando=$true; Tarefa='diagnostico'; Cancelar=$false }
$Script:Job=@{ H=@{ IsCompleted=$false } }
$body=@{ id=7; forcar=$false }
Assert-True ((Get-SCCancelDecision $Global:Estado $Script:Job $body) -eq 200 -and -not $Global:Estado.Cancelar) 'valid request decision is read only'
Assert-True ((Get-SCCancelDecision $Global:Estado $Script:Job @{id=7;forcar=$true}) -eq 400) 'forced request denied'
Assert-True ((Get-SCCancelDecision $Global:Estado $Script:Job @{id=7}) -eq 400 -and (Get-SCCancelDecision $Global:Estado $Script:Job @{id=7;forcar='false'}) -eq 400) 'explicit boolean required'
Assert-True ((Get-SCCancelDecision $Global:Estado $Script:Job @{id='7';forcar=$false}) -eq 400 -and (Get-SCCancelDecision $Global:Estado $Script:Job @{id=7.0;forcar=$false}) -eq 400) 'numeric integer ID required'
Assert-True ((Get-SCCancelDecision $Global:Estado $Script:Job @{id=8;forcar=$false}) -eq 409) 'stale or wrong ID denied'
$Global:Estado.Rodando=$false
Assert-True ((Get-SCCancelDecision $Global:Estado $Script:Job $body) -eq 409) 'idle state denied'
$Global:Estado.Rodando=$true
Assert-True ((Get-SCCancelDecision $Global:Estado $null $body) -eq 409) 'missing job denied'
$Script:Job.H.IsCompleted=$true
Assert-True ((Get-SCCancelDecision $Global:Estado $Script:Job $body) -eq 409) 'completed job denied'
$Script:Job.H.IsCompleted=$false
$blocked=@('corrigir','limpeza','otimizar','inicializacao-alterar','rede','reparo','atualizacoes-buscar','atualizacoes-instalar','completa','desfazer','unknown','')
$allDenied=$true
foreach ($name in $blocked) { $Global:Estado.Tarefa=$name; if ((Get-SCCancelDecision $Global:Estado $Script:Job $body) -ne 409) { $allDenied=$false } }
Assert-True $allDenied 'protected and unknown tasks denied'
$allAllowed=$true
foreach ($name in 'diagnostico','analise','inicializacao','inventario') { $Global:Estado.Tarefa=$name; if ((Get-SCCancelDecision $Global:Estado $Script:Job $body) -ne 200) { $allAllowed=$false } }
Assert-True $allAllowed 'only four classified consultations allowed'
$Token='a'*64; $Porta=8765; $Script:Sair=$false
function Finalizar-Job { }
function Responder($ctx,$obj,[int]$status=200) { $script:last=$status; $script:response=$obj }
function Invoke-Fixture([string]$path,[string]$json) {
    $stream=[IO.MemoryStream]::new([Text.Encoding]::UTF8.GetBytes($json))
    try {
        $ctx=[pscustomobject]@{ Request=[pscustomobject]@{ Url=[uri]('http://localhost:8765'+$path); RemoteEndPoint=[pscustomobject]@{ Address=[Net.IPAddress]::Loopback }; Headers=@{Host='localhost:8765';'X-Token'=$Token}; QueryString=(New-Object Collections.Specialized.NameValueCollection); HttpMethod='POST'; InputStream=$stream } }
        $script:last=0; $script:response=$null; Tratar-Requisicao $ctx; return $script:last
    } finally { $stream.Dispose() }
}
$Global:Estado.Tarefa='diagnostico'
Assert-True ((Invoke-Fixture '/api/cancelar' '{"id":7,"forcar":true}') -eq 400 -and -not $Global:Estado.Cancelar) 'forced route has no mutation'
Assert-True ((Invoke-Fixture '/api/cancelar' '{"id":7,"forcar":false}') -eq 200 -and $Global:Estado.Cancelar -and $script:response.solicitado -and $script:response.id -eq 7 -and $Global:Estado.Rodando) 'route acknowledges request not completion'
Assert-True ((Invoke-Fixture '/api/cancelar' '{"id":7,"forcar":false}') -eq 200 -and $Global:Estado.Cancelar -and $Global:Estado.Rodando) 'repeated request is idempotent'
$busy=(Invoke-Fixture '/api/acao' '{"acao":"encerrar"}') -eq 409 -and -not $Script:Sair
$Global:Estado.Rodando=$false; $Script:Job=$null
Assert-True ($busy -and (Invoke-Fixture '/api/acao' '{"acao":"encerrar"}') -eq 200 -and $Script:Sair -and $script:passed -eq 13) 'close denied while busy and allowed when idle'
Write-Output 'FND-06A: 14 tests passed.'
