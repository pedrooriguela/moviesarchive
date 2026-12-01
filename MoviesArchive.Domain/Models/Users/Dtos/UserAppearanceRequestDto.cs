namespace MoviesArchive.Domain.Models.Users.Dtos;

// Atalhos de acessibilidade não gravam dados de perfil nem rascunhos de privacidade.
public sealed class UserAppearanceRequestDto
{
    public string? ThemeKey { get; set; }
    public string? FontScale { get; set; }
}
