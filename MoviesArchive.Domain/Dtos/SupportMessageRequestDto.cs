using System.ComponentModel.DataAnnotations;

namespace MoviesArchive.Domain.Dtos;

public sealed class SupportMessageRequestDto
{
    [Required, StringLength(80)]
    public string Name { get; set; } = string.Empty;

    [Required, EmailAddress, StringLength(254)]
    public string Email { get; set; } = string.Empty;

    [Required, StringLength(4000, MinimumLength = 10)]
    public string Description { get; set; } = string.Empty;
}
