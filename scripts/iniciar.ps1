# Sobe a API (.NET) e o front-end (Vite) juntos, já conectados. Versão para Windows (PowerShell).
# Uso, a partir da raiz do repositório:  powershell -ExecutionPolicy Bypass -File scripts\iniciar.ps1
# Ctrl+C encerra os dois.
#
# Na primeira vez, grava sozinho a configuração da API (scripts\segredos.json).
# O banco precisa estar atualizado (README, passo 2.2).
$ErrorActionPreference = 'Stop'

$Root = Split-Path -Parent $PSScriptRoot
$ApiDir = Join-Path $Root 'MoviesArchive.Api'
$ClientDir = Join-Path $Root 'MoviesArchive.Client'
$ApiUrl = 'http://localhost:5197'
$FrontUrl = 'http://localhost:5173'
$ApiLog = Join-Path ([System.IO.Path]::GetTempPath()) 'moviesarchive-api.log'
$ApiErr = Join-Path ([System.IO.Path]::GetTempPath()) 'moviesarchive-api-erros.log'

function Fail($message) {
    Write-Host ''
    Write-Host "ERRO: $message" -ForegroundColor Red
    exit 1
}

function Info($message) {
    Write-Host "==> $message" -ForegroundColor Cyan
}

function Test-Url($url) {
    try {
        Invoke-WebRequest -Uri $url -UseBasicParsing -TimeoutSec 2 | Out-Null
        return 200
    } catch [System.Net.WebException] {
        if ($_.Exception.Response) { return [int]$_.Exception.Response.StatusCode }
        return 0
    } catch {
        if ($_.Exception.Response) { return [int]$_.Exception.Response.StatusCode }
        return 0
    }
}

# ---------- 1. Ferramentas
if (-not (Get-Command dotnet -ErrorAction SilentlyContinue)) { Fail 'o .NET não está instalado. Instale o .NET SDK 10 (README, Pré-requisitos).' }
if (-not ((dotnet --list-sdks) -match '^10\.')) { Fail 'o .NET SDK 10 não foi encontrado (dotnet --list-sdks). Instale a versão 10.' }
if (-not (Get-Command node -ErrorAction SilentlyContinue)) { Fail 'o Node.js não está instalado. Instale o Node 22 LTS (README, Pré-requisitos).' }
if (-not (Get-Command npm -ErrorAction SilentlyContinue)) { Fail 'o npm não foi encontrado. Ele vem junto com o Node.js.' }
$nodeVersion = [version]((node -v).TrimStart('v'))
$nodeOk = $nodeVersion.Major -gt 22 -or ($nodeVersion.Major -eq 22 -and $nodeVersion.Minor -ge 12) -or ($nodeVersion.Major -eq 20 -and $nodeVersion.Minor -ge 19)
if (-not $nodeOk) { Fail "o Vite 8 exige Node.js 20.19+ ou 22.12+, e este é o v$nodeVersion. Atualize com: nvm install lts" }

# ---------- 2. Portas livres (a API só aceita o front em 5173, por causa do CORS)
if ((Test-Url $ApiUrl) -ne 0) { Fail 'a porta 5197 já está em uso. Feche a outra API (ou o outro terminal com dotnet run).' }
if ((Test-Url $FrontUrl) -ne 0) { Fail "a porta 5173 já está em uso. Feche o outro 'npm run dev'." }

# ---------- 3. Primeira vez nesta máquina: grava a configuração de scripts\segredos.json
$secrets = dotnet user-secrets list --project $ApiDir 2>$null
if (-not ($secrets -match '^PostgresSettings:ConnectionString')) {
    Info 'Configuração da API ainda não existe nesta máquina: gravando a partir de scripts\segredos.json'
    & (Join-Path $PSScriptRoot 'configurar-segredos.ps1') | Out-Null
}

# ---------- 4. Front-end: .env e dependências
Set-Location $ClientDir
if (-not (Test-Path '.env')) {
    Info 'Criando MoviesArchive.Client\.env a partir do .env.example'
    Copy-Item '.env.example' '.env'
}
# Sem VITE_USE_MOCKS=false o front mostra dados fictícios em vez dos da API
if (-not (Select-String -Path '.env' -Pattern '^VITE_USE_MOCKS=false' -Quiet)) {
    Write-Host 'AVISO: o .env não tem VITE_USE_MOCKS=false; o front vai usar dados fictícios em vez da API.' -ForegroundColor Yellow
}
$installed = Join-Path 'node_modules' '.package-lock.json'
if (-not (Test-Path $installed) -or (Get-Item 'package-lock.json').LastWriteTime -gt (Get-Item $installed).LastWriteTime) {
    Info 'Instalando as dependências do front-end (npm install)'
    npm install
    if ($LASTEXITCODE -ne 0) { Fail 'o npm install falhou. Veja as mensagens acima.' }
}

# ---------- 5. API
Info "Subindo a API em $ApiUrl (log em $ApiLog)"
$api = Start-Process -FilePath 'dotnet' `
    -ArgumentList @('run', '--project', "`"$ApiDir`"", '--launch-profile', 'http') `
    -RedirectStandardOutput $ApiLog -RedirectStandardError $ApiErr `
    -NoNewWindow -PassThru

try {
    # A primeira compilação pode levar um ou dois minutos
    $code = 0
    for ($i = 0; $i -lt 180; $i++) {
        if ($api.HasExited) {
            Get-Content $ApiLog -Tail 30 -ErrorAction SilentlyContinue
            Get-Content $ApiErr -Tail 30 -ErrorAction SilentlyContinue
            Fail 'a API parou ao subir. As últimas linhas do log estão acima.'
        }
        $code = Test-Url "$ApiUrl/api/plans"
        if ($code -ne 0) { break }
        Start-Sleep -Seconds 1
    }

    if ($code -eq 0) { Fail "a API não respondeu em 3 minutos. Veja o log: $ApiLog" }
    elseif ($code -eq 200) { Info 'API no ar e conectada ao banco' }
    else { Write-Host "AVISO: a API subiu, mas não conseguiu ler o banco (HTTP $code). O servidor PostgreSQL está acessível?" -ForegroundColor Yellow }

    # ---------- 6. Front-end (fica neste terminal; Ctrl+C encerra)
    Write-Host ''
    Write-Host "Tudo no ar. Abra $FrontUrl no navegador."
    Write-Host "Documentação da API: $ApiUrl/swagger"
    Write-Host 'Ctrl+C encerra a API e o front-end.'
    Write-Host ''
    Info "Subindo o front-end em $FrontUrl"
    npm run dev -- --port 5173 --strictPort
}
finally {
    Write-Host ''
    Info 'Encerrando a API'
    # /T encerra também o processo que o dotnet run abriu
    if (-not $api.HasExited) { & taskkill /PID $api.Id /T /F | Out-Null }
}
