
# =====================================================================
# PAINEL WEB LOCAL - servidor HTTP em localhost + runspace de tarefas
# =====================================================================
try { $Host.UI.RawUI.WindowTitle = "$Global:SCNome - painel em execução (não feche esta janela)" } catch { }
Clear-Host
Write-Host ""
Write-Host "  $Global:SCNome v$Global:SCVersao" -ForegroundColor Cyan
Write-Host "  Painel em execução nesta estação. Fechar esta janela encerra o painel." -ForegroundColor Gray
Write-Host "  Para abrir outra sessao, encerre este painel e use StationCare.bat." -ForegroundColor DarkGray
Write-Host ""

$Global:Estado = [hashtable]::Synchronized(@{
    Id = 0; ExecucaoId = $null; Rodando = $false; Tarefa = ''; Titulo = ''; Etapa = ''; Detalhe = ''; Fase = ''; Pct = 0; Inicio = (Get-Date); Fim = $null
    Log = [Collections.ArrayList]::Synchronized((New-Object Collections.ArrayList))
    Resultado = $null; Erro = $null; StatusExecucao = $null; Cancelar = $false; CancelamentoObservado = $false; CancelamentoSolicitado = $false; Correcoes = @(); Saude = (Get-UltimaSaude)
})

# Runspace único e persistente: guarda a última análise (correções) e a lista de inicialização entre tarefas
$Script:Motor = [runspacefactory]::CreateRunspace()
$Script:Motor.ApartmentState = 'STA'
$Script:Motor.ThreadOptions = 'ReuseThread'
$Script:Motor.Open()
$Script:Motor.SessionStateProxy.SetVariable('Estado', $Global:Estado)
$Script:Motor.SessionStateProxy.SetVariable('SCMutexPai', $scOwnedLease)
$Script:Motor.SessionStateProxy.SetVariable('SCMutexPaiPid', $PID)
$q = { param($t) "'" + ("$t" -replace "'", "''") + "'" }
$cmdMotor = ". $(& $q $PSCommandPath) -ModoMotor"
if ($PastaRelatorio) { $cmdMotor += " -PastaRelatorio $(& $q $PastaRelatorio)" }
if ($Empresa)        { $cmdMotor += " -Empresa $(& $q $Empresa)" }
if ($WebhookUrl)     { $cmdMotor += " -WebhookUrl $(& $q $WebhookUrl)" }
$ps0 = [powershell]::Create(); $ps0.Runspace = $Script:Motor
try {
    [void]$ps0.AddScript($cmdMotor + "; if (-not (Get-Command Executar-Tarefa -CommandType Function -ErrorAction SilentlyContinue)) { throw 'Motor interno indisponivel.' }; 'SC_MOTOR_OK'")
    $motorInit = @($ps0.Invoke())
    if ($ps0.HadErrors -or $motorInit.Count -ne 1 -or "$($motorInit[0])" -cne 'SC_MOTOR_OK') { throw 'Falha ao inicializar motor interno.' }
} finally { $ps0.Dispose() }
$Script:Job = $null

# FND-06A: only explicitly classified consultation tasks permit cooperative cancellation.
function Test-SCCancelavel([string]$Tarefa) {
    return ($Tarefa -cin 'diagnostico', 'analise', 'inicializacao', 'inventario')
}
function Get-SCCancelDecision($Estado, $Job, $Corpo) {
    if ($null -eq $Corpo -or $Corpo.forcar -isnot [bool] -or $Corpo.forcar -ne $false) { return 400 }
    if (($Corpo.id -isnot [int] -and $Corpo.id -isnot [long]) -or $Corpo.id -le 0) { return 400 }
    if (-not $Estado.Rodando -or $null -ne $Estado.StatusExecucao -or -not $Job -or -not $Job.H -or $Job.H.IsCompleted -ne $false) { return 409 }
    if ($Corpo.id -ne $Estado.Id -or -not (Test-SCCancelavel $Estado.Tarefa)) { return 409 }
    return 200
}
# FND-06B: acknowledgement is a request guard, not proof of identity or authorization.
function Test-SCRiskConfirmation($Ack, [string]$Operation) {
    if ($null -eq $Ack -or $Ack -isnot [pscustomobject]) { return $false }
    $names = @($Ack.PSObject.Properties.Name)
    return ($names.Count -eq 2 -and $names -ccontains 'operacao' -and $names -ccontains 'aceito' -and
        $Ack.operacao -is [string] -and $Ack.operacao -ceq $Operation -and $Ack.aceito -is [bool] -and $Ack.aceito -eq $true)
}
function Get-SCTaskRiskDecision($Corpo) {
    if ($null -eq $Corpo -or $Corpo -isnot [pscustomobject] -or $Corpo.tarefa -isnot [string]) { return 400 }
    $t = $Corpo.tarefa
    if ($t -cin 'diagnostico','analise','inicializacao','inventario') { return 200 }
    if ($t -ceq 'completa') { return 403 }
    if ($t -ceq 'limpeza') {
        if ($null -eq $Corpo.opcoes -or $Corpo.opcoes -isnot [pscustomobject] -or $Corpo.opcoes.simular -isnot [bool] -or -not $Corpo.opcoes.simular) { return 403 }
        foreach ($name in 'windowsUpdate','navegadores','fecharNavegadores','lixeira','dism') {
            if ($null -ne $Corpo.opcoes.$name -and ($Corpo.opcoes.$name -isnot [bool] -or $Corpo.opcoes.$name)) { return 403 }
        }
        return 200
    }
    # Rede is always guarded: omission of limparDns currently enables a mutation.
    if ($t -cin 'corrigir','otimizar','inicializacao-alterar','rede','reparo','atualizacoes-buscar','atualizacoes-instalar','desfazer') {
        if (Test-SCRiskConfirmation $Corpo.confirmacaoRisco $t) { return 200 }
        return 428
    }
    return 400
}
function Finalizar-Job {
    if ($Script:Job -and $Script:Job.H.IsCompleted) {
        $ok = $true; $hadErrors = $false
        try {
            [void]$Script:Job.PS.EndInvoke($Script:Job.H)
            $hadErrors = [bool]$Script:Job.PS.HadErrors
        } catch {
            $ok = $false
            if (-not $Global:Estado.Erro) { $Global:Estado.Erro = "$($_.Exception.Message)" }
        }
        try { $Script:Job.PS.Dispose() } catch { $ok = $false; Log 'Falha ao liberar pipeline concluido.' 'aviso' }
        $Script:Job = $null
        Complete-SCTaskState $Global:Estado $ok $hadErrors
    }
}
function Iniciar-Tarefa([string]$t, $op) {
    for ($i = 0; $i -lt 30 -and $Script:Job -and -not $Script:Job.H.IsCompleted -and -not $Global:Estado.Rodando; $i++) { Start-Sleep -Milliseconds 100 }
    Finalizar-Job
    if ($Global:Estado.Rodando -or $Script:Job) { return $false }
    $E = $Global:Estado
    $E.Id = [int]$E.Id + 1; $E.ExecucaoId = [guid]::NewGuid().ToString('D'); $E.Log.Clear(); $E.Tarefa = $t; $E.Titulo = $Global:SCTitulos[$t]
    $E.Etapa = 'Iniciando...'; $E.Detalhe = ''; $E.Fase = ''; $E.Pct = 0; $E.Resultado = $null; $E.Erro = $null; $E.StatusExecucao = $null
    $E.Cancelar = $false; $E.CancelamentoObservado = $false; $E.CancelamentoSolicitado = $false; $E.Inicio = Get-Date; $E.Fim = $null; $E.Rodando = $true
    $ps = $null
    try {
        $ps = [powershell]::Create(); $ps.Runspace = $Script:Motor
        [void]$ps.AddScript('param($t, $o) Aplicar-Config; Executar-Tarefa $t $o').AddArgument($t).AddArgument($op)
        $Script:Job = @{ PS = $ps; H = $ps.BeginInvoke() }
    } catch {
        $E.Erro = 'Falha ao iniciar pipeline da tarefa.'
        if ($ps) { try { $ps.Dispose() } catch { } }
        Complete-SCTaskState $E $false $false
        return $true # request accepted; snapshot carries the failure
    }
    Write-Host ("  [{0:HH:mm:ss}] Executando: {1}" -f (Get-Date), $E.Titulo) -ForegroundColor Gray
    return $true
}
function Get-Snapshot([int]$desde) {
    $E = $Global:Estado
    $n = $E.Log.Count
    if ($desde -gt $n -or $desde -lt 0) { $desde = 0 }
    $novos = if ($n -gt $desde) { @($E.Log.GetRange($desde, $n - $desde)) } else { @() }
    $fim = if ($E.Fim) { $E.Fim } else { Get-Date }
    $pct = if (-not $E.Rodando -and $E.StatusExecucao -ceq 'sucesso') { 100 } else { [math]::Max(0, [math]::Min(99, [int]$E.Pct)) }
    return [ordered]@{
        id = $E.Id; execucao_id = $E.ExecucaoId; rodando = [bool]$E.Rodando; tarefa = $E.Tarefa; titulo = $E.Titulo; etapa = $E.Etapa; detalhe = $E.Detalhe
        fase = $E.Fase; pct = $pct; segundos = $(if ($E.Id -gt 0) { [int][math]::Max(0, ($fim - $E.Inicio).TotalSeconds) } else { 0 }); log = $novos; total = $n
        erro = $(if (-not $E.Rodando) { $E.Erro }); statusExecucao = $(if (-not $E.Rodando) { $E.StatusExecucao }); cancelando = [bool]($E.Rodando -and $E.Cancelar); cancelamentoSolicitado = [bool]($E.Cancelar -or $E.CancelamentoSolicitado); cancelavel = [bool]($E.Rodando -and $null -eq $E.StatusExecucao -and $Script:Job -and -not $Script:Job.H.IsCompleted -and (Test-SCCancelavel $E.Tarefa)); resultado = $(if ($E.Rodando) { $null } else { $E.Resultado })
    }
}
function Enviar-Bytes($ctx, [byte[]]$bytes, [string]$tipo, [int]$status = 200, [string]$anexo = '') {
    $r = $ctx.Response
    $r.StatusCode = $status; $r.ContentType = $tipo
    $r.Headers.Add('Referrer-Policy', 'no-referrer'); $r.Headers.Add('Cache-Control', 'no-store'); $r.Headers.Add('X-Content-Type-Options', 'nosniff'); $r.Headers.Add('X-Frame-Options', 'DENY')
    if ($anexo) { $r.Headers.Add('Content-Disposition', "attachment; filename=`"$anexo`"") }
    $r.ContentLength64 = $bytes.Length
    $r.OutputStream.Write($bytes, 0, $bytes.Length); $r.OutputStream.Close()
}
function Responder($ctx, $obj, [int]$status = 200) {
    $json = ConvertTo-Json -InputObject $obj -Depth 8 -Compress
    if (-not $json) { $json = 'null' }
    Enviar-Bytes $ctx ([Text.Encoding]::UTF8.GetBytes($json)) 'application/json; charset=utf-8' $status
}
function Listar-Arquivos {
    @(Get-ChildItem $Global:SCPastaRelatorio -File | Where-Object { $_.Extension -in '.html', '.csv' } | Sort-Object LastWriteTime -Descending | Select-Object -First 80 | ForEach-Object {
        [pscustomobject]@{ nome = $_.Name; data = ('{0:dd/MM/yyyy HH:mm}' -f $_.LastWriteTime); tamanho = (FormatTam $_.Length); tipo = $(if ($_.Extension -eq '.csv') { 'Inventário (CSV)' } else { 'Relatório técnico' }) }
    })
}

# Host and optional browser Origin are checked even for public assets.
function Test-FronteiraLocal([Net.IPAddress]$remoto, [string]$hostRecebido, [string]$origem, [int]$porta) {
    if ($null -eq $remoto) { return $false }
    if ($remoto.IsIPv4MappedToIPv6) { $remoto = $remoto.MapToIPv4() }
    if (-not [Net.IPAddress]::IsLoopback($remoto)) { return $false }
    if ($hostRecebido -ine "localhost:$porta") { return $false }
    if ($origem -and $origem -cne "http://localhost:$porta") { return $false }
    return $true
}
function Test-AcessoLocal([string]$esperado, [string]$recebido, [bool]$tokenNaQuery) {
    if ($tokenNaQuery) { return $false }
    return (Test-TokenLocal $esperado $recebido)
}

function Tratar-Requisicao($ctx) {
    $req = $ctx.Request
    $caminho = $req.Url.AbsolutePath
    if (-not (Test-FronteiraLocal $req.RemoteEndPoint.Address $req.Headers['Host'] $req.Headers['Origin'] $Porta)) { Responder $ctx @{ erro = 'Acesso negado.' } 403; return }
    if ($req.QueryString.AllKeys -contains 't') { Responder $ctx @{ erro = 'Acesso negado.' } 403; return }
    if ($caminho -eq '/' -or $caminho -eq '/index.html') { Enviar-Bytes $ctx ([Text.Encoding]::UTF8.GetBytes($Global:SCHtml)) 'text/html; charset=utf-8'; return }
    if ($caminho -eq '/favicon.ico') { Enviar-Bytes $ctx ([byte[]]@()) 'image/x-icon' 204; return }
    # Only the header authorizes API and file requests; never accept a URL token.
    if (-not (Test-AcessoLocal $Token $req.Headers['X-Token'] ($req.QueryString.AllKeys -contains 't'))) { Responder $ctx @{ erro = 'Acesso negado.' } 403; return }
    if ($caminho -eq '/api/ping') { Responder $ctx @{ ok = $true }; return }
    $Script:UltimoAcesso = Get-Date
    if ($caminho -ceq '/api/historico/exportar') {
        if ($req.HttpMethod -cne 'GET') { Responder $ctx @{ erro = 'Use GET.' } 405; return }
        try { $json = ConvertTo-Json -InputObject (Get-SCHistoryExport) -Depth 6 -Compress -ErrorAction Stop }
        catch { Responder $ctx @{ erro = 'Historico indisponivel para exportacao.' } 500; return }
        Enviar-Bytes $ctx ([Text.Encoding]::UTF8.GetBytes($json)) 'application/json; charset=utf-8' 200 'historico-minimizado.json'; return
    }
    $corpo = $null
    if ($req.HttpMethod -eq 'POST') {
        $sr = New-Object IO.StreamReader($req.InputStream, [Text.Encoding]::UTF8); $txt = $sr.ReadToEnd(); $sr.Close()
        if ($txt) { $corpo = $txt | ConvertFrom-Json }
    }
    $post = ($req.HttpMethod -eq 'POST')
    switch -Regex ($caminho) {
        '^/api/status$'     { Responder $ctx (Get-StatusPC); return }
        '^/api/estado$'     { Finalizar-Job; Responder $ctx (Get-Snapshot ([int]$req.QueryString['desde'])); return }
        '^/api/historico$'  { Responder $ctx @{ itens = @(Get-Historico) }; return }
        '^/api/relatorios$' { Responder $ctx @{ itens = (Listar-Arquivos); pasta = $Global:SCPastaRelatorio }; return }
        '^/api/backup$'     { Responder $ctx (Resumo-Backup); return }
        '^/api/config$' {
            if ($post) { Save-Config $corpo }
            Responder $ctx @{ config = (Get-Config); pasta = $Global:SCPastaRelatorio; base = $Global:SCBase; script = $PSCommandPath }; return
        }
        '^/api/executar$' {
            if (-not $post) { Responder $ctx @{ erro = 'Use POST.' } 405; return }
            $risco = Get-SCTaskRiskDecision $corpo
            if ($risco -eq 428) { Responder $ctx @{ erro = 'Confirmacao explicita de risco obrigatoria para esta tarefa.' } 428; return }
            if ($risco -eq 403) { Responder $ctx @{ erro = 'Operacao bloqueada durante FND-05.' } 403; return }
            if ($risco -ne 200) { Responder $ctx @{ erro = 'Tarefa invalida.' } 400; return }
            $t = $corpo.tarefa
            if (-not $Global:SCTitulos.ContainsKey($t)) { Responder $ctx @{ erro = 'Tarefa inválida.' } 400; return }
            if (Iniciar-Tarefa $t $corpo.opcoes) { Responder $ctx @{ ok = $true; id = $Global:Estado.Id; execucao_id = $Global:Estado.ExecucaoId } }
            else { Responder $ctx @{ erro = 'Já existe uma tarefa em execução. Aguarde terminar.' } 409 }
            return
        }
        '^/api/cancelar$' {
            if (-not $post) { Responder $ctx @{ erro = 'Use POST.' } 405; return }
            Finalizar-Job
            $decisao = Get-SCCancelDecision $Global:Estado $Script:Job $corpo
            if ($decisao -eq 400) { Responder $ctx @{ erro = 'Informe ID numerico da tarefa e forcar=false. Parada forcada indisponivel.' } 400; return }
            if ($decisao -ne 200) { Responder $ctx @{ erro = 'Tarefa inativa, divergente ou protegida contra cancelamento.' } 409; return }
            $Global:Estado.Cancelar = $true
            Responder $ctx @{ ok = $true; solicitado = $true; id = $Global:Estado.Id }; return
        }
        '^/api/acao$' {
            if (-not $post) { Responder $ctx @{ erro = 'Use POST.' } 405; return }
            switch ("$($corpo.acao)") {
                'abrir-pasta'       { Start-Process explorer.exe -ArgumentList "`"$Global:SCPastaRelatorio`"" }
                'abrir-logs'        { Start-Process explorer.exe -ArgumentList "`"$Global:SCLogDir`"" }
                'taskmgr'           { Start-Process taskmgr.exe -ArgumentList '/0 /startup' }
                'cancelar-reinicio' {
                    if ($corpo.acao -isnot [string] -or $corpo.acao -cne 'cancelar-reinicio' -or -not (Test-SCRiskConfirmation $corpo.confirmacaoRisco 'cancelar-reinicio')) { Responder $ctx @{ erro = 'Confirmacao explicita de risco obrigatoria para cancelar reinicio.' } 428; return }
                    $global:LASTEXITCODE = $null
                    shutdown.exe /a | Out-Null
                    if ($null -eq $global:LASTEXITCODE -or $global:LASTEXITCODE -ne 0) { Responder $ctx @{ erro = 'Cancelamento do reinicio nao confirmado pelo comando.' } 409; return }
                }
                'encerrar'          {
                    Finalizar-Job
                    if ($Global:Estado.Rodando -or $Script:Job) { Responder $ctx @{ erro = 'Aguarde o termino da tarefa antes de encerrar.' } 409; return }
                    $Script:Sair = $true
                }
                default             { Responder $ctx @{ erro = 'Ação inválida.' } 400; return }
            }
            Responder $ctx @{ ok = $true }; return
        }
        '^/arquivo/(.+)$' {
            $nome = [Uri]::UnescapeDataString($matches[1])
            if ($nome -notmatch '^[\w\-\. ]+\.(html|csv)$' -or $nome -match '\.\.') { Responder $ctx @{ erro = 'Arquivo inválido.' } 400; return }
            $arq = Join-Path $Global:SCPastaRelatorio $nome
            if (-not (Test-Path -LiteralPath $arq)) { Responder $ctx @{ erro = 'Arquivo não encontrado.' } 404; return }
            $bytes = [IO.File]::ReadAllBytes($arq)
            if ($nome -like '*.csv') { Enviar-Bytes $ctx $bytes 'text/csv; charset=utf-8' 200 $nome } else { Enviar-Bytes $ctx $bytes 'text/html; charset=utf-8' 200 $nome }
            return
        }
    }
    Responder $ctx @{ erro = 'Não encontrado.' } 404
}

$listener = New-Object Net.HttpListener
$listener.Prefixes.Add("http://localhost:$Porta/")
try { $listener.Start() } catch { Write-Host "  Não foi possível abrir a porta $Porta : $($_.Exception.Message)" -ForegroundColor Red; Read-Host '  ENTER para sair' | Out-Null; exit 1 }
$Script:UltimoAcesso = Get-Date
$Script:Sair = $false
$ociosoMax = 30   # minutos sem o navegador aberto => painel encerra sozinho

while (-not $Script:Sair) {
    $async = $listener.BeginGetContext($null, $null)
    while (-not $async.AsyncWaitHandle.WaitOne(1000)) {
        Finalizar-Job
        if (-not $Global:Estado.Rodando -and ((Get-Date) - $Script:UltimoAcesso).TotalMinutes -gt $ociosoMax) {
            Write-Host "  Painel encerrado por inatividade ($ociosoMax min)." -ForegroundColor Yellow
            $Script:Sair = $true; break
        }
    }
    if ($Script:Sair) { break }
    try { $ctx = $listener.EndGetContext($async) } catch { continue }
    try { Tratar-Requisicao $ctx } catch { try { Responder $ctx @{ erro = "$($_.Exception.Message)" } 500 } catch { } }
}
# SC_INSTANCE_SCOPE_END: cleanup and exit are generated by build.py.
