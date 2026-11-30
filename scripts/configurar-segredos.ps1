# Grava de uma vez, nesta máquina, a configuração local da API (banco, JWT e e-mail),
# a partir de scripts\segredos.json. Versão para Windows (PowerShell).
# Usa o "dotnet user-secrets", que guarda os valores fora do repositório, no perfil do usuário.
# Valores que já existem são substituídos; outros que você tenha configurado continuam lá.
#
# Uso, a partir da raiz do repositório:  powershell -ExecutionPolicy Bypass -File scripts\configurar-segredos.ps1
$ErrorActionPreference = 'Stop'

$Root = Split-Path -Parent $PSScriptRoot
$ApiDir = Join-Path $Root 'MoviesArchive.Api'
$Secrets = Join-Path $Root 'scripts\segredos.json'

if (-not (Get-Command dotnet -ErrorAction SilentlyContinue)) {
    Write-Host 'ERRO: o .NET não está instalado. Instale o .NET SDK 10 (README, Pré-requisitos).' -ForegroundColor Red
    exit 1
}
if (-not (Test-Path $Secrets)) {
    Write-Host "ERRO: não encontrei $Secrets." -ForegroundColor Red
    exit 1
}

Write-Host '==> Gravando a configuração da API a partir de scripts\segredos.json' -ForegroundColor Cyan
Get-Content $Secrets -Raw -Encoding UTF8 | dotnet user-secrets set --project $ApiDir
if ($LASTEXITCODE -ne 0) {
    Write-Host 'ERRO: o dotnet user-secrets falhou. Veja a mensagem acima.' -ForegroundColor Red
    exit 1
}

Write-Host ''
Write-Host 'Configuração gravada. Chaves configuradas:'
dotnet user-secrets list --project $ApiDir | ForEach-Object { '  ' + ($_ -replace ' = .*', '') }
