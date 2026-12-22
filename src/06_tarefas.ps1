
# =====================================================================
# HISTÓRICO, ALERTAS E DESPACHANTE DE TAREFAS
# =====================================================================
$Global:SCTitulos = @{
    'diagnostico' = 'Diagnóstico completo'; 'analise' = 'Análise de problemas'; 'corrigir' = 'Aplicar correções'
    'limpeza' = 'Limpeza de arquivos'; 'otimizar' = 'Otimização para trabalho'; 'inicializacao' = 'Programas na inicialização'
    'inicializacao-alterar' = 'Alterar item de inicialização'; 'rede' = 'Diagnóstico e reparo de rede'; 'reparo' = 'Reparo do Windows'
    'atualizacoes-buscar' = 'Buscar atualizações'; 'atualizacoes-instalar' = 'Instalar atualizações'; 'inventario' = 'Inventário de software'
    'completa' = 'Manutenção completa'; 'desfazer' = 'Desfazer otimizações'
}
function Resumo-Tarefa($tarefa, $r) {
    if (-not $r) { return '' }
    switch ($tarefa) {
        { $_ -in 'diagnostico', 'analise' } { return ("Saúde {0}/100 · {1} crítico(s) · {2} aviso(s)" -f $r.saude, $r.erros, $r.avisos) + $(if ($r.desconhecidos) { " · $($r.desconhecidos) não verificado(s)" } else { '' }) }
        'completa'   { return ("Liberado {0} · Saúde {1}/100" -f $r.limpeza.ganhoDisco, $r.diagnostico.saude) + $(if ($r.diagnostico.desconhecidos) { " · $($r.diagnostico.desconhecidos) não verificado(s)" } else { '' }) }
        'limpeza'    { return $(if ($r.simulacao) { "Auditoria: {0} observado; cobertura {1}; nenhuma exclusao" -f $r.totalTexto,$r.cobertura } else { "Liberado {0}" -f $r.ganhoDisco }) }
        'corrigir'   { return ("{0} correção(ões) aplicada(s)" -f @($r.correcoes | Where-Object Ok).Count) }
        'inventario' { return ("{0} programas" -f @($r.itens).Count) }
        'atualizacoes-buscar' { return ("{0} disponível(is)" -f @($r.itens).Count) }
        'atualizacoes-instalar' { return ("{0} instalada(s)" -f @($r.itens | Where-Object Ok).Count) }
        'desfazer'   { return ("{0} valor(es) verificado(s); plano: {1}; {2} falha(s); backup: {3}" -f $r.restaurados, $(if ($r.planoRestaurado) { 'verificado' } else { 'nao confirmado/nao solicitado' }), $r.falhas, $(if ($r.persistenciaOk -eq $true) { 'conciliado' } else { 'revisar' })) }
        'rede'       { return ("{0} teste(s), {1} falha(s)" -f @($r.testes).Count, @($r.testes | Where-Object Status -eq 'erro').Count) }
        default      { return 'Concluído' }
    }
}
# Estado da execucao, distinto dos achados de saude da estacao.
function Get-ResultadoDiagnostico($r) {
    if ($null -eq $r -or $null -eq $r.saude -or $null -eq $r.erros) { return 'falha' }
    $saude = 0; $erros = 0; $desconhecidos = 0
    if (-not [int]::TryParse([string]$r.saude, [ref]$saude) -or $saude -lt 0 -or $saude -gt 100) { return 'falha' }
    if (-not [int]::TryParse([string]$r.erros, [ref]$erros) -or $erros -lt 0) { return 'falha' }
    if ($null -ne $r.desconhecidos) {
        if (-not [int]::TryParse([string]$r.desconhecidos, [ref]$desconhecidos) -or $desconhecidos -lt 0) { return 'falha' }
    }
    if ($desconhecidos -gt 0) { return 'parcial' }
    return 'sucesso'
}
function Get-ResultadoCompleto($r) {
    $estados = @(
        $(if ($null -ne $r.limpeza -and $null -ne $r.limpeza.ganhoDisco) { 'sucesso' } else { 'falha' })
        (Get-ResultadoDiagnostico $r.diagnostico)
    )
    if ($r.otimizacaoSolicitada -or $null -ne $r.otimizacao) {
        $estados += $(if ($null -ne $r.otimizacao -and $null -ne $r.otimizacao.feitas) { 'sucesso' } else { 'falha' })
    }
    if (@($estados | Where-Object { $_ -eq 'falha' }).Count -eq $estados.Count) { return 'falha' }
    if (@($estados | Where-Object { $_ -ne 'sucesso' }).Count) { return 'parcial' }
    return 'sucesso'
}
# Existing exit contract: 0 normal, 1 warnings, 2 critical, 3 technical failure/incomplete.
function Get-CodigoSaidaAutomatico([string]$status, $r) {
    if ($status -ne 'sucesso' -or (Get-ResultadoDiagnostico $r) -ne 'sucesso') { return 3 }
    if ($r.erros) { return 2 }
    if ($r.avisos) { return 1 }
    return 0
}
function Get-ResultadoExecucao([string]$tarefa, $resultado) {
    if ($null -eq $resultado) { return 'falha' }
    if ($tarefa -in 'diagnostico', 'analise') { return (Get-ResultadoDiagnostico $resultado) }
    if ($tarefa -eq 'completa') { return (Get-ResultadoCompleto $resultado) }
    if ($tarefa -eq 'limpeza') {
        if ($resultado.simulacao -isnot [bool] -or -not $resultado.simulacao -or $null -eq $resultado.excluidos -or $resultado.excluidos -ne 0) { return 'falha' }
        switch ($resultado.cobertura) { 'completa' { return 'sucesso' }; 'parcial' { return 'parcial' }; default { return 'falha' } }
    }
    if ($tarefa -eq 'desfazer') {
        if ($null -eq $resultado.itens -or $resultado.persistenciaOk -isnot [bool]) { return 'falha' }
        $itens = @($resultado.itens)
        $ok = @($itens | Where-Object { $_.Ok -is [bool] -and $_.Ok }).Count
        if ($ok -eq 0 -and ($itens.Count -gt 0 -or -not $resultado.persistenciaOk)) { return 'falha' }
        if ($ok -ne $itens.Count -or -not $resultado.persistenciaOk) { return 'parcial' }
        return 'sucesso'
    }
    if ($tarefa -eq 'reparo') {
        $etapas = @($resultado.etapas | Where-Object { $null -ne $_ })
        if ($etapas.Count -eq 0) { return 'falha' }
        $falhas = @($etapas | Where-Object { $_.Status -notin 'ok', 'aviso' }).Count
        if ($falhas -eq $etapas.Count) { return 'falha' }
        if ($falhas -gt 0 -or @($etapas | Where-Object Status -eq 'aviso').Count -gt 0) { return 'parcial' }
        return 'sucesso'
    }
    if ($tarefa -eq 'corrigir') { $itens = @($resultado.correcoes) }
    elseif ($tarefa -eq 'atualizacoes-instalar') { $itens = @($resultado.itens) }
    elseif ($tarefa -in 'inicializacao','inicializacao-alterar','inventario','atualizacoes-buscar') {
        if ($resultado.itens -isnot [array]) { return 'falha' }
        return 'sucesso'
    } elseif ($tarefa -eq 'rede') {
        if ($resultado.testes -isnot [array] -or $resultado.testes.Count -eq 0) { return 'falha' }
        return 'sucesso'
    } elseif ($tarefa -eq 'otimizar') {
        if ($resultado.feitas -isnot [array]) { return 'falha' }
        return 'sucesso'
    } else { return 'falha' }
    $itens = @($itens | Where-Object { $null -ne $_ })
    if ($itens.Count -eq 0) { return 'falha' }
    $falhas = @($itens | Where-Object { $_.Ok -ne $true }).Count
    if ($falhas -eq $itens.Count) { return 'falha' }
    if ($falhas -gt 0 -or @($itens | Where-Object { $_.Resultado -eq 'OK com avisos' }).Count -gt 0) { return 'parcial' }
    return 'sucesso'
}
function Get-SaudeHistorico($tarefa, $resultado) {
    $d = if ($tarefa -eq 'completa') { $resultado.diagnostico } elseif ($tarefa -in 'diagnostico', 'analise') { $resultado } else { $null }
    if ((Get-ResultadoDiagnostico $d) -eq 'falha') { return $null }
    return @{ valor = $d.saude; desconhecidos = $d.desconhecidos; nivelScore = $d.nivelScore; politicaScore = $d.politicaScore }
}
# FND-08A: only fixed metadata and validated diagnostic aggregates in new records.
function Get-SCHistoricoCount($valor) {
    if ($valor -isnot [int] -and $valor -isnot [long]) { return $null }
    if ($valor -lt 0 -or $valor -gt [int]::MaxValue) { return $null }
    return [int]$valor
}
# FND-08C: only the fixed repair catalog and returned statuses; no free text.
# Null is unavailable/not covered, not an assertion that no steps ran.
function Convert-SCRepairStages($tarefa, $status, $stages) {
    if ($tarefa -cne 'reparo' -or $status -cnotin 'sucesso','parcial','falha' -or
        $stages -isnot [array] -or $stages.Count -lt 1 -or $stages.Count -gt 3) { return $null }
    $seen = @{}; $items = @(); $errors = 0; $warnings = 0
    foreach ($step in $stages) {
        if ($step -isnot [pscustomobject] -or $step.Id -isnot [string] -or
            $step.Id -cnotin 'dism','sfc','chkdsk' -or $seen.ContainsKey($step.Id) -or
            $step.Status -isnot [string] -or $step.Status -cnotin 'ok','aviso','erro') { return $null }
        $seen[$step.Id] = $true
        if ($step.Status -ceq 'erro') { $errors++ }
        if ($step.Status -ceq 'aviso') { $warnings++ }
        $items += [ordered]@{ id = $step.Id; status = $step.Status }
    }
    # A partial pipeline may contain all OK steps. A failed pipeline supplies no result.
    if (($status -ceq 'sucesso' -and ($errors + $warnings) -gt 0) -or
        ($status -ceq 'falha' -and $errors -ne $items.Count) -or
        ($status -ceq 'parcial' -and $errors -eq $items.Count)) { return $null }
    return [ordered]@{ schema = 1; itens = $items }
}
function New-SCHistoricoRegistro($E, [string]$status) {
    $guid = [guid]::Empty
    if ($E.ExecucaoId -isnot [string] -or -not [guid]::TryParseExact($E.ExecucaoId, 'D', [ref]$guid) -or
        $guid -eq [guid]::Empty -or $E.ExecucaoId -cne $guid.ToString('D') -or
        $status -cnotin 'sucesso','parcial','falha','cancelado' -or
        $E.Tarefa -isnot [string] -or -not $Global:SCTitulos.ContainsKey($E.Tarefa) -or
        $E.Inicio -isnot [datetime] -or $E.Fim -isnot [datetime]) { throw 'Metadados de execucao invalidos.' }
    $inicio = $E.Inicio.ToUniversalTime(); $fim = $E.Fim.ToUniversalTime()
    $seg = [int][math]::Min([int]::MaxValue, [math]::Max(0, ($fim - $inicio).TotalSeconds))
    $saudeAtual = $null; $d = $null
    if ($status -in 'sucesso','parcial') {
        $saudeAtual = Get-SaudeHistorico $E.Tarefa $E.Resultado
        if ($saudeAtual) { $d = if ($E.Tarefa -eq 'completa') { $E.Resultado.diagnostico } else { $E.Resultado } }
    }
    $score = Get-SCHistoricoCount $saudeAtual.valor
    if ($null -ne $score -and $score -gt 100) { $score = $null }
    $criticos = Get-SCHistoricoCount $d.erros; $avisos = Get-SCHistoricoCount $d.avisos
    $desconhecidos = Get-SCHistoricoCount $saudeAtual.desconhecidos
    if ($null -eq $desconhecidos) { $score = $null }
    $naoAplicaveis = Get-SCHistoricoCount $d.naoAplicaveis
    $politica = $null; $nivel = $null
    if ($saudeAtual.politicaScore -ceq 'agrupado-v1' -and $saudeAtual.nivelScore -cin 'critico','atencao','sem_penalidades') {
        $politica = 'agrupado-v1'; $nivel = $saudeAtual.nivelScore
    }
    $resumo = switch ($status) {
        'sucesso' { 'Concluido' }; 'parcial' { 'Resultado parcial; consulte o log.' }
        'falha' { 'Falha na execucao; consulte o log.' }; 'cancelado' { 'Cancelado em checkpoint; sem resultado final.' }
    }
    if ($null -ne $score) {
        $resumo += (" | Saude {0}/100" -f $score)
        if ($null -ne $criticos) { $resumo += (" | {0} critico(s)" -f $criticos) }
        if ($null -ne $avisos) { $resumo += (" | {0} aviso(s)" -f $avisos) }
        if ($null -ne $desconhecidos) { $resumo += (" | {0} nao verificado(s)" -f $desconhecidos) }
    }
    $subetapas = $null
    if ($E.Tarefa -ceq 'reparo') { $subetapas = Convert-SCRepairStages $E.Tarefa $status $E.Resultado.etapas }
    return [ordered]@{
        subetapas = $subetapas
        schema = 1; execucao_id = $E.ExecucaoId; inicio_utc = $inicio.ToString('o'); fim_utc = $fim.ToString('o')
        relogio_recuou = ($fim -lt $inicio); data = $E.Fim.ToString('dd/MM/yyyy HH:mm'); tarefa = $E.Tarefa; titulo = $Global:SCTitulos[$E.Tarefa]
        ok = ($status -ceq 'sucesso'); status = $status; resumo = $resumo; duracao = $seg
        cancelamento_solicitado = [bool]$E.CancelamentoSolicitado; saude_desconhecidos = $desconhecidos; saude = $score
        saude_politica = $politica; saude_nivel = $nivel
        metricas = [ordered]@{ criticos = $criticos; avisos = $avisos; desconhecidos = $desconhecidos; nao_aplicaveis = $naoAplicaveis }
    }
}
function Add-Historico($E, [string]$status) {
    $linha = New-SCHistoricoRegistro $E $status
    Add-Content -LiteralPath (Join-Path $Global:SCHistDir 'historico.jsonl') -Value (ConvertTo-Json -InputObject $linha -Depth 5 -Compress) -Encoding UTF8 -ErrorAction Stop
}
function Get-Historico([int]$max = 60) {
    $arq = Join-Path $Global:SCHistDir 'historico.jsonl'
    if (-not (Test-Path $arq)) { return @() }
    $linhas = @(Get-Content $arq -Encoding UTF8 -Tail $max)
    [array]::Reverse($linhas)
    return @($linhas | ForEach-Object { try { $_ | ConvertFrom-Json } catch { } })
}
# FND-08B: separate allowlisted projection; never export raw JSONL or legacy free text.
function Convert-SCHistoryExportRow($row) {
    if ($row -isnot [pscustomobject] -or (Get-SCHistoricoCount $row.schema) -ne 1) { return $null }
    $id = [guid]::Empty
    if ($row.execucao_id -isnot [string] -or -not [guid]::TryParseExact($row.execucao_id,'D',[ref]$id) -or
        $id -eq [guid]::Empty -or $row.execucao_id -cne $id.ToString('D') -or
        $row.tarefa -isnot [string] -or $row.tarefa -cnotin @($Global:SCTitulos.Keys) -or
        $row.status -isnot [string] -or $row.status -cnotin 'sucesso','parcial','falha','cancelado' -or
        $row.cancelamento_solicitado -isnot [bool] -or $row.relogio_recuou -isnot [bool]) { return $null }
    $start = [datetime]::MinValue; $end = [datetime]::MinValue
    $culture = [Globalization.CultureInfo]::InvariantCulture; $style = [Globalization.DateTimeStyles]::RoundtripKind
    if ($row.inicio_utc -isnot [string] -or $row.fim_utc -isnot [string] -or
        $row.inicio_utc -cnotmatch '^[0-9]{4}-[0-9]{2}-[0-9]{2}T[0-9]{2}:[0-9]{2}:[0-9]{2}\.[0-9]{7}Z$' -or
        $row.fim_utc -cnotmatch '^[0-9]{4}-[0-9]{2}-[0-9]{2}T[0-9]{2}:[0-9]{2}:[0-9]{2}\.[0-9]{7}Z$' -or
        -not [datetime]::TryParseExact($row.inicio_utc,'o',$culture,$style,[ref]$start) -or
        -not [datetime]::TryParseExact($row.fim_utc,'o',$culture,$style,[ref]$end) -or
        $row.relogio_recuou -ne ($end -lt $start)) { return $null }
    $duration = Get-SCHistoricoCount $row.duracao
    $expected = [int][math]::Min([int]::MaxValue,[math]::Max(0,($end-$start).TotalSeconds))
    if ($null -eq $duration -or $duration -ne $expected) { return $null }
    $score = $null; $policy = $null; $level = $null
    $metrics = [ordered]@{ criticos=$null; avisos=$null; desconhecidos=$null; nao_aplicaveis=$null }
    if ($row.status -cin 'sucesso','parcial' -and $row.tarefa -cin 'diagnostico','analise','completa') {
        if ($row.metricas -is [pscustomobject]) {
            foreach ($key in @($metrics.Keys)) { $metrics[$key] = Get-SCHistoricoCount $row.metricas.$key }
        }
        $candidate = Get-SCHistoricoCount $row.saude
        if ($null -ne $candidate -and $candidate -le 100 -and $null -ne $metrics.desconhecidos -and
            (Get-SCHistoricoCount $row.saude_desconhecidos) -eq $metrics.desconhecidos -and
            $row.saude_politica -is [string] -and $row.saude_politica -ceq 'agrupado-v1' -and
            $row.saude_nivel -is [string] -and $row.saude_nivel -cin 'critico','atencao','sem_penalidades') {
            $score = $candidate; $policy = 'agrupado-v1'; $level = $row.saude_nivel
        }
    }
    $subetapas = $null
    if ($row.tarefa -ceq 'reparo' -and $row.subetapas -is [pscustomobject] -and
        (Get-SCHistoricoCount $row.subetapas.schema) -eq 1) {
        $subetapas = Convert-SCRepairStages $row.tarefa $row.status $row.subetapas.itens
    }
    return [ordered]@{ subetapas=$subetapas; execucao_id=$id.ToString('D'); inicio_utc=$start.ToString('o'); fim_utc=$end.ToString('o');
        relogio_recuou=$row.relogio_recuou; tarefa=$row.tarefa; status=$row.status; duracao=$duration;
        cancelamento_solicitado=$row.cancelamento_solicitado; saude=$score; saude_politica=$policy; saude_nivel=$level; metricas=$metrics }
}
function Get-SCHistoryExport {
    $path = Join-Path $Global:SCHistDir 'historico.jsonl'
    $lines = @()
    if (Test-Path -LiteralPath $path -ErrorAction Stop) {
        $lines = @(Get-Content -LiteralPath $path -Encoding UTF8 -Tail 60 -ErrorAction Stop)
    }
    [array]::Reverse($lines)
    $items = New-Object Collections.Generic.List[object]
    $seen = @{}; $legacy = 0; $invalid = 0; $duplicate = 0
    foreach ($line in $lines) {
        if ($line.Length -gt 16384) { $invalid++; continue }
        try { $row = ConvertFrom-Json -InputObject $line -ErrorAction Stop } catch { $invalid++; continue }
        if ($row -is [pscustomobject] -and $null -eq $row.schema) { $legacy++; continue }
        $item = Convert-SCHistoryExportRow $row
        if ($null -eq $item) { $invalid++; continue }
        if ($seen.ContainsKey($item.execucao_id)) { $duplicate++; continue }
        $seen[$item.execucao_id] = $true; $items.Add($item)
    }
    return [ordered]@{ schema=1; tipo='historico-minimizado'; janela_linhas=60; linhas_lidas=$lines.Count;
        exportados=$items.Count; omitidos_legados=$legacy; omitidos_invalidos=$invalid; omitidos_duplicados=$duplicate; itens=@($items.ToArray()) }
}
function Get-UltimaSaude {
    $h = Get-Historico 200 | Where-Object { $null -ne $_.saude } | Select-Object -First 1
    if ($h) {
        $v = [int]$h.saude; $n = [int]$h.saude_desconhecidos
        $nivel = if ($h.saude_politica -ceq 'agrupado-v1' -and $h.saude_nivel -cin 'critico','atencao','sem_penalidades') { $h.saude_nivel } else { 'historico' }
        return @{ valor = $v; rotulo = (Get-SCRotuloScore $nivel $n); desconhecidos = $n; nivelScore = $nivel; politicaScore = $h.saude_politica; data = $h.data }
    }
    return $null
}

function Enviar-Alerta($r, [switch]$Sempre) {
    $url = $Global:SCConfig.WebhookUrl
    if (-not $url -or (-not $Sempre -and $r.erros -eq 0 -and $r.saude -ge 85)) { return }
    try {
        [Net.ServicePointManager]::SecurityProtocol = [Net.SecurityProtocolType]::Tls12
        $principais = @($Global:SC.Achados | Where-Object { $_.Gravidade -ne 'info' } | Sort-Object { if ($_.Gravidade -eq 'erro') { 0 } else { 1 } } | Select-Object -First 5 |
            ForEach-Object { "- [$($_.Categoria)] $($_.Problema)" }) -join "`n"
        $card = @{
            type = 'message'
            attachments = @(@{
                contentType = 'application/vnd.microsoft.card.adaptive'
                content = @{
                    '$schema' = 'http://adaptivecards.io/schemas/adaptive-card.json'; type = 'AdaptiveCard'; version = '1.4'
                    body = @(
                        @{ type = 'TextBlock'; size = 'Medium'; weight = 'Bolder'; text = "StationCare · $env:COMPUTERNAME · $($r.rotulo) ($($r.saude)/100)" }
                        @{ type = 'FactSet'; facts = @(
                            @{ title = 'Empresa'; value = "$($Global:SCConfig.Empresa)" }
                            @{ title = 'Críticos'; value = "$($r.erros)" }
                            @{ title = 'Avisos'; value = "$($r.avisos)" }
                            @{ title = 'Relatório'; value = "$($r.relatorio)" }) }
                        @{ type = 'TextBlock'; wrap = $true; text = $(if ($principais) { $principais } else { 'Sem problemas relevantes.' }) }
                    )
                }
            })
        }
        $corpo = [Text.Encoding]::UTF8.GetBytes((ConvertTo-Json -InputObject $card -Depth 10))
        Invoke-RestMethod -Uri $url -Method Post -ContentType 'application/json; charset=utf-8' -Body $corpo -TimeoutSec 20 | Out-Null
        Log 'Alerta enviado ao webhook.' 'ok'
    } catch { Log "Falha ao enviar alerta: $($_.Exception.Message)" 'aviso' }
}

# FND-06C: the server publishes one terminal outcome only after EndInvoke.
function Complete-SCTaskState($E, [bool]$PipelineOk, [bool]$PipelineHadErrors) {
    if (-not $E.Rodando) { return }
    $status = $E.StatusExecucao
    if (-not $PipelineOk -or $status -cnotin 'sucesso','parcial','falha','cancelado' -or
        ($status -eq 'cancelado' -and ($E.CancelamentoObservado -ne $true -or $E.Cancelar -ne $true)) -or
        ($status -in 'sucesso','parcial' -and $null -eq $E.Resultado)) {
        $status = 'falha'; $E.Resultado = $null
        if (-not $E.Erro) { $E.Erro = 'Motor terminou sem resultado de execucao verificavel.' }
    } elseif ($status -eq 'sucesso' -and ($PipelineHadErrors -or $E.Erro)) {
        $status = 'parcial'
        Log 'Motor registrou erros; resultado integral nao confirmado.' 'aviso'
    }
    if ($status -eq 'cancelado') { $E.Resultado = $null; $E.Erro = $null }
    $E.CancelamentoSolicitado = [bool]$E.Cancelar
    if ($E.CancelamentoSolicitado -and $status -ne 'cancelado') {
        Log 'Cancelamento solicitado, mas interrupcao nao confirmada. Consulte o estado final.' 'aviso'
    }
    $E.Fim = Get-Date
    if ($E.Tarefa -notin 'inicializacao','atualizacoes-buscar') {
        try {
            Add-Historico $E $status
        } catch {
            if ($status -eq 'sucesso') { $status = 'parcial' }
            Log "Falha ao registrar historico: $($_.Exception.Message)" 'aviso'
        }
    }
    $E.StatusExecucao = $status
    $E.Pct = if ($status -eq 'sucesso') { 100 } else { [math]::Max(0, [math]::Min(99, [int]$E.Pct)) }
    $E.Etapa = switch ($status) { 'sucesso' { 'Concluido' }; 'parcial' { 'Resultado parcial' }; 'cancelado' { 'Cancelado' }; default { 'Falha na execucao' } }
    $E.Fase = ''; $E.Detalhe = ''; $E.Cancelar = $false
    $E.Rodando = $false
}

function Executar-Tarefa([string]$tarefa, $o) {
    $inicio = Get-Date; $status = 'falha'; $res = $null
    try {
        Log ("{0} - {1}" -f $Global:SCTitulos[$tarefa], $env:COMPUTERNAME) 'titulo'
        $saida = @(switch ($tarefa) {
            'diagnostico'           { Diagnostico $o }
            'analise'               { AnaliseProblemas $o }
            'corrigir'              { Executar-Correcoes $o }
            'limpeza'               { Limpeza $o }
            'otimizar'              { Otimizar $o }
            'inicializacao'         { Inicializacao $o }
            'inicializacao-alterar' { Alterar-Inicializacao $o }
            'rede'                  { Rede $o }
            'reparo'                { Reparo $o }
            'atualizacoes-buscar'   { Buscar-Atualizacoes $o }
            'atualizacoes-instalar' { Instalar-Atualizacoes $o }
            'inventario'            { Inventario $o }
            'completa'              { ManutencaoCompleta $o }
            'desfazer'              { Desfazer $o }
            default                 { throw "Tarefa desconhecida: $tarefa" }
        })
        # o valor de retorno é sempre o último objeto (protege contra saídas soltas de comandos)
        if ($saida.Count) { $res = $saida[-1] }
        $status = Get-ResultadoExecucao $tarefa $res
        if ($status -eq 'falha') { Log 'A tarefa retornou falha ou nenhum resultado verificável.' 'erro' }
        elseif ($status -eq 'parcial') { Log 'Tarefa concluída parcialmente. Consulte o resultado de cada item.' 'aviso' }
        if ($Global:Estado) { $Global:Estado.Resultado = $res }
    } catch [System.OperationCanceledException] {
        if ($Global:Estado -and $Global:Estado.CancelamentoObservado -eq $true) {
            $status = 'cancelado'
            $Global:Estado.Resultado = $null
            Log 'Cancelamento cooperativo observado; sem resultado final.' 'aviso'
        } else {
            $status = 'falha'
            if ($Global:Estado) { $Global:Estado.Erro = "$($_.Exception.Message)" }
            Log "ERRO: $($_.Exception.Message)" 'erro'
        }
    } catch {
        $status = 'falha'
        Log "ERRO: $($_.Exception.Message)" 'erro'
        if ($Global:Estado) { $Global:Estado.Erro = "$($_.Exception.Message)" }
    } finally {
        $seg = ((Get-Date) - $inicio).TotalSeconds
        Log ("Duração: {0:N0} s" -f $seg) 'detalhe'
        if ($Global:Estado) { $Global:Estado.StatusExecucao = $status }
    }
}

# Quando carregado pelo painel (runspace de tarefas), para aqui: só define as funções
if ($ModoMotor) { return }

# =====================================================================
# MODO AUTOMÁTICO (sem perguntas - tarefa agendada / GPO / RMM)
# =====================================================================
if ($Automatico) {
    Log 'Modo automatico suspenso durante FND-05A; nenhuma tarefa de manutencao iniciada.' 'aviso'
    exit 3
}
