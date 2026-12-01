using MoviesArchive.Domain.Models.Social;
using MoviesArchive.Domain.Models.Users;
using MoviesArchive.Domain.Models.Social.Dtos;
using MoviesArchive.Domain.Models.Lists;

namespace MoviesArchive.Domain.Interfaces;

// Seguidores, pedidos para seguir, bloqueios e privacidade do perfil.
// Contas anonimizadas ("Usuário removido") nunca aparecem nas listas.
public interface ISocialRepository
{
    Task<User?> GetActiveUserAsync(Guid userId);
    Task<bool> SetPrivacyAsync(Guid userId, bool isPrivate);

    // Busca por nome de usuário, sem quem busca e sem quem tem bloqueio com ele
    Task<(List<User> Items, int TotalCount)> SearchAsync(Guid viewerId, string query, int page, int pageSize);

    // ---- seguir
    Task<UserFollow?> GetFollowAsync(Guid followerId, Guid followingId);
    // Relê a privacidade sob bloqueio do perfil; false indica que a relação já existia.
    Task<bool> AddFollowAsync(UserFollow follow);
    Task<bool> RemoveFollowAsync(Guid followerId, Guid followingId);
    Task<bool> AcceptFollowAsync(Guid followerId, Guid followingId);

    // Perfil que ficou público: os pedidos pendentes viram seguidores. Devolve quem foi aceito.
    Task<List<Guid>> AcceptAllPendingAsync(Guid followingId);

    Task<int> CountFollowersAsync(Guid userId);
    Task<int> CountFollowingAsync(Guid userId);
    Task<(List<User> Items, int TotalCount)> GetFollowersAsync(Guid userId, IReadOnlyCollection<Guid> hidden, int page, int pageSize);
    Task<(List<User> Items, int TotalCount)> GetFollowingAsync(Guid userId, IReadOnlyCollection<Guid> hidden, int page, int pageSize);
    Task<(List<User> Items, int TotalCount)> GetPendingRequestsAsync(Guid userId, int page, int pageSize);

    // Relação de quem vê com várias pessoas de uma vez (para montar as listas)
    Task<List<UserFollow>> GetFollowsBetweenAsync(Guid viewerId, IReadOnlyCollection<Guid> others);

    // ---- bloqueio
    Task<bool> HasBlockedAsync(Guid blockerId, Guid blockedId);
    Task<bool> IsBlockedEitherWayAsync(Guid userId, Guid otherId);

    // Todo mundo que bloqueou o usuário ou foi bloqueado por ele
    Task<HashSet<Guid>> GetBlockRelatedIdsAsync(Guid userId);

    // Grava o bloqueio e desfaz as relações de seguir nos dois sentidos (pedidos também)
    Task BlockAsync(Guid blockerId, Guid blockedId);
    Task<bool> UnblockAsync(Guid blockerId, Guid blockedId);
    Task<(List<User> Items, int TotalCount)> GetBlockedAsync(Guid blockerId, int page, int pageSize);

    // ---- conteúdo do perfil
    Task<int> CountReviewsAsync(Guid userId);
    Task<int> CountPublicListsAsync(Guid userId, bool includeLists = true, bool includeWatchlist = true);
    Task<int?> CountWatchlistItemsAsync(Guid userId, bool isOwner);
    Task<(List<ProfileReviewRow> Items, int TotalCount)> GetReviewsAsync(Guid userId, int page, int pageSize);
    Task<(List<CommunityReviewRow> Items, int TotalCount)> GetCommunityReviewsAsync(Guid viewerId, int page, int pageSize);
    Task<(List<CommunityListRow> Items, int TotalCount)> GetCommunityListsAsync(Guid viewerId, int page, int pageSize);
    Task<(List<ProfileActivityDto> Items, int TotalCount)> GetActivityAsync(
        Guid userId, bool isOwner, bool includeReviews, bool includeLists, bool includeWatchlist, int page, int pageSize);
}

public record ProfileReviewRow(
    Guid Id, Guid MovieId, string MovieTitle, string? PosterUrl, decimal Rating, string? Comment, DateTimeOffset CreatedAt);

public record CommunityReviewRow(ProfileReviewRow Review, User Author);
public record CommunityListRow(MovieList List, User Author, int ItemCount);
