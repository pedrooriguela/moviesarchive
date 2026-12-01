using System.Data;
using System.Data.Common;
using System.Reflection;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Diagnostics;
using Microsoft.Extensions.Logging.Abstractions;
using MoviesArchive.Domain.Common;
using MoviesArchive.Domain.Exceptions;
using MoviesArchive.Domain.Interfaces;
using MoviesArchive.Domain.Models.Notifications;
using MoviesArchive.Domain.Models.Reviews;
using MoviesArchive.Domain.Models.Social;
using MoviesArchive.Domain.Models.Social.Dtos;
using MoviesArchive.Domain.Models.Users;
using MoviesArchive.Infra.Database;
using MoviesArchive.Infra.Repositories;
using MoviesArchive.Infra.Services;

public static class SocialChecks
{
    public static async Task RunAsync(Action<bool, string> check)
    {
        var owner = new User("owner", "owner@example.invalid")
        {
            Bio = "Biografia pública", PhotoData = [1], CoverData = [1], FavoriteGenres = ["Drama"],
            BirthDate = new DateOnly(1990, 6, 12), CreatedAt = DateTimeOffset.UtcNow.AddYears(-1),
        };
        var visitor = new User("visitor", "visitor@example.invalid");
        var fixture = new Fixture(owner, visitor);
        var service = fixture.Service;

        var profile = await service.GetProfileAsync(visitor.Id, owner.Id);
        check(profile.IsPrivate && profile.Bio == owner.Bio && profile.PhotoUrl != null && profile.CoverUrl != null,
            "Perfil geral Privado mantém bio, foto e capa Públicas para visitante autenticado.");
        check(profile.FavoriteGenres.Length == 0 && profile.JoinedAt == null && profile.Birthday == null,
            "Visitante não aprovado não recebe gêneros Privados, Membro desde nem aniversário Particular.");
        check(profile.SectionAccess["reviews"] == "private" && profile.SectionAccess["connections"] == "private" &&
            profile.SectionAccess["activity"] == "private" && profile.SectionAccess["watchlist"] == "empty",
            "Privado conserva a aba bloqueada; Particular usa estado vazio.");
        check(profile.ReviewCount == 17 && profile.ListCount == 3 && profile.FollowersCount == 2 && profile.WatchlistCount == null,
            "Contadores Privados continuam visíveis, sem incluir watchlist Particular.");
        await ExpectError(() => service.GetReviewsAsync(visitor.Id, owner.Id, 1, 10),
            SocialErrorKind.Forbidden, "private-section", check, "Avaliações Privadas exigem aprovação.");
        await ExpectError(() => service.GetFollowersAsync(visitor.Id, owner.Id, 1, 10),
            SocialErrorKind.Forbidden, "private-section", check, "Seguidores Privados exigem aprovação.");
        check(fixture.ReviewReads == 0, "Acesso negado não consulta conteúdo de avaliações.");

        fixture.Follows.Add(new UserFollow(visitor.Id, owner.Id, true));
        profile = await service.GetProfileAsync(visitor.Id, owner.Id);
        check(profile.FavoriteGenres.SequenceEqual(owner.FavoriteGenres) && profile.JoinedAt == owner.CreatedAt &&
            profile.SectionAccess["reviews"] == "visible", "Seguidor aprovado recebe conteúdo Privado e Membro desde.");
        var reviews = await service.GetReviewsAsync(visitor.Id, owner.Id, 1, 10);
        check(reviews.Items.Count == 1, "Seguidor aprovado pode consultar avaliações Privadas.");
        await service.GetActivityAsync(visitor.Id, owner.Id, 1, 10);
        check(fixture.ActivitySources == (true, true, false),
            "Atividade não reabre a watchlist Particular, mesmo para seguidor aprovado.");

        owner.ReviewsVisibility = owner.ListsVisibility = owner.ConnectionsVisibility = owner.ActivityVisibility = ProfileVisibility.Particular;
        profile = await service.GetProfileAsync(visitor.Id, owner.Id);
        check(profile.ReviewCount == null && profile.ListCount == null && profile.FollowersCount == null &&
            profile.FollowingCount == null && profile.JoinedAt == null,
            "Particular esconde contadores e Membro desde também de seguidores aprovados.");
        check((await service.GetReviewsAsync(visitor.Id, owner.Id, 1, 10)).Items.Count == 0 &&
            (await service.GetFollowersAsync(visitor.Id, owner.Id, 1, 10)).Items.Count == 0 &&
            (await service.GetActivityAsync(visitor.Id, owner.Id, 1, 10)).Items.Count == 0,
            "Endpoints Particulares respondem com estados vazios para terceiros.");
        var ownProfile = await service.GetProfileAsync(owner.Id, owner.Id);
        check(ownProfile.SectionAccess.Values.All(access => access == "visible") && ownProfile.ReviewCount == 17 &&
            (await service.GetReviewsAsync(owner.Id, owner.Id, 1, 10)).Items.Count == 1,
            "O dono conserva acesso às próprias seções Particulares.");

        fixture.Follows.Clear();
        owner.ReviewsVisibility = owner.ConnectionsVisibility = ProfileVisibility.Public;
        owner.WatchlistVisibility = ProfileVisibility.Public;
        owner.ListsVisibility = ProfileVisibility.Public;
        owner.BirthdayVisibility = ProfileVisibility.Public;
        profile = await service.GetProfileAsync(visitor.Id, owner.Id);
        check(profile.IsPrivate && profile.SectionAccess["reviews"] == "visible" && profile.Birthday == "12/06" &&
            profile.ListCount == 4, "Seções Públicas funcionam em perfil Privado e watchlist pública entra no total de listas.");
        check((await service.GetReviewsAsync(visitor.Id, owner.Id, 1, 10)).Items.Count == 1,
            "Privacidade geral não bloqueia uma seção explicitamente Pública.");

        fixture.Blocks.Add((owner.Id, visitor.Id));
        await ExpectError(() => service.GetProfileAsync(visitor.Id, owner.Id), SocialErrorKind.NotFound,
            "user-not-found", check, "Para quem foi bloqueado, o perfil responde como inexistente.");
        fixture.Blocks.Clear();
        fixture.Blocks.Add((visitor.Id, owner.Id));
        profile = await service.GetProfileAsync(visitor.Id, owner.Id);
        check(profile.BlockedByMe && !profile.CanViewContent && profile.PhotoUrl == null && profile.CoverUrl == null &&
            profile.Bio == null && profile.ReviewCount == null,
            "Quem bloqueou vê a identidade para desbloquear, sem conteúdo nem mídia do perfil.");
        await ExpectError(() => service.GetReviewsAsync(visitor.Id, owner.Id, 1, 10), SocialErrorKind.Forbidden,
            "blocked-by-me", check, "Bloqueio impede consultar conteúdo mesmo de seção Pública.");
        fixture.Blocks.Clear();

        ProfilePrivacyPolicy.ApplyPreset(owner, false);
        var state = await service.FollowAsync(visitor.Id, owner.Id);
        check(state.FollowStatus == FollowStatus.Following && fixture.Notifications.Last() == NotificationType.NewFollower,
            "Seguir perfil Público é imediato e notifica novo seguidor.");
        var notificationCount = fixture.Notifications.Count;
        await service.FollowAsync(visitor.Id, owner.Id);
        check(fixture.Notifications.Count == notificationCount, "Seguir de novo não duplica o aviso.");
        fixture.Follows.Clear();
        ProfilePrivacyPolicy.ApplyPreset(owner, true);
        state = await service.FollowAsync(visitor.Id, owner.Id);
        check(state.FollowStatus == FollowStatus.Requested && fixture.Notifications.Last() == NotificationType.FollowRequested,
            "Seguir perfil Privado cria solicitação e seu aviso.");
        await service.SetPrivacyAsync(owner.Id, false);
        check(fixture.Follows.Single().IsAccepted && fixture.Notifications.Last() == NotificationType.FollowAccepted,
            "Ao tornar Público, pedidos pendentes são aprovados e notificados.");
        foreach (var section in ProfilePrivacyPolicy.Sections) section.Write(owner, ProfileVisibility.Particular);
        fixture.Follows.Clear();
        fixture.Follows.Add(new UserFollow(visitor.Id, owner.Id, false));
        await service.SetPrivacyAsync(owner.Id, true);
        check(!owner.IsPrivate && ProfilePrivacyPolicy.GetState(owner) == "particular" && fixture.Follows.Single().IsAccepted,
            "Tudo Particular mantém estado Particular e processa pendentes sem exigir aprovação.");
        fixture.Follows.Clear();
        state = await service.FollowAsync(visitor.Id, owner.Id);
        check(state.FollowStatus == FollowStatus.Following && state.FollowersCount == null &&
            (await service.GetProfileAsync(visitor.Id, owner.Id)).SectionAccess.Values.All(access => access == "empty"),
            "Seguir perfil Particular é imediato, mas não libera seções nem contadores.");

        await DiscoveryChecks(check);
        await RepositorySqlChecks(check);
    }

    private static async Task DiscoveryChecks(Action<bool, string> check)
    {
        var visitor = new User("visitor", "visitor@example.invalid");
        var publicPhoto = new User("public-photo", "public@example.invalid") { PhotoData = [1] };
        var privatePhoto = new User("private-photo", "private@example.invalid")
            { PhotoData = [1], PhotoVisibility = ProfileVisibility.Private };
        var particularPhoto = new User("particular-photo", "particular@example.invalid")
            { PhotoData = [1], PhotoVisibility = ProfileVisibility.Particular };
        var fixture = new Fixture(visitor, publicPhoto, privatePhoto, particularPhoto)
        {
            SearchResult = ([publicPhoto, privatePhoto, particularPhoto], 143),
        };

        var suggestions = await fixture.Service.SearchAsync(visitor.Id, null, 0, 99);
        check(fixture.SearchRequests.Single() == (visitor.Id, string.Empty, 1, 50) &&
            suggestions.Page == 1 && suggestions.PageSize == 50 && suggestions.TotalCount == 143 &&
            suggestions.TotalPages == 3 && suggestions.Items.Select(person => person.Id)
                .SequenceEqual(new[] { publicPhoto.Id, privatePhoto.Id, particularPhoto.Id }),
            "Busca sem texto consulta sugestões do repositório, preserva os perfis e limita a paginação.");
        check(suggestions.Items[0].PhotoUrl != null && suggestions.Items[1].PhotoUrl == null &&
            suggestions.Items[2].PhotoUrl == null,
            "Sugestões respeitam fotos Públicas, Privadas e Particulares para quem não segue.");

        await fixture.Service.SearchAsync(visitor.Id, " \t ", 2, 10);
        check(fixture.SearchRequests.Last() == (visitor.Id, string.Empty, 2, 10),
            "Busca com espaços também lista sugestões e permite carregar outra página.");

        fixture.Follows.Add(new UserFollow(visitor.Id, privatePhoto.Id, true));
        fixture.Follows.Add(new UserFollow(visitor.Id, particularPhoto.Id, true));
        suggestions = await fixture.Service.SearchAsync(visitor.Id, string.Empty, 1, 20);
        check(suggestions.Items[1].PhotoUrl != null && suggestions.Items[1].FollowStatus == FollowStatus.Following &&
            suggestions.Items[2].PhotoUrl == null,
            "Sugestões liberam foto Privada para aprovado, mantendo foto Particular oculta.");

        await fixture.Service.SearchAsync(visitor.Id, "  photo  ", 1, 20);
        check(fixture.SearchRequests.Last().Query == "photo",
            "Digitar nome continua encaminhando o filtro normalizado à busca.");
    }

    private static async Task ExpectError(Func<Task> action, SocialErrorKind kind, string code,
        Action<bool, string> check, string description)
    {
        try { await action(); check(false, description); }
        catch (SocialException error) { check(error.Kind == kind && error.Code == code, description); }
    }

    // As consultas são traduzidas pelo Npgsql real. Interceptores devolvem leitores vazios,
    // portanto estes checks não abrem conexão nem alteram qualquer banco.
    private static async Task RepositorySqlChecks(Action<bool, string> check)
    {
        var capture = new CaptureCommands();
        var options = new DbContextOptionsBuilder<MoviesArchiveDbContext>()
            .UseNpgsql("Host=localhost;Database=profile_checks;Username=checks;Password=not-used")
            .AddInterceptors(new NoNetworkConnection(), capture).Options;
        var viewer = new ViewerContext();
        viewer.Set(Guid.NewGuid(), 12);
        await using var db = new MoviesArchiveDbContext(options, viewer);
        var social = new SocialRepository(db);
        var ownerId = Guid.NewGuid();
        await social.CountReviewsAsync(ownerId);
        var countSql = capture.Commands.Single();
        check(!countSql.Contains("\"AgeRating\"") && countSql.Contains("\"DeletedAt\""),
            "SQL do contador preserva avaliações acima da idade, mas continua excluindo filmes removidos.");
        capture.Commands.Clear();
        await social.GetReviewsAsync(ownerId, 1, 10);
        check(capture.Commands.All(sql => sql.Contains("\"AgeRating\"") && sql.Contains("\"DeletedAt\"")),
            "SQL do conteúdo de avaliações conserva filtros de idade e remoção.");
        capture.Commands.Clear();
        await new MovieListRepository(db).GetVisibleByUserIdAsync(ownerId, viewer.UserId!.Value);
        var listsSql = string.Join("\n", capture.Commands);
        check(listsSql.Contains("\"IsPublic\"") && listsSql.Contains("\"ListsVisibility\"") &&
            listsSql.Contains("\"WatchlistVisibility\"") && listsSql.Contains("\"UserBlocks\"") &&
            listsSql.Contains("\"IsAccepted\""), "SQL de listas exige publicação individual, seção autorizada e ausência de bloqueio.");
        capture.Commands.Clear();
        await social.GetActivityAsync(ownerId, false, true, true, false, 1, 10);
        check(capture.Commands.Any(sql => sql.Contains("UNION ALL") && sql.Contains("\"IsPublic\"")),
            "Consulta de atividade combina avaliações e listas públicas com paginação traduzida pelo banco.");

        capture.Commands.Clear();
        capture.Parameters.Clear();
        await social.SearchAsync(viewer.UserId!.Value, string.Empty, 3, 10);
        check(capture.Commands.Count == 2 && capture.Commands.All(sql =>
            sql.Contains(ReservedUserNames.Removed) && sql.Contains("\"Id\" <>") &&
            sql.Contains("NOT EXISTS") && sql.Contains("\"UserBlocks\"") &&
            sql.Contains("\"BlockerId\"") && sql.Contains("\"BlockedId\"") && sql.Contains(" OR ")),
            "Contagem e página de sugestões excluem conta removida, próprio usuário e bloqueios nos dois sentidos.");
        var suggestionSql = capture.Commands.Last();
        check(!capture.Commands.Any(sql => sql.Contains("ILIKE")) &&
            System.Text.RegularExpressions.Regex.IsMatch(suggestionSql,
                """ORDER BY (?<alias>\w+)\."Name", \k<alias>\."Id"(?:\s|$)""") &&
            suggestionSql.Contains("LIMIT") && suggestionSql.Contains("OFFSET") &&
            capture.Parameters.Last().Contains(10) && capture.Parameters.Last().Contains(20),
            "Sugestões sem filtro usam ordem estável por nome e Id e paginação no banco.");

        capture.Commands.Clear();
        capture.Parameters.Clear();
        await social.SearchAsync(viewer.UserId.Value, @"a%_\", 1, 10);
        var searchPatterns = capture.Parameters.SelectMany(values => values).OfType<string>().ToList();
        check(capture.Commands.All(sql => sql.Contains("ILIKE") && sql.Contains("ESCAPE")) &&
            searchPatterns.Contains(@"%a\%\_\\%") && searchPatterns.Contains(@"a\%\_\\%"),
            "Busca por nome conserva comparação sem diferenciar caixa e trata %, _ e barra como texto.");
    }

    public class StubProxy : DispatchProxy
    {
        public required Func<MethodInfo, object?[], object?> Handler { get; set; }
        protected override object? Invoke(MethodInfo? method, object?[]? args) => Handler(method!, args ?? []);
    }

    private static T Proxy<T>(Func<MethodInfo, object?[], object?> handler) where T : class
    {
        var proxy = DispatchProxy.Create<T, StubProxy>();
        ((StubProxy)(object)proxy).Handler = handler;
        return proxy;
    }

    private sealed class Fixture
    {
        public List<User> Users { get; }
        public List<UserFollow> Follows { get; } = [];
        public HashSet<(Guid Blocker, Guid Blocked)> Blocks { get; } = [];
        public List<NotificationType> Notifications { get; } = [];
        public int ReviewReads { get; private set; }
        public (bool Reviews, bool Lists, bool Watchlist) ActivitySources { get; private set; }
        public (List<User> Items, int TotalCount) SearchResult { get; init; } = ([], 0);
        public List<(Guid ViewerId, string Query, int Page, int PageSize)> SearchRequests { get; } = [];
        public SocialService Service { get; }

        public Fixture(params User[] users)
        {
            // No banco, Id é gerado pelo PostgreSQL. Os doubles precisam de identidades distintas.
            foreach (var user in users)
                typeof(User).GetProperty(nameof(User.Id))!.SetValue(user, Guid.NewGuid());
            Users = users.ToList();
            var social = Proxy<ISocialRepository>((method, args) => method.Name switch
            {
                nameof(ISocialRepository.GetActiveUserAsync) => Task.FromResult(Users.Find(user => user.Id == (Guid)args[0]! && !user.IsRemoved)),
                nameof(ISocialRepository.SearchAsync) => Search(args),
                nameof(ISocialRepository.GetFollowAsync) => Task.FromResult(Follows.Find(f => f.FollowerId == (Guid)args[0]! && f.FollowingId == (Guid)args[1]!)),
                nameof(ISocialRepository.HasBlockedAsync) => Task.FromResult(Blocks.Contains(((Guid)args[0]!, (Guid)args[1]!))),
                nameof(ISocialRepository.IsBlockedEitherWayAsync) => Task.FromResult(Blocks.Contains(((Guid)args[0]!, (Guid)args[1]!)) || Blocks.Contains(((Guid)args[1]!, (Guid)args[0]!))),
                nameof(ISocialRepository.CountFollowersAsync) or nameof(ISocialRepository.CountFollowingAsync) => Task.FromResult(2),
                nameof(ISocialRepository.CountReviewsAsync) => Task.FromResult(17),
                nameof(ISocialRepository.CountPublicListsAsync) => Task.FromResult(((bool)args[1]! ? 3 : 0) + ((bool)args[2]! ? 1 : 0)),
                nameof(ISocialRepository.CountWatchlistItemsAsync) => Task.FromResult<int?>(6),
                nameof(ISocialRepository.GetReviewsAsync) => ReadReviews((Guid)args[0]!),
                nameof(ISocialRepository.GetActivityAsync) => ReadActivity(args),
                nameof(ISocialRepository.GetBlockRelatedIdsAsync) => Task.FromResult(Blocks.Where(b => b.Blocker == (Guid)args[0]! || b.Blocked == (Guid)args[0]!).Select(b => b.Blocker == (Guid)args[0]! ? b.Blocked : b.Blocker).ToHashSet()),
                nameof(ISocialRepository.GetFollowsBetweenAsync) => Task.FromResult(Follows.Where(f => f.FollowerId == (Guid)args[0]! || f.FollowingId == (Guid)args[0]!).ToList()),
                nameof(ISocialRepository.GetFollowersAsync) or nameof(ISocialRepository.GetFollowingAsync) => Task.FromResult((new List<User>(), 0)),
                nameof(ISocialRepository.SetPrivacyAsync) => SetPrivacy((Guid)args[0]!, (bool)args[1]!),
                nameof(ISocialRepository.AddFollowAsync) => AddFollow((UserFollow)args[0]!),
                nameof(ISocialRepository.AcceptAllPendingAsync) => AcceptPending((Guid)args[0]!),
                _ => throw new NotSupportedException($"Chamada de repositório não prevista no cenário: {method.Name}"),
            });
            var interactions = Proxy<IReviewInteractionRepository>((method, _) =>
                method.Name == nameof(IReviewInteractionRepository.GetReviewEngagementAsync)
                    ? Task.FromResult(new Dictionary<Guid, ReviewEngagement>()) : throw new NotSupportedException(method.Name));
            var notifications = Proxy<INotificationRepository>((method, args) =>
            {
                if (method.Name == nameof(INotificationRepository.AddAsync)) Notifications.Add(((Notification)args[0]!).Type);
                return Task.CompletedTask;
            });
            Service = new SocialService(social, interactions, notifications, NullLogger<SocialService>.Instance);
        }

        private Task<(List<User>, int)> Search(object?[] args)
        {
            SearchRequests.Add(((Guid)args[0]!, (string)args[1]!, (int)args[2]!, (int)args[3]!));
            return Task.FromResult(SearchResult);
        }

        private Task<(List<ProfileReviewRow>, int)> ReadReviews(Guid ownerId)
        {
            ReviewReads++;
            return Task.FromResult((new List<ProfileReviewRow> { new(Guid.NewGuid(), Guid.NewGuid(), "Filme", null, 4, "Resenha", DateTimeOffset.UtcNow) }, 1));
        }

        private Task<(List<ProfileActivityDto>, int)> ReadActivity(object?[] args)
        {
            ActivitySources = ((bool)args[2]!, (bool)args[3]!, (bool)args[4]!);
            return Task.FromResult((new List<ProfileActivityDto>(), 0));
        }

        private Task<bool> SetPrivacy(Guid ownerId, bool isPrivate)
        {
            ProfilePrivacyPolicy.ApplyPreset(Users.Single(user => user.Id == ownerId), isPrivate);
            return Task.FromResult(true);
        }

        private Task<bool> AddFollow(UserFollow follow)
        {
            if (Follows.Any(f => f.FollowerId == follow.FollowerId && f.FollowingId == follow.FollowingId)) return Task.FromResult(false);
            follow.IsAccepted = !Users.Single(user => user.Id == follow.FollowingId).IsPrivate;
            Follows.Add(follow);
            return Task.FromResult(true);
        }

        private Task<List<Guid>> AcceptPending(Guid ownerId)
        {
            var pending = Follows.Where(f => f.FollowingId == ownerId && !f.IsAccepted).ToList();
            pending.ForEach(f => f.IsAccepted = true);
            return Task.FromResult(pending.Select(f => f.FollowerId).ToList());
        }
    }

    private sealed class NoNetworkConnection : DbConnectionInterceptor
    {
        public override ValueTask<InterceptionResult> ConnectionOpeningAsync(DbConnection connection,
            ConnectionEventData eventData, InterceptionResult result, CancellationToken cancellationToken = default) =>
            ValueTask.FromResult(InterceptionResult.Suppress());
    }

    private sealed class CaptureCommands : DbCommandInterceptor
    {
        public List<string> Commands { get; } = [];
        public List<object?[]> Parameters { get; } = [];
        public override ValueTask<InterceptionResult<DbDataReader>> ReaderExecutingAsync(DbCommand command,
            CommandEventData eventData, InterceptionResult<DbDataReader> result, CancellationToken cancellationToken = default)
        {
            Commands.Add(command.CommandText);
            Parameters.Add(command.Parameters.Cast<DbParameter>().Select(parameter => parameter.Value).ToArray());
            var table = new DataTable();
            if (command.CommandText.TrimStart().StartsWith("SELECT count(", StringComparison.OrdinalIgnoreCase))
            {
                table.Columns.Add("count", typeof(int));
                table.Rows.Add(0);
            }
            return ValueTask.FromResult(InterceptionResult<DbDataReader>.SuppressWithResult(table.CreateDataReader()));
        }
    }
}
