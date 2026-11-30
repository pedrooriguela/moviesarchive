# Social: perfis, seguidores, privacidade e bloqueio

Cobre as histórias de Social (ver o perfil de outras pessoas, seguir e deixar de seguir, bloquear) e a de
Conta sobre visibilidade do perfil e das listas.

## Regras

| Situação | O que acontece |
|---|---|
| Perfil **público** | Qualquer pessoa vê avaliações, listas públicas, seguidores e quem a pessoa segue. Seguir é imediato. |
| Perfil **privado** | Nome, foto e contadores aparecem para todos; o resto só para seguidores aprovados. Seguir vira um **pedido**, que a pessoa aceita ou recusa (pelo sino, pela Comunidade ou pelo perfil de quem pediu). |
| Privado → público | Os pedidos pendentes são aceitos e quem pediu é avisado. |
| Lista privada | Continua só do dono, mesmo com perfil público. Lista pública de perfil privado só aparece para seguidores aprovados. |
| Avaliações na página do filme | Aparecem para todos, mesmo com perfil privado: fazem parte da conversa sobre o filme. |
| **Bloqueio** (vale nos dois sentidos) | Os dois deixam de se seguir (pedidos também somem), não se encontram na busca, não veem as avaliações um do outro na página do filme, e as respostas de um aparecem para o outro como "resposta oculta". Não dá para curtir, responder nem convidar para o plano familiar. Os avisos entre os dois são apagados. |
| Para quem foi bloqueado | O perfil de quem bloqueou responde como inexistente (404), igual a uma conta que não existe. |
| Conta anonimizada ("Usuário removido") | Some da comunidade: não aparece na busca nem nas listas de seguidores, e o perfil não abre. |
| Remover seguidor | O dono tira alguém dos próprios seguidores (útil em perfil privado). |

Avisos no sino: **começou a seguir você** (perfil público), **pediu para seguir você** (privado, com Aceitar e
Recusar no próprio aviso) e **aceitou seu pedido para seguir**. Recusar um pedido não avisa quem pediu.

## Banco

Script `database/2026-11-30_social.sql` (rodar depois de `2026-11-17_notificacoes_plano.sql`; pode rodar mais de uma vez):

- `Users."IsPrivate"` (padrão falso)
- `UserFollowers."IsAccepted"`: falso enquanto o pedido espera resposta; quem já seguia continua seguindo
- tabela `UserBlocks` (`BlockerId`, `BlockedId`, `CreatedAt`)
- `Notifications`: tipos `NewFollower`, `FollowRequested`, `FollowAccepted`, sem filme, avaliação nem convite

## API (`SocialController`)

| Rota | O quê |
|---|---|
| `GET api/users/search?q=` | Busca por nome de usuário |
| `GET api/users/{id}/profile` | Perfil com contadores e a relação com quem vê |
| `GET api/users/{id}/reviews` | Avaliações (403 `private-profile` sem acesso) |
| `GET api/users/{id}/followers`, `/following` | Seguidores e seguindo |
| `PUT` / `DELETE api/users/{id}/follow` | Seguir (ou pedir) / deixar de seguir (ou cancelar o pedido) |
| `DELETE api/users/me/followers/{id}` | Remover seguidor |
| `GET api/users/me/follow-requests` | Pedidos esperando resposta |
| `POST api/users/me/follow-requests/{id}/accept`, `/decline` | Responder pedido |
| `PUT` / `DELETE api/users/{id}/block`, `GET api/users/me/blocked` | Bloqueio |
| `PUT api/users/me/privacy` `{ isPrivate }` | Privacidade do perfil |

`GET api/users/{id}/lists` (já existia) passou a respeitar privacidade e bloqueio.
Erros de regra: 404, 403 ou 409 com `{ code, message }`.

## Onde está no código

| O quê | Onde |
|---|---|
| Regras | `MoviesArchive.Infra/Services/SocialService.cs` |
| Consultas | `MoviesArchive.Infra/Repositories/SocialRepository.cs` |
| Bloqueio em avaliações, respostas e curtidas | `ReviewService`, `ReviewRepository.GetByMovieAsync`, `ReviewInteractionService` |
| Bloqueio em convites do plano | `SubscriptionService.InviteAsync` |
| Privacidade nas listas | `MovieListService.GetByIdAsync` / `GetByUserIdAsync` |
| Telas | `pages/CommunityPage.jsx` (Comunidade, atalho em Meu perfil), `pages/UserProfilePage.jsx`, `components/social/*` |
| Nome do autor que abre o perfil | `components/UserLink.jsx` (usa o `OpenUserContext` fornecido pelo `App.jsx`) |
