namespace MoviesArchive.Domain.Models.Social.Dtos;

// Resposta de seguir, deixar de seguir, bloquear e desbloquear: o perfil atualizado
// seria mais do que o front precisa; isto basta para redesenhar o botão e o contador
public class FollowStateDto
{
    public FollowStatus FollowStatus { get; set; }
    public bool FollowsMe { get; set; }
    public bool BlockedByMe { get; set; }
    public int? FollowersCount { get; set; }
}
