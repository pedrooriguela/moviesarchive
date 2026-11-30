namespace MoviesArchive.Domain.Models.Social.Dtos;

// Perfil de uma pessoa visto por outra. Nome, foto e contadores aparecem sempre;
// avaliações, listas e seguidores só quando CanViewContent.
public class UserProfileDto
{
    public Guid Id { get; set; }
    public string Name { get; set; } = string.Empty;
    public string? PhotoUrl { get; set; }
    public bool IsPrivate { get; set; }

    // É o perfil de quem está vendo
    public bool IsMe { get; set; }

    public FollowStatus FollowStatus { get; set; }
    public bool FollowsMe { get; set; }

    // Ela pediu para seguir quem está vendo (dá para aceitar pelo perfil)
    public bool HasRequestedToFollowMe { get; set; }

    // Quem está vendo bloqueou esta pessoa
    public bool BlockedByMe { get; set; }

    public bool CanViewContent { get; set; }

    public int FollowersCount { get; set; }
    public int FollowingCount { get; set; }
    public int ReviewCount { get; set; }
    public int ListCount { get; set; }
}
