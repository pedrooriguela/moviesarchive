# Movies Archive

Plataforma web de filmes: catálogo com busca, avaliações e respostas, listas, histórico e player, planos individual e familiar, comunidade (seguir, perfil privado, bloqueio), notificações, recomendações e painel do administrador.

- **Front-end:** React 19 + Vite 8 (`MoviesArchive.Client`)
- **Back-end:** .NET 10, ASP.NET Core Web API (`MoviesArchive.Api`, `MoviesArchive.Domain`, `MoviesArchive.Infra`)
- **Banco:** PostgreSQL do servidor da disciplina (`t3_grupo_6`), acessado pelo EF Core

**Caminho rápido**, depois de instalar as ferramentas abaixo:

```bash
bash scripts/atualizar-banco.sh   # só quando houver script de banco novo (passo 2.2)
bash scripts/iniciar.sh           # sobe a API e o front-end juntos (passo 4)
```

O que testar, e em que ordem, está no passo 5 (fluxo de execução).

No Windows, use os `.ps1` equivalentes (veja os passos 2.2 e 4).

## Pré-requisitos

| Ferramenta | Versão | Para quê | Como conferir |
|---|---|---|---|
| Git | qualquer recente | clonar o repositório | `git --version` |
| .NET SDK | **10** | compilar e rodar a API | `dotnet --list-sdks` (deve listar `10.x`) |
| Node.js | **20.19+ ou 22.12+** (use a LTS) | rodar o front-end (Vite 8) | `node -v` |
| psql (cliente do PostgreSQL) | qualquer recente | rodar os scripts de banco | `psql --version` |
| Acesso de rede ao servidor `143.107.102.29:65432` | | o banco do projeto | `psql ... -c 'select 1'` (passo 2.2) |

Opcional: [DBeaver](https://dbeaver.io/), para ver o banco com interface gráfica (também roda os scripts `.sql`).

### Como instalar

**macOS** (com [Homebrew](https://brew.sh/)):

```bash
brew install git
brew install --cask dotnet-sdk          # .NET SDK (confira com dotnet --list-sdks que veio a 10)
brew install libpq && brew link --force libpq   # psql
```

**Windows:**

- **Git:** instalador em [git-scm.com](https://git-scm.com/download/win). Ele traz o **Git Bash**, que também roda os scripts `.sh` deste repositório.
- **.NET SDK 10:** instalador em [dotnet.microsoft.com/download](https://dotnet.microsoft.com/download/dotnet/10.0) (escolha **SDK**, não Runtime), ou `winget install Microsoft.DotNet.SDK.10`.
- **psql:** instalador do PostgreSQL em [postgresql.org/download/windows](https://www.postgresql.org/download/windows/). Na tela de componentes, marque só **Command Line Tools**. Depois, inclua `C:\Program Files\PostgreSQL\<versão>\bin` no `PATH` e abra um terminal novo.

**Linux (Debian/Ubuntu):**

```bash
sudo apt update
sudo apt install git postgresql-client
sudo apt install dotnet-sdk-10.0   # Ubuntu 24.04+; em outras versões, siga learn.microsoft.com/dotnet/core/install/linux
```

**Node.js**, em qualquer sistema: pelo nvm, como no passo 3.1.

## 1. Clonar o repositório

```bash
git clone <URL_DO_REPOSITORIO>
cd MoviesArchive
```

## 2. Configurar o back-end

### 2.1. Configurar a API (banco, JWT e e-mail)

A API precisa de 10 valores de configuração: a conexão com o banco, a chave do JWT e o e-mail usado na redefinição de senha. Eles ficam em `scripts/segredos.json` e são gravados nesta máquina com um comando, a partir da raiz do repositório:

```bash
bash scripts/configurar-segredos.sh                                          # macOS, Linux ou Git Bash
powershell -ExecutionPolicy Bypass -File scripts\configurar-segredos.ps1    # Windows (PowerShell)
```

**Se for usar o `scripts/iniciar.sh` (passo 4), pode pular este passo:** ele grava a configuração sozinho na primeira vez.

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

### 2.2. Atualizar o banco (scripts em ordem)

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

### 2.2.1. Perfil, personalização e privacidade

Para subir esta versão, aplique os scripts 10, 11 e 12 nessa ordem **antes de reiniciar a API**. O atualizador já inclui os três. No DBeaver, execute cada arquivo inteiro como script. Não use `schema.sql` para atualizar o banco compartilhado: ele descreve uma instalação nova.

Na conversão inicial, os controles antigos de visibilidade que estavam desativados passam a **Particular**. Os ativados recebem o novo padrão da seção; configurações novas também recebem o padrão. A conversão acontece apenas quando cada coluna nova é criada: reexecutar o script não redefine escolhas de privacidade já salvas. As flags antigas ficam no banco para compatibilidade, mas a API atual usa as colunas `*Visibility`.

| Seção | Padrão |
|---|---|
| Foto, capa e biografia | Pública |
| Gêneros favoritos, avaliações, listas, atividade | Privada |
| Seguidores, Seguindo e Membro desde | Privada, sob uma configuração compartilhada |
| Aniversário e watchlist | Particular |

**Pública** permite acesso a pessoas autenticadas. **Privada** permite acesso ao dono e aos seguidores aprovados; os demais veem a aba com a mensagem “Conteúdo Privado”. **Particular** permite acesso apenas ao dono; para visitantes, a aba apresenta o estado vazio normal e seu contador não aparece. Contadores de seções Públicas ou Privadas continuam visíveis, mesmo quando o visitante não pode abrir seu conteúdo. Restrições de idade ocultam o conteúdo de avaliações, preservando sua contagem.

Uma seção Privada torna o perfil geral Privado. Sem seções Privadas e com alguma Pública, ele fica Público; nesse modo, as opções individuais são apenas Público ou Particular. Se todas as seções forem Particulares, o perfil geral fica Particular: seguir é imediato, sem liberar conteúdo ou contadores. O seletor geral fica desabilitado, com uma observação explicando que é necessário alterar uma seção para Público ou Privado para sair desse estado. Ao alterar uma seção, as demais escolhas são preservadas. Ao trocar manualmente a privacidade geral, as seções não Particulares recebem o padrão do modo escolhido: todas Públicas no modo Público; os padrões da tabela no modo Privado. Seções Particulares permanecem Particulares nos dois casos.

O estado geral Particular é calculado pelas visibilidades já armazenadas; este ajuste não exige nova coluna nem nova migração no banco. `IsPrivate` continua indicando somente a necessidade de aprovação para seguir, enquanto `profileState` nas preferências distingue os três estados gerais.

Se a troca para Privado não produzir nenhuma seção Privada com os padrões disponíveis, a tela pede: “Escolha uma seção Pública para tornar Privada.” Só seções atualmente Públicas aparecem na escolha. Cancelar mantém o formulário como estava; confirmar altera o rascunho, que será gravado em **Salvar alterações**. Durante o salvamento da Personalização, seus controles ficam temporariamente desabilitados.

Listas e watchlist também precisam estar marcadas individualmente como públicas para serem vistas por terceiros; o controle da seção não torna uma lista privada pública. A watchlist pública entra no contador de listas públicas quando sua visibilidade permite exibir a contagem. “Exibir capas nas listas” e “Mostrar prévia da watchlist” são opções de aparência e não concedem acesso ao conteúdo.

Os atalhos laterais de tema e tamanho do texto salvam apenas a opção escolhida. Alterações de privacidade ainda não salvas permanecem no formulário até clicar em **Salvar alterações**; os atalhos não as gravam nem as descartam.

Contas antigas sem data de criação registrada continuam sem “Membro desde”; novos cadastros recebem a data automaticamente. Tema, tamanho do texto, cor do avatar e enquadramento da capa são preservados na atualização.

Depois de atualizar o banco, reinicie a API e o front-end e entre novamente. O login aceita e-mail ou nome de usuário. Login inválido usa mensagem genérica; a recuperação responde “Se o e-mail estiver cadastrado, enviamos um link”. O link de redefinição vale **30 minutos**.

No cadastro, o e-mail precisa ter o formato `nome@dominio.com`; o nome de usuário não pode ter esse formato. O login usa a mesma regra para identificar qual campo foi informado. Para conferir contas antigas, execute manualmente `database/2026-12-01_preconferencia_identificadores.sql`: ele faz somente uma consulta e retorna contagens de nomes antigos nesse formato e de colisões com e-mails de outras contas, sem listar dados pessoais. Se houver ocorrências, avalie a correção antes de alterar essas contas; nenhuma renomeação é feita automaticamente. Essa consulta não entra no atualizador do banco.

### 2.3. Iniciar a API

A partir da raiz do repositório:

```bash
cd MoviesArchive.Api
dotnet run
```

No perfil de desenvolvimento, a API fica disponível em `http://localhost:5197`, com a documentação em `http://localhost:5197/swagger`.

O banco `t3_grupo_6` e suas tabelas já existem. **Não execute `dotnet ef database update` nem rode `schema.sql` nesse banco**: as migrations atuais não representam todo o schema e podem tentar criar tabelas existentes.

## 3. Configurar o front-end

### 3.1. Instalar o Node.js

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

### 3.2. Instalar as dependências

A partir da raiz do repositório:

```bash
cd MoviesArchive.Client
npm install
```

Isso cria a pasta `node_modules` com todas as dependências (React, Vite etc.). Só é necessário repetir quando o `package.json` mudar.

### 3.3. Conectar o front-end à API (.env)

Dentro de `MoviesArchive.Client`, crie o `.env` a partir do exemplo:

```bash
cp .env.example .env          # macOS, Linux ou Git Bash
copy .env.example .env        # Windows (cmd ou PowerShell)
```

```env
VITE_API_URL=http://localhost:5197
VITE_USE_MOCKS=false
```

**Não pule este passo.** Sem `VITE_USE_MOCKS=false`, o front-end mostra dados fictícios em vez dos da API. Se a API rodar em outro endereço, ajuste `VITE_API_URL`. Reinicie o `npm run dev` sempre que alterar o `.env`.

O `scripts/iniciar.sh` cria esse arquivo sozinho quando ele não existe.

### 3.4. Iniciar o front-end

Com a API já rodando (passo 2.3), em **outro terminal**:

```bash
cd MoviesArchive.Client
npm run dev
```

Acesse `http://localhost:5173` no navegador.

> Use a porta `5173`: a política de CORS da API só aceita requisições dessa origem. Se o Vite subir em outra porta (por exemplo `5174`, porque a 5173 já estava ocupada), encerre o outro processo e rode novamente.

## 4. Subir tudo com um comando

Com as ferramentas instaladas e o banco atualizado (2.2), um script faz os passos 2.1, 2.3, 3.2, 3.3 e 3.4 de uma vez. A partir da raiz do repositório:

```bash
bash scripts/iniciar.sh                                          # macOS, Linux ou Git Bash
powershell -ExecutionPolicy Bypass -File scripts\iniciar.ps1     # Windows (PowerShell)
```

O script:

1. confere se o .NET SDK 10 e o Node.js (20.19+ ou 22.12+) estão instalados e se as portas 5197 e 5173 estão livres;
2. grava a configuração da API (`scripts/segredos.json`), se esta máquina ainda não tiver;
3. cria o `MoviesArchive.Client/.env` a partir do `.env.example`, se ainda não existir;
4. roda o `npm install` quando falta a pasta `node_modules` ou o `package-lock.json` mudou;
5. sobe a API em `http://localhost:5197` e espera ela responder (a primeira compilação leva um ou dois minutos), avisando se ela não conseguir ler o banco;
6. sobe o front-end em `http://localhost:5173`.

Abra `http://localhost:5173` no navegador. **Ctrl+C** encerra a API e o front-end juntos. A saída da API vai para um arquivo de log, cujo caminho o script mostra ao subir.

## 5. Fluxo de execução (roteiro para ver todas as funcionalidades)

Este roteiro passa por todas as funcionalidades em cerca de 15 minutos. Algumas só aparecem entre duas pessoas (convite do plano, pedido para seguir, avisos no sino), por isso ele usa **duas contas em duas janelas**: uma normal e uma anônima (a sessão fica no navegador, então cada janela é uma pessoa).

### Preparação (uma vez)

1. **Banco atualizado** (passo 2.2) e **tudo no ar** (passo 4). Abra `http://localhost:5173`.
2. **Duas contas, criadas pelo próprio site** em **Criar conta**: `ana` e `bia`, ambas maiores de 18 anos (a data de nascimento é pedida no cadastro). Opcional: uma terceira, menor de idade, para ver a restrição por faixa etária.
3. **Ana administradora:** no banco, rode `UPDATE "Users" SET "IsAdmin" = true WHERE "Name" = 'ana';` e entre de novo com a Ana.
4. **Filmes com vídeo:** os scripts de banco 8 e 9 (passo 2.2) deixam 20 filmes prontos para assistir, como *Nosferatu* e *A General*.
5. **Janela normal com a Ana**, **janela anônima com a Bia.**

### Roteiro

1. **Vitrine, cadastro e login** (janela anônima, antes de entrar). A vitrine mostra o projeto; **Criar conta** pede nome de usuário, e-mail, senha e data de nascimento. **Entrar** abre a tela inicial. A sessão se renova sozinha (o login dura 7 dias).
2. **Busca** (Ana, tela inicial). Em **Título ou diretor**, busque `psicose` ou `hitchcock`: a busca ignora acentos e maiúsculas e aceita várias palavras. Abra **Filtros** (gêneros, idioma, ano inicial e final), troque **Ordenar por** e repare nos estados de carregando, erro e "nenhum resultado".
3. **Ficha do filme e avaliação** (Ana). Abra o filme com vídeo: sinopse, direção, gêneros, idioma, ano e a média dos espectadores. Em **Dê sua nota**, avalie com meia estrela e um comentário (**Publicar avaliação**); depois edite e veja que só existe uma avaliação por pessoa e filme. Use **Adicionar à watchlist** e **Adicionar à lista** (dá para criar uma lista ali mesmo).
4. **Interação entre pessoas** (Bia). Abra o mesmo filme, **curta** a avaliação da Ana e **responda**. Na janela da Ana, o **sino** mostra os dois avisos; clicar abre a conversa. Ordene as avaliações e responda a uma resposta; exclua uma resposta sua.
5. **Assistir exige plano** (Bia). Clique em **▶ Assistir**: sem plano, a Bia é levada a **Planos**. Volte.
6. **Plano familiar** (Ana). **Meu perfil → Assinatura → Planos**, escolha o **Familiar** e **Confirmar assinatura**. Em **Minha assinatura**, use **Convidar para o plano** com o nome `bia`. Na janela da Bia, o **sino** mostra o convite: **Aceitar** ali mesmo. A Ana recebe o aviso de que a Bia entrou. Mostre também trocar de plano, remover integrante e cancelar.
7. **Player, histórico e recomendações** (Bia). Agora **▶ Assistir** abre o player. Em **Meu perfil → Meu histórico** aparece o filme; ele ganha a marca **Visto**, e a tela inicial passa a mostrar **Recomendado para você**, com o motivo em cada cartão (veja `docs/recomendacoes.md`).
8. **Restrição por idade** (opcional, conta menor de idade). Filmes acima da idade não aparecem na busca, nas listas nem na ficha.
9. **Listas** (Ana). **Meu perfil → Minhas listas**: crie, edite e exclua listas, reordene os filmes, alterne entre **Pública** e **Privada**. A watchlist fica fixa no topo.
10. **Comunidade e privacidade** (Bia, depois Ana). A Bia confere os níveis em **Meu perfil → Privacidade**: o padrão já contém seções Privadas e exige aprovação para seguir. A Ana abre **Meu perfil → Comunidade**, busca `bia` e clica **Pedir para seguir**. Antes da aprovação, as seções Privadas mostram “Conteúdo Privado”; as Particulares ficam no estado vazio. No sino da Bia: **Aceitar**. A Ana passa a ver as seções Privadas, incluindo avaliações, listas marcadas como públicas e Seguidores/Seguindo. Teste trocar uma seção para Particular e confira que ela fica vazia para a Ana. Teste **Bloquear**: as avaliações da Bia somem da ficha para a Ana; **Comunidade → Bloqueados → Desbloquear** desfaz.
11. **Administração** (Ana). **Meu perfil → Administração**: **Estatísticas** da plataforma; **Filmes** para **Cadastrar filme** (com endereço do vídeo), editar, remover e restaurar; **Administradores** para tornar a Bia administradora e tirar o acesso.
12. **Perfil e conta** (Bia). **Meu perfil → Editar perfil**: nome de usuário, nome de exibição, biografia, gêneros, foto e capa. Em **Personalização**, altere tema, tamanho do texto, cor de destaque e opções de aparência. Saia e entre usando o e-mail ou nome de usuário. Use **Esqueci minha senha** para solicitar um link válido por 30 minutos; a resposta não confirma se o endereço tem uma conta. **Fale com o suporte** permite enviar uma mensagem aos administradores. Por fim, em **Meu perfil → Conta → Excluir conta…**, escolha entre anonimizar (as avaliações continuam, como "Usuário removido") ou apagar tudo, confirmando com a senha.

## 6. Problemas comuns

| Erro | Causa | Solução |
|---|---|---|
| `npm: command not found` | Node.js não instalado ou nvm não carregado no terminal | Refaça o passo 3.1 e abra um novo terminal |
| `vite: not found` | Dependências não instaladas | Rode `npm install` dentro de `MoviesArchive.Client` |
| Página padrão do Vite em vez da tela de login | Navegador com cache ou outro servidor na porta 5173 | Recarregue com `Ctrl + Shift + R` e confira se só há um `npm run dev` rodando |
| "Não foi possível conectar à API" | API parada ou em outra porta | Inicie a API (passo 2.3) ou ajuste `VITE_API_URL` |
| Erro de CORS no console | Front-end rodando fora da porta 5173 | Rode o front-end em `http://localhost:5173` |
| O site mostra filmes, mas nada é salvo de verdade | `.env` ausente ou sem `VITE_USE_MOCKS=false` | Refaça o passo 3.3 e reinicie o front-end |
| `transient failure` no terminal da API | A API não alcança o banco | Teste com `psql ... -c 'select 1'`. "Network is unreachable" ou timeout: o servidor está fora do ar ou fora da sua rede |
| `psql: command not found` | Cliente do PostgreSQL não instalado ou fora do `PATH` | Veja Pré-requisitos, "Como instalar" |
| Windows: "a execução de scripts foi desabilitada" | Política de execução do PowerShell | Rode com `powershell -ExecutionPolicy Bypass -File scripts\iniciar.ps1` |
