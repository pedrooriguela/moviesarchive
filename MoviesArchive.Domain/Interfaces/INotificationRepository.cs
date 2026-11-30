using MoviesArchive.Domain.Models.Notifications;

namespace MoviesArchive.Domain.Interfaces;

public interface INotificationRepository
{
    Task AddAsync(Notification notification);

    // Descurtiu: o aviso daquela curtida some
    Task DeleteLikeAsync(Guid actorId, NotificationType type, Guid reviewId, Guid? replyId);

    // Resposta excluída: somem os avisos sobre ela (curtidas e o aviso de que ela foi escrita)
    Task DeleteForReplyAsync(Guid replyId);

    // Convite cancelado ou trocado por um novo: some o aviso de "convite recebido"
    Task DeleteInviteReceivedAsync(Guid inviteId);

    // Convite respondido (pelo sino ou pela página da assinatura): o aviso dele conta como lido
    Task MarkInviteReadAsync(Guid userId, Guid inviteId);

    // Deixou de seguir, cancelou ou teve o pedido recusado: somem "começou a seguir" e "pediu para seguir"
    Task DeleteFollowAsync(Guid followerId, Guid followingId);

    // Pedido respondido: o aviso "pediu para seguir" conta como lido
    Task MarkFollowRequestReadAsync(Guid userId, Guid followerId);

    // Bloqueio: somem os avisos entre as duas pessoas, nos dois sentidos
    Task DeleteBetweenAsync(Guid userId, Guid otherId);

    Task<(List<Notification> Items, int TotalCount)> GetPageAsync(Guid userId, int page, int pageSize);
    Task<int> CountUnreadAsync(Guid userId);
    Task MarkAllReadAsync(Guid userId);
    Task<bool> MarkReadAsync(Guid userId, Guid notificationId);
}
