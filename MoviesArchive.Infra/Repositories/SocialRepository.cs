using Microsoft.EntityFrameworkCore;
using MoviesArchive.Domain.Interfaces;
using MoviesArchive.Domain.Models.Social;
using MoviesArchive.Domain.Models.Social.Dtos;
using MoviesArchive.Domain.Exceptions;
using MoviesArchive.Domain.Models.Users;
using MoviesArchive.Infra.Database;

namespace MoviesArchive.Infra.Repositories;

public class SocialRepository : ISocialRepository
{
    private readonly MoviesArchiveDbContext _dbContext;

    public SocialRepository(
        MoviesArchiveDbContext dbContext)
    {
        _dbContext = dbContext;
    }

    // Contas anonimizadas não participam da comunidade
    private IQueryable<User> ActiveUsers =>
        _dbContext.Users.AsNoTracking().Where(user => user.Name != ReservedUserNames.Removed);

    public Task<User?> GetActiveUserAsync(Guid userId) =>
        ActiveUsers.FirstOrDefaultAsync(user => user.Id == userId);

    public async Task<bool> SetPrivacyAsync(Guid userId, bool isPrivate)
    {
        await using var transaction = await _dbContext.Database.BeginTransactionAsync();
        var users = await _dbContext.Users.FromSqlInterpolated(
            $"SELECT * FROM \"Users\" WHERE \"Id\" = {userId} FOR UPDATE").ToListAsync();
        var user = users.SingleOrDefault();
        if (user == null) return false;
        // A autenticação pode já ter carregado uma entidade tracked antes de obtermos o lock.
        await _dbContext.Entry(user).ReloadAsync();
        if (user.IsRemoved) return false;
        ProfilePrivacyPolicy.ApplyPreset(user, isPrivate);
        await _dbContext.SaveChangesAsync();
        await transaction.CommitAsync();
        return true;
    }

    public async Task<(List<User> Items, int TotalCount)> SearchAsync(Guid viewerId, string query, int page, int pageSize)
    {
        var users = ActiveUsers
            .Where(user => user.Id != viewerId)
            .Where(user => !_dbContext.UserBlocks.Any(block =>
                (block.BlockerId == viewerId && block.BlockedId == user.Id) ||
                (block.BlockerId == user.Id && block.BlockedId == viewerId)));

        IOrderedQueryable<User> ordered;
        if (query.Length > 0)
        {
            var pattern = $"%{EscapeLike(query)}%";
            var prefix = $"{EscapeLike(query)}%";
            users = users.Where(user => EF.Functions.ILike(user.Name, pattern, "\\"));
            // Quem começa com o texto buscado vem antes; depois, ordem alfabética.
            ordered = users.OrderByDescending(user => EF.Functions.ILike(user.Name, prefix, "\\"))
                .ThenBy(user => user.Name).ThenBy(user => user.Id);
        }
        else
        {
            ordered = users.OrderBy(user => user.Name).ThenBy(user => user.Id);
        }

        var totalCount = await users.CountAsync();
        var items = await ordered
            .Skip((page - 1) * pageSize)
            .Take(pageSize)
            .ToListAsync();

        return (items, totalCount);
    }

    // ---------- seguir ----------

    public Task<UserFollow?> GetFollowAsync(Guid followerId, Guid followingId) =>
        _dbContext.UserFollows.AsNoTracking()
            .FirstOrDefaultAsync(follow => follow.FollowerId == followerId && follow.FollowingId == followingId);

    public async Task<bool> AddFollowAsync(UserFollow follow)
    {
        // O mesmo lock das alterações de privacidade decide a ordem das duas ações.
        // Assim uma requisição iniciada antes da troca para Público não cria pedido órfão.
        await using var transaction = await _dbContext.Database.BeginTransactionAsync();
        var users = await _dbContext.Users.FromSqlInterpolated(
            $"SELECT * FROM \"Users\" WHERE \"Id\" = {follow.FollowingId} FOR UPDATE")
            .AsNoTracking().ToListAsync();
        var owner = users.SingleOrDefault();
        if (owner == null || owner.IsRemoved || await HasBlockedAsync(follow.FollowingId, follow.FollowerId))
            throw new SocialException(SocialErrorKind.NotFound, "user-not-found", "Usuário não encontrado.");
        if (await HasBlockedAsync(follow.FollowerId, follow.FollowingId))
            throw new SocialException(SocialErrorKind.Conflict, "blocked-by-me", $"Você bloqueou {owner.Name}. Desbloqueie para seguir.");
        if (await _dbContext.UserFollows.AnyAsync(item => item.FollowerId == follow.FollowerId && item.FollowingId == follow.FollowingId))
            return false;
        follow.IsAccepted = !owner.IsPrivate;
        await _dbContext.UserFollows.AddAsync(follow);
        await _dbContext.SaveChangesAsync();
        await transaction.CommitAsync();
        return true;
    }

    public async Task<bool> RemoveFollowAsync(Guid followerId, Guid followingId) =>
        await _dbContext.UserFollows
            .Where(follow => follow.FollowerId == followerId && follow.FollowingId == followingId)
            .ExecuteDeleteAsync() > 0;

    public async Task<bool> AcceptFollowAsync(Guid followerId, Guid followingId) =>
        await _dbContext.UserFollows
            .Where(follow => follow.FollowerId == followerId && follow.FollowingId == followingId && !follow.IsAccepted)
            .ExecuteUpdateAsync(set => set.SetProperty(follow => follow.IsAccepted, true)) > 0;

    public async Task<List<Guid>> AcceptAllPendingAsync(Guid followingId)
    {
        // A verificação do serviço pode ter ocorrido antes de outra troca para Privado.
        // Revalidar sob o mesmo lock de Follow e privacidade impede aprovar pedidos novos
        // com base na configuração Pública antiga.
        await using var transaction = await _dbContext.Database.BeginTransactionAsync();
        var users = await _dbContext.Users.FromSqlInterpolated(
            $"SELECT * FROM \"Users\" WHERE \"Id\" = {followingId} FOR UPDATE")
            .AsNoTracking().ToListAsync();
        var owner = users.SingleOrDefault();
        if (owner == null || owner.IsRemoved || owner.IsPrivate)
            return [];

        var pending = await _dbContext.UserFollows.AsNoTracking()
            .Where(follow => follow.FollowingId == followingId && !follow.IsAccepted)
            .Select(follow => follow.FollowerId)
            .ToListAsync();
        if (pending.Count == 0)
            return pending;

        await _dbContext.UserFollows
            .Where(follow => follow.FollowingId == followingId && pending.Contains(follow.FollowerId))
            .ExecuteUpdateAsync(set => set.SetProperty(follow => follow.IsAccepted, true));
        await transaction.CommitAsync();
        return pending;
    }

    public Task<int> CountFollowersAsync(Guid userId) =>
        _dbContext.UserFollows
            .Where(follow => follow.FollowingId == userId && follow.IsAccepted)
            .Join(ActiveUsers, follow => follow.FollowerId, user => user.Id, (follow, user) => follow)
            .CountAsync();

    public Task<int> CountFollowingAsync(Guid userId) =>
        _dbContext.UserFollows
            .Where(follow => follow.FollowerId == userId && follow.IsAccepted)
            .Join(ActiveUsers, follow => follow.FollowingId, user => user.Id, (follow, user) => follow)
            .CountAsync();

    public Task<(List<User> Items, int TotalCount)> GetFollowersAsync(
        Guid userId, IReadOnlyCollection<Guid> hidden, int page, int pageSize)
    {
        var hiddenIds = hidden.ToArray();
        return PageAsync(
            _dbContext.UserFollows
                .Where(follow => follow.FollowingId == userId && follow.IsAccepted && !hiddenIds.Contains(follow.FollowerId))
                .Join(ActiveUsers, follow => follow.FollowerId, user => user.Id, (follow, user) => new UserRow { User = user, Since = follow.CreatedAt }),
            newestFirst: true, page, pageSize);
    }

    public Task<(List<User> Items, int TotalCount)> GetFollowingAsync(
        Guid userId, IReadOnlyCollection<Guid> hidden, int page, int pageSize)
    {
        var hiddenIds = hidden.ToArray();
        return PageAsync(
            _dbContext.UserFollows
                .Where(follow => follow.FollowerId == userId && follow.IsAccepted && !hiddenIds.Contains(follow.FollowingId))
                .Join(ActiveUsers, follow => follow.FollowingId, user => user.Id, (follow, user) => new UserRow { User = user, Since = follow.CreatedAt }),
            newestFirst: true, page, pageSize);
    }

    // Pedidos: do mais antigo para o mais novo, como uma fila
    public Task<(List<User> Items, int TotalCount)> GetPendingRequestsAsync(Guid userId, int page, int pageSize) =>
        PageAsync(
            _dbContext.UserFollows
                .Where(follow => follow.FollowingId == userId && !follow.IsAccepted)
                .Join(ActiveUsers, follow => follow.FollowerId, user => user.Id, (follow, user) => new UserRow { User = user, Since = follow.CreatedAt }),
            newestFirst: false, page, pageSize);

    public Task<List<UserFollow>> GetFollowsBetweenAsync(Guid viewerId, IReadOnlyCollection<Guid> others)
    {
        var otherIds = others.ToArray();
        return _dbContext.UserFollows.AsNoTracking()
            .Where(follow =>
                (follow.FollowerId == viewerId && otherIds.Contains(follow.FollowingId)) ||
                (follow.FollowingId == viewerId && otherIds.Contains(follow.FollowerId)))
            .ToListAsync();
    }

    // ---------- bloqueio ----------

    public Task<bool> HasBlockedAsync(Guid blockerId, Guid blockedId) =>
        _dbContext.UserBlocks.AnyAsync(block => block.BlockerId == blockerId && block.BlockedId == blockedId);

    public Task<bool> IsBlockedEitherWayAsync(Guid userId, Guid otherId) =>
        _dbContext.UserBlocks.AnyAsync(block =>
            (block.BlockerId == userId && block.BlockedId == otherId) ||
            (block.BlockerId == otherId && block.BlockedId == userId));

    public async Task<HashSet<Guid>> GetBlockRelatedIdsAsync(Guid userId)
    {
        var ids = await _dbContext.UserBlocks.AsNoTracking()
            .Where(block => block.BlockerId == userId || block.BlockedId == userId)
            .Select(block => block.BlockerId == userId ? block.BlockedId : block.BlockerId)
            .ToListAsync();
        return ids.ToHashSet();
    }

    public async Task BlockAsync(Guid blockerId, Guid blockedId)
    {
        await using var transaction = await _dbContext.Database.BeginTransactionAsync();

        // A ordem fixa evita deadlock se as duas pessoas bloquearem uma à outra ao mesmo tempo.
        // Follow trava o perfil alvo, portanto não pode criar vínculo durante este bloqueio.
        await _dbContext.Users.FromSqlInterpolated(
            $"SELECT * FROM \"Users\" WHERE \"Id\" IN ({blockerId}, {blockedId}) ORDER BY \"Id\" FOR UPDATE")
            .AsNoTracking().ToListAsync();

        if (!await HasBlockedAsync(blockerId, blockedId))
        {
            await _dbContext.UserBlocks.AddAsync(new UserBlock(blockerId, blockedId));
            await _dbContext.SaveChangesAsync();
        }

        await _dbContext.UserFollows
            .Where(follow =>
                (follow.FollowerId == blockerId && follow.FollowingId == blockedId) ||
                (follow.FollowerId == blockedId && follow.FollowingId == blockerId))
            .ExecuteDeleteAsync();

        await transaction.CommitAsync();
    }

    public async Task<bool> UnblockAsync(Guid blockerId, Guid blockedId) =>
        await _dbContext.UserBlocks
            .Where(block => block.BlockerId == blockerId && block.BlockedId == blockedId)
            .ExecuteDeleteAsync() > 0;

    public Task<(List<User> Items, int TotalCount)> GetBlockedAsync(Guid blockerId, int page, int pageSize) =>
        PageAsync(
            _dbContext.UserBlocks
                .Where(block => block.BlockerId == blockerId)
                .Join(ActiveUsers, block => block.BlockedId, user => user.Id, (block, user) => new UserRow { User = user, Since = block.CreatedAt }),
            newestFirst: true, page, pageSize);

    // ---------- conteúdo do perfil ----------

    // A junção aplica a restrição de idade apenas ao conteúdo. A contagem abaixo
    // desliga somente esse filtro, conservando o filtro de filmes removidos.
    private IQueryable<ReviewRow> ReviewsOf(Guid userId) =>
        _dbContext.Reviews.AsNoTracking()
            .Where(review => review.UserId == userId)
            .Join(_dbContext.Movies.AsNoTracking(), review => review.MovieId, movie => movie.Id,
                (review, movie) => new ReviewRow
                {
                    Id = review.Id,
                    MovieId = review.MovieId,
                    MovieTitle = movie.Title,
                    PosterUrl = movie.PosterUrl,
                    Rating = review.Rating,
                    Comment = review.Comment,
                    CreatedAt = review.CreatedAt,
                });

    public Task<int> CountReviewsAsync(Guid userId) =>
        _dbContext.Reviews.AsNoTracking()
            .Where(review => review.UserId == userId)
            .Join(_dbContext.Movies.IgnoreQueryFilters([MovieQueryFilters.AgeRating]),
                review => review.MovieId, movie => movie.Id, (review, movie) => review.Id)
            .CountAsync();

    // Listas que aparecem no perfil para os outros: as públicas (a watchlist conta, se for pública)
    public Task<int> CountPublicListsAsync(Guid userId, bool includeLists = true, bool includeWatchlist = true) =>
        _dbContext.Lists.CountAsync(list => list.UserId == userId && list.IsPublic &&
            (list.IsWatchlist ? includeWatchlist : includeLists));

    public Task<int?> CountWatchlistItemsAsync(Guid userId, bool isOwner) =>
        _dbContext.Lists.Where(list => list.UserId == userId && list.IsWatchlist && (isOwner || list.IsPublic))
            .Select(list => (int?)list.Items.Count).SingleOrDefaultAsync();

    public async Task<(List<ProfileReviewRow> Items, int TotalCount)> GetReviewsAsync(Guid userId, int page, int pageSize)
    {
        var reviews = ReviewsOf(userId);
        var totalCount = await reviews.CountAsync();
        var rows = await reviews
            .OrderByDescending(review => review.CreatedAt)
            .ThenBy(review => review.Id)
            .Skip((page - 1) * pageSize)
            .Take(pageSize)
            .ToListAsync();
        var items = rows
            .Select(row => new ProfileReviewRow(
                row.Id, row.MovieId, row.MovieTitle, row.PosterUrl, row.Rating, row.Comment, row.CreatedAt))
            .ToList();
        return (items, totalCount);
    }

    public async Task<(List<CommunityReviewRow> Items, int TotalCount)> GetCommunityReviewsAsync(Guid viewerId, int page, int pageSize)
    {
        var query = from review in _dbContext.Reviews.AsNoTracking()
                    join movie in _dbContext.Movies.AsNoTracking() on review.MovieId equals movie.Id
                    join author in ActiveUsers on review.UserId equals author.Id
                    let followed = _dbContext.UserFollows.Any(follow =>
                        follow.FollowerId == viewerId && follow.FollowingId == author.Id && follow.IsAccepted)
                    where author.Id != viewerId
                        && (author.ReviewsVisibility == ProfileVisibility.Public ||
                            (author.ReviewsVisibility == ProfileVisibility.Private && followed))
                        && !_dbContext.UserBlocks.Any(block =>
                            (block.BlockerId == viewerId && block.BlockedId == author.Id) ||
                            (block.BlockerId == author.Id && block.BlockedId == viewerId))
                    select new CommunityReviewProjection
                    {
                        ReviewId = review.Id,
                        MovieId = movie.Id,
                        MovieTitle = movie.Title,
                        PosterUrl = movie.PosterUrl,
                        Rating = review.Rating,
                        Comment = review.Comment,
                        CreatedAt = review.CreatedAt,
                        Author = author,
                        IsFollowed = followed,
                    };

        var totalCount = await query.CountAsync();
        var rows = await query
            .OrderByDescending(row => row.IsFollowed)
            .ThenByDescending(row => row.CreatedAt)
            .ThenBy(row => row.ReviewId)
            .Skip((page - 1) * pageSize)
            .Take(pageSize)
            .ToListAsync();
        return (rows.Select(row => new CommunityReviewRow(
            new ProfileReviewRow(row.ReviewId, row.MovieId, row.MovieTitle, row.PosterUrl,
                row.Rating, row.Comment, row.CreatedAt), row.Author)).ToList(), totalCount);
    }

    public async Task<(List<CommunityListRow> Items, int TotalCount)> GetCommunityListsAsync(Guid viewerId, int page, int pageSize)
    {
        var visibleLists = from list in _dbContext.Lists.AsNoTracking()
                           join author in ActiveUsers on list.UserId equals author.Id
                           let followed = _dbContext.UserFollows.Any(follow =>
                               follow.FollowerId == viewerId && follow.FollowingId == author.Id && follow.IsAccepted)
                           where author.Id != viewerId && !list.IsWatchlist && list.IsPublic
                               && (author.ListsVisibility == ProfileVisibility.Public ||
                                   (author.ListsVisibility == ProfileVisibility.Private && followed))
                               && !_dbContext.UserBlocks.Any(block =>
                                   (block.BlockerId == viewerId && block.BlockedId == author.Id) ||
                                   (block.BlockerId == author.Id && block.BlockedId == viewerId))
                           select new { ListId = list.Id, AuthorId = author.Id, followed, list.UpdatedAt };

        var totalCount = await visibleLists.CountAsync();
        var pageRows = await visibleLists
            .OrderByDescending(row => row.followed)
            .ThenByDescending(row => row.UpdatedAt)
            .ThenBy(row => row.ListId)
            .Skip((page - 1) * pageSize)
            .Take(pageSize)
            .ToListAsync();
        if (pageRows.Count == 0)
            return ([], totalCount);

        var listIds = pageRows.Select(row => row.ListId).ToList();
        var authorIds = pageRows.Select(row => row.AuthorId).Distinct().ToList();
        var lists = await _dbContext.Lists.AsNoTracking()
            .Where(list => listIds.Contains(list.Id) && list.IsPublic && !list.IsWatchlist &&
                _dbContext.Users.Any(author => author.Id == list.UserId && author.Name != ReservedUserNames.Removed &&
                    (author.ListsVisibility == ProfileVisibility.Public ||
                        (author.ListsVisibility == ProfileVisibility.Private && _dbContext.UserFollows.Any(follow =>
                            follow.FollowerId == viewerId && follow.FollowingId == author.Id && follow.IsAccepted)))) &&
                !_dbContext.UserBlocks.Any(block =>
                    (block.BlockerId == viewerId && block.BlockedId == list.UserId) ||
                    (block.BlockerId == list.UserId && block.BlockedId == viewerId)))
            .Include(list => list.Items.OrderBy(item => item.Position).Take(4))
            .ThenInclude(item => item.Movie)
            .ToListAsync();
        var authors = await ActiveUsers
            .Where(user => authorIds.Contains(user.Id))
            .ToDictionaryAsync(user => user.Id);
        var counts = await _dbContext.ListMovies.AsNoTracking()
            .Where(item => listIds.Contains(item.ListId))
            .GroupBy(item => item.ListId)
            .Select(group => new { ListId = group.Key, Count = group.Count() })
            .ToDictionaryAsync(row => row.ListId, row => row.Count);
        var byListId = lists.ToDictionary(list => list.Id);
        var result = pageRows.Where(row => byListId.ContainsKey(row.ListId)).Select(row => new CommunityListRow(
            byListId[row.ListId], authors[row.AuthorId], counts.GetValueOrDefault(row.ListId))).ToList();
        return (result, totalCount);
    }

    public async Task<(List<ProfileActivityDto> Items, int TotalCount)> GetActivityAsync(
        Guid userId, bool isOwner, bool includeReviews, bool includeLists, bool includeWatchlist, int page, int pageSize)
    {
        // Uma atividade não reabre uma seção ou lista que a pessoa escolheu ocultar.
        var reviews = ReviewsOf(userId).Where(_ => includeReviews).Select(review => new ActivityRow
        {
            Id = review.Id,
            Type = "review",
            CreatedAt = review.CreatedAt,
            MovieId = review.MovieId,
            MovieTitle = review.MovieTitle,
            Rating = review.Rating,
            ListId = null,
            ListTitle = null,
            MovieCount = null,
        });
        var lists = _dbContext.Lists.AsNoTracking()
            .Where(list => list.UserId == userId && (isOwner || list.IsPublic) &&
                (list.IsWatchlist ? includeWatchlist : includeLists))
            .Select(list => new ActivityRow
            {
                Id = list.Id,
                Type = "list",
                CreatedAt = list.CreatedAt,
                MovieId = null,
                MovieTitle = null,
                Rating = null,
                ListId = list.Id,
                ListTitle = list.Title,
                MovieCount = list.Items.Count,
            });
        var activity = reviews.Concat(lists);
        var total = await activity.CountAsync();
        var rows = await activity.OrderByDescending(item => item.CreatedAt)
            .ThenBy(item => item.Type).ThenBy(item => item.Id)
            .Skip((page - 1) * pageSize).Take(pageSize).ToListAsync();
        return (rows.Select(item => new ProfileActivityDto
        {
            Id = $"{item.Type}-{item.Id}", Type = item.Type, CreatedAt = item.CreatedAt,
            MovieId = item.MovieId, MovieTitle = item.MovieTitle, Rating = item.Rating,
            ListId = item.ListId, ListTitle = item.ListTitle, MovieCount = item.MovieCount,
        }).ToList(), total);
    }

    // ---------- apoio ----------

    // Classe com propriedades (e não record posicional): o EF só traduz ordenações sobre membros inicializados assim
    private sealed class UserRow
    {
        public required User User { get; init; }
        public DateTimeOffset Since { get; init; }
    }

    private sealed class ReviewRow
    {
        public Guid Id { get; init; }
        public Guid MovieId { get; init; }
        public required string MovieTitle { get; init; }
        public string? PosterUrl { get; init; }
        public decimal Rating { get; init; }
        public string? Comment { get; init; }
        public DateTimeOffset CreatedAt { get; init; }
    }

    private sealed class CommunityReviewProjection
    {
        public Guid ReviewId { get; init; }
        public Guid MovieId { get; init; }
        public required string MovieTitle { get; init; }
        public string? PosterUrl { get; init; }
        public decimal Rating { get; init; }
        public string? Comment { get; init; }
        public DateTimeOffset CreatedAt { get; init; }
        public required User Author { get; init; }
        public bool IsFollowed { get; init; }
    }

    private sealed class ActivityRow
    {
        public Guid Id { get; init; }
        public required string Type { get; init; }
        public DateTimeOffset CreatedAt { get; init; }
        public Guid? MovieId { get; init; }
        public string? MovieTitle { get; init; }
        public decimal? Rating { get; init; }
        public Guid? ListId { get; init; }
        public string? ListTitle { get; init; }
        public int? MovieCount { get; init; }
    }

    private static async Task<(List<User> Items, int TotalCount)> PageAsync(
        IQueryable<UserRow> rows, bool newestFirst, int page, int pageSize)
    {
        var totalCount = await rows.CountAsync();
        var ordered = newestFirst
            ? rows.OrderByDescending(row => row.Since)
            : rows.OrderBy(row => row.Since);
        var items = await ordered
            .ThenBy(row => row.User.Id)
            .Skip((page - 1) * pageSize)
            .Take(pageSize)
            .Select(row => row.User)
            .ToListAsync();
        return (items, totalCount);
    }

    // % e _ digitados pela pessoa valem como texto, não como curinga
    private static string EscapeLike(string text) =>
        text.Replace("\\", "\\\\").Replace("%", "\\%").Replace("_", "\\_");
}
