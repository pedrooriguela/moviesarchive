# Social: perfis, seguidores, privacidade e bloqueio

## Visibilidade de cada seção

Todas as rotas de perfil, conteúdo e mídia exigem autenticação. **Público** significa todos os usuários logados.

| Nível | Dono | Seguidor aprovado | Outro usuário logado |
|---|---|---|---|
| Público (`public`) | Conteúdo | Conteúdo | Conteúdo |
| Privado (`private`) | Conteúdo | Conteúdo | Aba com **Conteúdo Privado** |
| Particular (`particular`) | Conteúdo | Estado vazio normal | Estado vazio normal |

Em uma seção Particular, terceiros recebem a mesma apresentação de uma seção sem conteúdo, por exemplo
“Nenhuma lista pública disponível”. Não recebem os dados nem os contadores escondidos. As abas permanecem
presentes. Campos do cabeçalho sem permissão, como aniversário, são simplesmente omitidos.

| Seção ou campo | Padrão |
|---|---|
| Foto, capa e biografia | Público |
| Gêneros favoritos | Privado |
| Avaliações | Privado |
| Listas | Privado |
| Watchlist | Particular |
| Aniversário (somente dia e mês) | Particular |
| Seguidores, Seguindo e Membro desde | Privado; um único controle governa os três |
| Atividade do perfil | Privado |

Nome de usuário e nome de exibição identificam a pessoa. E-mail e data de nascimento completa pertencem
somente aos dados da própria conta. O dono pode editar foto, capa, dados, aparência e privacidade no
`ProfileWorkspace` e sempre conserva acesso ao próprio conteúdo.

Em **Editar perfil**, **Alterar foto** e **Alterar capa** abrem uma galeria de imagens de cinema.
O dono pode escolher uma opção pronta ou **Enviar meu arquivo**. A escolha atualiza somente a prévia;
**Salvar alterações** grava a imagem pelos mesmos endpoints de upload, com as mesmas regras de privacidade.
Cancelar o formulário descarta a escolha. Fotos aceitam JPEG, PNG ou WebP até 5 MB; capas, até 512 KB.
As imagens da galeria acompanham o cliente e seus créditos estão em `public/profile-media/README.md`.

## Perfil geral e solicitações

O perfil geral controla **como alguém passa a seguir a pessoa**. O acesso ao conteúdo usa cada seção.
Por exemplo, uma biografia Pública continua visível mesmo quando o perfil geral é Privado.

- Qualquer seção Privada classifica o perfil geral como **Privado**, exigindo pedido para novos seguidores.
- Sem seções Privadas e com alguma Pública, o perfil é **Público** e seguir é imediato. Seus seletores individuais permitem somente Público ou Particular.
- Se tudo estiver Particular, o perfil geral é **Particular**. Seguir é imediato, sem liberar conteúdo ou contadores. O seletor geral fica desabilitado com uma observação ao dono; só alterar uma seção para Público ou Privado permite sair desse estado, preservando as demais.
- Alterar uma seção pode mudar essa classificação automaticamente, preservando as outras escolhas.
- Trocar o perfil geral manualmente aplica o padrão do modo escolhido às seções que não estão Particulares.
  No modo Público, elas ficam Públicas; no modo Privado, seguem a tabela de padrões acima.
- Seções Particulares permanecem Particulares em qualquer troca do perfil geral.
- Ao ficar Público, pedidos pendentes são aceitos e os solicitantes são avisados. Seguidores já aprovados
  continuam aprovados quando o perfil fica Privado.

A criação de um vínculo, a edição de privacidade e o processamento automático de pedidos usam o mesmo
bloqueio de linha do usuário. A criação relê a classificação antes de decidir se é pedido ou aprovação;
o processamento automático a relê antes de aprovar os pendentes. Se o perfil já estiver Privado novamente,
o processamento preserva os pedidos para aprovação manual. A troca de preferências e o processamento
posterior são operações separadas; as notificações são criadas depois da gravação das ações.

## Listas, contadores e atividade

Uma lista ou watchlist só aparece para terceiros se **a própria lista estiver marcada como pública**
e a seção permitir o acesso. A seção não publica uma lista individual privada. O dono vê todas em
suas próprias telas, independentemente desses controles.

Contadores de avaliações, listas e conexões continuam visíveis quando a seção é Pública ou Privada;
são omitidos para terceiros quando é Particular. O contador **Listas públicas** inclui a watchlist
marcada como pública, respeitando também sua seção. A quantidade de filmes na watchlist tem campo próprio.

A restrição de idade esconde o conteúdo das avaliações de filmes acima da idade do visitante, conservando
a quantidade total de avaliações. Filmes removidos do catálogo continuam excluídos da contagem.

**Atividade** mostra avaliações e criação de listas, sem histórico de visualizações. O acesso à atividade
não reabre uma avaliação, seção ou lista individual que o visitante não possa consultar. A aparência
`showListCovers` e `showWatchlistPreview` não altera autorização de acesso.

As avaliações na página do filme conservam a lógica da comunidade da `main`: a privacidade de uma seção
controla sua exibição no perfil. Bloqueios e classificação indicativa também valem na conversa do filme.

## Comunidade e bloqueios

A Comunidade tem abas separadas: **Encontrar pessoas**, **Seguindo**, **Seguidores**, **Pedidos** e
**Bloqueados**. Encontrar pessoas lista os perfis cadastrados em ordem alfabética, com paginação, mesmo
sem preencher a busca. Digitar um nome filtra essa lista. O próprio usuário e contas removidas ficam
fora das sugestões. Pessoas bloqueadas aparecem apenas na aba de bloqueados, fora da busca e das demais relações.

| Situação | Resultado |
|---|---|
| Seguir perfil Público | Relação imediata e aviso de novo seguidor |
| Seguir perfil Privado | Pedido; pode ser aceito ou recusado pelo sino, comunidade ou perfil |
| Recusar pedido | Remove o pedido sem avisar quem pediu |
| Remover seguidor | Desfaz a aprovação; a pessoa precisa seguir ou pedir novamente |
| Bloquear | Desfaz relações e pedidos nos dois sentidos e apaga os avisos entre as pessoas |
| Quem foi bloqueado tenta abrir o perfil | 404, como um perfil inexistente |
| Quem bloqueou abre o perfil | Vê a identidade e a opção de desbloquear, sem conteúdo do perfil |
| Conta anonimizada | Some da comunidade e seu perfil não abre |

O bloqueio também impede avaliações, curtidas, respostas e convites familiares entre as pessoas, conforme
a implementação social da `main`. Desbloquear não restaura relações de seguir.

Ao visitar um perfil, **Voltar** retorna à origem: comunidade, ficha de filme ou perfil anterior.

## Banco e conversão de preferências antigas

Aplicar `database/2026-12-01_privacidade_por_secao.sql` depois dos scripts de personalização de 30/11.
Os scripts de atualização do banco executam os arquivos na ordem. A API nova depende dessa migração.

- Controle antigo de visibilidade **desativado** vira **Particular**.
- Controle antigo **ativado** recebe o novo padrão da seção.
- Campos sem configuração antiga recebem os padrões acima.
- A classificação geral é recalculada a partir das seções, preservando seguidores aprovados e os dados da conta.
- A migração não substitui escolhas já convertidas ao ser executada novamente.

`UserFollowers` continua sendo a tabela da implementação social da `main`, mapeada pelo modelo `UserFollow`.
Não existe uma segunda implementação de seguidores para o perfil personalizado.

## API

| Rota | Resultado |
|---|---|
| `GET api/users/search?q=` | Perfis paginados; `q` filtra por nome de usuário e pode ficar vazio |
| `GET api/community/reviews` | Feed paginado de avaliações, com quem o visitante segue primeiro |
| `GET api/community/lists` | Feed paginado de listas públicas, com quem o visitante segue primeiro |
| `GET api/users/{id}/profile` | Cabeçalho, contadores permitidos, relação com o visitante e `sectionAccess` |
| `GET api/users/{id}/reviews` | Avaliações permitidas, paginadas |
| `GET api/users/{id}/lists` | Listas autorizadas; inclui watchlist quando permitida |
| `GET api/users/{id}/activity` | Atividade permitida, paginada |
| `GET api/users/{id}/followers`, `/following` | Conexões autorizadas, paginadas |
| `GET api/users/{id}/photo`, `/cover` | Mídia autenticada, com a permissão do campo e bloqueios |
| `PUT` / `DELETE api/users/{id}/follow` | Seguir/pedir ou deixar de seguir/cancelar |
| `DELETE api/users/me/followers/{id}` | Remover seguidor |
| `GET api/users/me/follow-requests` | Pedidos pendentes |
| `POST api/users/me/follow-requests/{id}/accept`, `/decline` | Responder pedido |
| `PUT` / `DELETE api/users/{id}/block`, `GET api/users/me/blocked` | Bloqueio |
| `PUT api/users/me/privacy` `{ isPrivate }` | Aplicar o padrão de privacidade geral |
| `GET` / `PUT api/users/me/preferences` | Ler ou salvar as preferências completas do dono |

As preferências usam strings `public`, `private` e `particular`. O `PUT preferences` usa
`applyPrivacyPreset: true` para uma troca manual do modo geral; sem essa marca, preserva as escolhas
individuais e recalcula somente a classificação geral. A resposta devolve o estado efetivamente salvo.

`sectionAccess` contém as chaves `reviews`, `lists`, `watchlist`, `connections` e `activity`, com valores
`visible`, `private` ou `empty`. A interface usa esses estados para conteúdo, aviso privado ou estado vazio.
Contadores omitidos vêm como `null` e nunca devem ser transformados em um contador visível de zero.

Os feeds só retornam conteúdo permitido pela seção do autor e por eventuais bloqueios. Seções Públicas
aparecem para usuários autenticados; seções Privadas, apenas para seguidores aprovados. As avaliações
ficam em ordem de mais recente dentro de cada grupo de seguidos e demais perfis. As listas comuns
(watchlist excluída) usam a data da última alteração. A migração
`database/2026-12-01_feed_comunidade_listas.sql` adiciona `Lists.UpdatedAt`; listas existentes usam
`CreatedAt` como data inicial, e edições, inclusão/remoção/reordenação de filmes atualizam o campo.

Conteúdo Privado sem aprovação responde 403 com `{ code: "private-section", message: "Conteúdo Privado" }`.
Conteúdo Particular responde como vazio para terceiros. Listas individuais sem autorização continuam
respondendo como inexistentes, inclusive em URLs diretas. Outros erros sociais usam 404, 403 ou 409 com
`{ code, message }`.

## Onde está no código

| Responsabilidade | Arquivos |
|---|---|
| Níveis e padrões | `Domain/Models/Users/ProfileVisibility.cs`, `ProfilePrivacyPolicy.cs` |
| Regras sociais e leitura do perfil | `Infra/Services/SocialService.cs` |
| Consultas sociais | `Infra/Repositories/SocialRepository.cs` |
| Preferências do dono | `ProfilePreferencesController`, `ProfilePreferencesRepository` |
| Privacidade individual das listas | `MovieListRepository.VisibleTo`, `MovieListService` |
| Bloqueio na conversa dos filmes | `ReviewService`, `ReviewRepository`, `ReviewInteractionService` |
| Bloqueio em convites | `SubscriptionService.InviteAsync` |
| Interface de perfil e configurações | `Client/src/pages/ProfileWorkspace.jsx` |
| Comunidade | `Client/src/pages/CommunityPage.jsx`, `components/social/*` |
