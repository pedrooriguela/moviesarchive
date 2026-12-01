# Verificações de perfil, privacidade e acesso

O executável verifica as regras de visibilidade, presets e classificação geral, acesso de visitantes e seguidores, bloqueios, contadores, tradução SQL e autenticação. Os doubles de e-mail não enviam mensagens; os interceptores SQL não abrem conexão com banco.

Na raiz do repositório, com .NET 10:

```powershell
dotnet restore tests/MoviesArchive.ProfileChecks/MoviesArchive.ProfileChecks.csproj --disable-parallel
dotnet build tests/MoviesArchive.ProfileChecks/MoviesArchive.ProfileChecks.csproj --no-restore --disable-build-servers -m:1 -p:BaseOutputPath=out/perfil/
dotnet tests/MoviesArchive.ProfileChecks/out/perfil/Debug/net10.0/MoviesArchive.ProfileChecks.dll
```

A pasta de saída separada permite compilar enquanto uma API antiga estiver em execução.

Com Node.js, os cenários do formulário verificam a preservação de Particular e a ordem entre trocar o modo geral e editar uma seção:

```powershell
node --test tests/MoviesArchive.ProfileChecks/profile-options.test.mjs
```

A galeria de fotos e capas tem verificações de arquivos, limites da API, cancelamento de carregamento e integridade das imagens incluídas:

```powershell
node --test tests/MoviesArchive.ProfileChecks/profile-media.test.mjs
```

O teste abaixo precisa dos binários locais de PostgreSQL (`initdb`, `pg_ctl` e `psql`). Cria um cluster temporário em `out/`, testa instalação nova, migração de preferências antigas e reexecução, e encerra o servidor no `finally`. Não lê a configuração da API nem acessa o banco compartilhado:

```powershell
pwsh -File tests/MoviesArchive.ProfileChecks/check-migrations.ps1
```
