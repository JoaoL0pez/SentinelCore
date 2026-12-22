# Isolated authentication tests: no listener, maintenance or real station data.
$ErrorActionPreference = 'Stop'
$names = @('New-TokenLocal','Test-FormatoTokenLocal','Test-TokenLocal','Test-FronteiraLocal','Test-AcessoLocal','Tratar-Requisicao')
foreach ($file in '01_base.ps1','07_servidor.ps1') {
    $tokens=$null; $errors=$null
    $ast=[System.Management.Automation.Language.Parser]::ParseFile((Join-Path (Join-Path $PSScriptRoot '..\src') $file),[ref]$tokens,[ref]$errors)
    if ($errors.Count) { throw "Cannot parse $file" }
    foreach ($name in $names) {
        $node=$ast.Find({param($n) $n -is [System.Management.Automation.Language.FunctionDefinitionAst] -and $n.Name -eq $name},$true)
        if ($node) { . ([scriptblock]::Create($node.Extent.Text)) }
    }
}
foreach ($name in $names) { Get-Command $name -CommandType Function -ErrorAction Stop | Out-Null }
$script:passed = [System.Collections.Generic.List[string]]::new()
function Assert-True($ok,[string]$name) {
    if (-not $ok) { throw "FAIL: $name" }
    if ($script:passed.Contains($name)) { throw "Duplicate: $name" }
    $script:passed.Add($name)
}
$Token='a'*64; $Porta=8765
$t1=New-TokenLocal; $t2=New-TokenLocal
Assert-True (Test-FormatoTokenLocal $t1) 'generated credential format'
Assert-True ($t1 -cne $t2 -and (Test-FormatoTokenLocal $t2)) 'independent credentials'
Assert-True (Test-TokenLocal $Token $Token) 'exact credential accepted'
Assert-True (-not (Test-TokenLocal $Token ('b'+'a'*63))) 'different credential rejected'
Assert-True (-not (Test-TokenLocal $Token ('A'*64))) 'case variation rejected'
Assert-True (-not (Test-TokenLocal $Token '')) 'missing credential rejected'
Assert-True (-not (Test-TokenLocal $Token ($Token+', '+$Token))) 'multiple header values rejected'
Assert-True (-not (Test-TokenLocal '' '')) 'invalid server credential rejected'
Assert-True (-not (Test-AcessoLocal $Token $Token $true)) 'query credential rejected even with header'
Assert-True (Test-FronteiraLocal ([Net.IPAddress]::Loopback) 'localhost:8765' '' $Porta) 'local native client accepted'
Assert-True (Test-FronteiraLocal ([Net.IPAddress]::IPv6Loopback) 'localhost:8765' 'http://localhost:8765' $Porta) 'local browser origin accepted'
Assert-True (Test-FronteiraLocal ([Net.IPAddress]::Parse('::ffff:127.0.0.1')) 'localhost:8765' '' $Porta) 'mapped loopback accepted'
Assert-True (-not (Test-FronteiraLocal ([Net.IPAddress]::Parse('192.0.2.1')) 'localhost:8765' '' $Porta)) 'nonloopback rejected'
Assert-True (-not (Test-FronteiraLocal ([Net.IPAddress]::Loopback) 'example.invalid:8765' '' $Porta)) 'wrong host rejected'
Assert-True (-not (Test-FronteiraLocal ([Net.IPAddress]::Loopback) 'localhost:8765' 'http://example.invalid' $Porta)) 'foreign origin rejected'
Assert-True (-not (Test-FronteiraLocal ([Net.IPAddress]::Loopback) 'localhost:8765' 'null' $Porta)) 'opaque origin rejected'
function Responder($ctx,$obj,[int]$status=200) { $script:last=$status }
function Enviar-Bytes($ctx,$bytes,$tipo,[int]$status=200,$anexo='') { $script:last=$status }
function Get-StatusPC { @{ ficticio=$true } }
$Global:SCHtml='fixture'; $Global:Estado=@{ Cancelar=$false }
function Invoke-Fixture([string]$path,[string]$header='', [string]$query='', [string]$origin='', [string]$method='GET') {
    $q=New-Object Collections.Specialized.NameValueCollection
    if ($query) { $q.Add('t',$query) }
    $ctx=[pscustomobject]@{ Request=[pscustomobject]@{ Url=[uri]('http://localhost:8765'+$path); RemoteEndPoint=[pscustomobject]@{ Address=[Net.IPAddress]::Loopback }; Headers=@{Host='localhost:8765';Origin=$origin;'X-Token'=$header}; QueryString=$q; HttpMethod=$method } }
    $script:last=0; Tratar-Requisicao $ctx; return $script:last
}
Assert-True ((Invoke-Fixture '/') -eq 200) 'static shell public'
Assert-True ((Invoke-Fixture '/api/ping') -eq 403) 'ping requires authentication'
Assert-True ((Invoke-Fixture '/api/ping' $Token) -eq 200) 'authenticated ping'
Assert-True ((Invoke-Fixture '/api/status' '' $Token) -eq 403) 'query cannot authorize status'
Assert-True ((Invoke-Fixture '/arquivo/ficticio.html') -eq 403) 'file denied before access'
Assert-True ((Invoke-Fixture '/api/cancelar') -eq 403 -and -not $Global:Estado.Cancelar) 'unauthenticated mutation blocked'
Assert-True ((Invoke-Fixture '/api/cancelar' $Token) -eq 405 -and -not $Global:Estado.Cancelar) 'GET cancel does not mutate'
Assert-True ((Invoke-Fixture '/api/status' $Token '' 'http://example.invalid') -eq 403) 'origin enforced before handler'
Assert-True ((Invoke-Fixture '/api/status' $Token) -eq 200) 'authenticated read succeeds'
if ($script:passed.Count -ne 25) { throw "Unexpected assertion count $($script:passed.Count)" }
for ($i=0;$i -lt $script:passed.Count;$i++) { Write-Output ('PASS: {0:00}/25 {1}' -f ($i+1),$script:passed[$i]) }
Write-Output "FND-04A: $($script:passed.Count) tests passed."
