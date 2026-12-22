# Read-only fixtures; no real hardware/registry queries or administrative actions.
$ErrorActionPreference = 'Stop'
. ([scriptblock]::Create([IO.File]::ReadAllText((Join-Path (Join-Path $PSScriptRoot '..\src') '02_diagnostico.ps1'), [Text.Encoding]::UTF8)))
function Log($msg, $nivel) { }
function Assert-Equal($actual, $expected, $name) {
    if ($actual -ne $expected) { throw "$name expected $expected, got $actual" }
    Write-Host "PASS: $name"
}
function Reset-Fixture {
    $Global:SC = @{ Relatorio = (New-Object Collections.ArrayList); Achados = (New-Object Collections.ArrayList) }
    $Global:Estado = $null
    $script:av = @([pscustomobject]@{displayName='fixture'; productState=0x041000})
    $script:fw = @('Domain','Private','Public' | ForEach-Object { [pscustomobject]@{Name=$_; Enabled=$true} })
    $script:bl = [pscustomobject]@{ProtectionStatus='On'}
    $script:uac = [pscustomobject]@{EnableLUA=1}
    $script:bat = @([pscustomobject]@{Name='fixture'})
    $script:full = [pscustomobject]@{InstanceName='fixture'; FullChargedCapacity=80}
    $script:design = [pscustomobject]@{InstanceName='fixture'; DesignedCapacity=100}
    $script:fail = ''
}
function Get-CimInstance { [CmdletBinding()] param($Namespace,$ClassName)
    if ($script:fail -eq $ClassName) { Write-Error 'fixture failure'; return }
    switch ($ClassName) {
        'AntiVirusProduct' { $script:av }
        'Win32_Battery' { $script:bat }
        'BatteryFullChargedCapacity' { $script:full }
        'BatteryStaticData' { $script:design }
        default { throw 'Unexpected fixture query' }
    }
}
function Get-NetFirewallProfile { [CmdletBinding()] param(); if ($script:fail -eq 'fw') { Write-Error 'fixture'; return }; $script:fw }
function Get-BitLockerVolume { [CmdletBinding()] param($MountPoint); if ($script:fail -eq 'bl') { Write-Error 'fixture'; return }; $script:bl }
function Get-ItemProperty { [CmdletBinding()] param($Path,$Name); if ($script:fail -eq 'uac') { Write-Error 'fixture'; return }; $script:uac }
function Count-Status($status) { return @($Global:SC.Relatorio | Where-Object Status -eq $status).Count }
# Match the engine preference. Assertions must still throw on failure.
$ErrorActionPreference = 'SilentlyContinue'
Reset-Fixture
$q = Invoke-ColetaDiag { 'partial'; Write-Error 'fixture' }
Assert-Equal (-not $q.Ok -and $q.Dados.Count -eq 0 -and $ErrorActionPreference -eq 'SilentlyContinue') $true 'collection failure discards partial output and preserves preference'
Reset-Fixture; Coletar-SegurancaDiag
Assert-Equal (Count-Status 'ok') 6 'known security values'
Reset-Fixture; $script:fail='AntiVirusProduct'; Coletar-SegurancaDiag
Assert-Equal (Count-Status 'desconhecido') 1 'antivirus query error unknown'
Reset-Fixture; $script:av=@(); Coletar-SegurancaDiag
Assert-Equal (Count-Status 'desconhecido') 1 'empty security center unknown'
Reset-Fixture; $script:av[0].productState=$null; Coletar-SegurancaDiag
Assert-Equal (Count-Status 'desconhecido') 1 'missing antivirus state unknown'
Reset-Fixture; $script:av[0].productState='999999999999999999999999'; Coletar-SegurancaDiag
Assert-Equal (Count-Status 'desconhecido') 1 'invalid antivirus state unknown'
Reset-Fixture; $script:fw=@($script:fw[0]); Coletar-SegurancaDiag
Assert-Equal (Count-Status 'desconhecido') 2 'missing firewall profiles unknown'
Reset-Fixture; $script:fw[0].Enabled=$false; $script:uac.EnableLUA=0; $script:bl.ProtectionStatus='Off'; Coletar-SegurancaDiag
Assert-Equal ((Count-Status 'erro') -eq 2 -and (Count-Status 'aviso') -eq 1) $true 'known disabled protection remains adverse'
Reset-Fixture; $script:fail='bl'; $script:uac=[pscustomobject]@{}; Coletar-SegurancaDiag
Assert-Equal (Count-Status 'desconhecido') 2 'bitlocker error and missing uac unknown'
Reset-Fixture; $script:bat=@(); Coletar-BateriaDiag
Assert-Equal (Count-Status 'nao_aplicavel') 1 'no battery reported'
Reset-Fixture; $script:fail='Win32_Battery'; Coletar-BateriaDiag
Assert-Equal (Count-Status 'desconhecido') 1 'battery query error unknown'
Reset-Fixture; $script:design.DesignedCapacity=0; Coletar-BateriaDiag
Assert-Equal (Count-Status 'desconhecido') 1 'invalid battery capacity unknown'
Reset-Fixture; $script:design.InstanceName='different'; Coletar-BateriaDiag
Assert-Equal (Count-Status 'desconhecido') 1 'unmatched battery capacity unknown'
Reset-Fixture; $script:fail='fw'; Coletar-SegurancaDiag
Assert-Equal (Count-Status 'desconhecido') 3 'firewall query error unknown'
Reset-Fixture; Coletar-BateriaDiag
Assert-Equal (Count-Status 'ok') 1 'known battery health'
Reset-Fixture; Add-ItemDiag 'fixture' 'unknown' 'fixture' 'desconhecido'; Add-ItemDiag 'fixture' 'not applicable' 'fixture' 'nao_aplicavel'; $r=Resumo-Diagnostico
Assert-Equal ($r.desconhecidos -eq 1 -and $r.naoAplicaveis -eq 1 -and $r.ok -eq 0 -and $r.erros -eq 0 -and $r.saude -eq 100 -and $r.rotulo -eq 'Coleta incompleta') $true 'unknown not counted healthy; score explicitly incomplete'
Write-Host 'FND-02B3: 16 tests passed.'
