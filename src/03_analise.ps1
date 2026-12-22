
# =====================================================================
# 2. ANÁLISE DE PROBLEMAS - identifica sintomas e aponta causas prováveis
# =====================================================================
# Correções são DADOS (tipo + parâmetro), executadas por um despachante fixo.
# Nada é montado como código a partir de nomes de dispositivos (corrige risco de injeção do original).
function Achado($categoria, $problema, $evidencia, $solucao, $gravidade = 'aviso', $tipo = $null, $param = $null, $descCorrecao = $null, [string]$regraScore = '') {
    [void]$Global:SC.Achados.Add([pscustomobject]@{
        Categoria = $categoria; Problema = $problema; Evidencia = "$evidencia"; Solucao = $solucao; Gravidade = $gravidade; Correcao = $descCorrecao; RegraScore = $regraScore })
    if ($tipo -and -not ($Global:SC.Correcoes | Where-Object Descricao -eq $descCorrecao)) {
        [void]$Global:SC.Correcoes.Add([pscustomobject]@{ Id = $Global:SC.Correcoes.Count + 1; Descricao = $descCorrecao; Tipo = $tipo; Param = $param
            Reinicia = ($tipo -eq 'reiniciar') })
    }
    $n = switch ($gravidade) { 'erro' { 'erro' } 'aviso' { 'aviso' } default { 'info' } }
    Log ("  [{0}] {1}" -f $categoria, $problema) $n
}

$Global:ProcessosConhecidos = @{
    'MsMpEng' = 'antivírus Defender verificando'; 'NisSrv' = 'antivírus Defender'
    'TiWorker' = 'Windows Update instalando'; 'TrustedInstaller' = 'Windows Update instalando'
    'MoUsoCoreWorker' = 'Windows Update procurando atualizações'; 'wuauserv' = 'Windows Update'
    'SearchIndexer' = 'indexação da pesquisa'; 'SearchProtocolHost' = 'indexação da pesquisa'
    'OneDrive' = 'OneDrive sincronizando'; 'ms-teams' = 'Microsoft Teams'; 'Teams' = 'Microsoft Teams'
    'chrome' = 'Chrome: muitas abas/extensões'; 'msedge' = 'Edge: muitas abas/extensões'; 'firefox' = 'Firefox: muitas abas/extensões'
    'OUTLOOK' = 'Outlook: caixa grande ou indexando'; 'CompatTelRunner' = 'telemetria do Windows'
    'WmiPrvSE' = 'consultas WMI de software de gestão/antivírus'; 'dwm' = 'gerenciador de janelas/driver de vídeo'
    'Memory Compression' = 'Windows comprimindo memória por falta de RAM'
}
function Nome-Amigavel($proc) { $d = $Global:ProcessosConhecidos[$proc]; if ($d) { "$proc ($d)" } else { $proc } }
function Eventos([hashtable]$filtro, [int]$dias) {
    $filtro.StartTime = (Get-Date).AddDays(-$dias)
    return @(Get-WinEvent -FilterHashtable $filtro -ErrorAction SilentlyContinue)
}
function DadoEvento($evento, $nome) {
    return (([xml]$evento.ToXml()).Event.EventData.Data | Where-Object { $_.Name -eq $nome } | Select-Object -First 1).'#text'
}

function Analisar-Problemas([int]$pctIni = 5, [int]$pctFim = 95) {
    $Global:SC.Achados.Clear(); $Global:SC.Correcoes.Clear()
    $passo = ($pctFim - $pctIni) / 6
    $os = Get-CimInstance Win32_OperatingSystem
    $nucleos = [Environment]::ProcessorCount

    # ---------- Medição em tempo real (5 s) ----------
    Etapa 'Análise: medindo CPU, memória e disco por 5 segundos' $pctIni
    $antes = @{}
    Get-Process | ForEach-Object { if ($_.TotalProcessorTime) { $antes[$_.Id] = $_.TotalProcessorTime.TotalMilliseconds } }
    $inicio = Get-Date
    $amostras = for ($i = 0; $i -lt 5; $i++) {
        Start-Sleep -Seconds 1
        $mem = Get-CimInstance Win32_PerfFormattedData_PerfOS_Memory
        $dsk = Get-CimInstance Win32_PerfFormattedData_PerfDisk_PhysicalDisk -Filter "Name='_Total'"
        $cpu = Get-CimInstance Win32_PerfFormattedData_Counters_ProcessorInformation -Filter "Name='_Total'"
        [pscustomobject]@{
            Cpu = [double]$cpu.PercentProcessorTime; Perf = [double]$cpu.PercentProcessorPerformance
            Pages = [double]$mem.PagesPersec; Commit = [double]$mem.PercentCommittedBytesInUse
            Ocioso = [double]$dsk.PercentIdleTime; Fila = [double]$dsk.CurrentDiskQueueLength
        }
    }
    $ms = ((Get-Date) - $inicio).TotalMilliseconds
    $media = { param($p) ($amostras | Measure-Object $p -Average).Average }
    $cpuMedia = & $media 'Cpu'; $perfMedia = & $media 'Perf'; $pages = & $media 'Pages'
    $commit = & $media 'Commit'; $ocioso = & $media 'Ocioso'; $fila = & $media 'Fila'
    Log ("  CPU média {0:N0}% | disco ocioso {1:N0}% | memória comprometida {2:N0}%" -f $cpuMedia, $ocioso, $commit) 'detalhe'

    $topCpu = Get-Process | Where-Object { $antes.ContainsKey($_.Id) -and $_.TotalProcessorTime -and $_.ProcessName -ne 'Idle' } | ForEach-Object {
        [pscustomobject]@{ Nome = $_.ProcessName; Cpu = ($_.TotalProcessorTime.TotalMilliseconds - $antes[$_.Id]) / $ms / $nucleos * 100 }
    } | Group-Object Nome | ForEach-Object { [pscustomobject]@{ Nome = $_.Name; Cpu = ($_.Group | Measure-Object Cpu -Sum).Sum } } |
        Sort-Object Cpu -Descending | Select-Object -First 4
    $txtCpu = ($topCpu | Where-Object { $_.Cpu -ge 2 } | ForEach-Object { "{0} {1:N0}%" -f (Nome-Amigavel $_.Nome), $_.Cpu }) -join '; '
    $topMem = Get-Process | Group-Object ProcessName | ForEach-Object {
        [pscustomobject]@{ Nome = $_.Name; Mem = ($_.Group | Measure-Object WorkingSet64 -Sum).Sum } } | Sort-Object Mem -Descending | Select-Object -First 4
    $txtMem = ($topMem | ForEach-Object { "{0} {1}" -f (Nome-Amigavel $_.Nome), (FormatTam $_.Mem) }) -join '; '

    # ---------- LENTIDÃO ----------
    Etapa 'Análise: causas de lentidão' ([int]($pctIni + $passo))
    $uptime = (Get-Date) - $os.LastBootUpTime
    $fastStartup = (Get-ItemProperty 'HKLM:\SYSTEM\CurrentControlSet\Control\Session Manager\Power').HiberbootEnabled -eq 1
    if ($uptime.TotalDays -ge 5) {
        $sol = 'Reiniciar o computador. Oriente o usuário a usar "Reiniciar" pelo menos 1x por semana'
        if ($fastStartup) { $sol += ' (a Inicialização Rápida está ativa: "Desligar" NÃO limpa a memória, só o "Reiniciar")' }
        Achado 'Lentidão' 'Computador sem reiniciar há muito tempo' ("Ligado há {0} dias" -f [int]$uptime.TotalDays) $sol `
            'aviso' 'reiniciar' $null 'Reiniciar o computador em 2 minutos (o usuário é avisado)' -regraScore 'UPTIME-001'
    }
    if ((Test-Path 'HKLM:\SOFTWARE\Microsoft\Windows\CurrentVersion\Component Based Servicing\RebootPending') -or
        (Test-Path 'HKLM:\SOFTWARE\Microsoft\Windows\CurrentVersion\WindowsUpdate\Auto Update\RebootRequired')) {
        Achado 'Lentidão' 'Atualizações aguardando reinicialização' 'O Windows instalou atualizações e precisa reiniciar para concluir' `
            'Reiniciar o computador; atualizações pendentes deixam o sistema mais lento e instável' 'aviso' 'reiniciar' $null 'Reiniciar o computador em 2 minutos (o usuário é avisado)' -regraScore 'REBOOT-001'
    }
    $ramTotal = [double]$os.TotalVisibleMemorySize * 1KB
    $ramUso = 100 - $os.FreePhysicalMemory / $os.TotalVisibleMemorySize * 100
    if ($ramUso -ge 85 -or $pages -gt 1500 -or $commit -gt 90) {
        Achado 'Lentidão' 'Memória RAM esgotada' ("{0:N0}% da RAM em uso, {1:N0} páginas/s gravadas em disco. Maiores consumidores: {2}" -f $ramUso, $pages, $txtMem) `
            'Fechar programas e abas que não estão em uso. Se acontecer todo dia, a máquina precisa de mais memória RAM' 'aviso' -regraScore 'RAM-001'
    }
    if ($ramTotal -lt 7.5GB) {
        Achado 'Lentidão' 'Pouca memória RAM instalada' ("{0} instalados" -f (FormatTam $ramTotal)) `
            'Para uso corporativo (navegador, Office, Teams) o mínimo é 8 GB; o ideal é 16 GB' 'aviso' -regraScore 'RAM-001'
    }
    if ($cpuMedia -ge 50) {
        Achado 'Lentidão' 'Processador sobrecarregado' ("Uso médio de {0:N0}% durante a medição. Maiores consumidores: {1}" -f $cpuMedia, $txtCpu) `
            'Verificar os programas listados. Se for antivírus ou Windows Update, é temporário: aguarde terminar' 'aviso' -regraScore 'CPU-001'
    }
    $limitacao = Eventos @{ LogName = 'System'; ProviderName = 'Microsoft-Windows-Kernel-Processor-Power'; Id = 37 } 7
    if ($limitacao.Count -gt 0 -or ($cpuMedia -ge 50 -and $perfMedia -gt 0 -and $perfMedia -lt 60)) {
        Achado 'Lentidão' 'Processador reduzindo a velocidade (superaquecimento ou energia)' `
            ("{0} avisos de velocidade limitada nos últimos 7 dias; desempenho atual {1:N0}% do nominal" -f $limitacao.Count, $perfMedia) `
            'Limpar poeira das ventoinhas, verificar pasta térmica e, em notebooks, usar o carregador original' 'aviso'
    }
    if ($ocioso -lt 10 -and $fila -ge 2) {
        Achado 'Lentidão' 'Disco sobrecarregado' ("Disco ocupado {0:N0}% do tempo, {1:N1} operações na fila" -f (100 - $ocioso), $fila) `
            'Normal por alguns minutos após ligar ou durante atualizações. Se for constante, o disco é o gargalo (ver troca por SSD)' 'aviso'
    }
    $partSistema = Get-Partition -DriveLetter $env:SystemDrive[0]
    $discoSistema = Get-PhysicalDisk | Where-Object { "$($_.DeviceId)" -eq "$($partSistema.DiskNumber)" }
    if ($discoSistema.MediaType -eq 'HDD') {
        Achado 'Lentidão' 'Windows instalado em HD mecânico' ("{0} ({1})" -f $discoSistema.FriendlyName, $discoSistema.MediaType) `
            'Trocar por SSD: é a melhoria de velocidade mais perceptível em computadores antigos' 'aviso'
    }
    $volSistema = Get-Volume -DriveLetter $env:SystemDrive[0]
    $livre = $volSistema.SizeRemaining / $volSistema.Size * 100
    if ($livre -lt 10) {
        Achado 'Lentidão' "Pouco espaço livre no disco $env:SystemDrive" ("{0} livres ({1:N0}%)" -f (FormatTam $volSistema.SizeRemaining), $livre) `
            'Rodar a limpeza e mover arquivos grandes para a rede/nuvem. Com menos de 10% livre o Windows fica lento' `
            $(if ($livre -lt 5) { 'erro' } else { 'aviso' }) 'limpeza' $null 'Executar a limpeza segura de arquivos' -regraScore 'DISK-SYSTEM-FREE-001'
    }
    $boots = Eventos @{ LogName = 'Microsoft-Windows-Diagnostics-Performance/Operational'; Id = 100 } 30 | Select-Object -First 5
    if ($boots) {
        $bootSeg = ($boots | ForEach-Object { [double](DadoEvento $_ 'BootTime') } | Measure-Object -Average).Average / 1000
        if ($bootSeg -gt 90) {
            $lentos = Eventos @{ LogName = 'Microsoft-Windows-Diagnostics-Performance/Operational'; Id = 101, 102, 103, 106, 109 } 30 | ForEach-Object {
                $n = DadoEvento $_ 'FriendlyName'; if (-not $n) { $n = DadoEvento $_ 'Name' }; $n
            } | Where-Object { $_ } | Group-Object | Sort-Object Count -Descending | Select-Object -First 5 | ForEach-Object { $_.Name }
            $ev = "Tempo médio para ligar: {0:N0} segundos" -f $bootSeg
            if ($lentos) { $ev += ". Itens que mais atrasam: " + ($lentos -join '; ') }
            Achado 'Lentidão' 'Windows demora para iniciar' $ev 'Desativar programas desnecessários no módulo Inicialização e atualizar os drivers listados' `
                $(if ($bootSeg -gt 180) { 'erro' } else { 'aviso' })
        }
    }
    $qtdStartup = @(Get-CimInstance Win32_StartupCommand).Count
    if ($qtdStartup -gt 12) {
        Achado 'Lentidão' 'Muitos programas abrindo com o Windows' "$qtdStartup programas na inicialização" `
            'Desativar os que não são necessários no módulo Inicialização (com backup e desfazer)' 'aviso' -regraScore 'STARTUP-001'
    }
    $plano = (powercfg /getactivescheme) -replace '.*\((.*)\).*', '$1'
    if ($plano -match 'Economia|Power saver') {
        Achado 'Lentidão' 'Plano de energia em modo Economia' "Plano ativo: $plano" 'Usar o plano Equilibrado ou Alto desempenho' 'aviso' `
            'plano-equilibrado' $null 'Ativar o plano de energia Equilibrado'
    }
    if (Test-Notebook) {
        $bat = Get-CimInstance Win32_Battery
        if ($bat.BatteryStatus -eq 1) {
            Achado 'Lentidão' 'Notebook funcionando na bateria' 'Fora da tomada o Windows reduz o desempenho para economizar energia' `
                'Ligar na tomada com o carregador original' 'info'
        }
        $cheia = (Get-CimInstance -Namespace root\wmi -ClassName BatteryFullChargedCapacity | Select-Object -First 1).FullChargedCapacity
        $projeto = (Get-CimInstance -Namespace root\wmi -ClassName BatteryStaticData | Select-Object -First 1).DesignedCapacity
        if ($cheia -and $projeto -and ($cheia / $projeto) -lt 0.6) {
            Achado 'Hardware' 'Bateria desgastada' ("Bateria segura {0:N0}% da carga original" -f ($cheia / $projeto * 100)) `
                'Solicitar troca da bateria; bateria fraca também limita o desempenho' 'aviso'
        }
    }
    $errosDisco = Eventos @{ LogName = 'System'; ProviderName = 'disk', 'Ntfs', 'stornvme', 'storahci', 'iaStorA', 'iaStorAC'; Level = 1, 2, 3 } 30
    if ($errosDisco.Count -gt 0) {
        Achado 'Hardware' 'Erros de leitura/gravação no disco' ("{0} erros registrados nos últimos 30 dias" -f $errosDisco.Count) `
            'FAZER BACKUP dos arquivos do usuário e verificar o disco (módulo Reparo). Erros de disco costumam piorar até a falha total' 'erro'
    }
    foreach ($d in Get-PhysicalDisk | Where-Object { $_.HealthStatus -ne 'Healthy' }) {
        Achado 'Hardware' "Disco com saúde comprometida: $($d.FriendlyName)" ("Status SMART: {0}" -f $d.HealthStatus) `
            'Fazer backup imediatamente e providenciar a troca do disco' 'erro'
    }

    # ---------- TRAVAMENTOS ----------
    Etapa 'Análise: travamentos e erros de hardware' ([int]($pctIni + 2 * $passo))
    $bsod = Eventos @{ LogName = 'System'; ProviderName = 'Microsoft-Windows-WER-SystemErrorReporting'; Id = 1001 } 30
    if ($bsod.Count) {
        $causasBsod = @{
            0x0A = 'IRQL_NOT_LESS_OR_EQUAL: driver com defeito ou memória RAM'
            0x1A = 'MEMORY_MANAGEMENT: provável problema na memória RAM'
            0x3B = 'SYSTEM_SERVICE_EXCEPTION: driver com defeito'
            0x50 = 'PAGE_FAULT_IN_NONPAGED_AREA: memória RAM ou driver'
            0x7A = 'KERNEL_DATA_INPAGE_ERROR: falha ao ler o disco (disco/cabo)'
            0x7E = 'SYSTEM_THREAD_EXCEPTION_NOT_HANDLED: driver com defeito'
            0x9F = 'DRIVER_POWER_STATE_FAILURE: driver falhou ao suspender/retomar'
            0xD1 = 'DRIVER_IRQL_NOT_LESS_OR_EQUAL: driver com defeito (comum em placa de rede)'
            0xEF = 'CRITICAL_PROCESS_DIED: arquivos do Windows corrompidos (rodar o módulo Reparo)'
            0xF4 = 'CRITICAL_OBJECT_TERMINATION: falha no disco/SSD'
            0x116 = 'VIDEO_TDR_FAILURE: driver ou placa de vídeo'
            0x124 = 'WHEA_UNCORRECTABLE_ERROR: falha de hardware (processador, fonte, superaquecimento)'
            0x133 = 'DPC_WATCHDOG_VIOLATION: driver travado (SSD/armazenamento, chipset ou rede; atualizar firmware e drivers)'
            0x139 = 'KERNEL_SECURITY_CHECK_FAILURE: driver incompatível ou memória RAM'
            0x154 = 'UNEXPECTED_STORE_EXCEPTION: falha no disco/SSD'
        }
        $codigos = $bsod | ForEach-Object {
            if ("$($_.Properties[0].Value)" -match '0x[0-9a-fA-F]+') { [Convert]::ToInt64($matches[0], 16) }
        } | Group-Object | Sort-Object Count -Descending | ForEach-Object {
            $cod = [int64]$_.Name
            $desc = $causasBsod[[int]$cod]; if (-not $desc) { $desc = 'código não catalogado' }
            "0x{0:X} ({1}x) = {2}" -f $cod, $_.Count, $desc
        }
        Achado 'Travamentos' 'Telas azuis (o Windows travou e reiniciou)' ("{0} nos últimos 30 dias. {1}" -f $bsod.Count, ($codigos -join ' | ')) `
            'Atualizar drivers e Windows (módulo Atualizações). Se continuar, testar a memória RAM com o Diagnóstico de Memória' 'erro' `
            'mdsched' $null 'Abrir o Diagnóstico de Memória do Windows (testa a RAM ao reiniciar)'
    }
    $quedas = Eventos @{ LogName = 'System'; ProviderName = 'Microsoft-Windows-Kernel-Power'; Id = 41 } 30
    if ($quedas.Count) {
        Achado 'Travamentos' 'Desligamentos inesperados' ("{0} vezes nos últimos 30 dias o PC desligou sem encerrar o Windows" -f $quedas.Count) `
            'Causas comuns: queda de energia, botão desligar pressionado, fonte de alimentação ou superaquecimento. Verificar nobreak, fonte e ventilação' `
            $(if ($quedas.Count -ge 3) { 'erro' } else { 'aviso' })
    }
    $whea = Eventos @{ LogName = 'System'; ProviderName = 'Microsoft-Windows-WHEA-Logger' } 30
    if ($whea.Count) {
        $graves = @($whea | Where-Object { $_.Level -le 2 }).Count
        Achado 'Hardware' 'Erros de hardware registrados pelo Windows' ("{0} eventos ({1} graves) nos últimos 30 dias" -f $whea.Count, $graves) `
            'Indica falha de processador, memória RAM ou placa-mãe. Testar a memória e acionar a garantia/fabricante se persistir' `
            $(if ($graves) { 'erro' } else { 'aviso' }) 'mdsched' $null 'Abrir o Diagnóstico de Memória do Windows (testa a RAM ao reiniciar)'
    }
    $falhasApp = Eventos @{ LogName = 'Application'; ProviderName = 'Application Error', 'Application Hang'; Id = 1000, 1002 } 7
    $piores = $falhasApp | ForEach-Object { "$($_.Properties[0].Value)" } | Group-Object | Where-Object Count -ge 3 | Sort-Object Count -Descending | Select-Object -First 4
    if ($piores) {
        Achado 'Travamentos' 'Programas travando ou fechando sozinhos' (($piores | ForEach-Object { "{0} ({1}x)" -f $_.Name, $_.Count }) -join '; ') `
            'Atualizar ou reparar o programa (Configurações > Aplicativos > Modificar/Reparar). No Office, usar "Reparo Rápido"' 'aviso'
    }

    # ---------- DISPOSITIVOS ----------
    Etapa 'Análise: dispositivos, câmera e áudio' ([int]($pctIni + 3 * $passo))
    $significado = @{
        1 = 'não configurado corretamente'; 3 = 'driver corrompido ou falta de memória'; 10 = 'o dispositivo não consegue iniciar'
        12 = 'conflito de recursos'; 14 = 'precisa reiniciar o computador'; 18 = 'driver precisa ser reinstalado'; 19 = 'configuração corrompida'
        28 = 'driver não instalado'; 31 = 'driver não carregou'; 32 = 'driver desativado'; 39 = 'driver corrompido ou ausente'
        43 = 'o dispositivo relatou falha (hardware ou driver)'; 48 = 'driver bloqueado por incompatibilidade'; 52 = 'driver sem assinatura válida'
    }
    $tipos = @{
        Camera = 'Câmera'; Image = 'Câmera'; AudioEndpoint = 'Áudio'; MEDIA = 'Áudio'; Net = 'Rede'; Bluetooth = 'Bluetooth'; USB = 'USB'
        Display = 'Vídeo'; Monitor = 'Monitor'; Printer = 'Impressora'; Keyboard = 'Teclado'; Mouse = 'Mouse'; HIDClass = 'Dispositivo USB'
        Biometric = 'Leitor biométrico'; SmartCardReader = 'Leitor de cartão/certificado'; DiskDrive = 'Disco'; Ports = 'Porta serial/USB'
    }
    foreach ($d in Get-CimInstance Win32_PnPEntity | Where-Object { $_.ConfigManagerErrorCode -and $_.ConfigManagerErrorCode -notin 22, 24, 45 }) {
        $cat = $tipos["$($d.PNPClass)"]; if (-not $cat) { $cat = 'Dispositivo' }
        $desc = $significado[[int]$d.ConfigManagerErrorCode]; if (-not $desc) { $desc = 'erro desconhecido' }
        $nome = if ($d.Name) { $d.Name } else { $d.PNPDeviceID }
        Achado $cat "$nome não está funcionando" ("Erro {0}: {1}" -f $d.ConfigManagerErrorCode, $desc) `
            'Reiniciar o dispositivo; se persistir, reinstalar o driver pelo site do fabricante ou pelo Windows Update' 'erro' `
            'reiniciar-dispositivo' "$($d.PNPDeviceID)" "Reiniciar o dispositivo: $nome" -regraScore 'PNP-001'
    }
    $cams = @(Get-CimInstance Win32_PnPEntity | Where-Object { $_.PNPClass -in 'Camera', 'Image' -and $_.Present })
    if (-not $cams) {
        Achado 'Câmera' 'Nenhuma câmera detectada' 'O Windows não encontrou nenhuma câmera conectada' `
            'Se a máquina deveria ter câmera: verificar cabo/porta USB, tampa ou tecla de privacidade do notebook e se não foi desativada na BIOS' 'info'
    }
    foreach ($c in $cams | Where-Object { $_.ConfigManagerErrorCode -eq 22 }) {
        Achado 'Câmera' "Câmera desativada: $($c.Name)" 'A câmera foi desativada no Gerenciador de Dispositivos' 'Reativar a câmera' 'erro' `
            'reativar-dispositivo' "$($c.PNPDeviceID)" "Reativar a câmera: $($c.Name)"
    }
    foreach ($rec in @(@{ Chave = 'webcam'; Nome = 'câmera'; Cat = 'Câmera'; Pol = 'Camera' }, @{ Chave = 'microphone'; Nome = 'microfone'; Cat = 'Áudio'; Pol = 'Microphone' })) {
        $politica = (Get-ItemProperty 'HKLM:\SOFTWARE\Policies\Microsoft\Windows\AppPrivacy')."LetAppsAccess$($rec.Pol)"
        if ($politica -eq 2) {
            Achado $rec.Cat "Acesso à $($rec.Nome) bloqueado por política" 'Uma política de grupo (GPO/Intune) impede os apps de usar o dispositivo' `
                'Verificar a política com a equipe de TI responsável pelo domínio' 'erro'
        }
        $userKey = $null
        try { $userKey = Resolve-CaminhoRegistro "HKCU:\Software\Microsoft\Windows\CurrentVersion\CapabilityAccessManager\ConsentStore\$($rec.Chave)" }
        catch { Log 'Privacidade por usuario: perfil nao confirmado; coleta omitida.' 'aviso' }
        foreach ($hive in 'HKLM', 'HKCU') {
            if ($hive -eq 'HKCU' -and -not $userKey) { continue }
            $chave = if ($hive -eq 'HKCU') { $userKey } else { "HKLM:\Software\Microsoft\Windows\CurrentVersion\CapabilityAccessManager\ConsentStore\$($rec.Chave)" }
            if ((Get-ItemProperty $chave).Value -eq 'Deny') {
                $escopo = if ($hive -eq 'HKLM') { 'para todos os usuários' } else { 'para este usuário' }
                Achado $rec.Cat "Acesso à $($rec.Nome) bloqueado nas configurações de privacidade" "Bloqueado $escopo em Configurações > Privacidade" `
                    "Liberar o acesso à $($rec.Nome)" 'erro' 'liberar-privacidade' $chave "Liberar o acesso à $($rec.Nome) ($escopo)"
            }
        }
        $emUso = @()
        if ($userKey) {
            $emUso = Get-ChildItem -LiteralPath $userKey -Recurse | ForEach-Object {
                $p = Get-ItemProperty $_.PSPath
                if ($p.LastUsedTimeStart -and $p.LastUsedTimeStop -eq 0) { Split-Path -Leaf ($_.PSChildName -replace '#', '\') }
            }
        }
        if ($emUso) {
            Achado $rec.Cat "A $($rec.Nome) está sendo usada por outro programa" ("Em uso agora por: {0}" -f (($emUso | Select-Object -Unique) -join ', ')) `
                "Se a $($rec.Nome) não funciona no Teams/Zoom/Meet, feche o programa listado: só um app por vez consegue usá-la" 'info'
        }
    }
    foreach ($svc in 'Audiosrv', 'AudioEndpointBuilder') {
        $sv = Get-Service $svc
        if ($sv -and $sv.Status -ne 'Running') {
            Achado 'Áudio' "Serviço de áudio parado ($svc)" 'Sem esse serviço não há som nem microfone' 'Iniciar o serviço' 'erro' `
                'iniciar-servico' $svc "Iniciar o serviço de áudio $svc"
        }
    }
    if (-not (Get-PnpDevice -Class AudioEndpoint -PresentOnly | Where-Object Status -eq 'OK')) {
        Achado 'Áudio' 'Nenhum dispositivo de som ativo' 'Não há alto-falante, fone ou microfone funcionando' `
            'Verificar se o fone/caixa está conectado e o driver de áudio instalado' 'aviso'
    }

    # ---------- REDE ----------
    Etapa 'Análise: rede' ([int]($pctIni + 4 * $passo))
    $conexoes = @(Get-NetIPConfiguration | Where-Object { $_.NetAdapter.Status -eq 'Up' })
    foreach ($n in $conexoes | Where-Object { $_.IPv4Address.IPAddress -like '169.254.*' }) {
        Achado 'Rede' "Sem endereço IP em $($n.InterfaceAlias)" 'O computador não recebeu IP do servidor DHCP (endereço 169.254.x.x)' `
            'Verificar cabo/Wi-Fi e o roteador/servidor DHCP' 'erro' 'renovar-ip' $null 'Renovar o endereço IP'
    }
    if (-not ($conexoes | Where-Object IPv4DefaultGateway)) {
        Achado 'Rede' 'Sem conexão de rede' 'Nenhum adaptador conectado com acesso a gateway' 'Verificar cabo de rede ou conexão Wi-Fi (módulo Rede para diagnóstico)' 'erro'
    } elseif (-not (Resolve-DnsName 'www.microsoft.com' -DnsOnly)) {
        Achado 'Rede' 'Falha na resolução de nomes (DNS)' 'Os sites não são encontrados pelo nome' `
            'Limpar o cache DNS; se persistir, verificar o servidor DNS da empresa' 'erro' 'limpar-dns' $null 'Limpar o cache DNS'
    }
    $sinal = (netsh wlan show interfaces) | Select-String '^\s*(Sinal|Signal)\s*:\s*(\d+)\s*%' | Select-Object -First 1
    if ($sinal -and [int]$sinal.Matches[0].Groups[2].Value -lt 50) {
        Achado 'Rede' 'Sinal de Wi-Fi fraco' ("Intensidade do sinal: {0}%" -f $sinal.Matches[0].Groups[2].Value) `
            'Aproximar do roteador, instalar repetidor/access point ou usar cabo de rede' 'aviso'
    }
    foreach ($a in Get-NetAdapter -Physical | Where-Object { $_.Status -eq 'Up' -and $_.MediaType -eq '802.3' -and $_.ReceiveLinkSpeed -gt 0 -and $_.ReceiveLinkSpeed -lt 1e9 }) {
        Achado 'Rede' "Rede cabeada lenta ($($a.LinkSpeed))" "O adaptador $($a.Name) conectou a $($a.LinkSpeed) em vez de 1 Gbps" `
            'Possível cabo danificado, conector ruim ou porta do switch limitada. Testar outro cabo/porta' 'aviso'
    }

    # ---------- IMPRESSÃO ----------
    Etapa 'Análise: impressão' ([int]($pctIni + 5 * $passo))
    $spooler = Get-Service Spooler
    if ($spooler.Status -ne 'Running') {
        Achado 'Impressora' 'Serviço de impressão parado' 'Nenhuma impressora vai funcionar' 'Iniciar o serviço de impressão' 'erro' `
            'iniciar-servico' 'Spooler' 'Iniciar o serviço de impressão'
    } else {
        $presos = @(Get-Printer | ForEach-Object { Get-PrintJob -PrinterName $_.Name } |
            Where-Object { "$($_.JobStatus)" -match 'Error|Blocked|Deleting' -or $_.SubmittedTime -lt (Get-Date).AddMinutes(-30) })
        if ($presos) {
            Achado 'Impressora' 'Fila de impressão travada' ("{0} documento(s) parado(s) na fila" -f $presos.Count) `
                'Reiniciar o serviço de impressão e reenviar os documentos' 'aviso' 'reiniciar-spooler' $null 'Reiniciar o serviço de impressão'
        }
        foreach ($p in Get-Printer | Where-Object { $_.Name -notmatch 'PDF|XPS|OneNote|Fax' -and "$($_.PrinterStatus)" -match 'Offline|Error|PaperJam|PaperOut|NoToner|TonerLow|DoorOpen' }) {
            Achado 'Impressora' "Impressora com problema: $($p.Name)" "Status: $($p.PrinterStatus)" `
                'Verificar se está ligada, conectada à rede e com papel/toner' 'aviso'
        }
    }
    if (-not $Global:SC.Achados.Count) { Log '  Nenhum problema encontrado.' 'ok' }
    if ($Global:Estado) { $Global:Estado.Correcoes = @($Global:SC.Correcoes) }
}

function AnaliseProblemas($o) {
    $Global:SC.Relatorio.Clear()
    Analisar-Problemas 5 90
    Etapa 'Gerando relatório da análise' 95
    $arq = Exportar-Relatorio "$(Opt $o 'chamado' '')"
    $res = Resumo-Diagnostico
    $res.relatorio = $arq.Nome
    $res.achados = @($Global:SC.Achados)
    $res.correcoes = @($Global:SC.Correcoes)
    return $res
}

function Executar-Correcoes($o) {
    $ids = @(Opt $o 'ids' @()) | ForEach-Object { [int]$_ }
    $lista = @($Global:SC.Correcoes | Where-Object { $_.Id -in $ids } | Sort-Object Reinicia)   # reinício sempre por último
    if (-not $lista) { throw 'Nenhuma correção selecionada (rode a análise novamente).' }
    $feitas = @(); $i = 0; $reinicioAgendado = $false
    foreach ($c in $lista) {
        $i++
        Etapa ("Corrigindo ({0}/{1}): {2}" -f $i, $lista.Count, $c.Descricao) ([int]($i / $lista.Count * 90))
        $ok = $true
        try {
            switch ($c.Tipo) {
                'reiniciar' {
                    $codigo = Executar-Nativo 'shutdown.exe' @('/r','/t','120','/c','Reinicio agendado pela equipe de TI (StationCare). Salve seus arquivos.')
                    if ($codigo -ne 0) { throw "Agendamento de reinicio falhou (codigo $codigo)." }
                    $reinicioAgendado = $true
                }
                'limpeza'               { [void](Limpeza ([pscustomobject]@{ navegadores = $true })) }
                'plano-equilibrado' {
                    Set-PlanoSeguro '381b4222-f694-41f0-9685-ff5bb260df2e'
                }
                'mdsched'               { Start-Process mdsched.exe -ErrorAction Stop }
                'reiniciar-dispositivo' {
                    $codigo = Executar-Nativo 'pnputil.exe' @('/restart-device', "$($c.Param)")
                    if ($codigo -ne 0) { throw "Reinicio de dispositivo: codigo $codigo." }
                }
                'reativar-dispositivo'  { Enable-PnpDevice -InstanceId "$($c.Param)" -Confirm:$false -ErrorAction Stop | Out-Null }
                'liberar-privacidade' {
                    if ("$($c.Param)" -notmatch '^(HKLM:|Registry::HKEY_USERS\\S-1-(?:\d+-)+\d+)\\Software\\Microsoft\\Windows\\CurrentVersion\\CapabilityAccessManager\\ConsentStore\\(webcam|microphone)$') { throw 'Caminho de registro nao permitido.' }
                    Set-RegSeguro $c.Param 'Value' 'Allow' 'String'
                }
                'iniciar-servico' {
                    if ("$($c.Param)" -notin 'Audiosrv', 'AudioEndpointBuilder', 'Spooler') { throw 'Servico nao permitido.' }
                    Start-Service -Name $c.Param -ErrorAction Stop
                }
                'renovar-ip' {
                    $release = Executar-Nativo 'ipconfig.exe' @('/release')
                    # Tentar renovar mesmo se release falhar, para recuperar a conectividade.
                    $renew = Executar-Nativo 'ipconfig.exe' @('/renew')
                    if ($release -ne 0 -or $renew -ne 0) { throw "Renovacao IP: release $release; renew $renew." }
                }
                'limpar-dns'            { Clear-DnsClientCache -ErrorAction Stop }
                'reiniciar-spooler'     { Restart-Service Spooler -Force -ErrorAction Stop }
                default                 { throw 'Tipo de correcao desconhecido.' }
            }
        } catch { $ok = $false; Log "  Falhou: $($_.Exception.Message)" 'erro' }
        if ($ok) { Log "  Comando concluido ou solicitado: $($c.Descricao) (sem verificacao pos-acao)" 'ok' }
        $feitas += [pscustomobject]@{ Descricao = $c.Descricao; Ok = $ok }
    }
    return @{ correcoes = $feitas; reinicio = $reinicioAgendado }
}
