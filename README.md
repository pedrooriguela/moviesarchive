# Movies Archive

Plataforma web de filmes: catálogo com busca, avaliações e respostas, listas, player e histórico, planos individual e familiar, comunidade (seguir, privacidade, bloqueio), notificações, recomendações e painel do administrador.

- **Front-end:** React 19 + Vite 8 (`MoviesArchive.Client`)
- **Back-end:** .NET 10, ASP.NET Core Web API (`MoviesArchive.Api`, `MoviesArchive.Domain`, `MoviesArchive.Infra`)
- **Banco:** PostgreSQL do servidor da disciplina, já pronto e com filmes cadastrados

## Como rodar

São três passos. O banco não precisa de nenhuma preparação: ele fica no servidor da disciplina e já está atualizado.

### 1. Instale as ferramentas (uma vez)

| Ferramenta | Versão | Onde baixar | Como conferir |
|---|---|---|---|
| Git | qualquer recente | [git-scm.com](https://git-scm.com/downloads) | `git --version` |
| .NET SDK | **10** | [dotnet.microsoft.com/download/dotnet/10.0](https://dotnet.microsoft.com/download/dotnet/10.0) (escolha **SDK**, não Runtime) | `dotnet --list-sdks` mostra uma linha `10.…` |
| Node.js | **22 LTS** (ou 20.19+) | [nodejs.org](https://nodejs.org/) (instalador LTS) | `node -v` |

Pelo terminal, se preferir:

- **macOS** ([Homebrew](https://brew.sh/)): `brew install git node` e `brew install --cask dotnet-sdk`
- **Windows**: `winget install Git.Git OpenJS.NodeJS.LTS Microsoft.DotNet.SDK.10`
- **Linux (Debian/Ubuntu 24.04+)**: `sudo apt install git dotnet-sdk-10.0`; o Node.js pelo [nodejs.org](https://nodejs.org/) (o do `apt` é antigo demais)

Depois de instalar, abra um terminal novo.

### 2. Baixe o projeto

```bash
git clone <URL_DO_REPOSITORIO>
cd MoviesArchive
```

### 3. Rode

```bash
bash scripts/iniciar.sh
```

No Windows, use o PowerShell: `powershell -ExecutionPolicy Bypass -File scripts\iniciar.ps1` (ou o comando acima no Git Bash, que vem com o Git).

Na primeira vez leva um ou dois minutos: o script configura a API, instala as dependências do front-end e compila tudo. Quando aparecer **"Tudo no ar"**, abra **http://localhost:5173** no navegador. **Ctrl+C** no terminal encerra o projeto.

Nas próximas vezes, basta o `bash scripts/iniciar.sh`.

## Contas para testar

| Usuário | Senha | Perfil |
|---|---|---|
| `joao1` | `joao123` | Administrador |
| `Bia` | `apresentacao` | Usuário comum |

O login aceita o nome de usuário ou o e-mail. Para criar outras contas, use **Criar conta** na página inicial.

**Tornar alguém administrador:** entre com o `joao1` e use **Meu perfil → Administração → Administradores**. Pelo banco, também dá: `UPDATE "Users" SET "IsAdmin" = true WHERE "Name" = '<nome de usuário>';`

## Roteiro para ver todas as funcionalidades

Cerca de 15 minutos. Algumas funcionalidades só aparecem entre duas pessoas (convite do plano, pedido para seguir, avisos no sino), por isso o roteiro usa **duas janelas do navegador**: uma normal com o **`joao1`** e uma anônima com a **`Bia`**. A sessão fica guardada no navegador, então cada janela é uma pessoa.

O banco é compartilhado: se algum passo já tiver sido feito antes (o `joao1` já assina um plano, ou a `Bia` já é seguida), desfaça antes de mostrar, ou pule o passo.

1. **Cadastro** (janela anônima, antes de entrar). **Criar conta** pede nome de usuário, e-mail, senha e data de nascimento. Crie uma conta descartável de alguém com **menos de 18 anos**: ela serve para os passos 8 e 12. Depois saia e entre com a `Bia`.
2. **Busca** (`joao1`). Em **Título ou diretor**, busque `nosferatu` ou `keaton`: a busca ignora acentos e maiúsculas e aceita várias palavras. Abra **Filtros** (gêneros, idioma, ano inicial e final), troque **Ordenar por** e repare nos estados de carregando e de "nenhum resultado".
3. **Ficha do filme e avaliação** (`joao1`). Abra *Nosferatu*: sinopse, direção, gêneros, idioma, ano, pôster e a média dos espectadores. Em **Dê sua nota**, avalie com meia estrela e um comentário (**Publicar avaliação**); edite e veja que só existe uma avaliação por pessoa e filme. Use **Adicionar à watchlist** e **Adicionar à lista** (dá para criar uma lista ali mesmo).
4. **Interação entre pessoas** (`Bia`). Abra o mesmo filme, **curta** a avaliação do `joao1` e **responda**. Na janela do `joao1`, o **sino** mostra os dois avisos; clicar abre a conversa. Responda a uma resposta e exclua uma resposta sua.
5. **Assistir exige plano** (`Bia`). Clique em **▶ Assistir**: sem plano, a `Bia` é levada a **Planos**.
6. **Plano familiar** (`joao1`). **Meu perfil → Assinatura → Ver planos**, escolha o **Familiar** e **Confirmar assinatura**. Em **Minha assinatura**, use **Convidar para o plano** com o nome `Bia`. No **sino** da `Bia`, **Aceitar**; o `joao1` recebe o aviso de que ela entrou. Trocar de plano e remover integrante também ficam em **Minha assinatura**, mas deixe para depois do passo 7, que precisa da `Bia` no plano.
7. **Player, histórico e recomendações** (`Bia`). Agora **▶ Assistir** abre o player. Em **Meu perfil → Meu histórico** aparece o filme, que ganha a marca **Visto**, e a tela inicial passa a mostrar **Recomendado para você**, com o motivo em cada cartão ([como funciona](docs/recomendacoes.md)).
8. **Restrição por idade** (conta do passo 1). Filmes acima da idade não aparecem na busca, nas listas nem na ficha.
9. **Listas** (`joao1`). **Meu perfil → Minhas listas**: crie, edite e exclua listas, reordene os filmes e alterne entre **Pública** e **Privada**. A watchlist fica fixa no topo.
10. **Comunidade e privacidade** (`Bia`, depois `joao1`). A `Bia` confere os níveis em **Meu perfil → Privacidade**. O `joao1` abre **Meu perfil → Comunidade**, busca `Bia` e clica **Pedir para seguir**; antes da aprovação, as seções privadas mostram "Conteúdo Privado". No sino da `Bia`, **Aceitar**: o `joao1` passa a ver avaliações, listas públicas, seguidores e seguindo. Teste **Bloquear** (as avaliações da `Bia` somem da ficha para o `joao1`) e desfaça em **Comunidade → Bloqueados → Desbloquear**. Regras em [privacidade.md](docs/privacidade.md) e [social.md](docs/social.md).
11. **Administração** (`joao1`). **Meu perfil → Administração**: **Estatísticas** da plataforma; **Filmes** para cadastrar (com endereço do vídeo), editar, remover e restaurar; **Administradores** para tornar a `Bia` administradora e tirar o acesso de novo.
12. **Perfil e conta** (`Bia`, depois a conta do passo 1). Em **Meu perfil → Editar perfil**: nome de exibição, biografia, gêneros, foto e capa; em **Personalização**, tema, tamanho do texto e cor de destaque. Na tela de login, **Esqueci minha senha** envia um link válido por 30 minutos, e **Fale com o suporte** manda uma mensagem aos administradores. Por fim, entre com a conta do passo 1 e use **Meu perfil → Conta → Excluir conta…**, escolhendo entre anonimizar (as avaliações ficam, como "Usuário removido") ou apagar tudo. **Não exclua a `Bia` nem o `joao1`.**

## Acesso ao banco

O banco é o PostgreSQL da disciplina, no servidor `143.107.102.29`, porta `65432`. Só a API se conecta a ele; o navegador fala apenas com a API. Não precisa de VPN: basta o computador ter internet e a rede não bloquear essa porta.

Para conferir se o servidor está acessível: `nc -vz 143.107.102.29 65432` deve responder **succeeded**. O `iniciar.sh` também avisa quando a API sobe mas não consegue ler o banco. Se o servidor estiver fora do ar, o projeto não funciona até ele voltar; se só a sua rede bloquear a porta (alguns Wi-Fi corporativos ou públicos fazem isso), roteie a internet do celular.

## Se algo der errado

| O que aparece | O que fazer |
|---|---|
| `dotnet`, `node` ou `git`: "command not found" | Instale a ferramenta (passo 1) e abra um terminal novo |
| "o .NET SDK 10 não foi encontrado" | Instale o **SDK** 10 (não só o Runtime) |
| "a porta 5197 (ou 5173) já está em uso" | Feche o outro terminal com o projeto rodando e tente de novo |
| "a API subiu, mas não conseguiu ler o banco" ou `transient failure` | O servidor do banco não está acessível: veja [Acesso ao banco](#acesso-ao-banco) |
| Windows: "a execução de scripts foi desabilitada" | Rode com `powershell -ExecutionPolicy Bypass -File scripts\iniciar.ps1` |
| O site abre, mas nada é salvo de verdade | O arquivo `MoviesArchive.Client/.env` precisa ter `VITE_USE_MOCKS=false`; apague o `.env` e rode o `iniciar.sh` de novo, que ele recria |

## Mais documentação

- [Guia do grupo](docs/desenvolvimento.md): atualizar o banco, configuração da API e execução manual
- [Privacidade por seção](docs/privacidade.md)
- [Social: seguir, pedidos e bloqueio](docs/social.md)
- [Como as recomendações são calculadas](docs/recomendacoes.md)
