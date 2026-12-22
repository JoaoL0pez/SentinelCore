
# =====================================================================
# 1. DIAGNÓSTICO + RELATÓRIO
# =====================================================================
function Add-ItemDiag($secao, $nome, $valor, $status = 'ok', [string]$regraScore = '') {
    [void]$Global:SC.Relatorio.Add([pscustomobject]@{ Secao = $secao; Nome = $nome; Valor = "$valor"; Status = $status; RegraScore = $regraScore })
    $nivel = switch ($status) { 'erro' { 'erro' } 'aviso' { 'aviso' } 'desconhecido' { 'aviso' } default { 'detalhe' } }
    Log ("  {0}: {1}" -f $nome, $valor) $nivel
}

# Coletas delimitadas: erro de consulta não equivale a ausência de proteção.
function Invoke-ColetaDiag([scriptblock]$consulta) {
    $ErrorActionPreference = 'Stop'
    try {
        $dados = @(& $consulta | Where-Object { $null -ne $_ })
        return @{ Ok = $true; Dados = $dados }
    } catch {
        return @{ Ok = $false; Dados = @() }
    }
}
function Coletar-SegurancaDiag {
    $s = 'Segurança'
    $q = Invoke-ColetaDiag { Get-CimInstance -Namespace root\SecurityCenter2 -ClassName AntiVirusProduct -ErrorAction Stop }
    if (-not $q.Ok) { Add-ItemDiag $s 'Antivírus' 'Consulta indisponível' 'desconhecido' }
    elseif (-not $q.Dados.Count) { Add-ItemDiag $s 'Antivírus' 'Nenhum produto retornado pelo Security Center; verificar proteção' 'desconhecido' }
    else {
        foreach ($av in $q.Dados) {
            $nome = "Antivírus: $($av.displayName)"
            [uint32]$estadoNumerico = 0
            if (-not [uint32]::TryParse("$($av.productState)", [ref]$estadoNumerico) -or $estadoNumerico -gt 16777215) {
                Add-ItemDiag $s $nome 'Estado indisponível ou inválido' 'desconhecido'; continue
            }
            $hex = '{0:X6}' -f $estadoNumerico
            $estado = $hex.Substring(2, 2); $assinatura = $hex.Substring(4, 2)
            if ($estado -notin '00','01','10','11' -or $assinatura -notin '00','10') {
                Add-ItemDiag $s $nome 'Estado não interpretado; verificar no produto' 'desconhecido'; continue
            }
            $ativo = $estado -in '10','11'; $atual = $assinatura -eq '00'
            $stAv = if ($ativo -and $atual) { 'ok' } elseif ($ativo) { 'aviso' } else { 'erro' }
            Add-ItemDiag $s $nome ("{0}, {1}" -f $(if ($ativo) { 'ativo' } else { 'DESATIVADO' }), $(if ($atual) { 'atualizado' } else { 'DESATUALIZADO' })) $stAv
        }
    }
    $q = Invoke-ColetaDiag { Get-NetFirewallProfile -ErrorAction Stop }
    foreach ($nome in 'Domain','Private','Public') {
        $fw = @($q.Dados | Where-Object Name -eq $nome)
        $enabled = if ($fw.Count -eq 1) { "$($fw[0].Enabled)" } else { '' }
        if (-not $q.Ok -or $enabled -notin 'True','False') { Add-ItemDiag $s "Firewall ($nome)" 'Estado indisponível' 'desconhecido' }
        elseif ($enabled -eq 'True') { Add-ItemDiag $s "Firewall ($nome)" 'ativo' 'ok' }
        else { Add-ItemDiag $s "Firewall ($nome)" 'DESATIVADO' 'erro' }
    }
    $q = Invoke-ColetaDiag { Get-BitLockerVolume -MountPoint $env:SystemDrive -ErrorAction Stop }
    $nome = "BitLocker ($env:SystemDrive)"
    $protecao = if ($q.Dados.Count -eq 1) { "$($q.Dados[0].ProtectionStatus)" } else { '' }
    if (-not $q.Ok -or $protecao -notin 'On','Off') { Add-ItemDiag $s $nome 'Estado indisponível' 'desconhecido' }
    elseif ($protecao -eq 'On') { Add-ItemDiag $s $nome 'proteção ativa' 'ok' }
    else { Add-ItemDiag $s $nome 'proteção desativada' 'aviso' }
    $q = Invoke-ColetaDiag { Get-ItemProperty 'HKLM:\SOFTWARE\Microsoft\Windows\CurrentVersion\Policies\System' -Name EnableLUA -ErrorAction Stop }
    $uac = if ($q.Dados.Count -eq 1) { "$($q.Dados[0].EnableLUA)" } else { '' }
    $nome = 'Controle de Conta de Usuário (UAC)'
    if (-not $q.Ok -or $uac -notin '0','1') { Add-ItemDiag $s $nome 'Estado indisponível' 'desconhecido' }
    elseif ($uac -eq '1') { Add-ItemDiag $s $nome 'ativo' 'ok' }
    else { Add-ItemDiag $s $nome 'DESATIVADO' 'erro' }
}
function Coletar-BateriaDiag {
    $q = Invoke-ColetaDiag { Get-CimInstance -ClassName Win32_Battery -ErrorAction Stop }
    if (-not $q.Ok) { Add-ItemDiag 'Hardware' 'Saúde da bateria' 'Consulta indisponível' 'desconhecido'; return }
    if (-not $q.Dados.Count) { Add-ItemDiag 'Hardware' 'Saúde da bateria' 'Nenhuma bateria retornada pelo provedor' 'nao_aplicavel'; return }
    $f = Invoke-ColetaDiag { Get-CimInstance -Namespace root\wmi -ClassName BatteryFullChargedCapacity -ErrorAction Stop }
    $p = Invoke-ColetaDiag { Get-CimInstance -Namespace root\wmi -ClassName BatteryStaticData -ErrorAction Stop }
    # Não combinar capacidades de baterias distintas.
    if (-not $f.Ok -or -not $p.Ok -or $q.Dados.Count -ne 1 -or $f.Dados.Count -ne 1 -or $p.Dados.Count -ne 1 -or
        -not $f.Dados[0].InstanceName -or $f.Dados[0].InstanceName -ne $p.Dados[0].InstanceName -or
        $f.Dados[0].FullChargedCapacity -le 0 -or -not $p.Dados[0].DesignedCapacity -or $p.Dados[0].DesignedCapacity -le 0) {
        Add-ItemDiag 'Hardware' 'Saúde da bateria' 'Capacidade não verificada' 'desconhecido'; return
    }
    $saude = [double]$f.Dados[0].FullChargedCapacity / $p.Dados[0].DesignedCapacity * 100
    Add-ItemDiag 'Hardware' 'Saúde da bateria' ("{0:N0}% da capacidade original" -f $saude) $(if ($saude -lt 60) { 'aviso' } else { 'ok' })
}

function Diagnostico($o) {
    $chamado = "$(Opt $o 'chamado' '')".Trim()
    $comAnalise = Opt $o 'analise' $true
    $Global:SC.Relatorio.Clear(); $Global:SC.Achados.Clear(); $Global:SC.Correcoes.Clear()
    $os   = Get-CimInstance Win32_OperatingSystem
    $cs   = Get-CimInstance Win32_ComputerSystem
    $bios = Get-CimInstance Win32_BIOS
    $cpu  = Get-CimInstance Win32_Processor | Select-Object -First 1

    # --- Identificação
    Etapa 'Identificação da estação' 5
    $s = 'Identificação'
    Add-ItemDiag $s 'Nome do computador' $env:COMPUTERNAME
    Add-ItemDiag $s 'Domínio / grupo de trabalho' $cs.Domain
    Add-ItemDiag $s 'Usuário logado' $cs.UserName
    Add-ItemDiag $s 'Fabricante / modelo' ("{0} {1}" -f $cs.Manufacturer, $cs.Model)
    Add-ItemDiag $s 'Número de série' $bios.SerialNumber
    Add-ItemDiag $s 'Sistema' ("{0} (build {1})" -f $os.Caption, $os.BuildNumber)
    $uptime = (Get-Date) - $os.LastBootUpTime
    Add-ItemDiag $s 'Ligado desde (último boot)' ("{0:dd/MM/yyyy HH:mm} - há {1} dia(s) e {2} h" -f $os.LastBootUpTime, $uptime.Days, $uptime.Hours) $(if ($uptime.TotalDays -gt 7) { 'aviso' } else { 'ok' }) -regraScore 'UPTIME-001'
    $desl = Get-UltimoDesligamento
    Add-ItemDiag $s 'Último desligamento' $desl.Texto $(if ($desl.Inesperado) { 'erro' } else { 'ok' })
    if ((Get-ItemProperty 'HKLM:\SYSTEM\CurrentControlSet\Control\Session Manager\Power').HiberbootEnabled -eq 1) {
        Add-ItemDiag $s 'Inicialização Rápida' 'ativa: "Desligar" não reinicia o Windows de verdade, só "Reiniciar" limpa a memória' 'info'
    }

    # --- Hardware
    Etapa 'Hardware: processador, memória, discos e bateria' 15
    $s = 'Hardware'
    Add-ItemDiag $s 'Processador' ("{0} ({1} núcleos / {2} threads)" -f $cpu.Name.Trim(), $cpu.NumberOfCores, $cpu.NumberOfLogicalProcessors)
    $cargaCpu = [double](Get-CimInstance Win32_PerfFormattedData_PerfOS_Processor -Filter "Name='_Total'").PercentProcessorTime
    Add-ItemDiag $s 'Uso de CPU agora' ("{0:N0}%" -f $cargaCpu) $(if ($cargaCpu -ge 85) { 'aviso' } else { 'ok' }) -regraScore 'CPU-001'
    $ramTotal = [double]$os.TotalVisibleMemorySize * 1KB; $ramLivre = [double]$os.FreePhysicalMemory * 1KB
    $usoRam = 100 - $ramLivre / $ramTotal * 100
    $stRam = 'ok'; if ($ramTotal -lt 7.5GB) { $stRam = 'aviso' }; if ($usoRam -ge 85) { $stRam = 'aviso' }
    Add-ItemDiag $s 'Memória RAM' ("{0:N0}% em uso - {1} de {2}, {3} livre" -f $usoRam, (FormatTam ($ramTotal - $ramLivre)), (FormatTam $ramTotal), (FormatTam $ramLivre)) $stRam -regraScore 'RAM-001'
    $pentes = @(Get-CimInstance Win32_PhysicalMemory)
    $velocidade = ($pentes | Measure-Object ConfiguredClockSpeed -Maximum).Maximum
    $slots = (Get-CimInstance Win32_PhysicalMemoryArray | Measure-Object MemoryDevices -Sum).Sum
    $txtPentes = "{0} pente(s): {1}{2}{3}" -f $pentes.Count, (($pentes | ForEach-Object { FormatTam $_.Capacity }) -join ' + '),
        $(if ($velocidade) { " a $velocidade MHz" } else { '' }), $(if ($slots) { " ($slots slots na placa)" } else { '' })
    $umPente = ($pentes.Count -eq 1)
    Add-ItemDiag $s 'Pentes de memória' ($txtPentes + $(if ($umPente) { ' - pente único: adicionar outro igual ativa o dual channel (mais rápido)' } else { '' })) $(if ($umPente) { 'aviso' } else { 'ok' })
    foreach ($d in Get-PhysicalDisk) {
        $rel = $d | Get-StorageReliabilityCounter
        $extra = ''
        if ($rel.Wear) { $extra += " | desgaste $($rel.Wear)%" }
        if ($rel.Temperature) { $extra += " | $($rel.Temperature) °C" }
        if ($rel.PowerOnHours) { $extra += " | $($rel.PowerOnHours) h ligado" }
        $stDisco = 'ok'
        if ($d.HealthStatus -ne 'Healthy' -or $rel.Wear -gt 80) { $stDisco = 'erro' } elseif ($d.MediaType -eq 'HDD') { $stDisco = 'aviso' }
        Add-ItemDiag $s ("Disco: {0}" -f $d.FriendlyName) ("{0} {1} - saúde: {2}{3}" -f $d.MediaType, (FormatTam $d.Size), $d.HealthStatus, $extra) $stDisco
    }
    foreach ($v in Get-Volume | Where-Object { $_.DriveLetter -and $_.Size -gt 0 -and $_.DriveType -eq 'Fixed' }) {
        $pct = $v.SizeRemaining / $v.Size * 100
        $stVol = 'ok'; if ($pct -lt 15) { $stVol = 'aviso' }; if ($pct -lt 5) { $stVol = 'erro' }
        Add-ItemDiag $s ("Unidade {0}:" -f $v.DriveLetter) ("{0} livres de {1} ({2:N0}%)" -f (FormatTam $v.SizeRemaining), (FormatTam $v.Size), $pct) $stVol -regraScore $(if ("$($v.DriveLetter):" -eq $env:SystemDrive) { 'DISK-SYSTEM-FREE-001' } else { '' })
    }
    Coletar-BateriaDiag

    # --- Segurança
    Etapa 'Segurança: antivírus, firewall e criptografia' 28
    $s = 'Segurança'
    Coletar-SegurancaDiag

    # --- Atualizações
    Etapa 'Atualizações e dispositivos' 38
    $s = 'Atualizações'
    $ultima = Get-HotFix | Where-Object InstalledOn | Sort-Object InstalledOn -Descending | Select-Object -First 1
    if ($ultima) {
        $dias = [int]((Get-Date) - $ultima.InstalledOn).TotalDays
        Add-ItemDiag $s 'Última atualização instalada' ("{0} em {1:dd/MM/yyyy} ({2} dias)" -f $ultima.HotFixID, $ultima.InstalledOn, $dias) $(if ($dias -gt 45) { 'erro' } elseif ($dias -gt 30) { 'aviso' } else { 'ok' })
    }
    $pend = (Test-Path 'HKLM:\SOFTWARE\Microsoft\Windows\CurrentVersion\Component Based Servicing\RebootPending') -or
            (Test-Path 'HKLM:\SOFTWARE\Microsoft\Windows\CurrentVersion\WindowsUpdate\Auto Update\RebootRequired')
    Add-ItemDiag $s 'Reinicialização pendente' $(if ($pend) { 'SIM - reinicie para concluir atualizações' } else { 'não' }) $(if ($pend) { 'aviso' } else { 'ok' }) -regraScore 'REBOOT-001'
    # 22 = desativado pelo usuário, 24/45 = dispositivo desconectado (não é problema)
    $prob = @(Get-CimInstance Win32_PnPEntity | Where-Object { $_.ConfigManagerErrorCode -and $_.ConfigManagerErrorCode -notin 22, 24, 45 })
    Add-ItemDiag $s 'Dispositivos com problema' $(if ($prob) { ($prob | ForEach-Object { $_.Name }) -join '; ' } else { 'nenhum' }) $(if ($prob) { 'aviso' } else { 'ok' }) -regraScore 'PNP-001'

    # --- Rede
    Etapa 'Rede e conectividade' 45
    $s = 'Rede'
    foreach ($n in Get-NetIPConfiguration | Where-Object { $_.IPv4DefaultGateway }) {
        Add-ItemDiag $s ("Adaptador: {0}" -f $n.InterfaceAlias) ("IP {0} | gateway {1} | DNS {2}" -f ($n.IPv4Address.IPAddress -join ', '), $n.IPv4DefaultGateway.NextHop, (($n.DNSServer.ServerAddresses | Select-Object -Unique) -join ', '))
    }
    $internet = Test-NetConnection -ComputerName 'www.microsoft.com' -Port 443 -InformationLevel Quiet -WarningAction SilentlyContinue
    Add-ItemDiag $s 'Acesso à internet (HTTPS)' $(if ($internet) { 'OK' } else { 'FALHOU' }) $(if ($internet) { 'ok' } else { 'erro' })

    # --- Desempenho
    Etapa 'Desempenho e inicialização' 52
    $s = 'Desempenho'
    $startup = @(Get-CimInstance Win32_StartupCommand)
    Add-ItemDiag $s 'Programas na inicialização' $startup.Count $(if ($startup.Count -gt 12) { 'aviso' } else { 'ok' }) -regraScore 'STARTUP-001'
    $plano = (powercfg /getactivescheme) -replace '.*\((.*)\).*', '$1'
    Add-ItemDiag $s 'Plano de energia' $plano
    $tempUsuarios = 0
    foreach ($p in Get-PerfisUsuarios) { $tempUsuarios += [double](Get-ChildItem (Join-Path $p.FullName 'AppData\Local\Temp') -Recurse -Force -File | Measure-Object Length -Sum).Sum }
    Add-ItemDiag $s 'Temporários (todos os usuários)' (FormatTam $tempUsuarios) $(if ($tempUsuarios -gt 2GB) { 'aviso' } else { 'ok' })
    $top = Get-Process | Sort-Object WorkingSet64 -Descending | Select-Object -First 5 | ForEach-Object { "{0} ({1})" -f $_.ProcessName, (FormatTam $_.WorkingSet64) }
    Add-ItemDiag $s 'Maiores consumidores de memória' ($top -join '; ')

    if ($comAnalise) { Analisar-Problemas 58 92 }

    Etapa 'Gerando relatório' 95
    $arq = Exportar-Relatorio $chamado
    $res = Resumo-Diagnostico
    Log ("Resumo: índice de saúde {0}/100 - {1} crítico(s), {2} aviso(s)" -f $res.saude, $res.erros, $res.avisos) $(if ($res.erros) { 'erro' } elseif ($res.avisos -or $res.desconhecidos) { 'aviso' } else { 'ok' })
    if ($res.desconhecidos) { Log "Coleta incompleta: $($res.desconhecidos) item(ns) não verificado(s)." 'aviso' }
    Log "Relatório salvo: $($arq.Html)" 'ok'
    $res.relatorio = $arq.Nome
    $res.itens = @($Global:SC.Relatorio)
    $res.achados = @($Global:SC.Achados)
    $res.correcoes = @($Global:SC.Correcoes)
    return $res
}

# Closed penalty groups. A group is a scoring policy, not a claim of common root cause.
function Get-SCPenalidadesDiag($relatorio, $achados) {
    $permitidos = @('UPTIME-001','CPU-001','RAM-001','REBOOT-001','PNP-001','STARTUP-001','DISK-SYSTEM-FREE-001')
    $grupos = @{}; $erros = 0; $avisos = 0
    foreach ($fonte in @(@{ Itens = $relatorio; Campo = 'Status' }, @{ Itens = $achados; Campo = 'Gravidade' })) {
        foreach ($item in $fonte.Itens) {
            $estado = $item.($fonte.Campo)
            if ($estado -cnotin 'erro','aviso') { continue }
            $id = $item.RegraScore
            if ($id -is [string] -and $id -cin $permitidos) {
                $peso = if ($estado -ceq 'erro') { 12 } else { 4 }
                if (-not $grupos.ContainsKey($id) -or $peso -gt $grupos[$id]) { $grupos[$id] = $peso }
            } elseif ($estado -ceq 'erro') { $erros++ }
            else { $avisos++ }
        }
    }
    foreach ($peso in $grupos.Values) {
        if ($peso -eq 12) { $erros++ } else { $avisos++ }
    }
    return @{ erros = $erros; avisos = $avisos }
}

# A numeric index is not an assertion of overall health. Severity remains visible.
function Get-SCRotuloScore($nivel, $desconhecidos) {
    $rotulo = switch -CaseSensitive ($nivel) {
        'critico' { 'Crítico' }
        'atencao' { 'Requer atenção' }
        'sem_penalidades' { if ($desconhecidos) { 'Coleta incompleta' } else { 'Sem penalidades conhecidas' } }
        default { 'Índice histórico (regra anterior ou não identificada)' }
    }
    if ($desconhecidos -and $nivel -cne 'sem_penalidades') { $rotulo += ' / coleta incompleta' }
    return $rotulo
}

function Resumo-Diagnostico {
    $penalidades = Get-SCPenalidadesDiag $Global:SC.Relatorio $Global:SC.Achados
    $erros = $penalidades.erros; $avisos = $penalidades.avisos
    $ok     = @($Global:SC.Relatorio | Where-Object Status -eq 'ok').Count
    $desconhecidos = @($Global:SC.Relatorio | Where-Object Status -eq 'desconhecido').Count + @($Global:SC.Achados | Where-Object Gravidade -eq 'desconhecido').Count
    $naoAplicaveis = @($Global:SC.Relatorio | Where-Object Status -eq 'nao_aplicavel').Count + @($Global:SC.Achados | Where-Object Gravidade -eq 'nao_aplicavel').Count
    $saude  = [math]::Max(0, 100 - 12 * $erros - 4 * $avisos)
    $nivel = if ($erros) { 'critico' } elseif ($avisos) { 'atencao' } else { 'sem_penalidades' }
    $rotulo = Get-SCRotuloScore $nivel $desconhecidos
    $Global:SC.Saude = @{ valor = $saude; rotulo = $rotulo; desconhecidos = $desconhecidos; nivelScore = $nivel; politicaScore = 'agrupado-v1'; data = (Get-Date -Format 'dd/MM/yyyy HH:mm') }
    if ($Global:Estado) { $Global:Estado.Saude = $Global:SC.Saude }
    return [ordered]@{ saude = $saude; rotulo = $rotulo; erros = $erros; avisos = $avisos; ok = $ok; desconhecidos = $desconhecidos; naoAplicaveis = $naoAplicaveis; nivelScore = $nivel; politicaScore = 'agrupado-v1'; relatorio = '' }
}

function Exportar-Relatorio([string]$chamado = '') {
    $base = "{0}_{1:yyyy-MM-dd_HH-mm}" -f $env:COMPUTERNAME, (Get-Date)
    $arq = Join-Path $Global:SCPastaRelatorio "$base.html"
    $arqJson = Join-Path $Global:SCPastaRelatorio "$base.json"
    $esc = { param($t) [System.Net.WebUtility]::HtmlEncode("$t") }
    $r = Resumo-Diagnostico
    $corSaude = if ($r.nivelScore -eq 'critico') { '#c0392b' } elseif ($r.desconhecidos -or $r.nivelScore -eq 'atencao') { '#c27c0e' } else { '#667085' }
    $empresaTxt = if ($Global:SCConfig.Empresa) { $Global:SCConfig.Empresa } else { 'Departamento de TI' }
    $tecnico = if ($Global:SCConfig.Tecnico) { $Global:SCConfig.Tecnico } else { $env:USERNAME }
    $sb = New-Object System.Text.StringBuilder
    [void]$sb.Append(@"
<!doctype html><html lang="pt-BR"><head><meta charset="utf-8"><meta name="viewport" content="width=device-width,initial-scale=1">
<title>Relatório técnico - $env:COMPUTERNAME</title><style>
:root{--navy:#0f2742;--ink:#1d2939;--mut:#667085;--line:#e4e7ec;--bg:#f2f4f7;--ok:#1f8a5b;--warn:#c27c0e;--err:#c0392b}
*{box-sizing:border-box}body{font-family:"Segoe UI",Arial,sans-serif;background:var(--bg);color:var(--ink);margin:0}
.top{background:var(--navy);color:#fff;padding:26px 40px;display:flex;justify-content:space-between;align-items:center;gap:20px}
.top small{opacity:.7;text-transform:uppercase;letter-spacing:.12em;font-size:11px}.top h1{margin:4px 0 0;font-size:22px;font-weight:600}
.marca{font-weight:700;letter-spacing:.04em;font-size:13px;opacity:.85;text-align:right}
.wrap{max-width:1000px;margin:0 auto;padding:28px 40px 48px}
.meta{display:grid;grid-template-columns:repeat(3,1fr);gap:1px;background:var(--line);border:1px solid var(--line);border-radius:10px;overflow:hidden;margin-bottom:22px}
.meta div{background:#fff;padding:12px 16px}.meta span{display:block;font-size:11px;color:var(--mut);text-transform:uppercase;letter-spacing:.06em}.meta b{font-weight:600;font-size:14px}
.resumo{display:grid;grid-template-columns:200px repeat(3,1fr);gap:14px;margin-bottom:26px}
.card{background:#fff;border:1px solid var(--line);border-radius:10px;padding:16px 18px}.card b{font-size:28px;display:block;line-height:1.1}.card span{color:var(--mut);font-size:13px}
.score{display:flex;align-items:center;gap:14px}.anel{width:72px;height:72px;border-radius:50%;background:conic-gradient($corSaude calc($($r.saude)*1%),#e4e7ec 0);display:grid;place-items:center}
.anel i{width:56px;height:56px;border-radius:50%;background:#fff;display:grid;place-items:center;font-style:normal;font-weight:700;font-size:18px;color:$corSaude}
h2{font-size:13px;text-transform:uppercase;letter-spacing:.1em;color:var(--mut);margin:28px 0 10px}
table{width:100%;border-collapse:collapse;background:#fff;border:1px solid var(--line);border-radius:10px;overflow:hidden}
td{padding:10px 14px;border-bottom:1px solid var(--line);vertical-align:top;font-size:13.5px}tr:last-child td{border-bottom:0}td:first-child{width:34%;color:var(--mut)}
.tag{display:inline-block;font-size:11px;font-weight:600;padding:2px 8px;border-radius:20px;margin-right:6px}
.t-ok{background:#e7f5ee;color:var(--ok)}.t-aviso{background:#fdf3e1;color:var(--warn)}.t-erro{background:#fbe9e7;color:var(--err)}.t-info,.t-nao_aplicavel{background:#eef2f6;color:#475467}.t-desconhecido{background:#fdf3e1;color:var(--warn)}
.achado{background:#fff;border:1px solid var(--line);border-left:4px solid var(--mut);border-radius:8px;padding:12px 16px;margin-bottom:10px}
.achado.erro{border-left-color:var(--err)}.achado.aviso{border-left-color:var(--warn)}.achado h3{margin:4px 0 6px;font-size:14.5px}.achado p{margin:4px 0;font-size:13px;color:#344054}
.rodape{margin-top:36px;font-size:12px;color:var(--mut);border-top:1px solid var(--line);padding-top:14px;display:flex;justify-content:space-between}
@media print{body{background:#fff}.top{-webkit-print-color-adjust:exact;print-color-adjust:exact}.achado,table{break-inside:avoid}}
</style></head><body>
<div class="top"><div><small>Relatório técnico de estação de trabalho</small><h1>$(& $esc $env:COMPUTERNAME)</h1></div>
<div class="marca">$(& $esc $empresaTxt)<br><span style="font-weight:400;opacity:.7">$Global:SCNome v$Global:SCVersao</span></div></div>
<div class="wrap">
<div class="meta">
<div><span>Gerado em</span><b>$(Get-Date -Format 'dd/MM/yyyy HH:mm')</b></div>
<div><span>Técnico responsável</span><b>$(& $esc $tecnico)</b></div>
<div><span>Chamado</span><b>$(if ($chamado) { & $esc $chamado } else { '—' })</b></div>
</div>
<p>Política agrupado-v1: índice heurístico, não comparável diretamente ao índice anterior; não certifica saúde integral.</p>
<div class="resumo">
<div class="card score"><div class="anel"><i>$($r.saude)</i></div><div><span>Índice heurístico (legado)</span><br><b style="font-size:16px;color:$corSaude">$($r.rotulo)</b></div></div>
<div class="card"><b style="color:var(--err)">$($r.erros)</b><span>penalidades críticas</span></div>
<div class="card"><b style="color:var(--warn)">$($r.avisos)</b><span>penalidades de atenção</span></div>
<div class="card"><b style="color:var(--ok)">$($r.ok)</b><span>itens verificados OK</span></div>
</div>
"@)
    if ($r.desconhecidos) { [void]$sb.Append("<p><b>Coleta incompleta:</b> $($r.desconhecidos) item(ns) não verificado(s). O índice considera os achados conhecidos, não comprova saúde integral.</p>") }
    if ($Global:SC.Achados.Count) {
        $ordem = @{ erro = 0; aviso = 1; info = 2 }
        $rot = @{ erro = 'Crítico'; aviso = 'Atenção'; info = 'Informativo'; desconhecido = 'Desconhecido'; nao_aplicavel = 'Não aplicável' }
        [void]$sb.Append("<h2>Problemas identificados e causas prováveis</h2>")
        foreach ($a in $Global:SC.Achados | Sort-Object { $ordem[$_.Gravidade] }) {
            [void]$sb.Append("<div class='achado $($a.Gravidade)'><span class='tag t-$($a.Gravidade)'>$($rot[$a.Gravidade])</span><span class='tag t-info'>$(& $esc $a.Categoria)</span>")
            [void]$sb.Append("<h3>$(& $esc $a.Problema)</h3><p><b>Evidência:</b> $(& $esc $a.Evidencia)</p><p><b>Recomendação:</b> $(& $esc $a.Solucao)</p></div>")
        }
    }
    $rotSt = @{ info = 'Informativo'; ok = 'OK'; aviso = 'Atenção'; erro = 'Crítico'; desconhecido = 'Desconhecido'; nao_aplicavel = 'Não aplicável' }
    foreach ($g in $Global:SC.Relatorio | Group-Object Secao) {
        [void]$sb.Append("<h2>$(& $esc $g.Name)</h2><table>")
        foreach ($i in $g.Group) {
            [void]$sb.Append("<tr><td>$(& $esc $i.Nome)</td><td><span class='tag t-$($i.Status)'>$($rotSt[$i.Status])</span>$(& $esc $i.Valor)</td></tr>")
        }
        [void]$sb.Append("</table>")
    }
    [void]$sb.Append("<div class='rodape'><span>Documento gerado automaticamente. Nenhum arquivo pessoal foi lido ou alterado.</span><span>$(& $esc $env:COMPUTERNAME) · $(Get-Date -Format 'dd/MM/yyyy')</span></div></div></body></html>")
    [IO.File]::WriteAllText($arq, $sb.ToString(), (New-Object Text.UTF8Encoding $true))

    # Versão estruturada (para painel central, planilha ou BI)
    $json = [ordered]@{
        estacao = $env:COMPUTERNAME; gerado = (Get-Date -Format 's'); empresa = $Global:SCConfig.Empresa; tecnico = $tecnico; chamado = $chamado
        versao = $Global:SCVersao; saude = $r.saude; rotulo = $r.rotulo; criticos = $r.erros; avisos = $r.avisos; desconhecidos = $r.desconhecidos; naoAplicaveis = $r.naoAplicaveis
        politicaScore = $r.politicaScore; nivelScore = $r.nivelScore
        itens = @($Global:SC.Relatorio); achados = @($Global:SC.Achados)
    }
    [IO.File]::WriteAllText($arqJson, (ConvertTo-Json -InputObject $json -Depth 6), (New-Object Text.UTF8Encoding $false))
    return @{ Html = $arq; Json = $arqJson; Nome = (Split-Path -Leaf $arq) }
}
