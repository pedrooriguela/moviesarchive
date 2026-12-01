namespace MoviesArchive.Domain.Models.Users.Dtos;

public class UserProfileResponseDto
{
    public string Name { get; set; } = string.Empty;
    public string? DisplayName { get; set; }
    public string Email { get; set; } = string.Empty;
    public string? PhotoUrl { get; set; }
    public string? CoverUrl { get; set; }
    public string AvatarBackgroundColor { get; set; } = "#3A3A3A";
    public DateOnly? BirthDate { get; set; }

    // Mostra a entrada "Administração" no perfil
    public bool IsAdmin { get; set; }

    // Perfil privado (configurado na tela "Meu perfil")
    public bool IsPrivate { get; set; }
}
