# Disposable mutex fixtures only: no elevated panel, real operations or production name acquisition.
$ErrorActionPreference = 'Stop'
$src = Join-Path $PSScriptRoot '..\src\01_base.ps1'
$tokens=$null; $errors=$null
$ast=[System.Management.Automation.Language.Parser]::ParseFile($src,[ref]$tokens,[ref]$errors)
if ($errors.Count) { throw 'Cannot parse base module.' }
$definitions = @()
foreach ($name in 'New-SCInstanceSecurity','New-SCInstanceLease','Close-SCInstanceLease','Test-SCParentLease','Close-SCServerResources') {
    $node=$ast.Find({param($n) $n -is [System.Management.Automation.Language.FunctionDefinitionAst] -and $n.Name -eq $name},$true)
    if (-not $node) { throw "Missing $name" }
    $definitions += $node.Extent.Text
    . ([scriptblock]::Create($node.Extent.Text))
}
$script:passed=0
function Assert-True($condition,[string]$name) {
    if (-not $condition) { throw "FAIL: $name" }
    $script:passed++
    Write-Output ('PASS: {0:00}/10 {1}' -f $script:passed,$name)
}
function Test-Throws([scriptblock]$action) {
    try { & $action | Out-Null; return $false } catch { return $true }
}
function Start-FixtureChild([string]$body) {
    $code = '$ErrorActionPreference = ''Stop'';' + "`n" + ($definitions -join "`n") + "`n" + $body
    $info = [Diagnostics.ProcessStartInfo]::new()
    $info.FileName = Join-Path $PSHOME 'powershell.exe'
    $info.Arguments = '-NoProfile -NonInteractive -EncodedCommand ' + [Convert]::ToBase64String([Text.Encoding]::Unicode.GetBytes($code))
    $info.UseShellExecute = $false
    $info.CreateNoWindow = $true
    return [Diagnostics.Process]::Start($info)
}
function Stop-FixtureChild($child) {
    if ($child) {
        try { if (-not $child.HasExited) { $child.Kill(); [void]$child.WaitForExit(5000) } }
        finally { $child.Dispose() }
    }
}
function Invoke-FixtureChild([string]$name) {
    $body = @'
$sid=[Security.Principal.WindowsIdentity]::GetCurrent().User
$acl=New-SCInstanceSecurity @($sid)
try { $lease=New-SCInstanceLease '__NAME__' $acl } catch { exit 3 }
Close-SCInstanceLease $lease
exit 0
'@
    $body=$body.Replace('__NAME__',$name)
    $child=Start-FixtureChild $body
    try { if (-not $child.WaitForExit(15000)) { throw 'Fixture process timeout.' }; return $child.ExitCode }
    finally { Stop-FixtureChild $child }
}
$admin=[Security.Principal.SecurityIdentifier]::new('S-1-5-32-544')
$system=[Security.Principal.SecurityIdentifier]::new('S-1-5-18')
$prodAcl=New-SCInstanceSecurity @($admin,$system)
$rules=@($prodAcl.GetAccessRules($true,$false,[Security.Principal.SecurityIdentifier]))
Assert-True ($prodAcl.AreAccessRulesProtected -and $rules.Count -eq 2 -and @($rules | Where-Object { $_.IdentityReference.Value -notin $admin.Value,$system.Value -or $_.AccessControlType -ne 'Allow' -or $_.MutexRights -ne 'FullControl' }).Count -eq 0) 'explicit production ACL without inheritance'
$sid=[Security.Principal.WindowsIdentity]::GetCurrent().User
$acl=New-SCInstanceSecurity @($sid)
$name='Global\SentinelCore.FND05B.Test.'+[guid]::NewGuid().ToString('N')
$other=$name+'.other'; $collision=$name+'.collision'; $abandoned=$name+'.abandoned'
$lease=$null; $second=$null; $event=$null; $ready=$null; $go=$null; $child=$null; $retained=$null
try {
    $lease=New-SCInstanceLease $name $acl
    Assert-True ($lease -is [Threading.Mutex] -and (Test-SCParentLease $lease $PID)) 'first lease and parent reference'
    Assert-True (Test-Throws { $duplicate=New-SCInstanceLease $name $acl; Close-SCInstanceLease $duplicate }) 'same thread cannot reenter'
    Assert-True ((Invoke-FixtureChild $name) -eq 3) 'distinct process denied while held'
    $second=New-SCInstanceLease $other $acl
    Assert-True ((Test-SCParentLease $second $PID) -and (Invoke-FixtureChild ($name+'.free')) -eq 0) 'separate fixture names independent'
    Close-SCInstanceLease $second
    Assert-True (-not (Test-SCParentLease $second $PID) -and -not (Test-SCParentLease $lease ($PID+1)) -and -not (Test-SCParentLease $null $PID)) 'closed missing and wrong owner reference denied'
    $second=$null
    Close-SCInstanceLease $lease; $lease=$null
    Assert-True ((Invoke-FixtureChild $name) -eq 0) 'new process admitted after release'
    $event=[Threading.EventWaitHandle]::new($false,[Threading.EventResetMode]::ManualReset,$collision)
    Assert-True ((Test-Throws { New-SCInstanceLease $collision $acl }) -and (Test-Throws { New-SCInstanceLease '' $acl }) -and (Test-Throws { New-SCInstanceLease $name $null })) 'collision and invalid parameters fail closed'
    # Child owns a disposable mutex, parent retains a non-owning handle; abrupt exit must not be adopted.
    $readyName='Local\SentinelCore.FND05B.Ready.'+[guid]::NewGuid().ToString('N')
    $goName='Local\SentinelCore.FND05B.Go.'+[guid]::NewGuid().ToString('N')
    $ready=[Threading.EventWaitHandle]::new($false,[Threading.EventResetMode]::ManualReset,$readyName)
    $go=[Threading.EventWaitHandle]::new($false,[Threading.EventResetMode]::ManualReset,$goName)
    $body=@'
$sid=[Security.Principal.WindowsIdentity]::GetCurrent().User
$lease=New-SCInstanceLease '__MUTEX__' (New-SCInstanceSecurity @($sid))
$ready=[Threading.EventWaitHandle]::OpenExisting('__READY__')
$go=[Threading.EventWaitHandle]::OpenExisting('__GO__')
[void]$ready.Set()
if (-not $go.WaitOne(15000)) { exit 4 }
# Deliberately exit without releasing ownership; only this disposable fixture is affected.
exit 0
'@
    $body=$body.Replace('__MUTEX__',$abandoned).Replace('__READY__',$readyName).Replace('__GO__',$goName)
    $child=Start-FixtureChild $body
    if (-not $ready.WaitOne(15000)) { throw 'Abandonment fixture not ready.' }
    $retained=[Threading.Mutex]::OpenExisting($abandoned)
    [void]$go.Set()
    if (-not $child.WaitForExit(15000) -or $child.ExitCode -ne 0) { throw 'Abandonment fixture failed.' }
    Assert-True (Test-Throws { $duplicate=New-SCInstanceLease $abandoned $acl; Close-SCInstanceLease $duplicate }) 'abandoned retained object not adopted'
    $retained.Dispose(); $retained=$null
    Assert-True ((Invoke-FixtureChild $abandoned) -eq 0) 'new object only after retained handle closes'
    Write-Output 'FND-05B: 10 tests passed.'
} finally {
    if ($go) { [void]$go.Set() }
    Stop-FixtureChild $child
    if ($retained) { $retained.Dispose() }
    if ($event) { $event.Dispose() }
    if ($ready) { $ready.Dispose() }
    if ($go) { $go.Dispose() }
    if ($second -and -not $second.SafeWaitHandle.IsClosed) { Close-SCInstanceLease $second }
    if ($lease) { Close-SCInstanceLease $lease }
}
