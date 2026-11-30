using MoviesArchive.Domain.Models.Reviews;

namespace MoviesArchive.Domain.Interfaces;

public interface IReviewRepository
{
    Task<Review?> GetByUserAndMovieAsync(Guid userId, Guid movieId);
    // hiddenAuthorIds: autores que quem vê não deve ver (bloqueio nos dois sentidos)
    Task<(List<ReviewWithAuthor> Items, int TotalCount)> GetByMovieAsync(
        Guid movieId, int page, int pageSize, IReadOnlyCollection<Guid> hiddenAuthorIds);
    Task<Dictionary<decimal, int>> CountByRatingAsync(Guid movieId);
    Task AddAsync(Review review);
    Task UpdateAsync(Review review);
    Task DeleteAsync(Review review);
}
