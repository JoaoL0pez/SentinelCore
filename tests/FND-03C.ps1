# Pure identity/type fixtures and mocked registry operations; no real registry writes.
$ErrorActionPreference = 'Stop'
$names = @('Confirmar-SidSessaoRegistro','Get-IdentidadeCaminhoRegistro','Resolve-CaminhoRegistro','Assert-NomeValorRegistro','ConvertTo-ValorRegistro','Assert-BackupRegistroSemAmbiguidade','ConvertFrom-BackupRegistro','Set-RegSeguro','Desfazer')
foreach ($file in '01_base.ps1','05_rede_reparo_updates.ps1') {
    $tokens=$null; $errors=$null
    $ast=[System.Management.Automation.Language.Parser]::ParseFile((Join-Path (Join-Path $PSScriptRoot '..\src') $file),[ref]$tokens,[ref]$errors)
    if ($errors.Count) { throw "Cannot parse $file" }
    foreach ($name in $names) {
        $node=$ast.Find({param($n) $n -is [System.Management.Automation.Language.FunctionDefinitionAst] -and $n.Name -eq $name},$true)
        if ($node) { . ([scriptblock]::Create($node.Extent.Text)) }
    }
}
$script:count=0
function Assert-True($condition,$name) { if (-not $condition) { throw "FAIL: $name" }; $script:count++; Write-Host "PASS: $name" }
function Assert-Throws([scriptblock]$action,$name) {
    $failed=$false; try { & $action | Out-Null } catch { $failed=$true }
    Assert-True $failed $name
}
$script:sid='S-1-5-21-100-200-300-1001'
$script:other='S-1-5-21-100-200-300-1002'
$script:resolved=$script:sid
$script:path="Registry::HKEY_USERS\$script:sid\Software\Fixture"
$script:reads=0; $script:writes=0; $script:saves=0; $script:identities=0; $script:changeAt=-1
$script:restoreStarts=0; $script:items=@(); $script:saved=$null; $script:kind='ExpandString'; $script:value='%TEMP%\Fixture'
function Get-PerfilRegistroSid { $script:identities++; if ($script:identities -eq $script:changeAt) { throw 'Identity changed' }; return $script:resolved }
function Get-BackupEstado { return @{ Existe=($script:items.Count -gt 0); Itens=$script:items } }
function Get-Backup { return $script:items }
function Salvar-BackupRegistro($Anterior,[object[]]$Itens) { $script:saves++; $script:saved=$Itens[-1]; $script:items=$Itens }
function Assert-BackupRegistroInalterado($Anterior) { }
function Log($msg,$nivel) { }
function Etapa($msg,$pct) { $script:restoreStarts++; throw 'Restore should have been blocked before changes' }
function Test-Path { [CmdletBinding()] param($LiteralPath); $script:reads++; if ($LiteralPath -ne $script:path -and $LiteralPath -ne 'HKLM:\Software\Fixture') { throw 'Unexpected registry path' }; return $true }
function Get-Item { [CmdletBinding()] param($LiteralPath); $script:reads++; if ($LiteralPath -ne $script:path -and $LiteralPath -ne 'HKLM:\Software\Fixture') { throw 'Unexpected registry path' }; return $script:key }
function New-Item { throw 'Unexpected registry key creation' }
function New-ItemProperty { [CmdletBinding()] param($LiteralPath,$Name,$Value,$PropertyType,[switch]$Force); if (-not $script:saved -or $LiteralPath -ne $script:saved.Path) { throw 'No matching backup' }; $script:writes++ }
function Remove-ItemProperty { throw 'Unexpected restore write' }
function powercfg { throw 'Unexpected power command' }
function Remove-Item { throw 'Unexpected file removal' }
function Move-Item { throw 'Unexpected file move' }
$script:key=[pscustomobject]@{}
$script:key | Add-Member ScriptMethod GetValueNames { return ,@('Fixture') }
$script:key | Add-Member ScriptMethod GetValueKind { param($Name); return $script:kind }
$script:key | Add-Member ScriptMethod GetValue { param($Name,$Default,$Options); if ($Options -ne [Microsoft.Win32.RegistryValueOptions]::DoNotExpandEnvironmentNames) { throw 'Original ExpandString not read literally' }; return ,$script:value }
function New-Fixture($Path,$Type,$Value,[switch]$Legacy) {
    $entry=[ordered]@{Path=$Path;Name='Fixture';Existed=$true;Value=$Value;Type=$Type;Data='fixture'}
    if (-not $Legacy) { $entry.Schema=2 }
    return [pscustomobject]$entry
}
function Read-Fixture($entry) { return @(ConvertFrom-BackupRegistro (ConvertTo-Json -InputObject @($entry) -Depth 5)) }
$ErrorActionPreference='SilentlyContinue'
Assert-True ((Confirmar-SidSessaoRegistro 1 $script:sid @($script:sid)) -eq $script:sid) 'same interactive identity accepted'
Assert-Throws { Confirmar-SidSessaoRegistro 1 $script:other @($script:sid) } 'alternate administrator rejected'
Assert-Throws { Confirmar-SidSessaoRegistro 0 $script:sid @($script:sid) } 'session zero rejected'
Assert-Throws { Confirmar-SidSessaoRegistro 1 $script:sid @() } 'missing shell rejected'
Assert-Throws { Confirmar-SidSessaoRegistro 1 $script:sid @($script:sid,$script:other) } 'ambiguous shell rejected'
Assert-True ((Resolve-CaminhoRegistro 'HKCU:\Software\Fixture') -eq $script:path) 'HKCU resolves to explicit SID'
Assert-Throws { Resolve-CaminhoRegistro "Registry::HKEY_USERS\$script:other\Software\Fixture" } 'another user hive rejected'
Assert-True ((Resolve-CaminhoRegistro 'HKLM:\Software\Fixture') -eq 'HKLM:\Software\Fixture') 'machine path independent of shell'
Assert-Throws { Resolve-CaminhoRegistro 'HKLM:\Software\..\Fixture' } 'relative registry path rejected'
Assert-Throws { Assert-NomeValorRegistro 'Fixture*' } 'wildcard value name rejected'
$d=ConvertTo-ValorRegistro 'DWord' 4344967345L
Assert-True ($d -is [int] -and $d -eq -1) 'DWORD high bits preserved'
$q=ConvertTo-ValorRegistro 'QWord' ([long]::MinValue)
Assert-True ($q -is [long] -and $q -eq [long]::MinValue) 'QWORD high bits preserved'
$b=ConvertTo-ValorRegistro 'Binary' @(0,255)
Assert-True ($b -is [byte[]] -and $b.Length -eq 2 -and $b[1] -eq 255) 'binary typed without flattening'
$empty=ConvertTo-ValorRegistro 'Binary' @()
Assert-True ($empty -is [byte[]] -and $empty.Length -eq 0) 'empty binary preserved'
$m=ConvertTo-ValorRegistro 'MultiString' @('one','')
Assert-True ($m -is [string[]] -and $m.Length -eq 2 -and $m[1] -ceq '') 'multi string typed without flattening'
Assert-Throws { ConvertTo-ValorRegistro 'DWord' '7' } 'numeric string rejected'
Assert-Throws { ConvertTo-ValorRegistro 'Binary' @(256) } 'invalid byte rejected'
Assert-Throws { ConvertTo-ValorRegistro 'MultiString' @(7) } 'invalid multi string rejected'
$raw=@(Read-Fixture (New-Fixture $script:path 'ExpandString' '%TEMP%\Fixture'))
Assert-True ($raw.Count -eq 1 -and $raw[0].Value -ceq '%TEMP%\Fixture') 'expand string survives JSON literally'
Assert-Throws { Read-Fixture (New-Fixture 'HKCU:\Software\Fixture' 'String' 'a') } 'schema two requires explicit user identity'
$legacy=@(Read-Fixture (New-Fixture 'HKCU:\Software\Fixture' 'String' 'a' -Legacy))
Assert-Throws { Assert-BackupRegistroSemAmbiguidade $legacy } 'legacy HKCU retained but blocked'
Assert-Throws { Assert-BackupRegistroSemAmbiguidade (Read-Fixture (New-Fixture 'HKLM:\Software\Fixture' 'ExpandString' 'expanded' -Legacy)) } 'legacy expand string blocked'
$script:items=$legacy; $before=$script:reads
Assert-Throws { Set-RegSeguro 'HKCU:\Software\Fixture' 'Fixture' 0 } 'legacy ambiguous backup prevents mutation'
Assert-True ($script:reads -eq $before -and $script:writes -eq 0 -and $script:saves -eq 0) 'no registry access after legacy rejection'
Assert-Throws { Desfazer $null } 'legacy restore blocked at preflight'
Assert-True ($script:restoreStarts -eq 0) 'legacy rejection precedes restore stage'
$script:items=@(); $script:identities=0; $script:changeAt=2
Assert-Throws { Set-RegSeguro 'HKCU:\Software\Fixture' 'Fixture' 0 } 'identity change before write blocks mutation'
Assert-True ($script:saves -eq 1 -and $script:writes -eq 0 -and $script:saved.Schema -eq 2 -and $script:saved.Path -eq $script:path -and $script:saved.Type -eq 'ExpandString' -and $script:saved.Value -ceq '%TEMP%\Fixture') 'backup preserves raw value and explicit SID'
$script:changeAt=-1
Set-RegSeguro 'HKCU:\Software\Fixture' 'Fixture' 0
Assert-True ($script:saves -eq 1 -and $script:writes -eq 1 -and $ErrorActionPreference -eq 'SilentlyContinue') 'repeat write retains first backup and caller preference'
$script:items=@(New-Fixture "Registry::HKEY_USERS\$script:other\Software\Fixture" 'String' 'a')
Assert-Throws { Desfazer $null } 'other user restore blocked before any mutation'
Assert-True ($script:restoreStarts -eq 0 -and $script:writes -eq 1) 'wrong SID rejection precedes restore stage'
$rb=@(Read-Fixture (New-Fixture $script:path 'Binary' @(0,255)))
Assert-True ($rb.Count -eq 1 -and $rb[0].Value.Count -eq 2 -and $rb[0].Value[1] -eq 255) 'binary survives JSON'
$rm=@(Read-Fixture (New-Fixture $script:path 'MultiString' @('one','')))
Assert-True ($rm.Count -eq 1 -and $rm[0].Value.Count -eq 2 -and $rm[0].Value[1] -ceq '') 'multi string survives JSON'
Assert-Throws { Read-Fixture (New-Fixture $script:path 'Binary' @(256)) } 'invalid persisted binary rejected'
if ($script:count -ne 34) { throw "Unexpected test count: $script:count" }
Write-Host 'FND-03C: 34 tests passed.'
