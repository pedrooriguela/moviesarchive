using Microsoft.Extensions.Logging;
using MoviesArchive.Domain.Exceptions;
using MoviesArchive.Domain.Interfaces;
using MoviesArchive.Domain.Models.Movies.Dtos;
using MoviesArchive.Domain.Models.Notifications;
using MoviesArchive.Domain.Models.Social;
using MoviesArchive.Domain.Models.Social.Dtos;
using MoviesArchive.Domain.Models.Users;

namespace MoviesArchive.Infra.Services;

// O perfil geral determina se seguir é imediato ou exige aprovação.
// Cada seção determina seu próprio público, sem reabrir conteúdo Particular.
// - bloqueio vale para os dois lados: quem bloqueou e quem foi bloqueado deixam de se seguir, não se
//   encontram na busca e não veem as avaliações e respostas um do outro. Para quem foi bloqueado,
//   o perfil de quem bloqueou simplesmente não existe.
// - contas anonimizadas ("Usuário removido") não aparecem na comunidade
public class SocialService : ISocialService
{
    private const int MaxPageSize = 50;
    private const int MaxQueryLength = 50;

    private readonly ISocialRepository _social;
    private readonly IReviewInteractionRepository _interactions;
    private readonly INotificationRepository _notifications;
    private readonly ILogger<SocialService> _logger;

    public SocialService(
        ISocialRepository social,
        IReviewInteractionRepository interactions,
        INotificationRepository notifications,
        ILogger<SocialService> logger)
    {
        _social = social;
        _interactions = interactions;
        _notifications = notifications;
        _logger = logger;
    }

    // ---------- busca e perfil ----------

    public async Task<PagedResponseDto<UserSummaryDto>> SearchAsync(Guid viewerId, string? query, int page, int pageSize)
    {
        (page, pageSize) = Paging(page, pageSize);
        var text = query?.Trim() ?? string.Empty;
        if (text.Length > MaxQueryLength)
            text = text[..MaxQueryLength];

        var (users, total) = await _social.SearchAsync(viewerId, text, page, pageSize);
        return Paged(await SummariesAsync(viewerId, users), total, page, pageSize);
    }

    public async Task<UserProfileDto> GetProfileAsync(Guid viewerId, Guid userId)
    {
        var user = await GetVisibleUserAsync(viewerId, userId);
        var isMe = user.Id == viewerId;

        var outgoing = isMe ? null : await _social.GetFollowAsync(viewerId, userId);
        var incoming = isMe ? null : await _social.GetFollowAsync(userId, viewerId);
        var blockedByMe = !isMe && await _social.HasBlockedAsync(viewerId, userId);
        var approved = outgoing?.IsAccepted == true;
        bool CanSee(string visibility) => !blockedByMe && ProfileVisibility.CanView(visibility, isMe, approved);
        bool CanCount(string visibility) => !blockedByMe && (isMe || visibility != ProfileVisibility.Particular);

        return new UserProfileDto
        {
            Id = user.Id,
            Name = user.Name,
            DisplayName = user.DisplayName ?? user.Name,
            Bio = CanSee(user.BioVisibility) ? user.Bio : null,
            PhotoUrl = CanSee(user.PhotoVisibility) ? PhotoUrl(user) : null,
            CoverUrl = CanSee(user.CoverVisibility) && user.CoverData != null ? $"/api/users/{user.Id}/cover" : null,
            AvatarBackgroundColor = user.AvatarBackgroundColor,
            CoverPositionX = user.CoverPositionX,
            CoverPositionY = user.CoverPositionY,
            FavoriteGenres = CanSee(user.GenresVisibility) ? user.FavoriteGenres : [],
            Birthday = CanSee(user.BirthdayVisibility)
                ? user.BirthDate?.ToString("dd/MM", System.Globalization.CultureInfo.InvariantCulture) : null,
            JoinedAt = CanSee(user.ConnectionsVisibility) ? user.CreatedAt : null,
            ProfileAccentColor = user.ProfileAccentColor,
            ShowListCovers = user.ShowListCovers,
            ShowWatchlistPreview = user.ShowWatchlistPreview,
            IsPrivate = user.IsPrivate,
            IsMe = isMe,
            FollowStatus = StatusOf(outgoing),
            FollowsMe = incoming?.IsAccepted == true,
            HasRequestedToFollowMe = incoming is { IsAccepted: false },
            BlockedByMe = blockedByMe,
            CanViewContent = !blockedByMe,
            SectionAccess = new Dictionary<string, string>
            {
                ["reviews"] = SectionAccess(user.ReviewsVisibility, isMe, approved, blockedByMe),
                ["lists"] = SectionAccess(user.ListsVisibility, isMe, approved, blockedByMe),
                ["watchlist"] = SectionAccess(user.WatchlistVisibility, isMe, approved, blockedByMe),
                ["connections"] = SectionAccess(user.ConnectionsVisibility, isMe, approved, blockedByMe),
                ["activity"] = SectionAccess(user.ActivityVisibility, isMe, approved, blockedByMe),
            },
            FollowersCount = CanCount(user.ConnectionsVisibility) ? await _social.CountFollowersAsync(userId) : null,
            FollowingCount = CanCount(user.ConnectionsVisibility) ? await _social.CountFollowingAsync(userId) : null,
            ReviewCount = CanCount(user.ReviewsVisibility) ? await _social.CountReviewsAsync(userId) : null,
            ListCount = CanCount(user.ListsVisibility)
                ? await _social.CountPublicListsAsync(userId, includeWatchlist: CanCount(user.WatchlistVisibility)) : null,
            WatchlistCount = CanCount(user.WatchlistVisibility) ? await _social.CountWatchlistItemsAsync(userId, isMe) : null,
        };
    }

    public async Task<PagedResponseDto<ProfileReviewDto>> GetReviewsAsync(Guid viewerId, Guid userId, int page, int pageSize)
    {
        (page, pageSize) = Paging(page, pageSize);
        var context = await GetContentContextAsync(viewerId, userId);
        if (!EnsureSectionAccess(context.User.ReviewsVisibility, context.IsOwner, context.Approved))
            return Paged(new List<ProfileReviewDto>(), 0, page, pageSize);

        var (rows, total) = await _social.GetReviewsAsync(userId, page, pageSize);
        var engagement = await _interactions.GetReviewEngagementAsync(rows.Select(row => row.Id).ToList(), viewerId);

        var items = rows.Select(row =>
        {
            var stats = engagement.GetValueOrDefault(row.Id);
            return new ProfileReviewDto
            {
                Id = row.Id,
                MovieId = row.MovieId,
                MovieTitle = row.MovieTitle,
                PosterUrl = row.PosterUrl,
                Rating = row.Rating,
                Comment = row.Comment,
                CreatedAt = row.CreatedAt,
                LikeCount = stats?.LikeCount ?? 0,
                ReplyCount = stats?.ReplyCount ?? 0,
            };
        }).ToList();

        return Paged(items, total, page, pageSize);
    }

    public async Task<PagedResponseDto<CommunityReviewDto>> GetCommunityReviewsAsync(Guid viewerId, int page, int pageSize)
    {
        (page, pageSize) = Paging(page, pageSize);
        var (rows, total) = await _social.GetCommunityReviewsAsync(viewerId, page, pageSize);
        var engagement = await _interactions.GetReviewEngagementAsync(rows.Select(row => row.Review.Id).ToList(), viewerId);
        var authors = await SummariesAsync(viewerId, rows.Select(row => row.Author).ToList());
        var authorById = authors.ToDictionary(author => author.Id);
        var items = rows.Select(row =>
        {
            var stats = engagement.GetValueOrDefault(row.Review.Id);
            return new CommunityReviewDto
            {
                Review = new ProfileReviewDto
                {
                    Id = row.Review.Id,
                    MovieId = row.Review.MovieId,
                    MovieTitle = row.Review.MovieTitle,
                    PosterUrl = row.Review.PosterUrl,
                    Rating = row.Review.Rating,
                    Comment = row.Review.Comment,
                    CreatedAt = row.Review.CreatedAt,
                    LikeCount = stats?.LikeCount ?? 0,
                    ReplyCount = stats?.ReplyCount ?? 0,
                },
                Author = authorById[row.Author.Id],
            };
        }).ToList();
        return Paged(items, total, page, pageSize);
    }

    public async Task<PagedResponseDto<CommunityListDto>> GetCommunityListsAsync(Guid viewerId, int page, int pageSize)
    {
        (page, pageSize) = Paging(page, pageSize);
        var (rows, total) = await _social.GetCommunityListsAsync(viewerId, page, pageSize);
        var authors = await SummariesAsync(viewerId, rows.Select(row => row.Author).ToList());
        var authorById = authors.ToDictionary(author => author.Id);
        var items = rows.Select(row => new CommunityListDto
        {
            Id = row.List.Id,
            Title = row.List.Title,
            Description = row.List.Description,
            CreatedAt = row.List.CreatedAt,
            UpdatedAt = row.List.UpdatedAt,
            ItemCount = row.ItemCount,
            PreviewItems = row.List.Items.OrderBy(item => item.Position).Take(4).Select(item => new MoviesArchive.Domain.Models.Lists.Dtos.ListItemResponseDto
            {
                MovieId = item.MovieId,
                MovieTitle = item.Movie?.Title ?? string.Empty,
                Position = item.Position,
                AddedAt = item.AddedAt,
                PosterUrl = item.Movie?.PosterUrl,
                ReleaseDate = item.Movie?.ReleaseDate,
            }).ToList(),
            Author = authorById[row.Author.Id],
        }).ToList();
        return Paged(items, total, page, pageSize);
    }

    public Task<PagedResponseDto<UserSummaryDto>> GetFollowersAsync(Guid viewerId, Guid userId, int page, int pageSize) =>
        PeopleOfProfileAsync(viewerId, userId, page, pageSize, _social.GetFollowersAsync);

    public Task<PagedResponseDto<UserSummaryDto>> GetFollowingAsync(Guid viewerId, Guid userId, int page, int pageSize) =>
        PeopleOfProfileAsync(viewerId, userId, page, pageSize, _social.GetFollowingAsync);

    public async Task<PagedResponseDto<ProfileActivityDto>> GetActivityAsync(Guid viewerId, Guid userId, int page, int pageSize)
    {
        (page, pageSize) = Paging(page, pageSize);
        var context = await GetContentContextAsync(viewerId, userId);
        if (!EnsureSectionAccess(context.User.ActivityVisibility, context.IsOwner, context.Approved))
            return Paged(new List<ProfileActivityDto>(), 0, page, pageSize);
        bool CanSee(string visibility) => ProfileVisibility.CanView(visibility, context.IsOwner, context.Approved);
        var (items, total) = await _social.GetActivityAsync(userId, context.IsOwner,
            CanSee(context.User.ReviewsVisibility), CanSee(context.User.ListsVisibility),
            CanSee(context.User.WatchlistVisibility), page, pageSize);
        return Paged(items, total, page, pageSize);
    }

    public async Task<bool> CanViewContentAsync(Guid ownerId, Guid viewerId)
    {
        var owner = await _social.GetActiveUserAsync(ownerId);
        return owner != null && (ownerId == viewerId || !await _social.IsBlockedEitherWayAsync(viewerId, ownerId));
    }

    // ---------- seguir ----------

    public async Task<FollowStateDto> FollowAsync(Guid viewerId, Guid userId)
    {
        if (viewerId == userId)
            throw Conflict("self-follow", "Você não pode seguir a si mesmo.");

        var user = await GetVisibleUserAsync(viewerId, userId);
        if (await _social.HasBlockedAsync(viewerId, userId))
            throw Conflict("blocked-by-me", $"Você bloqueou {user.Name}. Desbloqueie para seguir.");

        // Já segue ou já pediu: nada muda (clicar duas vezes não duplica nem reenvia o aviso)
        if (await _social.GetFollowAsync(viewerId, userId) == null)
        {
            var follow = new UserFollow(viewerId, userId, !user.IsPrivate);
            if (await _social.AddFollowAsync(follow))
                await NotifyAsync(userId, viewerId, follow.IsAccepted ? NotificationType.NewFollower : NotificationType.FollowRequested);
        }

        return await StateAsync(viewerId, userId);
    }

    // Deixa de seguir ou cancela o pedido
    public async Task<FollowStateDto> UnfollowAsync(Guid viewerId, Guid userId)
    {
        await GetVisibleUserAsync(viewerId, userId);

        if (await _social.RemoveFollowAsync(viewerId, userId))
            await RunNotificationAsync(() => _notifications.DeleteFollowAsync(viewerId, userId));

        return await StateAsync(viewerId, userId);
    }

    public async Task<FollowStateDto> RemoveFollowerAsync(Guid viewerId, Guid followerId)
    {
        var follow = await _social.GetFollowAsync(followerId, viewerId);
        if (follow is not { IsAccepted: true })
            throw NotFound("follower-not-found", "Essa pessoa não segue você.");

        await _social.RemoveFollowAsync(followerId, viewerId);
        await RunNotificationAsync(() => _notifications.DeleteFollowAsync(followerId, viewerId));
        return await StateAsync(viewerId, followerId);
    }

    public async Task<PagedResponseDto<UserSummaryDto>> GetFollowRequestsAsync(Guid viewerId, int page, int pageSize)
    {
        (page, pageSize) = Paging(page, pageSize);
        var (users, total) = await _social.GetPendingRequestsAsync(viewerId, page, pageSize);
        return Paged(await SummariesAsync(viewerId, users), total, page, pageSize);
    }

    public async Task<FollowStateDto> AcceptFollowRequestAsync(Guid viewerId, Guid followerId)
    {
        if (!await _social.AcceptFollowAsync(followerId, viewerId))
            throw RequestNotFound();

        await RunNotificationAsync(() => _notifications.MarkFollowRequestReadAsync(viewerId, followerId));
        await NotifyAsync(followerId, viewerId, NotificationType.FollowAccepted);
        return await StateAsync(viewerId, followerId);
    }

    public async Task<FollowStateDto> DeclineFollowRequestAsync(Guid viewerId, Guid followerId)
    {
        var follow = await _social.GetFollowAsync(followerId, viewerId);
        if (follow is not { IsAccepted: false })
            throw RequestNotFound();

        await _social.RemoveFollowAsync(followerId, viewerId);
        // Quem pediu não é avisado da recusa; o aviso do pedido some do sino de quem recusou
        await RunNotificationAsync(() => _notifications.DeleteFollowAsync(followerId, viewerId));
        return await StateAsync(viewerId, followerId);
    }

    // ---------- bloqueio ----------

    public async Task<FollowStateDto> BlockAsync(Guid viewerId, Guid userId)
    {
        if (viewerId == userId)
            throw Conflict("self-block", "Você não pode bloquear a si mesmo.");

        // Também dá para bloquear quem já bloqueou você: o bloqueio vale mesmo se ela desbloquear depois
        if (await _social.GetActiveUserAsync(userId) == null)
            throw UserNotFound();

        await _social.BlockAsync(viewerId, userId);
        await RunNotificationAsync(() => _notifications.DeleteBetweenAsync(viewerId, userId));
        return await StateAsync(viewerId, userId);
    }

    public async Task<FollowStateDto> UnblockAsync(Guid viewerId, Guid userId)
    {
        await _social.UnblockAsync(viewerId, userId);
        return await StateAsync(viewerId, userId);
    }

    public async Task<PagedResponseDto<UserSummaryDto>> GetBlockedAsync(Guid viewerId, int page, int pageSize)
    {
        (page, pageSize) = Paging(page, pageSize);
        var (users, total) = await _social.GetBlockedAsync(viewerId, page, pageSize);
        // Bloqueados não têm relação de seguir com quem bloqueou
        var items = users.Select(user => Summary(user, FollowStatus.None, followsMe: false, canSeePhoto: false)).ToList();
        return Paged(items, total, page, pageSize);
    }

    // ---------- privacidade ----------

    public async Task SetPrivacyAsync(Guid viewerId, bool isPrivate)
    {
        if (!await _social.SetPrivacyAsync(viewerId, isPrivate))
            throw UserNotFound();

        await ProcessPublicProfileAsync(viewerId);
    }

    public async Task ProcessPublicProfileAsync(Guid viewerId)
    {
        var user = await _social.GetActiveUserAsync(viewerId);
        if (user == null) throw UserNotFound();
        if (user.IsPrivate) return;

        // Perfil público não tem pedidos: quem estava esperando passa a seguir e é avisado
        var accepted = await _social.AcceptAllPendingAsync(viewerId);
        foreach (var followerId in accepted)
        {
            await RunNotificationAsync(() => _notifications.MarkFollowRequestReadAsync(viewerId, followerId));
            await NotifyAsync(followerId, viewerId, NotificationType.FollowAccepted);
        }
    }

    // ---------- apoio ----------

    // Perfil inexistente, anonimizado ou de quem bloqueou quem vê: as três respostas são iguais
    private async Task<User> GetVisibleUserAsync(Guid viewerId, Guid userId)
    {
        var user = await _social.GetActiveUserAsync(userId);
        if (user == null)
            throw UserNotFound();
        if (userId != viewerId && await _social.HasBlockedAsync(userId, viewerId))
            throw UserNotFound();
        return user;
    }

    private async Task<(User User, bool IsOwner, bool Approved)> GetContentContextAsync(Guid viewerId, Guid userId)
    {
        var user = await GetVisibleUserAsync(viewerId, userId);
        if (userId == viewerId)
            return (user, true, true);

        if (await _social.HasBlockedAsync(viewerId, userId))
            throw Forbidden("blocked-by-me", $"Você bloqueou {user.Name}.");
        return (user, false, (await _social.GetFollowAsync(viewerId, userId))?.IsAccepted == true);
    }

    private static string SectionAccess(string visibility, bool isOwner, bool approved, bool blocked) =>
        blocked ? "empty" : ProfileVisibility.Access(visibility, isOwner, approved);

    // Particular se comporta como vazio; Privado não aprovado conserva a mensagem da aba.
    private static bool EnsureSectionAccess(string visibility, bool isOwner, bool approved)
    {
        if (ProfileVisibility.CanView(visibility, isOwner, approved)) return true;
        if (visibility == ProfileVisibility.Private)
            throw Forbidden("private-section", "Conteúdo Privado");
        return false;
    }

    private async Task<PagedResponseDto<UserSummaryDto>> PeopleOfProfileAsync(
        Guid viewerId, Guid userId, int page, int pageSize,
        Func<Guid, IReadOnlyCollection<Guid>, int, int, Task<(List<User> Items, int TotalCount)>> load)
    {
        (page, pageSize) = Paging(page, pageSize);
        var context = await GetContentContextAsync(viewerId, userId);
        if (!EnsureSectionAccess(context.User.ConnectionsVisibility, context.IsOwner, context.Approved))
            return Paged(new List<UserSummaryDto>(), 0, page, pageSize);

        // Quem tem bloqueio com quem vê não aparece nas listas dele
        var hidden = await _social.GetBlockRelatedIdsAsync(viewerId);
        var (users, total) = await load(userId, hidden, page, pageSize);
        return Paged(await SummariesAsync(viewerId, users), total, page, pageSize);
    }

    private async Task<List<UserSummaryDto>> SummariesAsync(Guid viewerId, List<User> users)
    {
        var follows = await _social.GetFollowsBetweenAsync(viewerId, users.Select(user => user.Id).ToList());
        return users.Select(user =>
        {
            var outgoing = follows.FirstOrDefault(follow => follow.FollowerId == viewerId && follow.FollowingId == user.Id);
            var incoming = follows.FirstOrDefault(follow => follow.FollowerId == user.Id && follow.FollowingId == viewerId);
            return Summary(user, user.Id == viewerId ? FollowStatus.None : StatusOf(outgoing), incoming?.IsAccepted == true,
                ProfileVisibility.CanView(user.PhotoVisibility, user.Id == viewerId, outgoing?.IsAccepted == true));
        }).ToList();
    }

    private static UserSummaryDto Summary(User user, FollowStatus status, bool followsMe, bool canSeePhoto) => new()
    {
        Id = user.Id,
        Name = user.Name,
        DisplayName = user.DisplayName ?? user.Name,
        PhotoUrl = canSeePhoto ? PhotoUrl(user) : null,
        AvatarBackgroundColor = user.AvatarBackgroundColor,
        IsPrivate = user.IsPrivate,
        FollowStatus = status,
        FollowsMe = followsMe,
    };

    private async Task<FollowStateDto> StateAsync(Guid viewerId, Guid userId)
    {
        var outgoing = await _social.GetFollowAsync(viewerId, userId);
        var incoming = await _social.GetFollowAsync(userId, viewerId);
        var user = await _social.GetActiveUserAsync(userId);
        var blockedEitherWay = await _social.IsBlockedEitherWayAsync(viewerId, userId);
        return new FollowStateDto
        {
            FollowStatus = StatusOf(outgoing),
            FollowsMe = incoming?.IsAccepted == true,
            BlockedByMe = await _social.HasBlockedAsync(viewerId, userId),
            FollowersCount = user != null && !blockedEitherWay &&
                (userId == viewerId || user.ConnectionsVisibility != ProfileVisibility.Particular)
                ? await _social.CountFollowersAsync(userId) : null,
        };
    }

    private static FollowStatus StatusOf(UserFollow? follow) => follow switch
    {
        null => FollowStatus.None,
        { IsAccepted: true } => FollowStatus.Following,
        _ => FollowStatus.Requested,
    };

    // Mesma rota usada pelo UserController
    private static string? PhotoUrl(User user) =>
        user.PhotoData != null ? $"/api/users/{user.Id}/photo" : null;

    private static (int Page, int PageSize) Paging(int page, int pageSize) =>
        (Math.Max(1, page), Math.Clamp(pageSize, 1, MaxPageSize));

    private static PagedResponseDto<T> Paged<T>(List<T> items, int total, int page, int pageSize) => new()
    {
        Items = items,
        Page = page,
        PageSize = pageSize,
        TotalCount = total,
        TotalPages = Math.Max(1, (int)Math.Ceiling(total / (double)pageSize)),
    };

    private Task NotifyAsync(Guid recipientId, Guid actorId, NotificationType type) =>
        RunNotificationAsync(() => _notifications.AddAsync(Notification.Builder.CreateForFollow(recipientId, actorId, type)));

    // O aviso é secundário: a ação já foi gravada, então uma falha aqui só vai para o log
    private async Task RunNotificationAsync(Func<Task> action)
    {
        try
        {
            await action();
        }
        catch (Exception exception)
        {
            _logger.LogError(exception, "Falha ao gravar aviso de seguidores.");
        }
    }

    private static SocialException UserNotFound() =>
        NotFound("user-not-found", "Usuário não encontrado.");

    private static SocialException RequestNotFound() =>
        NotFound("request-not-found", "Esse pedido não existe mais.");

    private static SocialException NotFound(string code, string message) =>
        new(SocialErrorKind.NotFound, code, message);

    private static SocialException Forbidden(string code, string message) =>
        new(SocialErrorKind.Forbidden, code, message);

    private static SocialException Conflict(string code, string message) =>
        new(SocialErrorKind.Conflict, code, message);
}
