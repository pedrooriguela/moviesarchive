using Microsoft.Extensions.Logging;
using MoviesArchive.Domain.Exceptions;
using MoviesArchive.Domain.Interfaces;
using MoviesArchive.Domain.Models.Movies.Dtos;
using MoviesArchive.Domain.Models.Notifications;
using MoviesArchive.Domain.Models.Social;
using MoviesArchive.Domain.Models.Social.Dtos;
using MoviesArchive.Domain.Models.Users;

namespace MoviesArchive.Infra.Services;

// Regras do social:
// - perfil público: qualquer pessoa vê avaliações, listas públicas e seguidores, e seguir é imediato
// - perfil privado: nome, foto e contadores aparecem para todos; o resto só para seguidores aprovados.
//   Seguir vira um pedido, que a pessoa aceita ou recusa. Ao tornar o perfil público, os pedidos são aceitos.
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
        if (text.Length == 0)
            return Paged(new List<UserSummaryDto>(), 0, page, pageSize);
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

        return new UserProfileDto
        {
            Id = user.Id,
            Name = user.Name,
            PhotoUrl = PhotoUrl(user),
            IsPrivate = user.IsPrivate,
            IsMe = isMe,
            FollowStatus = StatusOf(outgoing),
            FollowsMe = incoming?.IsAccepted == true,
            HasRequestedToFollowMe = incoming is { IsAccepted: false },
            BlockedByMe = blockedByMe,
            CanViewContent = CanView(user, viewerId, outgoing, blockedByMe),
            FollowersCount = await _social.CountFollowersAsync(userId),
            FollowingCount = await _social.CountFollowingAsync(userId),
            ReviewCount = await _social.CountReviewsAsync(userId),
            ListCount = await _social.CountPublicListsAsync(userId),
        };
    }

    public async Task<PagedResponseDto<ProfileReviewDto>> GetReviewsAsync(Guid viewerId, Guid userId, int page, int pageSize)
    {
        (page, pageSize) = Paging(page, pageSize);
        await EnsureCanViewContentAsync(viewerId, userId);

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

    public Task<PagedResponseDto<UserSummaryDto>> GetFollowersAsync(Guid viewerId, Guid userId, int page, int pageSize) =>
        PeopleOfProfileAsync(viewerId, userId, page, pageSize, _social.GetFollowersAsync);

    public Task<PagedResponseDto<UserSummaryDto>> GetFollowingAsync(Guid viewerId, Guid userId, int page, int pageSize) =>
        PeopleOfProfileAsync(viewerId, userId, page, pageSize, _social.GetFollowingAsync);

    public async Task<bool> CanViewContentAsync(Guid ownerId, Guid viewerId)
    {
        if (ownerId == viewerId)
            return true;

        var owner = await _social.GetActiveUserAsync(ownerId);
        if (owner == null || await _social.IsBlockedEitherWayAsync(viewerId, ownerId))
            return false;

        return CanView(owner, viewerId, await _social.GetFollowAsync(viewerId, ownerId), blockedByMe: false);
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
            var accepted = !user.IsPrivate;
            await _social.AddFollowAsync(new UserFollow(viewerId, userId, accepted));
            await NotifyAsync(userId, viewerId, accepted ? NotificationType.NewFollower : NotificationType.FollowRequested);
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
        var items = users.Select(user => Summary(user, FollowStatus.None, followsMe: false)).ToList();
        return Paged(items, total, page, pageSize);
    }

    // ---------- privacidade ----------

    public async Task SetPrivacyAsync(Guid viewerId, bool isPrivate)
    {
        if (!await _social.SetPrivacyAsync(viewerId, isPrivate))
            throw UserNotFound();

        if (isPrivate)
            return;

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

    private async Task EnsureCanViewContentAsync(Guid viewerId, Guid userId)
    {
        var user = await GetVisibleUserAsync(viewerId, userId);
        if (userId == viewerId)
            return;

        if (await _social.HasBlockedAsync(viewerId, userId))
            throw Forbidden("blocked-by-me", $"Você bloqueou {user.Name}.");
        if (!CanView(user, viewerId, await _social.GetFollowAsync(viewerId, userId), blockedByMe: false))
            throw Forbidden("private-profile", $"O perfil de {user.Name} é privado.");
    }

    private static bool CanView(User owner, Guid viewerId, UserFollow? viewerFollow, bool blockedByMe) =>
        owner.Id == viewerId || (!blockedByMe && (!owner.IsPrivate || viewerFollow?.IsAccepted == true));

    private async Task<PagedResponseDto<UserSummaryDto>> PeopleOfProfileAsync(
        Guid viewerId, Guid userId, int page, int pageSize,
        Func<Guid, IReadOnlyCollection<Guid>, int, int, Task<(List<User> Items, int TotalCount)>> load)
    {
        (page, pageSize) = Paging(page, pageSize);
        await EnsureCanViewContentAsync(viewerId, userId);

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
            return Summary(user, user.Id == viewerId ? FollowStatus.None : StatusOf(outgoing), incoming?.IsAccepted == true);
        }).ToList();
    }

    private static UserSummaryDto Summary(User user, FollowStatus status, bool followsMe) => new()
    {
        Id = user.Id,
        Name = user.Name,
        PhotoUrl = PhotoUrl(user),
        IsPrivate = user.IsPrivate,
        FollowStatus = status,
        FollowsMe = followsMe,
    };

    private async Task<FollowStateDto> StateAsync(Guid viewerId, Guid userId)
    {
        var outgoing = await _social.GetFollowAsync(viewerId, userId);
        var incoming = await _social.GetFollowAsync(userId, viewerId);
        return new FollowStateDto
        {
            FollowStatus = StatusOf(outgoing),
            FollowsMe = incoming?.IsAccepted == true,
            BlockedByMe = await _social.HasBlockedAsync(viewerId, userId),
            FollowersCount = await _social.CountFollowersAsync(userId),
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
