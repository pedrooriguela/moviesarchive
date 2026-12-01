using MoviesArchive.Infra.Database;
using MoviesArchive.Domain.Interfaces;
using MoviesArchive.Domain.Models.Lists;
using MoviesArchive.Domain.Models.Users;
using Microsoft.EntityFrameworkCore;

namespace MoviesArchive.Infra.Repositories;

public class MovieListRepository : IMovieListRepository
{
    private readonly MoviesArchiveDbContext _dbContext;
    public MovieListRepository(
        MoviesArchiveDbContext dbContext)
    {
        _dbContext = dbContext;
    }

    public async Task AddAsync(MovieList list)
    {
        await _dbContext.AddAsync(list);
        await _dbContext.SaveChangesAsync();
    }

    public async Task UpdateAsync(MovieList list)
    {
        list.UpdatedAt = DateTimeOffset.UtcNow;
        if (_dbContext.Entry(list).State == EntityState.Detached)
            _dbContext.Update(list);

        await _dbContext.SaveChangesAsync();
    }

    public async Task DeleteAsync(MovieList list)
    {
        _dbContext.Remove(list);
        await _dbContext.SaveChangesAsync();
    }

    // Sem filtro de visibilidade: usar apenas em operações do dono da lista
    public async Task<MovieList?> GetByIdAsync(Guid id)
    {
        return await ListsWithItems()
            .FirstOrDefaultAsync(list => list.Id == id);
    }

    public async Task<MovieList?> GetVisibleByIdAsync(Guid id, Guid requesterId)
    {
        return await VisibleTo(requesterId)
            .FirstOrDefaultAsync(list => list.Id == id);
    }

    public async Task<List<MovieList>> GetVisibleByUserIdAsync(Guid ownerId, Guid requesterId)
    {
        // A watchlist vem sempre primeiro; as outras, da mais nova para a mais antiga
        return await VisibleTo(requesterId)
            .Where(list => list.UserId == ownerId)
            .OrderByDescending(list => list.IsWatchlist)
            .ThenByDescending(list => list.CreatedAt)
            .ToListAsync();
    }

    public async Task<MovieList> GetOrCreateWatchlistAsync(Guid userId)
    {
        var existing = await ListsWithItems()
            .FirstOrDefaultAsync(list => list.UserId == userId && list.IsWatchlist);
        if (existing != null)
            return existing;

        var watchlist = MovieList.Builder.CreateWatchlist(userId);
        try
        {
            await AddAsync(watchlist);
            return watchlist;
        }
        catch (DbUpdateException)
        {
            // Outra requisição criou a watchlist ao mesmo tempo (índice único por usuário): usa a dela
            _dbContext.Entry(watchlist).State = EntityState.Detached;
            return await ListsWithItems()
                .FirstAsync(list => list.UserId == userId && list.IsWatchlist);
        }
    }

    public async Task<bool> TitleExistsAsync(Guid userId, string title, Guid? ignoredListId = null)
    {
        return await _dbContext.Lists.AnyAsync(list =>
            list.UserId == userId &&
            list.Title == title &&
            (ignoredListId == null || list.Id != ignoredListId));
    }

    public async Task<bool> MovieExistsAsync(Guid movieId)
    {
        return await _dbContext.Movies.AnyAsync(movie => movie.Id == movieId);
    }

    public async Task AddItemAsync(ListMovie item)
    {
        await TouchListAsync(item.ListId);
        await _dbContext.ListMovies.AddAsync(item);
        await _dbContext.SaveChangesAsync();
    }

    public async Task RemoveItemAsync(ListMovie item)
    {
        await TouchListAsync(item.ListId);
        _dbContext.ListMovies.Remove(item);
        await _dbContext.SaveChangesAsync();
    }

    private IQueryable<MovieList> ListsWithItems() =>
        _dbContext.Lists
            .Include(list => list.Items.OrderBy(item => item.Position))
            .ThenInclude(item => item.Movie);

    private async Task TouchListAsync(Guid listId)
    {
        var updatedAt = DateTimeOffset.UtcNow;
        var trackedList = _dbContext.Lists.Local.FirstOrDefault(list => list.Id == listId);
        if (trackedList != null)
        {
            trackedList.UpdatedAt = updatedAt;
            return;
        }

        await _dbContext.Lists
            .Where(list => list.Id == listId)
            .ExecuteUpdateAsync(set => set.SetProperty(list => list.UpdatedAt, updatedAt));
    }

    // As duas permissões são necessárias: lista individual pública e seção autorizada.
    // O dono continua vendo todas; bloqueios escondem também URLs diretas da lista.
    private IQueryable<MovieList> VisibleTo(Guid requesterId) =>
        ListsWithItems()
            .Where(list => requesterId != Guid.Empty && (list.UserId == requesterId ||
                (list.IsPublic && _dbContext.Users.Any(user => user.Id == list.UserId &&
                    user.Name != ReservedUserNames.Removed &&
                    ((list.IsWatchlist ? user.WatchlistVisibility : user.ListsVisibility) == ProfileVisibility.Public ||
                        ((list.IsWatchlist ? user.WatchlistVisibility : user.ListsVisibility) == ProfileVisibility.Private &&
                            _dbContext.UserFollows.Any(follow => follow.FollowerId == requesterId &&
                                follow.FollowingId == user.Id && follow.IsAccepted)))) &&
                    !_dbContext.UserBlocks.Any(block =>
                        (block.BlockerId == requesterId && block.BlockedId == list.UserId) ||
                        (block.BlockerId == list.UserId && block.BlockedId == requesterId)))));
}
