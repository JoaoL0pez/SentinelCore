# Filesystem fixtures only. Registry providers are never called.
$ErrorActionPreference = 'Stop'
$tokens = $null; $errors = $null
$ast = [System.Management.Automation.Language.Parser]::ParseFile((Join-Path $PSScriptRoot '..\src\01_base.ps1'), [ref]$tokens, [ref]$errors)
if ($errors.Count) { throw 'Cannot parse base module.' }
$names = @('Get-IdentidadeCaminhoRegistro','Resolve-CaminhoRegistro','Assert-NomeValorRegistro','ConvertTo-ValorRegistro','Assert-BackupRegistroSemAmbiguidade','ConvertFrom-BackupRegistro','Get-BackupEstado','Get-Backup','Assert-BackupRegistroInalterado','Salvar-BackupRegistro','Set-RegSeguro')
foreach ($name in $names) {
    $node = $ast.Find({ param($n) $n -is [System.Management.Automation.Language.FunctionDefinitionAst] -and $n.Name -eq $name }, $true)
    if (-not $node) { throw "Missing fixture function: $name" }
    . ([scriptblock]::Create($node.Extent.Text))
}
function Log($msg,$nivel) { }
function Assert-True($condition, $name) { if (-not $condition) { throw "FAIL: $name" }; Write-Host "PASS: $name" }
function Assert-Throws([scriptblock]$action, $name) {
    $failed = $false
    try { & $action | Out-Null } catch { $failed = $true }
    Assert-True $failed $name
}
function Write-Fixture([string]$text) { [IO.File]::WriteAllText($Global:SCBackupFile, $text) }
function Test-Path { [CmdletBinding()] param($LiteralPath); if ($script:allowRegistryRead) { $script:registryReads++; return $false }; $script:registryCalls++; throw 'Unexpected registry query' }
function New-Item { [CmdletBinding()] param($Path,[switch]$Force); $script:registryCalls++; throw 'Unexpected registry key mutation' }
function New-ItemProperty { [CmdletBinding()] param($LiteralPath,$Name,$Value,$PropertyType,[switch]$Force); $script:registryCalls++; throw 'Unexpected registry value mutation' }
$dir = Join-Path ([IO.Path]::GetTempPath()) ('sc-backup-test-' + [guid]::NewGuid().ToString('N'))
[void][IO.Directory]::CreateDirectory($dir)
$Global:SCBackupFile = Join-Path $dir 'registro.json'
$entry = [pscustomobject]@{Path='HKLM:\Software\Fixture';Name='First';Existed=$true;Value=42;Type='DWord';Data='fixture'}
$entry2 = [pscustomobject]@{Path='HKLM:\Software\Fixture';Name='Second';Existed=$false;Value=$null;Type=$null;Data='fixture'}
$script:registryCalls = 0
$script:registryReads = 0
$script:allowRegistryRead = $false
try {
    # Engine-like preference: all protection helpers must fail explicitly.
    $ErrorActionPreference = 'SilentlyContinue'
    $absent = Get-BackupEstado
    Assert-True (-not $absent.Existe -and @($absent.Itens).Count -eq 0) 'absent file distinguished from invalid'
    Salvar-BackupRegistro $absent @($entry)
    $one = Get-BackupEstado
    Assert-True ($one.Existe -and $one.Itens.Count -eq 1 -and $one.Itens[0].Value -eq 42) 'first verified publication'
    Salvar-BackupRegistro $one @($entry,$entry2)
    $two = Get-BackupEstado
    Assert-True ($two.Itens.Count -eq 2 -and $two.Itens[0].Value -eq 42 -and -not $two.Itens[1].Existed) 'atomic replacement preserves original entries'
    Assert-Throws { Salvar-BackupRegistro $one @($entry) } 'stale snapshot rejected'
    Assert-Throws { Salvar-BackupRegistro $two @($entry,$entry) } 'duplicate candidate rejected'
    Assert-True ((Get-BackupEstado).Texto -ceq $two.Texto) 'rejected candidates preserve original file'
    # Keep a read handle with no delete sharing: publication must fail on Windows.
    $lock = [IO.File]::Open($Global:SCBackupFile,[IO.FileMode]::Open,[IO.FileAccess]::Read,[IO.FileShare]::Read)
    try {
        Assert-Throws { Salvar-BackupRegistro $two @($entry) } 'locked original blocks replacement'
        $script:allowRegistryRead = $true
        Assert-Throws { Set-RegSeguro 'HKLM:\Software\Fixture' 'Third' 0 } 'failed save blocks registry mutation'
        Assert-True ($script:registryReads -eq 1 -and $script:registryCalls -eq 0) 'no mutation after failed save'
    } finally { $script:allowRegistryRead = $false; $lock.Dispose() }
    Assert-True ((Get-BackupEstado).Texto -ceq $two.Texto -and [IO.Directory]::GetFiles($dir,'*.tmp').Length -eq 0) 'failed publication preserves original and removes candidate'
    Write-Fixture ''
    Assert-Throws { Get-BackupEstado } 'empty file is invalid'
    Write-Fixture '{"Path":"fixture"}'
    Assert-Throws { Get-BackupEstado } 'non-array JSON is invalid'
    Write-Fixture '[{"Path":"fixture"}]'
    Assert-Throws { Get-BackupEstado } 'missing entry fields rejected'
    Write-Fixture ('[' + $two.Texto + ']')
    Assert-Throws { Get-BackupEstado } 'nested backup rejected'
    Write-Fixture '[null]'
    Assert-Throws { Get-BackupEstado } 'null entry rejected'
    Write-Fixture '[broken]'
    Assert-Throws { Set-RegSeguro 'HKLM:\Software\Fixture' 'First' 0 } 'corrupt backup blocks registry operation'
    Assert-True ($script:registryCalls -eq 0 -and [IO.File]::ReadAllText($Global:SCBackupFile) -ceq '[broken]') 'no registry calls and corrupt file preserved'
    Write-Fixture '[]'
    $empty = Get-BackupEstado
    Assert-True ($empty.Existe -and @($empty.Itens).Count -eq 0 -and $ErrorActionPreference -eq 'SilentlyContinue') 'valid empty array and preference preserved'
    Write-Host 'FND-03A: 18 tests passed.'
} finally {
    $ErrorActionPreference = 'Stop'
    [IO.Directory]::Delete($dir,$true)
}
