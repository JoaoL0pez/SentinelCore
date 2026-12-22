# Filesystem fixtures; never invoke a real native command or registry provider.
$ErrorActionPreference = 'Stop'
$names = @('ConvertTo-PlanoGuid','Get-PlanoAtivo','Get-BackupPlanoEstado','Assert-BackupPlanoInalterado','Salvar-BackupPlano','Set-PlanoSeguro','Novo-PontoRestauracao','Executar-Correcoes','Otimizar')
foreach ($file in '01_base.ps1','03_analise.ps1','04_limpeza_otimizacao.ps1') {
    $tokens = $null; $errors = $null
    $ast = [System.Management.Automation.Language.Parser]::ParseFile((Join-Path (Join-Path $PSScriptRoot '..\src') $file),[ref]$tokens,[ref]$errors)
    if ($errors.Count) { throw "Cannot parse $file" }
    foreach ($name in $names) {
        $node = $ast.Find({ param($n) $n -is [System.Management.Automation.Language.FunctionDefinitionAst] -and $n.Name -eq $name },$true)
        if ($node) { . ([scriptblock]::Create($node.Extent.Text)) }
    }
}
function Log($msg,$nivel) { }
function Etapa($msg,$pct) { }
function Opt($o,$nome,$padrao) { if ($o.ContainsKey($nome)) { return $o[$nome] }; return $false }
function Test-Notebook { return $false }
function Assert-True($condition,$name) { if (-not $condition) { throw "FAIL: $name" }; Write-Host "PASS: $name" }
function Assert-Throws([scriptblock]$action,$name) {
    $failed = $false
    try { & $action | Out-Null } catch { $failed = $true }
    Assert-True $failed $name
}
function powercfg.exe { throw 'Real native invocation forbidden' }
function powercfg { throw 'Real native invocation forbidden' }
function Set-RegSeguro { throw 'Real registry invocation forbidden' }
function Optimize-Volume { throw 'Real optimization forbidden' }
function Enable-ComputerRestore { $script:enabled++; throw 'Implicit enabling forbidden' }
function Checkpoint-Computer { [CmdletBinding()] param($Description,$RestorePointType); $script:checkpoints++; Write-Error 'Fixture policy prevents checkpoint' }
function Executar-Nativo($exe,$argumentos) {
    if ($exe -ne 'powercfg.exe') { throw 'Unexpected executable' }
    switch ($argumentos[0]) {
        '/getactivescheme' {
            $script:queries++
            if ($script:queryCode -ne 0) { return $script:queryCode }
            if ($script:changeAt -eq $script:queries) { $script:active = $script:other }
            $Global:SC.UltimaSaida = @($(if ($script:ambiguous) { "GUID $script:active $script:other" } else { "GUID $script:active (Fixture)" }))
            return 0
        }
        '/setactive' {
            $script:sets++
            if (-not [IO.File]::Exists($Global:SCPlanoFile)) { throw 'No backup before change' }
            if ($script:setCode -eq 0 -and -not $script:ignoreSet) { $script:active = $argumentos[1] }
            return $script:setCode
        }
        default { throw 'Unexpected native action' }
    }
}
$dir = Join-Path ([IO.Path]::GetTempPath()) ('sc-plan-test-' + [guid]::NewGuid().ToString('N'))
[void][IO.Directory]::CreateDirectory($dir)
$Global:SCPlanoFile = Join-Path $dir 'plano_energia.txt'
$Global:SC = @{}
$script:original = '381b4222-f694-41f0-9685-ff5bb260df2e'
$script:target = '8c5e7fda-e8bf-4a96-9a85-a6e23a8c635c'
$script:other = 'a1841308-3541-4fab-bc81-f71556f20b4a'
function Reset-Fixture {
    if ([IO.File]::Exists($Global:SCPlanoFile)) { [IO.File]::Delete($Global:SCPlanoFile) }
    $script:active = $script:original; $script:sets = 0; $script:queries = 0
    $script:queryCode = 0; $script:setCode = 0; $script:ignoreSet = $false; $script:ambiguous = $false; $script:changeAt = -1
}
try {
    $ErrorActionPreference = 'SilentlyContinue'
    Reset-Fixture
    Assert-True (-not (Get-BackupPlanoEstado).Existe) 'absent backup distinguished'
    Set-PlanoSeguro $script:target
    Assert-True ($script:sets -eq 1 -and $script:active -eq $script:target -and (Get-BackupPlanoEstado).Guid -eq $script:original) 'first backup before verified change'
    Set-PlanoSeguro $script:other
    Assert-True ($script:sets -eq 2 -and (Get-BackupPlanoEstado).Guid -eq $script:original) 'original preserved on later change'
    Reset-Fixture
    Set-PlanoSeguro $script:original
    Assert-True ($script:sets -eq 0 -and -not [IO.File]::Exists($Global:SCPlanoFile)) 'already active does not mutate or create backup'
    Assert-Throws { Set-PlanoSeguro 'bad-guid' } 'invalid target rejected'
    [IO.File]::WriteAllText($Global:SCPlanoFile,'corrupt')
    Assert-Throws { Set-PlanoSeguro $script:target } 'invalid existing backup blocks operation'
    Assert-True ($script:sets -eq 0 -and [IO.File]::ReadAllText($Global:SCPlanoFile) -eq 'corrupt') 'invalid backup preserved'
    Reset-Fixture; $script:queryCode = 1
    Assert-Throws { Set-PlanoSeguro $script:target } 'native query failure blocks operation'
    Reset-Fixture; $script:ambiguous = $true
    Assert-Throws { Set-PlanoSeguro $script:target } 'ambiguous active GUID rejected'
    Reset-Fixture
    $before = Get-BackupPlanoEstado
    [IO.File]::WriteAllText($Global:SCPlanoFile,$script:other)
    Assert-Throws { Salvar-BackupPlano $before $script:original } 'stale snapshot rejected'
    $lock = [IO.File]::Open($Global:SCPlanoFile,[IO.FileMode]::Open,[IO.FileAccess]::ReadWrite,[IO.FileShare]::None)
    try { Assert-Throws { Set-PlanoSeguro $script:target } 'locked backup blocks mutation' } finally { $lock.Dispose() }
    Reset-Fixture; $script:changeAt = 2
    Assert-Throws { Set-PlanoSeguro $script:target } 'active plan changed before mutation'
    Reset-Fixture; $script:setCode = 5
    Assert-Throws { Set-PlanoSeguro $script:target } 'native set failure reported'
    Assert-True ($script:sets -eq 1 -and (Get-BackupPlanoEstado).Guid -eq $script:original -and [IO.Directory]::GetFiles($dir,'*.tmp').Length -eq 0) 'backup retained after native failure'
    Reset-Fixture; $script:ignoreSet = $true
    Assert-Throws { Set-PlanoSeguro $script:target } 'unconfirmed activation rejected'
    Reset-Fixture; [IO.File]::WriteAllText($Global:SCPlanoFile,'corrupt')
    $script:active = $script:other
    $Global:SC.Correcoes = @([pscustomobject]@{Id=1;Descricao='fixture';Tipo='plano-equilibrado';Param='';Reinicia=$false})
    $r = Executar-Correcoes @{ids=@(1)}
    $otFailed = $false
    try { Otimizar @{planoEnergia=$true} | Out-Null } catch { $otFailed = $true }
    $script:enabled = 0; $script:checkpoints = 0
    $point = Novo-PontoRestauracao
    Assert-True ($r.correcoes[0].Ok -eq $false -and $otFailed -and $script:sets -eq 0 -and -not $point -and $script:checkpoints -eq 1 -and $script:enabled -eq 0 -and $ErrorActionPreference -eq 'SilentlyContinue') 'both callers block unsafe change and checkpoint respects policy'
    Write-Host 'FND-03B: 16 tests passed.'
} finally {
    $ErrorActionPreference = 'Stop'
    [IO.Directory]::Delete($dir,$true)
}
