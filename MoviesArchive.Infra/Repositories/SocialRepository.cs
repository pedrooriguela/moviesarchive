using Microsoft.EntityFrameworkCore;
using MoviesArchive.Domain.Interfaces;
using MoviesArchive.Domain.Models.Social;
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

    public async Task<bool> SetPrivacyAsync(Guid userId, bool isPrivate) =>
        await _dbContext.Users
            .Where(user => user.Id == userId)
            .ExecuteUpdateAsync(set => set.SetProperty(user => user.IsPrivate, isPrivate)) > 0;

    public async Task<(List<User> Items, int TotalCount)> SearchAsync(Guid viewerId, string query, int page, int pageSize)
    {
        var pattern = $"%{EscapeLike(query)}%";
        var prefix = $"{EscapeLike(query)}%";

        var users = ActiveUsers
            .Where(user => user.Id != viewerId)
            .Where(user => EF.Functions.ILike(user.Name, pattern, "\\"))
            .Where(user => !_dbContext.UserBlocks.Any(block =>
                (block.BlockerId == viewerId && block.BlockedId == user.Id) ||
                (block.BlockerId == user.Id && block.BlockedId == viewerId)));

        var totalCount = await users.CountAsync();
        // Quem começa com o texto buscado vem antes; depois, ordem alfabética
        var items = await users
            .OrderByDescending(user => EF.Functions.ILike(user.Name, prefix, "\\"))
            .ThenBy(user => user.Name)
            .ThenBy(user => user.Id)
            .Skip((page - 1) * pageSize)
            .Take(pageSize)
            .ToListAsync();

        return (items, totalCount);
    }

    // ---------- seguir ----------

    public Task<UserFollow?> GetFollowAsync(Guid followerId, Guid followingId) =>
        _dbContext.UserFollows.AsNoTracking()
            .FirstOrDefaultAsync(follow => follow.FollowerId == followerId && follow.FollowingId == followingId);

    public async Task AddFollowAsync(UserFollow follow)
    {
        await _dbContext.UserFollows.AddAsync(follow);
        await _dbContext.SaveChangesAsync();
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
        var pending = await _dbContext.UserFollows.AsNoTracking()
            .Where(follow => follow.FollowingId == followingId && !follow.IsAccepted)
            .Select(follow => follow.FollowerId)
            .ToListAsync();
        if (pending.Count == 0)
            return pending;

        await _dbContext.UserFollows
            .Where(follow => follow.FollowingId == followingId && pending.Contains(follow.FollowerId))
            .ExecuteUpdateAsync(set => set.SetProperty(follow => follow.IsAccepted, true));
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

    // A junção com Movies aplica o filtro de classificação indicativa de quem vê:
    // um menor não vê (nem conta) avaliações de filmes acima da idade dele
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
        ReviewsOf(userId).CountAsync();

    // Listas que aparecem no perfil para os outros: as públicas (a watchlist conta, se for pública)
    public Task<int> CountPublicListsAsync(Guid userId) =>
        _dbContext.Lists.CountAsync(list => list.UserId == userId && list.IsPublic);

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
