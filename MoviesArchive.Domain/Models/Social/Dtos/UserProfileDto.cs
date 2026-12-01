namespace MoviesArchive.Domain.Models.Social.Dtos;

// Acesso e dados já preparados para quem está vendo. Particular não entrega conteúdo
// nem contagem; Privado conserva a aba e os contadores, mas exige aprovação para o conteúdo.
public class UserProfileDto
{
    public Guid Id { get; set; }
    public string Name { get; set; } = string.Empty;
    public string DisplayName { get; set; } = string.Empty;
    public string? Bio { get; set; }
    public string? PhotoUrl { get; set; }
    public string? CoverUrl { get; set; }
    public string AvatarBackgroundColor { get; set; } = "#3A3A3A";
    public int CoverPositionX { get; set; } = 50;
    public int CoverPositionY { get; set; } = 50;
    public string[] FavoriteGenres { get; set; } = [];
    public DateTimeOffset? JoinedAt { get; set; }
    public string? Birthday { get; set; }
    public string ProfileAccentColor { get; set; } = "#D62728";
    public bool ShowListCovers { get; set; } = true;
    public bool ShowWatchlistPreview { get; set; } = true;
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

    // visible | private | empty; nenhuma preferência Particular é exposta a terceiros.
    public Dictionary<string, string> SectionAccess { get; set; } = [];
    public int? FollowersCount { get; set; }
    public int? FollowingCount { get; set; }
    public int? ReviewCount { get; set; }
    public int? ListCount { get; set; }
    public int? WatchlistCount { get; set; }
}
