namespace MoviesArchive.Domain.Models.Social.Dtos;

// Avaliação na página de perfil: o filme avaliado no lugar do autor
public class ProfileReviewDto
{
    public Guid Id { get; set; }
    public Guid MovieId { get; set; }
    public string MovieTitle { get; set; } = string.Empty;
    public string? PosterUrl { get; set; }
    public decimal Rating { get; set; }
    public string? Comment { get; set; }
    public DateTimeOffset CreatedAt { get; set; }
    public int LikeCount { get; set; }
    public int ReplyCount { get; set; }
}
