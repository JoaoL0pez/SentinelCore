# Isolated risk acknowledgements; no listener, runtime task or native command.
$ErrorActionPreference='Stop'
$names=@('Test-SCRiskConfirmation','Get-SCTaskRiskDecision','Test-FronteiraLocal','Test-AcessoLocal','Tratar-Requisicao','Test-TokenLocal','Test-FormatoTokenLocal')
foreach ($file in '01_base.ps1','07_servidor.ps1') {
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
    Write-Output ('PASS: {0:00}/16 {1}' -f $script:passed,$name)
}
function New-Request([string]$task,$ack=$null,$options=$null) {
    [pscustomobject]@{ tarefa=$task; opcoes=$options; confirmacaoRisco=$ack }
}
function New-Ack([string]$operation,$accepted=$true) {
    [pscustomobject]@{ operacao=$operation; aceito=$accepted }
}
$reads=@('diagnostico','analise','inicializacao','inventario')
$risks=@('corrigir','otimizar','inicializacao-alterar','rede','reparo','atualizacoes-buscar','atualizacoes-instalar','desfazer')
Assert-True (@($reads | Where-Object { (Get-SCTaskRiskDecision (New-Request $_)) -ne 200 }).Count -eq 0) 'four consultations require no acknowledgement'
Assert-True (@($risks | Where-Object { (Get-SCTaskRiskDecision (New-Request $_)) -ne 428 }).Count -eq 0) 'all eight risk tasks denied without acknowledgement'
Assert-True (@($risks | Where-Object { (Get-SCTaskRiskDecision (New-Request $_ (New-Ack $_))) -ne 200 }).Count -eq 0) 'explicit task acknowledgement accepted by guard only'
Assert-True ((Get-SCTaskRiskDecision (New-Request 'rede' $null ([pscustomobject]@{resetPilha=$false;limparDns=$false}))) -eq 428) 'network guard applies even to read options'
Assert-True ((Get-SCTaskRiskDecision (New-Request 'corrigir' (New-Ack 'corrigir' $false))) -eq 428) 'explicit refusal denied'
Assert-True ((Get-SCTaskRiskDecision (New-Request 'corrigir' (New-Ack 'corrigir' 'true'))) -eq 428 -and (Get-SCTaskRiskDecision (New-Request 'corrigir' (New-Ack 'corrigir' 1))) -eq 428) 'strings and integers are not consent'
Assert-True ((Get-SCTaskRiskDecision (New-Request 'rede' (New-Ack 'corrigir'))) -eq 428 -and (Get-SCTaskRiskDecision (New-Request 'rede' (New-Ack 'REDE'))) -eq 428) 'different operation or case denied'
Assert-True ((Get-SCTaskRiskDecision (New-Request 'rede' ([pscustomobject]@{operacao='rede';aceito=$true;extra=1}))) -eq 428 -and (Get-SCTaskRiskDecision (New-Request 'rede' ([pscustomobject]@{operacao='rede'}))) -eq 428 -and (Get-SCTaskRiskDecision (New-Request 'rede' $true)) -eq 428) 'closed acknowledgement shape'
Assert-True ((Get-SCTaskRiskDecision (New-Request 'unknown' (New-Ack 'unknown'))) -eq 400 -and (Get-SCTaskRiskDecision ([pscustomobject]@{tarefa=7})) -eq 400 -and (Get-SCTaskRiskDecision (New-Request 'Rede')) -eq 400 -and (Get-SCTaskRiskDecision $null) -eq 400) 'unknown and malformed task denied'
Assert-True ((Get-SCTaskRiskDecision (New-Request 'completa' (New-Ack 'completa'))) -eq 403 -and (Get-SCTaskRiskDecision (New-Request 'limpeza' (New-Ack 'limpeza'))) -eq 403 -and (Get-SCTaskRiskDecision (New-Request 'limpeza' $null ([pscustomobject]@{simular='true'}))) -eq 403) 'acknowledgement never enables blocked cleanup'
Assert-True ((Get-SCTaskRiskDecision (New-Request 'limpeza' $null ([pscustomobject]@{simular=$true}))) -eq 200 -and (Get-SCTaskRiskDecision (New-Request 'limpeza' $null ([pscustomobject]@{simular=$true;dism=$true}))) -eq 403) 'only explicit restricted audit admitted'
$Token='a'*64; $Porta=8765
$Global:SCTitulos=@{}; foreach($t in ($reads+$risks+@('limpeza','completa'))) { $Global:SCTitulos[$t]=$t }
$Global:Estado=@{Id=0}; $script:started=0; $script:aborts=0; $script:abortCode=0
function Iniciar-Tarefa($t,$o) { $script:started++; $Global:Estado.Id++; return $true }
function shutdown.exe { $script:aborts++; $global:LASTEXITCODE=$script:abortCode }
if ((Get-Command shutdown.exe -ErrorAction Stop).CommandType -ne 'Function') { throw 'Native command fixture not installed.' }
function Responder($ctx,$obj,[int]$status=200) { $script:last=$status; $script:response=$obj }
function Invoke-Fixture([string]$path,[string]$json,[string]$method='POST',[string]$header=$Token) {
    $stream=[IO.MemoryStream]::new([Text.Encoding]::UTF8.GetBytes($json))
    try {
        $ctx=[pscustomobject]@{ Request=[pscustomobject]@{ Url=[uri]('http://localhost:8765'+$path); RemoteEndPoint=[pscustomobject]@{ Address=[Net.IPAddress]::Loopback }; Headers=@{Host='localhost:8765';'X-Token'=$header}; QueryString=(New-Object Collections.Specialized.NameValueCollection); HttpMethod=$method; InputStream=$stream } }
        $script:last=0; $script:response=$null; Tratar-Requisicao $ctx; return $script:last
    } finally { $stream.Dispose() }
}
$payload='{"tarefa":"rede","opcoes":{"resetPilha":true},"confirmacaoRisco":{"operacao":"rede","aceito":true}}'
Assert-True ((Invoke-Fixture '/api/executar' $payload 'POST' '') -eq 403 -and (Invoke-Fixture '/api/executar' $payload 'GET') -eq 405 -and $script:started -eq 0) 'authentication and POST required before guard'
Assert-True ((Invoke-Fixture '/api/executar' '{"tarefa":"rede","opcoes":{"resetPilha":true}}') -eq 428 -and (Invoke-Fixture '/api/executar' '{"tarefa":"completa"}') -eq 403 -and $script:started -eq 0) 'denied routes never dispatch'
Assert-True ((Invoke-Fixture '/api/executar' $payload) -eq 200 -and (Invoke-Fixture '/api/executar' '{"tarefa":"diagnostico"}') -eq 200 -and $script:started -eq 2) 'only admitted requests reach fake dispatcher'
Assert-True ((Invoke-Fixture '/api/acao' '{"acao":"cancelar-reinicio"}') -eq 428 -and (Invoke-Fixture '/api/acao' '{"acao":"cancelar-reinicio","confirmacaoRisco":{"operacao":"rede","aceito":true}}') -eq 428 -and $script:aborts -eq 0) 'restart abort requires distinct acknowledgement'
$abort='{"acao":"cancelar-reinicio","confirmacaoRisco":{"operacao":"cancelar-reinicio","aceito":true}}'
$script:abortCode=1; $failed=(Invoke-Fixture '/api/acao' $abort) -eq 409
$script:abortCode=0
Assert-True ($failed -and (Invoke-Fixture '/api/acao' $abort) -eq 200 -and $script:aborts -eq 2 -and $script:passed -eq 15) 'fake native failure is not success'
Write-Output 'FND-06B: 16 tests passed.'
