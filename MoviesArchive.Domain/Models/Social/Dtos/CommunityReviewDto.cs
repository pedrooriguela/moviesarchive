namespace MoviesArchive.Domain.Models.Social.Dtos;

public sealed class CommunityReviewDto
{
    public ProfileReviewDto Review { get; set; } = new();
    public UserSummaryDto Author { get; set; } = new();
}
