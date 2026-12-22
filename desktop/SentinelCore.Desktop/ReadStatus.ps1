#Requires -Version 5.1
# DESK-03A: fixed, local, non-elevated collector. No configuration or maintenance.
$ErrorActionPreference = 'Stop'
[Console]::OutputEncoding = New-Object System.Text.UTF8Encoding($false)
function Read-One([string]$Class, [string]$Filter = '') {
    try {
        $argsCim = @{ ClassName = $Class; ErrorAction = 'Stop'; OperationTimeoutSec = 8 }
        if ($Filter) { $argsCim.Filter = $Filter }
        $items = @(Get-CimInstance @argsCim)
        if ($items.Count -eq 1) { return $items[0] }
    } catch { }
    return $null
}
function Read-Percent($Used, $Total) {
    if ($null -eq $Used -or $null -eq $Total) { return $null }
    if ($Total -le 0 -or $Used -lt 0 -or $Used -gt $Total) { return $null }
    return [int][Math]::Round(100.0 * $Used / $Total)
}
$os = Read-One 'Win32_OperatingSystem'
$cs = Read-One 'Win32_ComputerSystem'
$cpu = Read-One 'Win32_PerfFormattedData_PerfOS_Processor' "Name='_Total'"
$disk = $null
if ($env:SystemDrive -cmatch '\A[A-Za-z]:\z') { $disk = Read-One 'Win32_LogicalDisk' "DeviceID='$env:SystemDrive'" }
$ramPct = $null; $ramTotal = $null; $diskPct = $null; $diskTotal = $null; $cpuPct = $null; $boot = $null
if ($os -and $null -ne $os.TotalVisibleMemorySize -and $null -ne $os.FreePhysicalMemory) {
    $ramPct = Read-Percent ([double]$os.TotalVisibleMemorySize - [double]$os.FreePhysicalMemory) ([double]$os.TotalVisibleMemorySize)
    if ($null -ne $ramPct) { $ramTotal = [double]$os.TotalVisibleMemorySize * 1024 }
}
if ($disk) {
    $diskPct = Read-Percent $disk.FreeSpace $disk.Size
    if ($null -ne $diskPct) { $diskTotal = [double]$disk.Size }
}
if ($cpu -and $null -ne $cpu.PercentProcessorTime -and $cpu.PercentProcessorTime -ge 0 -and $cpu.PercentProcessorTime -le 100) { $cpuPct = [int]$cpu.PercentProcessorTime }
if ($os -and $os.LastBootUpTime -is [datetime] -and $os.LastBootUpTime -le (Get-Date)) { $boot = $os.LastBootUpTime.ToUniversalTime().ToString('o') }
[ordered]@{
    Schema = 1; Estacao = [string]$env:COMPUTERNAME; Usuario = [string]$cs.UserName; Dominio = [string]$cs.Domain
    Modelo = ("{0} {1}" -f $cs.Manufacturer, $cs.Model).Trim(); Windows = [string]$os.Caption; Build = [string]$os.BuildNumber
    BootUtc = $boot; ColetaUtc = [datetime]::UtcNow.ToString('o'); CpuPct = $cpuPct
    RamPct = $ramPct; RamTotal = $ramTotal; DiscoPctLivre = $diskPct; DiscoTotal = $diskTotal
} | ConvertTo-Json -Compress
