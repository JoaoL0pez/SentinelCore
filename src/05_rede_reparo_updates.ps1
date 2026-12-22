
# ---------- Execução de comandos nativos com saída ao vivo no painel ----------
function Executar-Nativo([string]$exe, [string[]]$argumentos, [switch]$Unicode) {
    $encAnt = $null
    $codigo = -1 # Falha de invocacao ou codigo indisponivel; nunca reutilizar resultado anterior.
    $Global:SC.UltimaSaida = New-Object Collections.ArrayList
    $ultima = ''
    try {
        $app = Get-Command -Name $exe -CommandType Application -ErrorAction Stop | Select-Object -First 1
        if (-not $app -or -not $app.Path) { throw 'Executavel indisponivel.' }
        if ($Unicode) { try { $encAnt = [Console]::OutputEncoding; [Console]::OutputEncoding = [Text.Encoding]::Unicode } catch { } }
        # PS 5.1 pode emitir stderr nativo como ErrorRecord; preservar a coleta.
        # A preferencia e local a esta funcao; falhas de invocacao sem codigo sao erro.
        $ErrorActionPreference = 'Continue'
        $global:LASTEXITCODE = $null
        & $app.Path @argumentos 2>&1 | ForEach-Object {
            $l = ("$_" -split "`r" | Where-Object { $_.Trim() } | Select-Object -Last 1)
            if ($l) {
                $l = ($l -replace "`0", '').Trim()
                if ($l -and $l -ne $ultima) {
                    $ultima = $l
                    [void]$Global:SC.UltimaSaida.Add($l)
                    if ($l -match '(\d{1,3}(?:[\.,]\d)?)\s*%') {
                        if ($Global:Estado) { $Global:Estado.Detalhe = "$($matches[1])%" }
                    } else { Log "    $l" 'detalhe' }
                }
            }
        }
        if ($null -eq $global:LASTEXITCODE) { throw 'Comando sem codigo de saida verificavel.' }
        $codigo = [int]$global:LASTEXITCODE
        if ($codigo -ne 0) { Log "  $exe retornou codigo $codigo." 'aviso' }
    } catch {
        $codigo = -1
        Log "  Falha ao executar ${exe}: $($_.Exception.Message)" 'erro'
    } finally {
        if ($Global:Estado) { $Global:Estado.Detalhe = '' }
        if ($null -ne $encAnt) { try { [Console]::OutputEncoding = $encAnt } catch { } }
    }
    return $codigo
}

# =====================================================================
# 6. REDE
# =====================================================================
function Rede($o) {
    $testes = New-Object Collections.ArrayList
    $add = { param($t, $r, $s) [void]$testes.Add([pscustomobject]@{ Teste = $t; Resultado = "$r"; Status = $s }); Log "  ${t}: $r" $(if ($s -eq 'ok') { 'ok' } elseif ($s -eq 'aviso') { 'aviso' } else { 'erro' }) }

    Etapa 'Adaptadores, gateway e latência' 10
    $ups = @(Get-NetIPConfiguration | Where-Object { $_.NetAdapter.Status -eq 'Up' })
    if (-not $ups) { & $add 'Conexão de rede' 'nenhum adaptador conectado' 'erro' }
    foreach ($n in $ups) {
        $ip = ($n.IPv4Address.IPAddress -join ', ')
        & $add "Adaptador $($n.InterfaceAlias)" ("IP {0} | velocidade {1}" -f $ip, $n.NetAdapter.LinkSpeed) $(if ($ip -like '169.254.*') { 'erro' } else { 'ok' })
        if ($n.IPv4DefaultGateway) {
            $gw = $n.IPv4DefaultGateway.NextHop
            $pings = @(Test-Connection -ComputerName $gw -Count 4)
            if ($pings) {
                $lat = ($pings | Measure-Object ResponseTime -Average).Average
                & $add "Gateway $gw" ("responde ({0}/4) - latência média {1:N0} ms" -f $pings.Count, $lat) $(if ($pings.Count -lt 4 -or $lat -gt 30) { 'aviso' } else { 'ok' })
            } else { & $add "Gateway $gw" 'NÃO responde (pode bloquear ping por política)' 'erro' }
        }
        & $add "Servidores DNS ($($n.InterfaceAlias))" (($n.DNSServer.ServerAddresses | Select-Object -Unique) -join ', ') 'ok'
    }

    Etapa 'Resolução de nomes (DNS)' 35
    $tempo = [Diagnostics.Stopwatch]::StartNew()
    $dns = [bool](Resolve-DnsName 'www.microsoft.com' -DnsOnly -QuickTimeout)
    $tempo.Stop()
    $tempo = $tempo.Elapsed
    & $add 'Resolução de nomes (DNS)' $(if ($dns) { "OK ({0:N0} ms)" -f $tempo.TotalMilliseconds } else { 'FALHOU' }) $(if (-not $dns) { 'erro' } elseif ($tempo.TotalMilliseconds -gt 500) { 'aviso' } else { 'ok' })

    Etapa 'Acesso à internet (HTTPS)' 50
    $web = Test-NetConnection -ComputerName 'www.microsoft.com' -Port 443 -InformationLevel Quiet -WarningAction SilentlyContinue
    & $add 'Acesso à internet (HTTPS)' $(if ($web) { 'OK' } else { 'FALHOU' }) $(if ($web) { 'ok' } else { 'erro' })

    Etapa 'Proxy, horário e Wi-Fi' 65
    $proxy = (netsh winhttp show proxy) -join ' '
    $txtProxy = if ($proxy -match 'Direct access|Acesso direto') { 'acesso direto (sem proxy de sistema)' } elseif ($proxy -match '(Proxy Server\(s\)|Servidor\(es\) proxy)\s*:\s*(\S+)') { "proxy $($matches[2])" } else { 'não identificado' }
    & $add 'Proxy WinHTTP' $txtProxy 'ok'
    $fonte = (w32tm /query /status) | Select-String '^\s*(Source|Fonte)\s*:\s*(.+)$' | Select-Object -First 1
    if ($fonte) {
        $f = $fonte.Matches[0].Groups[2].Value.Trim()
        & $add 'Sincronização de horário' $f $(if ($f -match 'Local CMOS|Free-running|Relógio CMOS') { 'aviso' } else { 'ok' })
    }
    $sinal = (netsh wlan show interfaces) | Select-String '^\s*(Sinal|Signal)\s*:\s*(\d+)\s*%' | Select-Object -First 1
    if ($sinal) { $v = [int]$sinal.Matches[0].Groups[2].Value; & $add 'Sinal do Wi-Fi' "$v%" $(if ($v -lt 50) { 'aviso' } else { 'ok' }) }

    if (Opt $o 'limparDns' $true) { Etapa 'Limpando cache DNS' 80; Clear-DnsClientCache; Log '  Cache DNS limpo.' 'ok' }
    $reset = Opt $o 'resetPilha' $false
    if ($reset) {
        Etapa 'Resetando Winsock e pilha TCP/IP' 90
        netsh winsock reset | Out-Null
        netsh int ip reset | Out-Null
        Log 'Pilha de rede resetada. REINICIE o computador.' 'aviso'
    }
    return @{ testes = @($testes); reset = $reset }
}

# =====================================================================
# 7. REPARO DO WINDOWS
# =====================================================================
function Reparo($o) {
    $res = New-Object Collections.ArrayList
    $etapas = @()
    if (Opt $o 'dism' $true)   { $etapas += 'dism' }
    if (Opt $o 'sfc' $true)    { $etapas += 'sfc' }
    if (Opt $o 'chkdsk' $true) { $etapas += 'chkdsk' }
    $i = 0
    foreach ($e in $etapas) {
        $i++; $pct = [int](($i - 1) / $etapas.Count * 100)
        switch ($e) {
            'dism' {
                Etapa "Etapa $i/$($etapas.Count): DISM RestoreHealth (repara a imagem do Windows)" $pct
                $c = Executar-Nativo 'Dism.exe' @('/Online', '/Cleanup-Image', '/RestoreHealth')
                [void]$res.Add([pscustomobject]@{ Id = 'dism'; Etapa = 'DISM RestoreHealth'; Status = $(if ($c -eq 0) { 'ok' } else { 'erro' }); Resultado = $(if ($c -eq 0) { 'imagem do Windows íntegra/reparada' } else { "falhou (código $c) - verifique conexão com o servidor de atualizações" }) })
            }
            'sfc' {
                Etapa "Etapa $i/$($etapas.Count): SFC /scannow (verifica arquivos do sistema)" $pct
                $c = Executar-Nativo 'sfc.exe' @('/scannow') -Unicode
                $txt = ($Global:SC.UltimaSaida -join ' ')
                $r = if ($c -ne 0) { @('erro', "resultado não confirmado (código $c) - consulte a saída do SFC") }
                     elseif ($txt -match 'did not find any integrity|não encontrou nenhuma viola') { @('ok', 'nenhum arquivo corrompido') }
                     elseif ($txt -match 'successfully repaired|reparou-os com êxito|reparou com êxito') { @('aviso', 'arquivos corrompidos encontrados e REPARADOS - reinicie') }
                     elseif ($txt -match 'unable to fix|não conseguiu corrigir|não pôde reparar') { @('erro', 'arquivos corrompidos que NÃO puderam ser reparados - ver CBS.log') }
                     else { @('aviso', "resultado não identificado (código $c)") }
                [void]$res.Add([pscustomobject]@{ Id = 'sfc'; Etapa = 'SFC /scannow'; Status = $r[0]; Resultado = $r[1] })
            }
            'chkdsk' {
                Etapa "Etapa $i/$($etapas.Count): verificação online do disco $env:SystemDrive" $pct
                $c = Executar-Nativo 'chkdsk.exe' @($env:SystemDrive, '/scan')
                [void]$res.Add([pscustomobject]@{ Id = 'chkdsk'; Etapa = "CHKDSK $env:SystemDrive /scan"; Status = $(if ($c -eq 0) { 'ok' } elseif ($c -eq -1) { 'erro' } else { 'aviso' }); Resultado = $(if ($c -eq 0) { 'nenhum problema no sistema de arquivos' } elseif ($c -eq -1) { 'execução não confirmada' } else { "resultado requer revisão (código $c)" }) })
            }
        }
    }
    Log 'Etapas de reparo finalizadas; consulte os resultados individuais.' 'info'
    return @{ etapas = @($res) }
}

# =====================================================================
# 8. ATUALIZAÇÕES DO WINDOWS E DRIVERS
# =====================================================================
function Get-ServidorUpdates {
    $wsus = (Get-ItemProperty 'HKLM:\SOFTWARE\Policies\Microsoft\Windows\WindowsUpdate').WUServer
    if ($wsus) { return "WSUS da empresa ($wsus)" }
    return 'Windows Update / Intune'
}
function Buscar-Atualizacoes($o) {
    Etapa ("Consultando atualizações em: {0} (pode levar alguns minutos)" -f (Get-ServidorUpdates)) 20
    $sessao = New-Object -ComObject Microsoft.Update.Session
    $res = $sessao.CreateUpdateSearcher().Search("IsInstalled=0 and IsHidden=0")
    $lista = @()
    for ($i = 0; $i -lt $res.Updates.Count; $i++) {
        $u = $res.Updates.Item($i)
        $lista += [pscustomobject]@{
            Id = "$($u.Identity.UpdateID)"; Titulo = "$($u.Title)"
            Tipo = $(if ($u.Type -eq 2) { "Driver ($($u.DriverClass))" } else { 'Windows' })
            KB = (@($u.KBArticleIDs) | ForEach-Object { "KB$_" }) -join ', '
            Tamanho = (FormatTam ([double]$u.MaxDownloadSize)); Severidade = "$($u.MsrcSeverity)"
        }
        Log ("  [{0}] {1}" -f $lista[-1].Tipo, $u.Title) 'detalhe'
    }
    Log $(if ($lista) { "$($lista.Count) atualização(ões) disponível(is)." } else { 'O computador está em dia.' }) 'ok'
    return @{ servidor = (Get-ServidorUpdates); itens = @($lista) }
}
function Instalar-Atualizacoes($o) {
    $ids = @(Opt $o 'ids' @()) | ForEach-Object { "$_" }
    if (-not $ids) { throw 'Nenhuma atualização selecionada.' }
    if (Opt $o 'pontoRestauracao' $true) { Etapa 'Criando ponto de restauração' 5; [void](Novo-PontoRestauracao) }
    Etapa 'Localizando as atualizações selecionadas' 15
    $sessao = New-Object -ComObject Microsoft.Update.Session
    $res = $sessao.CreateUpdateSearcher().Search("IsInstalled=0 and IsHidden=0")
    $col = New-Object -ComObject Microsoft.Update.UpdateColl
    for ($i = 0; $i -lt $res.Updates.Count; $i++) {
        $u = $res.Updates.Item($i)
        if ("$($u.Identity.UpdateID)" -in $ids) { if (-not $u.EulaAccepted) { $u.AcceptEula() }; [void]$col.Add($u) }
    }
    if ($col.Count -eq 0) { throw 'As atualizações selecionadas não estão mais disponíveis.' }
    Etapa ("Baixando {0} atualização(ões)" -f $col.Count) 30
    $dl = $sessao.CreateUpdateDownloader(); $dl.Updates = $col; [void]$dl.Download()
    Etapa 'Instalando (não desligue o computador)' 60
    $inst = $sessao.CreateUpdateInstaller(); $inst.Updates = $col
    $r = $inst.Install()
    $saida = @()
    for ($i = 0; $i -lt $col.Count; $i++) {
        $cod = $r.GetUpdateResult($i).ResultCode
        $txt = switch ($cod) { 2 { 'OK' } 3 { 'OK com avisos' } 4 { 'FALHOU' } 5 { 'cancelado' } default { "código $cod" } }
        $saida += [pscustomobject]@{ Titulo = "$($col.Item($i).Title)"; Resultado = $txt; Ok = ($cod -in 2, 3) }
        Log ("  [{0}] {1}" -f $txt, $col.Item($i).Title) $(if ($cod -in 2, 3) { 'ok' } else { 'erro' })
    }
    if ($r.RebootRequired) { Log 'Reinicie o computador para concluir.' 'aviso' }
    return @{ itens = $saida; reinicio = [bool]$r.RebootRequired }
}

# =====================================================================
# NOVO: INVENTÁRIO DE SOFTWARE (exporta CSV para planilha/auditoria de licenças)
# =====================================================================
function Inventario($o) {
    Etapa 'Lendo programas instalados (máquina e usuários)' 30
    $fontes = @(
        @{ P = 'HKLM:\SOFTWARE\Microsoft\Windows\CurrentVersion\Uninstall\*'; E = 'Máquina (64 bits)' }
        @{ P = 'HKLM:\SOFTWARE\WOW6432Node\Microsoft\Windows\CurrentVersion\Uninstall\*'; E = 'Máquina (32 bits)' }
    )
    foreach ($sid in Get-ChildItem 'Registry::HKEY_USERS' | Where-Object { $_.PSChildName -match '^S-1-5-21-[\d-]+$' }) {
        $fontes += @{ P = "Registry::HKEY_USERS\$($sid.PSChildName)\Software\Microsoft\Windows\CurrentVersion\Uninstall\*"; E = 'Usuário' }
    }
    $vistos = @{}; $lista = @()
    foreach ($f in $fontes) {
        foreach ($p in Get-ItemProperty $f.P) {
            if (-not $p.DisplayName -or $p.SystemComponent -eq 1 -or $p.ParentKeyName) { continue }
            $chave = "$($p.DisplayName)|$($p.DisplayVersion)"
            if ($vistos[$chave]) { continue }; $vistos[$chave] = $true
            $data = ''
            if ("$($p.InstallDate)" -match '^(\d{4})(\d{2})(\d{2})$') { $data = "$($matches[3])/$($matches[2])/$($matches[1])" }
            $lista += [pscustomobject]@{
                Nome = "$($p.DisplayName)".Trim(); Versao = "$($p.DisplayVersion)"; Fabricante = "$($p.Publisher)"; Instalado = $data
                Tamanho = $(if ($p.EstimatedSize) { FormatTam ([double]$p.EstimatedSize * 1KB) } else { '' }); Escopo = $f.E
            }
        }
    }
    $lista = @($lista | Sort-Object Nome)
    Etapa 'Exportando CSV' 85
    $arq = Join-Path $Global:SCPastaRelatorio ("{0}_software_{1:yyyy-MM-dd_HH-mm}.csv" -f $env:COMPUTERNAME, (Get-Date))
    $lista | Export-Csv -Path $arq -Delimiter ';' -NoTypeInformation -Encoding UTF8 -ErrorAction Stop
    Log ("{0} programas inventariados. CSV: {1}" -f $lista.Count, $arq) 'ok'
    return @{ itens = $lista; arquivo = (Split-Path -Leaf $arq) }
}

# =====================================================================
# 9. MANUTENÇÃO COMPLETA   |   10. DESFAZER
# =====================================================================
function ManutencaoCompleta($o) {
    throw 'Manutencao completa bloqueada durante FND-05A; use diagnostico ou auditoria de limpeza separadamente.'
}
function Resumo-Backup {
    $ErrorActionPreference = 'Stop'
    $registro = Get-BackupEstado; $plano = Get-BackupPlanoEstado
    return @{
        itens = @($registro.Itens | ForEach-Object { [pscustomobject]@{ Chave = "$($_.Path)\$($_.Name)"; Existia = [bool]$_.Existed; Data = "$($_.Data)" } })
        plano = $plano.Existe
    }
}
# Compare raw typed values; missing value is distinct from an unreadable key.
function Test-RegistroRestaurado($b, [string]$Path) {
    $ErrorActionPreference = 'Stop'
    if (-not (Test-Path -LiteralPath $Path -ErrorAction Stop)) { return (-not $b.Existed) }
    $key = Get-Item -LiteralPath $Path -ErrorAction Stop
    $exists = $key.GetValueNames() -contains $b.Name
    if (-not $b.Existed) { return (-not $exists) }
    if (-not $exists -or $key.GetValueKind($b.Name).ToString() -ne $b.Type) { return $false }
    $actual = ConvertTo-ValorRegistro $b.Type ($key.GetValue($b.Name, $null, [Microsoft.Win32.RegistryValueOptions]::DoNotExpandEnvironmentNames))
    $expected = ConvertTo-ValorRegistro $b.Type $b.Value
    if ($expected -is [array]) {
        if ($actual -isnot [array] -or $actual.Length -ne $expected.Length) { return $false }
        for ($i=0; $i -lt $expected.Length; $i++) {
            if ($expected[$i] -is [string]) {
                if (-not [string]::Equals($actual[$i], $expected[$i], [StringComparison]::Ordinal)) { return $false }
            } elseif ($actual[$i] -ne $expected[$i]) { return $false }
        }
        return $true
    }
    if ($expected -is [string]) { return [string]::Equals($actual, $expected, [StringComparison]::Ordinal) }
    return ($actual -eq $expected)
}
function Restaurar-ValorRegistro($b) {
    $ErrorActionPreference = 'Stop'
    $path = Resolve-CaminhoRegistro $b.Path -Restaurar
    if (-not (Test-RegistroRestaurado $b $path)) {
        if ($b.Existed) {
            $valor = ConvertTo-ValorRegistro $b.Type $b.Value
            if (-not (Test-Path -LiteralPath $path -ErrorAction Stop)) { New-Item -Path $path -Force -ErrorAction Stop | Out-Null }
            New-ItemProperty -LiteralPath $path -Name $b.Name -Value $valor -PropertyType $b.Type -Force -ErrorAction Stop | Out-Null
        } else { Remove-ItemProperty -LiteralPath $path -Name $b.Name -Force -ErrorAction Stop }
    }
    $path = Resolve-CaminhoRegistro $b.Path -Restaurar
    if (-not (Test-RegistroRestaurado $b $path)) { throw 'Estado original do registro nao confirmado.' }
}
function Restaurar-PlanoOriginal($estado) {
    $ErrorActionPreference = 'Stop'
    $destino = ConvertTo-PlanoGuid $estado.Guid
    if ((Get-PlanoAtivo) -ne $destino) {
        Assert-BackupPlanoInalterado $estado
        $codigo = Executar-Nativo 'powercfg.exe' @('/setactive', $destino)
        if ($codigo -ne 0) { throw "Restauracao do plano falhou (codigo $codigo)." }
    }
    if ((Get-PlanoAtivo) -ne $destino) { throw 'Plano original nao confirmado.' }
}
# Archive only an unchanged snapshot, with a unique destination and no overwrite.
function Arquivar-BackupRestaurado($estado, [string]$Tipo) {
    $ErrorActionPreference = 'Stop'
    if (-not $estado.Existe) { return }
    if ($Tipo -eq 'registro') {
        Assert-BackupRegistroInalterado $estado
        $arquivo = $Global:SCBackupFile; $ext = '.json'
    } elseif ($Tipo -eq 'plano') {
        Assert-BackupPlanoInalterado $estado
        $arquivo = $Global:SCPlanoFile; $ext = '.txt'
    } else { throw 'Tipo de backup invalido.' }
    $destino = Join-Path ([IO.Path]::GetDirectoryName($arquivo)) ($Tipo + '_restaurado_' + (Get-Date -Format 'yyyyMMdd_HHmmss') + '_' + [guid]::NewGuid().ToString('N') + $ext)
    [IO.File]::Move($arquivo, $destino)
    $lido = [IO.File]::ReadAllText($destino, [Text.UTF8Encoding]::new($false, $true))
    if (-not [string]::Equals($lido, $estado.Texto, [StringComparison]::Ordinal) -or [IO.File]::Exists($arquivo)) { throw 'Arquivamento do backup nao confirmado; preserve os arquivos.' }
}
function Desfazer($o) {
    $ErrorActionPreference = 'Stop'
    $registro = Get-BackupEstado
    $backup = @($registro.Itens)
    # Conservative preflight: invalid/ambiguous identity or backup blocks all writes.
    Assert-BackupRegistroSemAmbiguidade $backup
    foreach ($b in $backup) { $null = Resolve-CaminhoRegistro $b.Path -Restaurar }
    $plano = Get-BackupPlanoEstado
    Assert-BackupRegistroInalterado $registro
    Assert-BackupPlanoInalterado $plano
    $itens = @(); $pendentes = @(); $n = 0; $planoOk = $false; $persistenciaOk = $true
    if ($backup.Count) { Etapa 'Restaurando valores originais do registro' 30 }
    foreach ($b in $backup) {
        Checar-Cancelamento
        $nome = "$($b.Path)\$($b.Name)"
        try {
            Assert-BackupRegistroInalterado $registro
            Assert-BackupPlanoInalterado $plano
            Restaurar-ValorRegistro $b
            $n++
            $itens += @{ Item = $nome; Ok = $true; Resultado = 'Estado original verificado' }
            Log "  restaurado: $nome" 'ok'
        } catch {
            $pendentes += $b
            $itens += @{ Item = $nome; Ok = $false; Resultado = "$($_.Exception.Message)" }
            Log "  falhou: $nome - $($_.Exception.Message)" 'erro'
        }
    }
    if ($plano.Existe) {
        Etapa 'Restaurando plano de energia' 80
        try {
            Assert-BackupRegistroInalterado $registro
            Assert-BackupPlanoInalterado $plano
            Restaurar-PlanoOriginal $plano
            $planoOk = $true
            $itens += @{ Item = 'Plano de energia'; Ok = $true; Resultado = 'Plano original verificado' }
            Log 'Plano original verificado.' 'ok'
        } catch {
            $itens += @{ Item = 'Plano de energia'; Ok = $false; Resultado = "$($_.Exception.Message)" }
            Log "Falha ao restaurar plano: $($_.Exception.Message)" 'erro'
        }
    }
    # Retire only verified entries, after all restoration attempts. If persistence
    # fails, the result must not promise that the pending set was updated.
    try {
        if ($n -gt 0) {
            if ($pendentes.Count) { Salvar-BackupRegistro $registro $pendentes }
            else { Arquivar-BackupRestaurado $registro 'registro' }
        }
    } catch { $persistenciaOk = $false; Log "Falha ao conciliar backup de registro: $($_.Exception.Message)" 'erro' }
    if ($planoOk) {
        try { Arquivar-BackupRestaurado $plano 'plano' }
        catch { $persistenciaOk = $false; Log "Falha ao arquivar backup de energia: $($_.Exception.Message)" 'erro' }
    }
    $falhas = @($itens | Where-Object { -not $_.Ok }).Count
    Log ("Restauracao: {0} item(ns) verificado(s), {1} falha(s)." -f ($itens.Count-$falhas), $falhas) 'info'
    return @{ restaurados = $n; planoRestaurado = $planoOk; itens = $itens; falhas = $falhas; persistenciaOk = $persistenciaOk }
}
