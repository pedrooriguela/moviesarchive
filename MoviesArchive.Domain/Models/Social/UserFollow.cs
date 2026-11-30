namespace MoviesArchive.Domain.Models.Social;

// FollowerId segue FollowingId (tabela "UserFollowers"). Chave composta (FollowerId, FollowingId).
// Perfil privado: a relação nasce como pedido (IsAccepted falso) e só vale depois de aceita.
public class UserFollow
{
    public UserFollow(Guid followerId, Guid followingId, bool isAccepted)
    {
        FollowerId = followerId;
        FollowingId = followingId;
        IsAccepted = isAccepted;
        CreatedAt = DateTimeOffset.UtcNow;
    }

    public Guid FollowerId { get; set; }
    public Guid FollowingId { get; set; }
    public bool IsAccepted { get; set; }
    public DateTimeOffset CreatedAt { get; set; }
}
