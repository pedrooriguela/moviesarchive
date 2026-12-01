# Valida o schema e as migrações em um PostgreSQL local descartável.
# Não lê configurações da API, segredos nem acessa o banco compartilhado.
# Uso: pwsh -File tests/MoviesArchive.ProfileChecks/check-migrations.ps1 [-PostgresBin <pasta bin>]
[CmdletBinding()]
param(
    [string]$PostgresBin,
    [int]$PgPort = 0
)

$ErrorActionPreference = 'Stop'
$repoRoot = [System.IO.Path]::GetFullPath((Join-Path $PSScriptRoot '..\..'))
if (-not $PostgresBin) {
    $psqlCommand = Get-Command psql -ErrorAction SilentlyContinue
    if ($psqlCommand) {
        $PostgresBin = Split-Path -Parent $psqlCommand.Source
    } else {
        $installRoot = Join-Path $env:ProgramFiles 'PostgreSQL'
        $candidate = Get-ChildItem -LiteralPath $installRoot -Directory -ErrorAction SilentlyContinue |
            Sort-Object { [version]$_.Name } -Descending |
            Where-Object { Test-Path -LiteralPath (Join-Path $_.FullName 'bin\initdb.exe') } |
            Select-Object -First 1
        if ($candidate) { $PostgresBin = Join-Path $candidate.FullName 'bin' }
    }
}
if (-not $PostgresBin) { throw 'Informe -PostgresBin com a pasta de psql, initdb e pg_ctl.' }
$psql = Join-Path $PostgresBin 'psql.exe'
$initdb = Join-Path $PostgresBin 'initdb.exe'
$pgCtl = Join-Path $PostgresBin 'pg_ctl.exe'
foreach ($binary in @($psql, $initdb, $pgCtl)) {
    if (-not (Test-Path -LiteralPath $binary)) { throw "Binário não encontrado: $binary" }
}

$runRoot = Join-Path $repoRoot ('out\privacy-sql-checks\run-' + [guid]::NewGuid().ToString('N'))
$dataDirectory = Join-Path $runRoot 'data'
$sqlLog = Join-Path $runRoot 'sql.log'
New-Item -ItemType Directory -Path $runRoot -Force | Out-Null

# Credenciais/serviços de uma sessão externa não entram nas conexões do teste.
$env:PGPASSWORD = ''
$env:PGPASSFILE = Join-Path $runRoot 'unused.pgpass'
$env:PGSERVICE = ''
$env:PGSERVICEFILE = Join-Path $runRoot 'unused.pg_service.conf'
$env:PGOPTIONS = ''
$env:PGSSLMODE = 'disable'

if ($PgPort -eq 0) {
    $listener = [System.Net.Sockets.TcpListener]::new([System.Net.IPAddress]::Loopback, 0)
    try {
        $listener.Start()
        $PgPort = ([System.Net.IPEndPoint]$listener.LocalEndpoint).Port
    } finally {
        $listener.Stop()
    }
}

function Invoke-CheckSql {
    param([string]$Database, [string[]]$SqlArguments, [switch]$Capture)
    $ErrorActionPreference = 'Continue'
    $lines = & $psql -X -w -h 127.0.0.1 -p $PgPort -U privacy_check -d $Database -v ON_ERROR_STOP=1 @SqlArguments 2>&1
    $nativeStatus = $LASTEXITCODE
    $lines | ForEach-Object { "$_" } | Add-Content -LiteralPath $sqlLog -Encoding utf8
    if ($nativeStatus -ne 0) { throw "SQL falhou em $Database (código $nativeStatus):`n$($lines -join "`n")" }
    if ($Capture) { return ($lines | ForEach-Object { "$_" }) }
}

function Write-CheckSqlFile {
    param([string]$Name, [string]$Sql)
    $path = Join-Path $runRoot $Name
    [System.IO.File]::WriteAllText($path, $Sql, [System.Text.UTF8Encoding]::new($false))
    return $path
}

$orderedScripts = @(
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
$visibilityMigration = Join-Path $repoRoot 'database\2026-12-01_privacidade_por_secao.sql'
$preflight = Join-Path $repoRoot 'database\2026-12-01_preconferencia_identificadores.sql'
$initialized = $false
$initProcess = $null
try {
    $initArguments = @('-D', ('"' + $dataDirectory + '"'), '-U', 'privacy_check', '--auth=trust',
        '--encoding=UTF8', '--locale=C', '--no-sync', '-c', 'max_connections=20', '-c', 'shared_buffers=8MB')
    $initProcess = Start-Process -FilePath $initdb -ArgumentList $initArguments -WindowStyle Hidden `
        -RedirectStandardOutput (Join-Path $runRoot 'initdb.log') `
        -RedirectStandardError (Join-Path $runRoot 'initdb-error.log') -PassThru
    if (-not $initProcess.WaitForExit(60000)) {
        # PID obtido do processo deste teste: não atinge outro serviço PostgreSQL.
        & taskkill.exe /PID $initProcess.Id /T /F *> (Join-Path $runRoot 'initdb-timeout-stop.log')
        throw "initdb excedeu 60 segundos; árvore do processo de teste encerrada. Consulte $runRoot"
    }
    $initStatus = $initProcess.ExitCode
    if ($initStatus -ne 0) { throw "initdb falhou (código $initStatus). Consulte $runRoot\initdb.log" }
    $initialized = $true

    $ErrorActionPreference = 'Continue'
    & $pgCtl -D $dataDirectory -l (Join-Path $runRoot 'postgres.log') -w -t 30 -o "-h 127.0.0.1 -p $PgPort -F" start *> (Join-Path $runRoot 'start.log')
    $startStatus = $LASTEXITCODE
    $ErrorActionPreference = 'Stop'
    if ($startStatus -ne 0) { throw "PostgreSQL local não iniciou (código $startStatus). Consulte $runRoot\start.log" }

    Invoke-CheckSql postgres @('-c', 'CREATE DATABASE profile_fresh;')
    Invoke-CheckSql postgres @('-c', 'CREATE DATABASE profile_legacy;')

    # Instalação nova seguida de todos os scripts usados pelo atualizador real.
    Invoke-CheckSql profile_fresh @('-f', (Join-Path $repoRoot 'schema.sql'))
    foreach ($script in $orderedScripts) { Invoke-CheckSql profile_fresh @('-f', (Join-Path $repoRoot "database\$script")) }
    $freshAssertions = Write-CheckSqlFile 'fresh-assertions.sql' @'
INSERT INTO "Users" ("Name", "Email", "Password") VALUES ('fresh_check', 'fresh_check@example.test', 'synthetic-password');
DO $$ BEGIN
    IF NOT EXISTS (SELECT 1 FROM "Users" WHERE "Name" = 'fresh_check'
        AND "PhotoVisibility" = 'public' AND "CoverVisibility" = 'public' AND "BioVisibility" = 'public'
        AND "GenresVisibility" = 'private' AND "BirthdayVisibility" = 'particular'
        AND "ReviewsVisibility" = 'private' AND "ListsVisibility" = 'private'
        AND "WatchlistVisibility" = 'particular' AND "ConnectionsVisibility" = 'private'
        AND "ActivityVisibility" = 'private' AND "IsPrivate" AND "CreatedAt" IS NOT NULL)
    THEN RAISE EXCEPTION 'Padrões da instalação nova incorretos'; END IF;
    IF to_regclass('public."UserFollowers"') IS NULL OR to_regclass('public."UserBlocks"') IS NULL
    THEN RAISE EXCEPTION 'Tabelas sociais da main ausentes'; END IF;
END $$;
UPDATE "Users" SET "PhotoVisibility" = 'public', "CoverVisibility" = 'public', "BioVisibility" = 'public',
    "GenresVisibility" = 'public', "BirthdayVisibility" = 'particular', "ReviewsVisibility" = 'public',
    "ListsVisibility" = 'public', "WatchlistVisibility" = 'particular', "ConnectionsVisibility" = 'public',
    "ActivityVisibility" = 'public', "IsPrivate" = false WHERE "Name" = 'fresh_check';
'@
    Invoke-CheckSql profile_fresh @('-f', $freshAssertions)
    foreach ($script in $orderedScripts) { Invoke-CheckSql profile_fresh @('-f', (Join-Path $repoRoot "database\$script")) }
    $freshRerun = Write-CheckSqlFile 'fresh-rerun.sql' @'
DO $$ BEGIN
    IF NOT EXISTS (SELECT 1 FROM "Users" WHERE "Name" = 'fresh_check'
        AND "ReviewsVisibility" = 'public' AND "ActivityVisibility" = 'public' AND NOT "IsPrivate")
    THEN RAISE EXCEPTION 'Reexecução do atualizador redefiniu escolhas da instalação nova'; END IF;
END $$;
'@
    Invoke-CheckSql profile_fresh @('-f', $freshRerun)
    $freshPreflight = (Invoke-CheckSql profile_fresh @('-A', '-t', '-f', $preflight) -Capture) -join ''
    if ($freshPreflight.Trim() -ne '0|0') { throw "Pré-conferência da instalação nova retornou $freshPreflight" }
    Write-Output 'PASS: schema novo, 12 scripts em ordem, reexecução e SELECT de pré-conferência.'

    # Todas as 128 combinações das sete flags de visibilidade antigas.
    $legacyFixture = Write-CheckSqlFile 'legacy-fixture.sql' @'
CREATE TABLE "Users" (
    "Id" uuid PRIMARY KEY DEFAULT gen_random_uuid(), "Name" text NOT NULL, "Email" text NOT NULL,
    "IsPrivate" boolean NOT NULL DEFAULT false,
    "ShowProfilePhoto" boolean NOT NULL, "ShowProfileCover" boolean NOT NULL,
    "ShowBirthDate" boolean NOT NULL, "ShowReviews" boolean NOT NULL,
    "ShowPublicLists" boolean NOT NULL, "ShowWatchlist" boolean NOT NULL, "ShowFollowers" boolean NOT NULL,
    "CreatedAt" timestamptz, "ThemeKey" text NOT NULL DEFAULT 'dark',
    "AvatarBackgroundColor" text NOT NULL DEFAULT '#123456',
    "CoverPositionX" integer NOT NULL DEFAULT 32, "CoverPositionY" integer NOT NULL DEFAULT 61
);
INSERT INTO "Users" ("Name", "Email", "ShowProfilePhoto", "ShowProfileCover", "ShowBirthDate",
    "ShowReviews", "ShowPublicLists", "ShowWatchlist", "ShowFollowers", "CreatedAt")
SELECT 'legacy_' || mask, 'legacy_' || mask || '@example.test',
    (mask & 1) <> 0, (mask & 2) <> 0, (mask & 4) <> 0, (mask & 8) <> 0,
    (mask & 16) <> 0, (mask & 32) <> 0, (mask & 64) <> 0,
    CASE WHEN mask = 0 THEN timestamptz '2020-01-02 03:04:05+00' ELSE NULL END
FROM generate_series(0, 127) mask;
'@
    Invoke-CheckSql profile_legacy @('-f', $legacyFixture)
    Invoke-CheckSql profile_legacy @('-f', (Join-Path $repoRoot 'database\2026-11-30_perfil_personalizacao.sql'))
    Invoke-CheckSql profile_legacy @('-f', (Join-Path $repoRoot 'database\2026-11-30_ajustes_enquadramento_avatar.sql'))
    Invoke-CheckSql profile_legacy @('-f', $visibilityMigration)
    $legacyAssertions = Write-CheckSqlFile 'legacy-assertions.sql' @'
DO $$ BEGIN
    IF (SELECT count(*) FROM "Users") <> 128 THEN RAISE EXCEPTION 'Contas antigas foram alteradas'; END IF;
    IF EXISTS (SELECT 1 FROM "Users" WHERE
        "PhotoVisibility" <> CASE WHEN "ShowProfilePhoto" THEN 'public' ELSE 'particular' END OR
        "CoverVisibility" <> CASE WHEN "ShowProfileCover" THEN 'public' ELSE 'particular' END OR
        "ReviewsVisibility" <> CASE WHEN "ShowReviews" THEN 'private' ELSE 'particular' END OR
        "ListsVisibility" <> CASE WHEN "ShowPublicLists" THEN 'private' ELSE 'particular' END OR
        "ConnectionsVisibility" <> CASE WHEN "ShowFollowers" THEN 'private' ELSE 'particular' END OR
        "BirthdayVisibility" <> 'particular' OR "WatchlistVisibility" <> 'particular' OR
        "BioVisibility" <> 'public' OR "GenresVisibility" <> 'private' OR "ActivityVisibility" <> 'private' OR NOT "IsPrivate")
    THEN RAISE EXCEPTION 'Conversão de flags antigas incorreta'; END IF;
    IF EXISTS (SELECT 1 FROM "Users" WHERE "ThemeKey" <> 'dark' OR "AvatarBackgroundColor" <> '#123456'
        OR "CoverPositionX" <> 32 OR "CoverPositionY" <> 61)
    THEN RAISE EXCEPTION 'Migração alterou preferências de aparência'; END IF;
    IF EXISTS (SELECT 1 FROM "Users" WHERE "Name" <> 'legacy_0' AND "CreatedAt" IS NOT NULL)
        OR NOT EXISTS (SELECT 1 FROM "Users" WHERE "Name" = 'legacy_0' AND "CreatedAt" = timestamptz '2020-01-02 03:04:05+00')
    THEN RAISE EXCEPTION 'Migração inventou ou alterou data de cadastro'; END IF;
    BEGIN
        UPDATE "Users" SET "PhotoVisibility" = 'invalid' WHERE "Name" = 'legacy_0';
        RAISE EXCEPTION 'Visibilidade inválida foi aceita';
    EXCEPTION WHEN check_violation THEN NULL;
    END;
END $$;
UPDATE "Users" SET "PhotoVisibility" = 'public', "CoverVisibility" = 'public', "BioVisibility" = 'public',
    "GenresVisibility" = 'public', "BirthdayVisibility" = 'particular', "ReviewsVisibility" = 'public',
    "ListsVisibility" = 'public', "WatchlistVisibility" = 'particular', "ConnectionsVisibility" = 'public',
    "ActivityVisibility" = 'public', "IsPrivate" = false WHERE "Name" = 'legacy_0';
'@
    Invoke-CheckSql profile_legacy @('-f', $legacyAssertions)
    Invoke-CheckSql profile_legacy @('-f', $visibilityMigration)
    $legacyRerun = Write-CheckSqlFile 'legacy-rerun.sql' @'
DO $$ BEGIN
    IF NOT EXISTS (SELECT 1 FROM "Users" WHERE "Name" = 'legacy_0'
        AND "PhotoVisibility" = 'public' AND "ReviewsVisibility" = 'public'
        AND "ConnectionsVisibility" = 'public' AND "ActivityVisibility" = 'public' AND NOT "IsPrivate")
    THEN RAISE EXCEPTION 'Reexecução redefiniu escolhas depois da conversão'; END IF;
END $$;
UPDATE "Users" SET "Name" = 'legacy_collision@example.test' WHERE "Name" = 'legacy_1';
UPDATE "Users" SET "Email" = 'legacy_collision@example.test' WHERE "Name" = 'legacy_2';
'@
    Invoke-CheckSql profile_legacy @('-f', $legacyRerun)
    $legacyPreflight = (Invoke-CheckSql profile_legacy @('-A', '-t', '-f', $preflight) -Capture) -join ''
    if ($legacyPreflight.Trim() -ne '1|1') { throw "Pré-conferência do legado retornou $legacyPreflight" }
    Write-Output 'PASS: 128 combinações legadas, padrões, aparência, datas, validação e reexecução preservados.'
    Write-Output 'PASS: SELECT identifica a colisão sintética sem listar dados pessoais.'
} finally {
    if ($initProcess -and -not $initProcess.HasExited) {
        & taskkill.exe /PID $initProcess.Id /T /F *> (Join-Path $runRoot 'initdb-final-stop.log')
    }
    if ($initialized) {
        $ErrorActionPreference = 'Continue'
        & $pgCtl -D $dataDirectory status *> (Join-Path $runRoot 'status.log')
        if ($LASTEXITCODE -eq 0) {
            & $pgCtl -D $dataDirectory -m fast -w -t 30 stop *> (Join-Path $runRoot 'stop.log')
            if ($LASTEXITCODE -ne 0) { throw "Falha ao parar o cluster local em $dataDirectory" }
            Write-Output 'PostgreSQL temporário encerrado.'
        }
    }
    Write-Output "Logs locais: $runRoot"
}
