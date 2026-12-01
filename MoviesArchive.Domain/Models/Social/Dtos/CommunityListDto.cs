using MoviesArchive.Domain.Models.Lists.Dtos;

namespace MoviesArchive.Domain.Models.Social.Dtos;

public sealed class CommunityListDto
{
    public Guid Id { get; set; }
    public string Title { get; set; } = string.Empty;
    public string? Description { get; set; }
    public DateTimeOffset CreatedAt { get; set; }
    public DateTimeOffset UpdatedAt { get; set; }
    public int ItemCount { get; set; }
    public List<ListItemResponseDto> PreviewItems { get; set; } = [];
    public UserSummaryDto Author { get; set; } = new();
}
