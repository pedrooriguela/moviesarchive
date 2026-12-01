using System.ComponentModel.DataAnnotations;

namespace MoviesArchive.Domain.Models.Users.Dtos;

public class UserPreferencesDto
{
    [StringLength(40)]
    public string? DisplayName { get; set; }

    [StringLength(500)]
    public string? Bio { get; set; }

    [Required]
    public string AvatarBackgroundColor { get; set; } = "#3A3A3A";

    [Range(0, 100)]
    public int CoverPositionX { get; set; } = 50;

    [Range(0, 100)]
    public int CoverPositionY { get; set; } = 50;

    public string[] FavoriteGenres { get; set; } = [];

    [Required]
    public string ThemeKey { get; set; } = "classic";

    [Required]
    public string FontScale { get; set; } = "normal";

    [Required]
    public string ProfileAccentColor { get; set; } = "#D62728";

    public bool IsPrivate { get; set; } = true;
    public string ProfileState { get; init; } = "private";
    public bool ApplyPrivacyPreset { get; set; }
    public string PhotoVisibility { get; set; } = ProfileVisibility.Public;
    public string CoverVisibility { get; set; } = ProfileVisibility.Public;
    public string BioVisibility { get; set; } = ProfileVisibility.Public;
    public string GenresVisibility { get; set; } = ProfileVisibility.Private;
    public string BirthdayVisibility { get; set; } = ProfileVisibility.Particular;
    public string ReviewsVisibility { get; set; } = ProfileVisibility.Private;
    public string ListsVisibility { get; set; } = ProfileVisibility.Private;
    public string WatchlistVisibility { get; set; } = ProfileVisibility.Particular;
    public string ConnectionsVisibility { get; set; } = ProfileVisibility.Private;
    public string ActivityVisibility { get; set; } = ProfileVisibility.Private;
    public bool ShowListCovers { get; set; } = true;
    public bool ShowWatchlistPreview { get; set; } = true;
}
