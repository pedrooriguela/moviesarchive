namespace MoviesArchive.Domain.Models.Social.Dtos;

// Atividade do perfil (avaliações e criação de listas), sem histórico de visualizações.
public class ProfileActivityDto
{
    public string Id { get; set; } = string.Empty;
    public string Type { get; set; } = string.Empty;
    public DateTimeOffset CreatedAt { get; set; }
    public Guid? MovieId { get; set; }
    public string? MovieTitle { get; set; }
    public decimal? Rating { get; set; }
    public Guid? ListId { get; set; }
    public string? ListTitle { get; set; }
    public int? MovieCount { get; set; }
}
