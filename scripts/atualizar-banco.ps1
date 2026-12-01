# Roda, em ordem, os scripts de banco de database\ que a versão atual da API precisa. Versão para Windows.
# Todos são idempotentes: rodar de novo não quebra nada, então dá para usar sempre que alguém
# do grupo subir um script novo. Os dois scripts que APAGAM dados (remover_*) ficam de fora.
#
# Uso, a partir da raiz do repositório:  powershell -ExecutionPolicy Bypass -File scripts\atualizar-banco.ps1
# Para outro banco, defina antes as variáveis PGHOST, PGPORT, PGDATABASE e PGUSER.
$ErrorActionPreference = 'Stop'

$Root = Split-Path -Parent $PSScriptRoot

if (-not $env:PGHOST) { $env:PGHOST = '143.107.102.29' }
if (-not $env:PGPORT) { $env:PGPORT = '65432' }
if (-not $env:PGDATABASE) { $env:PGDATABASE = 't3_grupo_6' }
if (-not $env:PGUSER) { $env:PGUSER = 'admin_t3_g6' }

# Ordem importa: cada script depende das tabelas criadas pelos anteriores
$Scripts = @(
    '2026-11-03_avaliacoes_e_watchlist.sql',
    '2026-11-07_assinaturas.sql',
    '2026-11-17_respostas_curtidas_tokens_video.sql',
    '2026-11-17_notificacoes.sql',
    '2026-11-17_admin_e_watchlist_nas_listas.sql',
    '2026-11-17_notificacoes_plano.sql',
    '2026-11-30_social.sql',
    '2026-11-30_filmes_dominio_publico.sql',
    '2026-11-30_mais_filmes_dominio_publico.sql',
    '2026-11-30_perfil_personalizacao.sql',
    '2026-11-30_ajustes_enquadramento_avatar.sql',
    '2026-12-01_privacidade_por_secao.sql'
)

if (-not (Get-Command psql -ErrorAction SilentlyContinue)) {
    Write-Host 'ERRO: o psql não está instalado ou não está no PATH (README, Pré-requisitos).' -ForegroundColor Red
    exit 1
}

if (-not $env:PGPASSWORD) {
    $secure = Read-Host "Senha do usuário $($env:PGUSER) no banco $($env:PGDATABASE)" -AsSecureString
    $env:PGPASSWORD = [System.Net.NetworkCredential]::new('', $secure).Password
}

Write-Host "==> Testando a conexão com $($env:PGHOST):$($env:PGPORT)/$($env:PGDATABASE)" -ForegroundColor Cyan
psql -X -q -c 'select 1' | Out-Null
if ($LASTEXITCODE -ne 0) {
    Write-Host 'ERRO: não foi possível conectar ao banco. Ele está no ar?' -ForegroundColor Red
    exit 1
}

foreach ($script in $Scripts) {
    Write-Host "==> $script" -ForegroundColor Cyan
    # ON_ERROR_STOP: no primeiro erro o script para; como cada arquivo é uma transação, nada fica pela metade
    $ErrorActionPreference = 'Continue'
    psql -X -q -v ON_ERROR_STOP=1 -f (Join-Path $Root "database\$script") 2>&1 |
        ForEach-Object { "$_" } |
        Where-Object { $_ -notmatch 'NOTICE:' }
    $status = $LASTEXITCODE
    $ErrorActionPreference = 'Stop'
    if ($status -ne 0) {
        Write-Host "ERRO em $script. Os scripts anteriores foram aplicados; corrija e rode de novo." -ForegroundColor Red
        exit 1
    }
}

Write-Host ''
Write-Host 'Banco atualizado. As linhas NOTICE (o que já existia) foram omitidas.'
