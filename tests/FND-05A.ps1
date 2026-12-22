# Only load selected function definitions. All filesystem operations are in a disposable fixture.
$ErrorActionPreference = 'Stop'
foreach ($module in @(@{ File='04_limpeza_otimizacao.ps1'; Names=@('Get-EstadoPastaAuditoria','Test-EvidenciaLimpeza','Get-AuditoriaPastaLimpeza','Limpeza') }, @{ File='05_rede_reparo_updates.ps1'; Names=@('ManutencaoCompleta') }, @{ File='06_tarefas.ps1'; Names=@('Get-ResultadoExecucao') })) {
    $tokens=$null; $errors=$null
    $ast=[System.Management.Automation.Language.Parser]::ParseFile((Join-Path $PSScriptRoot ('..\src\'+$module.File)),[ref]$tokens,[ref]$errors)
    if ($errors.Count) { throw 'Module parser error' }
    foreach ($name in $module.Names) {
        $node=$ast.Find({param($n) $n -is [System.Management.Automation.Language.FunctionDefinitionAst] -and $n.Name -eq $name},$true)
        if (-not $node) { throw "Missing function: $name" }
        . ([scriptblock]::Create($node.Extent.Text))
    }
}
$script:count=0; $script:cancel=$false; $script:unexpected=0
function Assert-True($condition,[string]$name) { if (-not $condition) { throw "FAIL: $name" }; $script:count++; Write-Host ('PASS: {0:00}/12 {1}' -f $script:count,$name) }
function Test-Throws([scriptblock]$action) { try { & $action | Out-Null; return $false } catch { return $true } }
function Checar-Cancelamento { if ($script:cancel) { throw 'fixture cancellation' } }
function Log { $script:unexpected++; throw 'Unexpected real audit or maintenance' }
function Etapa { $script:unexpected++; throw 'Unexpected real audit or maintenance' }
function Add-FixtureFile([string]$path,[int]$size,[datetime]$stamp) { [IO.File]::WriteAllBytes($path,(New-Object byte[] $size)); [IO.File]::SetLastWriteTimeUtc($path,$stamp) }
$base=Join-Path ([IO.Path]::GetTempPath()) ('sc-audit-test-'+[guid]::NewGuid().ToString('N'))
$root=Join-Path $base 'scope'; $outside=Join-Path $base 'outside'; $link=Join-Path $root 'junction'; $empty=Join-Path $base 'empty'; $logs=Join-Path $root 'Logs'; $nested=Join-Path $root 'nested'
$cutoff=[datetime]::UtcNow.AddDays(-1); $old=$cutoff.AddDays(-1); $recent=$cutoff.AddHours(1)
try {
    foreach ($dir in @($root,$outside,$empty,$logs,$nested)) { [void][IO.Directory]::CreateDirectory($dir) }
    $a=Get-AuditoriaPastaLimpeza (Join-Path $base 'missing') $cutoff
    Assert-True ($a.Estado -eq 'ausente' -and $a.Bytes -eq 0) 'missing distinct from unavailable'
    $a=Get-AuditoriaPastaLimpeza '\\invalid\share\temp' $cutoff
    Assert-True ($a.Estado -eq 'bloqueada' -and $null -eq $a.Bytes) 'nonlocal root denied without network access'
    $a=Get-AuditoriaPastaLimpeza $empty $cutoff
    Assert-True ($a.Estado -eq 'ok' -and $a.Bytes -eq 0 -and $a.Arquivos -eq 0) 'known empty root'
    Add-FixtureFile (Join-Path $root 'old.tmp') 17 $old
    Add-FixtureFile (Join-Path $root 'recent.tmp') 23 $recent
    Add-FixtureFile (Join-Path $nested 'older.tmp') 13 $old
    Add-FixtureFile (Join-Path $root 'trace.log') 31 $old
    Add-FixtureFile (Join-Path $logs 'trace.txt') 43 $old
    Add-FixtureFile (Join-Path $outside 'outside.tmp') 53 $old
    $a=Get-AuditoriaPastaLimpeza $root $cutoff
    Assert-True ($a.Estado -eq 'ok' -and $a.Bytes -eq 30 -and $a.Arquivos -eq 2) 'age cutoff and nested files'
    Assert-True ($a.Evidencias -eq 2 -and [IO.File]::Exists((Join-Path $logs 'trace.txt')) -and [IO.File]::Exists((Join-Path $root 'trace.log'))) 'evidence excluded and retained'
    $a=Get-AuditoriaPastaLimpeza $root $cutoff 1
    Assert-True ($a.Estado -eq 'parcial' -and $a.Limite -and $a.Visitados -eq 1) 'bounded entry count'
    $a=Get-AuditoriaPastaLimpeza $root $cutoff 10000 0
    Assert-True ($a.Estado -eq 'parcial' -and $a.Limite -and $a.Bytes -eq 17) 'bounded depth'
    New-Item -ItemType Junction -Path $link -Value $outside -ErrorAction Stop | Out-Null
    $a=Get-AuditoriaPastaLimpeza $root $cutoff
    Assert-True ($a.Estado -eq 'parcial' -and $a.Reparse -eq 1 -and $a.Bytes -eq 30) 'junction not followed'
    [void][IO.Directory]::CreateDirectory((Join-Path $outside 'child'))
    $a=Get-AuditoriaPastaLimpeza (Join-Path $link 'child') $cutoff
    Assert-True ($a.Estado -eq 'bloqueada' -and $null -eq $a.Bytes) 'junction ancestor denied'
    $script:cancel=$true
    Assert-True (Test-Throws { Get-AuditoriaPastaLimpeza $root $cutoff }) 'cancel before enumeration'
    $script:cancel=$false
    Assert-True ((Test-Throws { Limpeza $null }) -and (Test-Throws { Limpeza ([pscustomobject]@{simular=$false}) }) -and (Test-Throws { Limpeza ([pscustomobject]@{simular='true'}) }) -and (Test-Throws { Limpeza ([pscustomobject]@{simular=$true;lixeira=$true}) }) -and (Test-Throws { ManutencaoCompleta $null }) -and $script:unexpected -eq 0) 'destructive and compound requests blocked'
    $complete=@{simulacao=$true;excluidos=0;cobertura='completa'}; $partial=@{simulacao=$true;excluidos=0;cobertura='parcial'}; $unknown=@{simulacao=$true;excluidos=0;cobertura='indisponivel'}
    Assert-True ((Get-ResultadoExecucao 'limpeza' $complete) -eq 'sucesso' -and (Get-ResultadoExecucao 'limpeza' $partial) -eq 'parcial' -and (Get-ResultadoExecucao 'limpeza' $unknown) -eq 'falha' -and (Get-ResultadoExecucao 'limpeza' @{simulacao=$true;cobertura='completa'}) -eq 'falha' -and ([IO.File]::ReadAllBytes((Join-Path $root 'old.tmp')).Length -eq 17) -and ([IO.File]::ReadAllBytes((Join-Path $outside 'outside.tmp')).Length -eq 53)) 'coverage and fixture preservation'
    Write-Host 'FND-05A: 12 tests passed.'
} finally {
    $script:cancel=$false
    # Remove only the junction itself before recursively removing the isolated fixture.
    if ([IO.Directory]::Exists($link)) { [IO.Directory]::Delete($link,$false) }
    if ([IO.Directory]::Exists($base)) { [IO.Directory]::Delete($base,$true) }
}
