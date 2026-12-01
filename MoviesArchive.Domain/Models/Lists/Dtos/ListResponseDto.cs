namespace MoviesArchive.Domain.Models.Lists.Dtos;

public class ListResponseDto
{
    public Guid Id { get; set; }
    public Guid UserId { get; set; }
    public string Title { get; set; } = string.Empty;
    public string? Description { get; set; }
    public bool IsPublic { get; set; }

    // A watchlist aparece junto das listas, mas não pode ser renomeada nem excluída
    public bool IsWatchlist { get; set; }
    public DateTimeOffset CreatedAt { get; set; }
    public DateTimeOffset UpdatedAt { get; set; }
    public List<ListItemResponseDto> Items { get; set; } = new();
}
