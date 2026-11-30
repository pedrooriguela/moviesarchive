using System.ComponentModel.DataAnnotations;

namespace MoviesArchive.Domain.Models.Social.Dtos;

public class PrivacyRequestDto
{
    [Required(ErrorMessage = "Informe se o perfil é privado")]
    public bool? IsPrivate { get; set; }
}
