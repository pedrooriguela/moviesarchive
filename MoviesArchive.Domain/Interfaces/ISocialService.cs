using MoviesArchive.Domain.Models.Movies.Dtos;
using MoviesArchive.Domain.Models.Social.Dtos;

namespace MoviesArchive.Domain.Interfaces;

public interface ISocialService
{
    Task<PagedResponseDto<UserSummaryDto>> SearchAsync(Guid viewerId, string? query, int page, int pageSize);
    Task<UserProfileDto> GetProfileAsync(Guid viewerId, Guid userId);
    Task<PagedResponseDto<ProfileReviewDto>> GetReviewsAsync(Guid viewerId, Guid userId, int page, int pageSize);
    Task<PagedResponseDto<ProfileActivityDto>> GetActivityAsync(Guid viewerId, Guid userId, int page, int pageSize);
    Task<PagedResponseDto<CommunityReviewDto>> GetCommunityReviewsAsync(Guid viewerId, int page, int pageSize);
    Task<PagedResponseDto<CommunityListDto>> GetCommunityListsAsync(Guid viewerId, int page, int pageSize);
    Task<PagedResponseDto<UserSummaryDto>> GetFollowersAsync(Guid viewerId, Guid userId, int page, int pageSize);
    Task<PagedResponseDto<UserSummaryDto>> GetFollowingAsync(Guid viewerId, Guid userId, int page, int pageSize);

    Task<FollowStateDto> FollowAsync(Guid viewerId, Guid userId);
    Task<FollowStateDto> UnfollowAsync(Guid viewerId, Guid userId);

    // Tira alguém da lista de seguidores de quem pede
    Task<FollowStateDto> RemoveFollowerAsync(Guid viewerId, Guid followerId);

    Task<PagedResponseDto<UserSummaryDto>> GetFollowRequestsAsync(Guid viewerId, int page, int pageSize);
    Task<FollowStateDto> AcceptFollowRequestAsync(Guid viewerId, Guid followerId);
    Task<FollowStateDto> DeclineFollowRequestAsync(Guid viewerId, Guid followerId);

    Task<FollowStateDto> BlockAsync(Guid viewerId, Guid userId);
    Task<FollowStateDto> UnblockAsync(Guid viewerId, Guid userId);
    Task<PagedResponseDto<UserSummaryDto>> GetBlockedAsync(Guid viewerId, int page, int pageSize);

    Task SetPrivacyAsync(Guid viewerId, bool isPrivate);
    Task ProcessPublicProfileAsync(Guid viewerId);

    // Validação comum entre áreas. Cada seção ainda deve aplicar sua própria visibilidade.
    Task<bool> CanViewContentAsync(Guid ownerId, Guid viewerId);
}
