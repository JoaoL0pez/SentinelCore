# Disposable history fixtures, no listener or machine maintenance.
$ErrorActionPreference='Stop'
$names=@('Get-SCHistoricoCount','Convert-SCHistoryExportRow','Get-SCHistoryExport','Test-FormatoTokenLocal','Test-TokenLocal','Test-FronteiraLocal','Test-AcessoLocal','Tratar-Requisicao')
foreach ($file in '01_base.ps1','06_tarefas.ps1','07_servidor.ps1') {
    $tokens=$null; $errors=$null
    $ast=[System.Management.Automation.Language.Parser]::ParseFile((Join-Path $PSScriptRoot "..\src\$file"),[ref]$tokens,[ref]$errors)
    if ($errors.Count) { throw "Cannot parse $file" }
    foreach ($name in $names) {
        $node=$ast.Find({param($n) $n -is [System.Management.Automation.Language.FunctionDefinitionAst] -and $n.Name -eq $name},$true)
        if ($node) { . ([scriptblock]::Create($node.Extent.Text)) }
    }
}
$Global:SCTitulos=@{diagnostico='Fixture'; inventario='Fixture inventory'}
$script:passed=0
function Assert-True($ok,[string]$name) {
    if (-not $ok) { throw "FAIL: $name" }
    $script:passed++; Write-Output ('PASS: {0:00}/12 {1}' -f $script:passed,$name)
}
function New-Row {
    [pscustomobject]@{schema=1; execucao_id=[guid]::NewGuid().ToString('D'); inicio_utc='2026-01-02T12:00:00.0000000Z'; fim_utc='2026-01-02T12:00:12.0000000Z'; relogio_recuou=$false; tarefa='diagnostico'; status='sucesso'; duracao=12; cancelamento_solicitado=$false; saude=88; saude_desconhecidos=0; saude_politica='agrupado-v1'; saude_nivel='critico'; metricas=[pscustomobject]@{criticos=1;avisos=0;desconhecidos=0;nao_aplicaveis=0;privado='fixture-secret'}; usuario='fixture-secret'; estacao='fixture-secret'; resumo='fixture-secret'; titulo='fixture-secret'}
}
$r=New-Row; $p=Convert-SCHistoryExportRow $r
Assert-True ($p.execucao_id -ceq $r.execucao_id -and $p.inicio_utc -ceq $r.inicio_utc -and $p.duracao -eq 12 -and $p.saude -eq 88 -and $p.metricas.avisos -eq 0 -and $p.saude_nivel -ceq 'critico') 'correlation UTC and typed aggregates'
Assert-True ((ConvertTo-Json -InputObject $p -Depth 6) -notmatch 'fixture-secret|usuario|estacao|resumo|titulo|privado') 'allowlist excludes free text and direct identifiers'
$r=New-Row; $r.schema='1'; $bad=$null -eq (Convert-SCHistoryExportRow $r); $r.schema=2
Assert-True ($bad -and $null -eq (Convert-SCHistoryExportRow $r)) 'wrong or unknown schema rejected'
$r=New-Row; $r.execucao_id='fixture-secret'; $bad=$null -eq (Convert-SCHistoryExportRow $r); $r=New-Row; $r.tarefa='Diagnostico'; $bad=$bad -and $null -eq (Convert-SCHistoryExportRow $r); $r=New-Row; $r.status=@('sucesso')
Assert-True ($bad -and $null -eq (Convert-SCHistoryExportRow $r)) 'invalid UUID task and status rejected'
$r=New-Row; $r.fim_utc='2026-02-30T12:00:12.0000000Z'; $bad=$null -eq (Convert-SCHistoryExportRow $r); $r=New-Row; $r.duracao=13
Assert-True ($bad -and $null -eq (Convert-SCHistoryExportRow $r)) 'invalid date or inconsistent duration rejected'
$r=New-Row; $r.fim_utc='2026-01-02T11:59:59.0000000Z'; $r.duracao=0; $r.relogio_recuou=$true; $p=Convert-SCHistoryExportRow $r
Assert-True ($p.relogio_recuou -and $p.duracao -eq 0) 'clock reversal preserved'
$r=New-Row; $r.saude=101; $r.metricas.avisos='0'; $r.metricas.criticos=-1; $p=Convert-SCHistoryExportRow $r
Assert-True ($null -eq $p.saude -and $null -eq $p.metricas.avisos -and $null -eq $p.metricas.criticos -and $p.metricas.desconhecidos -eq 0) 'invalid health and metrics remain unknown'
$r=New-Row; $r.status='cancelado'; $r.cancelamento_solicitado=$true; $p=Convert-SCHistoryExportRow $r; $r.status='falha'; $f=Convert-SCHistoryExportRow $r
Assert-True ($p.cancelamento_solicitado -and $null -eq $p.saude -and $null -eq $p.metricas.criticos -and $null -eq $f.saude) 'failed and cancelled rows never expose stale health'
$Global:SCHistDir=Join-Path ([IO.Path]::GetTempPath()) ('SC-FND08B-'+[guid]::NewGuid().ToString('N'))
try {
    New-Item -ItemType Directory -Path $Global:SCHistDir | Out-Null
    $p=Get-SCHistoryExport
    Assert-True ($p.exportados -eq 0 -and $p.linhas_lidas -eq 0 -and $p.itens.Count -eq 0) 'missing history empty with explicit counts'
    $path=Join-Path $Global:SCHistDir 'historico.jsonl'; $r=New-Row; $line=ConvertTo-Json -InputObject $r -Depth 6 -Compress
    Set-Content -LiteralPath $path -Value @('{"usuario":"fixture-secret"}','{invalid',$line,$line) -Encoding UTF8
    $before=[IO.File]::ReadAllBytes($path); $p=Get-SCHistoryExport; $after=[IO.File]::ReadAllBytes($path)
    Assert-True ($p.linhas_lidas -eq 4 -and $p.exportados -eq 1 -and $p.omitidos_legados -eq 1 -and $p.omitidos_invalidos -eq 1 -and $p.omitidos_duplicados -eq 1 -and $p.itens[0].execucao_id -ceq $r.execucao_id -and [Convert]::ToBase64String($before) -ceq [Convert]::ToBase64String($after)) 'mixed lines counted without rewriting history'
    Set-Content -LiteralPath $path -Value (@('{"usuario":"fixture-secret"}')*61 + @($line)) -Encoding UTF8
    $p=Get-SCHistoryExport
    Assert-True ($p.linhas_lidas -eq 60 -and $p.exportados -eq 1 -and $p.omitidos_legados -eq 59) 'bounded last 60 physical lines'
    $Token='a'*64; $Porta=8765
    function Responder($ctx,$obj,[int]$status=200) { $script:last=$status }
    function Enviar-Bytes($ctx,$bytes,$tipo,[int]$status=200,$anexo='') { $script:last=$status; $script:attachment=$anexo; $script:payload=[Text.Encoding]::UTF8.GetString($bytes) }
    function Invoke-Fixture($header,$method) {
        $ctx=[pscustomobject]@{ Request=[pscustomobject]@{ Url=[uri]'http://localhost:8765/api/historico/exportar'; RemoteEndPoint=[pscustomobject]@{Address=[Net.IPAddress]::Loopback}; Headers=@{Host='localhost:8765';'X-Token'=$header}; QueryString=(New-Object Collections.Specialized.NameValueCollection); HttpMethod=$method } }
        $script:last=0; Tratar-Requisicao $ctx; return $script:last
    }
    Assert-True ((Invoke-Fixture '' 'GET') -eq 403 -and (Invoke-Fixture $Token 'POST') -eq 405 -and (Invoke-Fixture $Token 'GET') -eq 200 -and $script:attachment -ceq 'historico-minimizado.json' -and $script:payload -notmatch 'fixture-secret' -and ($script:payload | ConvertFrom-Json).exportados -eq 1) 'authenticated GET only with fixed attachment and projected data'
} finally {
    if (Test-Path -LiteralPath $Global:SCHistDir) { Remove-Item -LiteralPath $Global:SCHistDir -Recurse -Force }
}
Write-Output 'FND-08B: 12 tests passed.'
