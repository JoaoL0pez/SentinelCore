# Isolated filesystem fixtures and registry/native mocks. Never modifies Windows.
$ErrorActionPreference = 'Stop'
$names = @('Get-IdentidadeCaminhoRegistro','Resolve-CaminhoRegistro','Assert-NomeValorRegistro','ConvertTo-ValorRegistro','Assert-BackupRegistroSemAmbiguidade','ConvertFrom-BackupRegistro','Get-BackupEstado','Assert-BackupRegistroInalterado','Salvar-BackupRegistro','ConvertTo-PlanoGuid','Get-BackupPlanoEstado','Assert-BackupPlanoInalterado','Test-RegistroRestaurado','Restaurar-ValorRegistro','Restaurar-PlanoOriginal','Arquivar-BackupRestaurado','Desfazer','Get-ResultadoExecucao','Resumo-Tarefa')
foreach ($file in '01_base.ps1','05_rede_reparo_updates.ps1','06_tarefas.ps1') {
    $tokens=$null; $errors=$null
    $ast=[System.Management.Automation.Language.Parser]::ParseFile((Join-Path (Join-Path $PSScriptRoot '..\src') $file),[ref]$tokens,[ref]$errors)
    if ($errors.Count) { throw "Cannot parse $file" }
    foreach ($name in $names) {
        $node=$ast.Find({param($n) $n -is [System.Management.Automation.Language.FunctionDefinitionAst] -and $n.Name -eq $name},$true)
        if ($node) { . ([scriptblock]::Create($node.Extent.Text)) }
    }
}
foreach ($name in $names) { if (-not (Get-Command $name -CommandType Function -ErrorAction Stop)) { throw "Missing $name" } }
$script:passedNames = [System.Collections.Generic.List[string]]::new()
function Assert-True($condition,$name) {
    if (-not $condition) { throw "FAIL: $name" }
    if ($script:passedNames.Contains($name)) { throw "Duplicate assertion: $name" }
    $script:passedNames.Add($name)
}
function Assert-Throws([scriptblock]$action,$name) { $failed=$false; try { & $action | Out-Null } catch { $failed=$true }; Assert-True $failed $name }
function Log($msg,$nivel) { }
function Etapa($msg,$pct) { }
function Checar-Cancelamento { }
function Get-PerfilRegistroSid { throw 'Interactive identity not authorized in fixture' }
$script:path='HKLM:\Software\Fixture'
$script:fixtureOriginalPlanGuid='381b4222-f694-41f0-9685-ff5bb260df2e'
$script:other='8c5e7fda-e8bf-4a96-9a85-a6e23a8c635c'
$script:values=@{}; $script:types=@{}
$script:key=[pscustomobject]@{}
$script:key | Add-Member ScriptMethod GetValueNames { return @($script:values.Keys) }
$script:key | Add-Member ScriptMethod GetValueKind { param($n) return $script:types[$n] }
$script:key | Add-Member ScriptMethod GetValue { param($n,$default,$options) if ($options -ne [Microsoft.Win32.RegistryValueOptions]::DoNotExpandEnvironmentNames) { throw 'Raw read required' }; if ($script:values[$n] -is [array]) { return ,$script:values[$n] }; return $script:values[$n] }
function Test-Path { [CmdletBinding()] param($LiteralPath); if ($LiteralPath -ne $script:path) { throw 'Unexpected Test-Path' }; return $script:keyExists }
function Get-Item { [CmdletBinding()] param($LiteralPath,[switch]$Force); if ($LiteralPath -eq $script:path) { if (-not $script:keyExists) { throw 'Missing key' }; return $script:key }; Microsoft.PowerShell.Management\Get-Item -LiteralPath $LiteralPath -Force:$Force -ErrorAction Stop }
function New-Item { [CmdletBinding()] param($Path,[switch]$Force); if ($Path -ne $script:path) { throw 'Unexpected registry path' }; $script:keyExists=$true; $script:writes++ }
function New-ItemProperty { [CmdletBinding()] param($LiteralPath,$Name,$Value,$PropertyType,[switch]$Force); if ($LiteralPath -ne $script:path) { throw 'Unexpected registry path' }; $script:writes++; if ($Name -eq $script:failName) { throw 'Simulated write failure' }; if ($Name -ne $script:noEffectName) { $script:values[$Name]=$Value; $script:types[$Name]=$PropertyType } }
function Remove-ItemProperty { [CmdletBinding()] param($LiteralPath,$Name,[switch]$Force); if ($LiteralPath -ne $script:path) { throw 'Unexpected registry path' }; $script:writes++; if ($Name -eq $script:failName) { throw 'Simulated removal failure' }; if ($Name -ne $script:noEffectName) { $script:values.Remove($Name); $script:types.Remove($Name) } }
function Get-PlanoAtivo { if ($script:queryFail) { throw 'Simulated query failure' }; return $script:active }
function Executar-Nativo($exe,$argv) { if ($exe -ne 'powercfg.exe' -or $argv[0] -ne '/setactive') { throw 'Unexpected native command' }; $script:powerWrites++; if ($script:nativeCode -eq 0 -and -not $script:powerNoEffect) { $script:active=$argv[1] }; return $script:nativeCode }
function powercfg { throw 'Unexpected direct native call' }
function powercfg.exe { throw 'Unexpected direct native call' }
$dir=Join-Path ([IO.Path]::GetTempPath()) ('sc-restore-test-'+[guid]::NewGuid().ToString('N'))
[void][IO.Directory]::CreateDirectory($dir)
$Global:SCBackupFile=Join-Path $dir 'registro.json'; $Global:SCPlanoFile=Join-Path $dir 'plano_energia.txt'
function Entry($name,$type,$value,[bool]$existed=$true) { [pscustomobject]@{Schema=2;Path=$script:path;Name=$name;Existed=$existed;Type=$type;Value=$value;Data='fixture'} }
function Reset-Fixture { foreach ($p in $Global:SCBackupFile,$Global:SCPlanoFile) { if ([IO.File]::Exists($p)) { [IO.File]::Delete($p) } }; $script:values=@{}; $script:types=@{}; $script:keyExists=$true; $script:writes=0; $script:powerWrites=0; $script:failName=''; $script:noEffectName=''; $script:active=$script:other; $script:nativeCode=0; $script:queryFail=$false; $script:powerNoEffect=$false }
function Save-Fixture([object[]]$entries,[switch]$Power) {
    if ($Power) {
        # Validate the fixture before publishing either backup; never hide a bad fixture.
        $fixtureGuid = ConvertTo-PlanoGuid $script:fixtureOriginalPlanGuid
    }
    Salvar-BackupRegistro (Get-BackupEstado) $entries
    if ($Power) { [IO.File]::WriteAllText($Global:SCPlanoFile,$fixtureGuid) }
}
try {
    # Harness errors must terminate. Test the production caller preference separately.
    Reset-Fixture
    $r=Desfazer $null
    Assert-True ((Get-ResultadoExecucao 'desfazer' $r) -eq 'sucesso' -and $r.itens.Count -eq 0 -and $script:writes -eq 0) 'explicit empty restore is no-op'
    $a=Entry 'A' 'DWord' 42; $b=Entry 'B' 'ExpandString' '%TEMP%\Fixture'; $c=Entry 'C' $null $null $false
    Save-Fixture @($a,$b,$c) -Power
    $script:values['C']='remove'; $script:types['C']='String'
    $r=Desfazer $null
    Assert-True ($r.restaurados -eq 3 -and $r.planoRestaurado -and $r.persistenciaOk -and (Get-ResultadoExecucao 'desfazer' $r) -eq 'sucesso') 'complete verified restoration'
    Assert-True ($script:values['A'] -eq 42 -and $script:values['B'] -ceq '%TEMP%\Fixture' -and -not $script:values.ContainsKey('C')) 'raw values and original absence restored'
    Assert-True (-not [IO.File]::Exists($Global:SCBackupFile) -and -not [IO.File]::Exists($Global:SCPlanoFile) -and [IO.Directory]::GetFiles($dir,'*_restaurado_*').Count -eq 2) 'both originals archived not deleted'
    Reset-Fixture; Save-Fixture @($a,$b) -Power; $script:failName='B'
    $r=Desfazer $null
    Assert-True ($r.restaurados -eq 1 -and $r.falhas -eq 1 -and $r.planoRestaurado -and (Get-ResultadoExecucao 'desfazer' $r) -eq 'parcial') 'mixed restore classified partial'
    Assert-True ((Get-BackupEstado).Itens.Count -eq 1 -and (Get-BackupEstado).Itens[0].Name -eq 'B') 'only failed registry entry remains'
    $script:failName=''; $r=Desfazer $null
    Assert-True ($r.restaurados -eq 1 -and (Get-ResultadoExecucao 'desfazer' $r) -eq 'sucesso' -and -not [IO.File]::Exists($Global:SCBackupFile)) 'retry restores remaining entry'
    Reset-Fixture; Save-Fixture @($a); $script:noEffectName='A'; $registryBackupOriginalText=(Get-BackupEstado).Texto
    $r=Desfazer $null
    Assert-True ((Get-ResultadoExecucao 'desfazer' $r) -eq 'falha' -and $r.falhas -eq 1 -and (Get-BackupEstado).Texto -ceq $registryBackupOriginalText) 'unconfirmed registry write retains backup'
    Reset-Fixture; Save-Fixture @($c); $script:keyExists=$false; $r=Desfazer $null
    Assert-True ($r.restaurados -eq 1 -and $script:writes -eq 0) 'missing original value and key is idempotent'
    Reset-Fixture; Save-Fixture @($a); $script:values['A']=42; $script:types['A']='String'; $r=Desfazer $null
    Assert-True ($r.restaurados -eq 1 -and $script:writes -eq 1 -and $script:types['A'] -eq 'DWord') 'type mismatch corrected'
    Reset-Fixture; $bin=Entry 'Bin' 'Binary' @(0,255); $multi=Entry 'Multi' 'MultiString' @('a','B'); Save-Fixture @($bin,$multi)
    $r=Desfazer $null
    Assert-True ($r.restaurados -eq 2 -and $script:values['Bin'] -is [byte[]] -and $script:values['Multi'] -is [string[]]) 'typed arrays restored and verified'
    $script:values['Multi']=[string[]]@('a','b')
    Assert-True (-not (Test-RegistroRestaurado $multi $script:path)) 'array comparison is case sensitive'
    Reset-Fixture; Save-Fixture @($a) -Power; $script:nativeCode=1; $r=Desfazer $null
    Assert-True ($r.restaurados -eq 1 -and -not $r.planoRestaurado -and (Get-ResultadoExecucao 'desfazer' $r) -eq 'parcial' -and [IO.File]::Exists($Global:SCPlanoFile)) 'power failure retains original GUID'
    Reset-Fixture; Save-Fixture @() -Power; $script:powerNoEffect=$true; $r=Desfazer $null
    Assert-True ((Get-ResultadoExecucao 'desfazer' $r) -eq 'falha' -and [IO.File]::Exists($Global:SCPlanoFile)) 'native zero without activation is failure'
    Reset-Fixture; Save-Fixture @() -Power; $script:active=$script:fixtureOriginalPlanGuid; $r=Desfazer $null
    Assert-True ($r.planoRestaurado -and $script:powerWrites -eq 0 -and (Get-ResultadoExecucao 'desfazer' $r) -eq 'sucesso') 'already active plan verified without mutation'
    Reset-Fixture; Save-Fixture @($a); [IO.File]::WriteAllText($Global:SCPlanoFile,'invalid')
    Assert-Throws { Desfazer $null } 'invalid power backup blocks preflight'
    Assert-True ($script:writes -eq 0 -and $script:powerWrites -eq 0 -and [IO.File]::Exists($Global:SCBackupFile)) 'preflight leaves both backups intact'
    Reset-Fixture; Save-Fixture @($a,$b); $script:failName='B'; $registryBackupOriginalText=(Get-BackupEstado).Texto
    $lock=[IO.File]::Open($Global:SCBackupFile,[IO.FileMode]::Open,[IO.FileAccess]::Read,[IO.FileShare]::Read)
    try { $r=Desfazer $null } finally { $lock.Dispose() }
    Assert-True ($r.restaurados -eq 1 -and -not $r.persistenciaOk -and (Get-ResultadoExecucao 'desfazer' $r) -eq 'parcial') 'failed pending-set publication cannot claim success'
    Assert-True ((Get-BackupEstado).Texto -ceq $registryBackupOriginalText) 'failed pending-set publication preserves original'
    Reset-Fixture; Save-Fixture @($a); $registryBackupOriginalText=(Get-BackupEstado).Texto
    $lock=[IO.File]::Open($Global:SCBackupFile,[IO.FileMode]::Open,[IO.FileAccess]::Read,[IO.FileShare]::Read)
    try {
        $ErrorActionPreference = 'SilentlyContinue'
        $r=Desfazer $null
        $preferencePreserved = $ErrorActionPreference -eq 'SilentlyContinue'
    } finally { $ErrorActionPreference = 'Stop'; $lock.Dispose() }
    Assert-True ($r.restaurados -eq 1 -and -not $r.persistenciaOk -and (Get-ResultadoExecucao 'desfazer' $r) -eq 'parcial' -and (Get-BackupEstado).Texto -ceq $registryBackupOriginalText) 'failed archive retains backup and partial status'
    Assert-True ((Get-ResultadoExecucao 'desfazer' @{restaurados=1}) -eq 'falha' -and (Resumo-Tarefa 'desfazer' $r) -match 'revisar') 'invalid result rejected and history exposes persistence failure'
    Assert-True $preferencePreserved 'caller error preference preserved'
} catch {
    [Console]::Error.WriteLine($_.ToString())
    [Console]::Error.WriteLine("Assertions completed: $($script:passedNames.Count)/22")
    if ($script:passedNames.Count -gt 0) { [Console]::Error.WriteLine("Last passed: $($script:passedNames[$script:passedNames.Count-1])") }
    [Console]::Error.WriteLine($_.InvocationInfo.PositionMessage)
    exit 1
} finally { [IO.Directory]::Delete($dir,$true) }
if ($script:passedNames.Count -ne 22) {
    [Console]::Error.WriteLine("Unexpected test count: $($script:passedNames.Count)")
    exit 1
}
for ($i=0; $i -lt $script:passedNames.Count; $i++) {
    [Console]::WriteLine(('PASS: {0:D2}/22 {1}' -f ($i+1), $script:passedNames[$i]))
}
[Console]::WriteLine(('FND-03D: {0} tests passed.' -f $script:passedNames.Count))
exit 0
