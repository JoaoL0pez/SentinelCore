#Requires -Version 5.1
# Collector executes only with a local mock of Get-CimInstance; no real queries.
$ErrorActionPreference = 'Stop'
$script:count = 0
# Share mutable fixture state across the collector's child script scope.
$fixture = @{ Mode = 'good'; Queries = [System.Collections.Generic.List[string]]::new() }
function Assert-Test($Condition, [string]$Name) {
    if (-not $Condition) { throw "FAIL: $Name" }
    $script:count++
    Write-Output ('PASS: {0:00}/8 {1}' -f $script:count, $Name)
}
function Get-CimInstance($ClassName, $Filter, $OperationTimeoutSec, $ErrorAction) {
    [void]$fixture.Queries.Add($ClassName)
    if ($fixture.Mode -eq 'fail') { throw 'simulated query denied' }
    switch ($ClassName) {
        'Win32_OperatingSystem' { [pscustomobject]@{Caption='Test OS';BuildNumber='123';LastBootUpTime=(Get-Date).AddHours(-2);TotalVisibleMemorySize=1000;FreePhysicalMemory=400} }
        'Win32_ComputerSystem' { [pscustomobject]@{UserName='TEST';Domain='LAB';Manufacturer='Example';Model='Unit'} }
        'Win32_PerfFormattedData_PerfOS_Processor' {
            if ($fixture.Mode -eq 'bad') { [pscustomobject]@{PercentProcessorTime=101} }
            else { [pscustomobject]@{PercentProcessorTime=0} }
        }
        'Win32_LogicalDisk' { [pscustomobject]@{Size=1000;FreeSpace=250} }
        default { throw 'unexpected query' }
    }
}
try {
    $path = Join-Path (Split-Path $PSScriptRoot -Parent) 'desktop/SentinelCore.Desktop/ReadStatus.ps1'
    $t=$null; $e=$null
    [void][System.Management.Automation.Language.Parser]::ParseFile($path,[ref]$t,[ref]$e)
    Assert-Test ($e.Count -eq 0) 'collector parses'
    $r = & $path | ConvertFrom-Json
    Assert-Test ($r.Schema -eq 1 -and $r.Windows -eq 'Test OS' -and $r.Modelo -eq 'Example Unit') 'typed identification'
    Assert-Test ($r.CpuPct -eq 0 -and $null -ne $r.CpuPct) 'real zero distinct from unknown'
    Assert-Test ($r.RamPct -eq 60 -and $r.RamTotal -eq 1024000) 'memory units and usage'
    Assert-Test ($r.DiscoPctLivre -eq 25 -and $r.DiscoTotal -eq 1000) 'system disk free percentage'
    $expected = 'Win32_OperatingSystem,Win32_ComputerSystem,Win32_PerfFormattedData_PerfOS_Processor,Win32_LogicalDisk'
    $actual = $fixture.Queries -join ','
    if ($actual -cne $expected) { throw "FAIL: fixed query sequence; count=$($fixture.Queries.Count); actual=$actual" }
    Assert-Test ($null -ne $r.BootUtc) 'four fixed queries and boot'
    $fixture.Mode = 'fail'; $r = & $path | ConvertFrom-Json
    Assert-Test ($null -eq $r.CpuPct -and $null -eq $r.RamPct -and $null -eq $r.DiscoPctLivre -and $null -eq $r.BootUtc -and $r.Windows -eq '') 'failed queries are unknown'
    $fixture.Mode = 'bad'; $r = & $path | ConvertFrom-Json
    Assert-Test ($null -eq $r.CpuPct -and $r.RamPct -eq 60) 'invalid percent rejected independently'
    if ($script:count -ne 8) { throw 'incomplete ledger' }
    Write-Output 'DESK-03A: 8 tests passed.'
    exit 0
} catch { [Console]::Error.WriteLine($_.Exception.Message); exit 1 }
