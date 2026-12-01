# Guia do grupo: banco, configuração e execução manual

Para **rodar** o projeto, o [README](../README.md) basta. Este guia é para quem mantém o projeto: atualizar o banco compartilhado, mudar a configuração da API ou rodar a API e o front-end separadamente.

## Ferramentas a mais

Além do Git, do .NET SDK 10 e do Node.js (veja o README), quem atualiza o banco precisa do **psql**, o cliente do PostgreSQL:

| Sistema | Como instalar |
|---|---|
| macOS | `brew install libpq && brew link --force libpq` |
| Windows | Instalador em [postgresql.org/download/windows](https://www.postgresql.org/download/windows/): marque só **Command Line Tools** e inclua `C:\Program Files\PostgreSQL\<versão>\bin` no `PATH` |
| Linux (Debian/Ubuntu) | `sudo apt install postgresql-client` |

Confira com `psql --version`. Opcional: [DBeaver](https://dbeaver.io/), para ver o banco com interface gráfica (também roda os scripts `.sql`).

## Configuração da API (banco, JWT e e-mail)

```bash
bash scripts/configurar-segredos.sh                                          # macOS, Linux ou Git Bash
powershell -ExecutionPolicy Bypass -File scripts\configurar-segredos.ps1    # Windows (PowerShell)
```

A API precisa de 10 valores de configuração: a conexão com o banco, a chave do JWT e o e-mail usado na redefinição de senha. Eles ficam em `scripts/segredos.json` e são gravados nesta máquina com um comando, a partir da raiz do repositório:

```bash
bash scripts/configurar-segredos.sh                                          # macOS, Linux ou Git Bash
powershell -ExecutionPolicy Bypass -File scripts\configurar-segredos.ps1    # Windows (PowerShell)
```

O `scripts/iniciar.sh` grava essa configuração sozinho na primeira vez; o comando acima serve para regravar depois de mudar algum valor.

O comando usa o `dotnet user-secrets`, que guarda os valores no perfil do usuário, fora da pasta do projeto. Rodar de novo atualiza os valores e mantém outras chaves que você tenha configurado. Para conferir:

```bash
dotnet user-secrets list --project MoviesArchive.Api
```

| Chave | Para quê |
|---|---|
| `PostgresSettings:ConnectionString` | Conexão com o banco `t3_grupo_6` |
| `JwtSettings:Key`, `Issuer`, `Audience` | Assinatura e validação do token de login. Com a mesma chave em todas as máquinas, um token gerado por uma instância local vale nas outras |
| `SmtpSettings:*` (6 chaves) | Gmail que envia links de redefinição de senha e mensagens do formulário de suporte. A senha é uma **senha de app** do Gmail |

Para mudar um valor, edite `scripts/segredos.json` e rode o comando de novo, ou mude só aquela chave:

```bash
dotnet user-secrets set "SmtpSettings:Password" "nova senha" --project MoviesArchive.Api
```

A sessão usa dois tokens: o JWT, que vale **15 minutos** e vai em cada requisição, e um *refresh token*, que vale **7 dias**, fica num cookie `httpOnly` e é trocado por um novo a cada renovação. O front renova o JWT sozinho quando ele vence. Para mudar os prazos (opcional):

```bash
dotnet user-secrets set "JwtSettings:AccessTokenMinutes" "15" --project MoviesArchive.Api
dotnet user-secrets set "JwtSettings:RefreshTokenDays" "7" --project MoviesArchive.Api
```

**E-mail e suporte:** os dois recursos usam a mesma configuração SMTP. Configure `Host`, `Port`, `Username`, `Password`, `FromName` e `FromEmail` na seção `SmtpSettings`. Use os dados do remetente do projeto; não grave a senha no código ou neste documento. Por exemplo, para atualizar apenas uma chave localmente:

```bash
dotnet user-secrets set "SmtpSettings:Password" "SUA_SENHA_DE_APP_GMAIL" --project MoviesArchive.Api
```

O formulário **Fale com o suporte** fica no login e na recuperação de senha e encaminha a mensagem aos administradores cadastrados. É necessário haver ao menos um administrador com e-mail válido e o SMTP estar configurado. O formulário aceita até três envios por endereço IP a cada 15 minutos.

## Atualizar o banco compartilhado

O banco `t3_grupo_6` já existe no servidor da disciplina. Cada mudança de estrutura que o projeto precisou virou um script em `database/`. Sempre que aparecer um script novo, **uma pessoa do grupo** roda os scripts no banco, antes de todos subirem a API nova. Todos podem ser rodados de novo sem quebrar nada nem duplicar dados.

**Jeito mais fácil:** o script abaixo, rodado a partir da raiz do repositório, roda todos na ordem certa e pede a senha do banco uma vez.

```bash
bash scripts/atualizar-banco.sh                                          # macOS, Linux ou Git Bash
powershell -ExecutionPolicy Bypass -File scripts\atualizar-banco.ps1    # Windows (PowerShell)
```

Ele para no primeiro erro. Como cada arquivo é uma transação, o script que falhou não fica pela metade, e dá para rodar tudo de novo depois de corrigir. As linhas `NOTICE` (avisando que algo já existia) são omitidas.

**Ordem dos scripts**, para rodar um a um pelo `psql` ou pelo DBeaver:

| # | Script | O que faz |
|---|---|---|
| 1 | `2026-11-03_avaliacoes_e_watchlist.sql` | Notas de 0,5 a 5 em `Reviews.Rating` e tabela `Watchlist` |
| 2 | `2026-11-07_assinaturas.sql` | Planos, assinaturas, convites do plano familiar e classificação indicativa dos filmes |
| 3 | `2026-11-17_respostas_curtidas_tokens_video.sql` | Respostas a respostas, curtidas, sessões (`RefreshTokens`) e `Movies.VideoUrl` |
| 4 | `2026-11-17_notificacoes.sql` | Tabela `Notifications` (curtidas e respostas) |
| 5 | `2026-11-17_admin_e_watchlist_nas_listas.sql` | `Users.IsAdmin`, remoção de filmes que mantém o histórico e watchlist dentro de "Minhas listas" |
| 6 | `2026-11-17_notificacoes_plano.sql` | Avisos de convite do plano familiar |
| 7 | `2026-11-30_social.sql` | Perfil privado, pedidos para seguir, bloqueio e avisos de seguidores |
| 8 | `2026-11-30_filmes_dominio_publico.sql` | 10 filmes em domínio público com vídeo e pôster (4 já estavam no catálogo e ganham vídeo; 6 são novos) |
| 9 | `2026-11-30_mais_filmes_dominio_publico.sql` | Mais 10 filmes em domínio público com vídeo e capa |
| 10 | `2026-11-30_perfil_personalizacao.sql` | Dados do perfil, capa, aparência e preferências antigas de visibilidade |
| 11 | `2026-11-30_ajustes_enquadramento_avatar.sql` | Cor do avatar sem foto e posição horizontal/vertical da capa |
| 12 | `2026-12-01_privacidade_por_secao.sql` | Visibilidade Pública, Privada ou Particular por seção, com conversão inicial das preferências antigas |

```bash
psql "host=143.107.102.29 port=65432 dbname=t3_grupo_6 user=admin_t3_g6" -f database/<nome do script>.sql
```

**Depois dos scripts, marque o primeiro administrador** pelo nome de usuário (uma vez só):

```sql
UPDATE "Users" SET "IsAdmin" = true WHERE "Name" = 'seu_nome_de_usuario';
```

Os próximos administradores são adicionados por quem já é administrador, em **Meu perfil → Administração → Administradores**. Nessa tela também ficam as estatísticas de uso e o cadastro de filmes (inclusive o endereço do vídeo). Quem não é administrador recebe `403` nas rotas `/api/admin/*`.

**Vídeo dos filmes.** O script 8 deixa 10 filmes em domínio público prontos para assistir: *Viagem à Lua*, *O Gabinete do Dr. Caligari*, *Nosferatu*, *Bancando o Águia*, *O Fantasma da Ópera*, *A General*, *Jejum de Amor*, *Curva do Destino*, *Carnaval das Almas* e *A Noite dos Mortos-Vivos*. O script 9 acrescenta mais 10: *O Homem Mosca*, *Steamboat Bill Jr.*, *O Mundo Perdido*, *Irene, a Teimosa*, *Nada É Sagrado*, *Com as Horas Contadas*, *The Hitch-Hiker*, *A Casa dos Maus Espíritos*, *A Pequena Loja dos Horrores* e *Mortos que Matam*. Os vídeos vêm do Internet Archive e os pôsteres do Wikimedia Commons; pôster que não carregar dá lugar à capa ilustrada. Para outros filmes, cadastre o endereço no painel do administrador, ou grave direto em `VideoUrl` o link de um arquivo **MP4 (H.264)** ou **WebM**. O Internet Archive tem muitos filmes antigos em domínio público, com links do tipo `https://archive.org/download/<item>/<arquivo>.mp4`. Filme sem vídeo aparece com o botão "Vídeo indisponível", e o endereço só é enviado ao front depois de a API conferir a assinatura.

**Scripts que apagam dados** (não entram no `atualizar-banco` e não têm volta). Rode só quando **todo o grupo** já estiver com a API nova:

- `2026-11-03_remover_movies_rating.sql`: apaga a coluna `Movies.Rating` (a nota agora é a média das avaliações).
- `2026-11-17_remover_tabela_watchlist.sql`: apaga a tabela `Watchlist` antiga (a watchlist agora é uma lista).

As regras da privacidade por seção (scripts 10 a 12) estão em [privacidade.md](privacidade.md).

**Não rode `schema.sql` nem `dotnet ef database update` no banco compartilhado.** O `schema.sql` descreve uma instalação nova, do zero, e as migrations do EF não representam todo o schema: os dois tentariam criar tabelas que já existem.

## Rodar a API e o front-end separadamente

O `scripts/iniciar.sh` faz tudo isto de uma vez. Separado, é útil para ver a saída da API no terminal ou reiniciar só uma das partes.

**API**, a partir da raiz do repositório:

```bash
cd MoviesArchive.Api
dotnet run
```

Ela fica em `http://localhost:5197`, com a documentação em `http://localhost:5197/swagger`.

**Front-end**, em outro terminal:

```bash
cd MoviesArchive.Client
cp .env.example .env      # só na primeira vez (no Windows: copy .env.example .env)
npm install               # na primeira vez e quando o package.json mudar
npm run dev
```

O `.env` precisa ter `VITE_USE_MOCKS=false`; sem isso, o front-end mostra dados fictícios em vez dos da API. Use a porta `5173`: a política de CORS da API só aceita requisições dessa origem.

### Instalar o Node.js pelo nvm (alternativa ao instalador)

O front-end usa Vite 8, que exige **Node.js 20.19+ ou 22.12+**. Recomendamos instalar a versão LTS pelo nvm.

**Linux / macOS (nvm):**

```bash
curl -o- https://raw.githubusercontent.com/nvm-sh/nvm/v0.40.3/install.sh | bash
```

Feche e abra o terminal (ou rode `source ~/.bashrc` / `source ~/.zshrc`) e instale o Node:

```bash
nvm install --lts
nvm use --lts
```

**Windows (nvm-windows):**

Baixe e execute o instalador `nvm-setup.exe` da página de [releases do nvm-windows](https://github.com/coreybutler/nvm-windows/releases). Depois, em um terminal aberto como administrador:

```bash
nvm install lts
nvm use lts
```

Confira se a instalação funcionou:

```bash
node -v
npm -v
```

> Evite instalar o Node pelo `apt` (Debian/Ubuntu): a versão dos repositórios costuma ser antiga demais para o Vite 8.
