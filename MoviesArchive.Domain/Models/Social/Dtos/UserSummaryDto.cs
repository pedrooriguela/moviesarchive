namespace MoviesArchive.Domain.Models.Social.Dtos;

// Uma pessoa nas listas da comunidade (busca, seguidores, seguindo, pedidos, bloqueados),
// já com a relação dela com quem está vendo
public class UserSummaryDto
{
    public Guid Id { get; set; }
    public string Name { get; set; } = string.Empty;
    public string? PhotoUrl { get; set; }
    public bool IsPrivate { get; set; }
    public FollowStatus FollowStatus { get; set; }

    // Ela segue quem está vendo
    public bool FollowsMe { get; set; }
}
