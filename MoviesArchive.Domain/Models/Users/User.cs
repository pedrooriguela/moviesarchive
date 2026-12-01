using System.ComponentModel.DataAnnotations;
using MoviesArchive.Domain.Common;

namespace MoviesArchive.Domain.Models.Users;

public class User : Entity
{
    public User(
        string name,
        string email)
    {
        Name = name;
        Email = email;
    }

    public string Name { get; set; }
    public string Email { get; set; }
    public byte[]? PhotoData { get; set; }
    public string? PhotoContentType { get; set; }
    public byte[]? CoverData { get; set; }
    public string? CoverContentType { get; set; }
    public string? DisplayName { get; set; }
    public string? Bio { get; set; }
    public string AvatarBackgroundColor { get; set; } = "#3A3A3A";
    public int CoverPositionX { get; set; } = 50;
    public int CoverPositionY { get; set; } = 50;
    public string[] FavoriteGenres { get; set; } = [];
    public string ThemeKey { get; set; } = "classic";
    public string FontScale { get; set; } = "normal";
    public string ProfileAccentColor { get; set; } = "#D62728";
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
    // Usuários antigos não tinham essa informação; não inventamos uma data de entrada.
    public DateTimeOffset? CreatedAt { get; set; } = DateTimeOffset.UtcNow;
    public string? Password { get; set; }
    public string? PasswordResetToken  { get; set; }
    public DateTime? PasswordResetExpiresAt { get; set; }

    // Obrigatória no cadastro novo. Contas antigas não têm: preenchem antes de contratar
    // um plano ou aceitar um convite, então ninguém sem data chega a ter acesso aos filmes.
    public DateOnly? BirthDate { get; set; }

    // Assinatura ATIVA de que a pessoa faz parte, como titular ou convidada.
    // Nula = conta gratuita. Ao encerrar a assinatura, volta a ser nula para todos.
    public Guid? SubscriptionId { get; set; }

    // Administrador: cadastra e remove filmes e vê as estatísticas da plataforma.
    // O primeiro é marcado direto no banco; depois, um administrador promove os outros pelo painel.
    public bool IsAdmin { get; set; }

    // Qualquer seção Privada exige aprovação para novos seguidores.
    public bool IsPrivate { get; set; } = true;

    // Conta excluída com anonimização: some da comunidade
    public bool IsRemoved => Name == ReservedUserNames.Removed;

    public const int AdultAge = 18;

    // Idade em anos completos na data informada; nula sem data de nascimento
    public int? AgeOn(DateOnly date) =>
        BirthDate is DateOnly birthDate ? BirthDates.AgeOn(birthDate, date) : null;

    public bool IsAdultOn(DateOnly date) => AgeOn(date) >= AdultAge;

    // Maior classificação indicativa liberada: a idade, para menores; nula (sem limite) para os demais
    public int? MaxAgeRatingOn(DateOnly date) =>
        AgeOn(date) is int age && age < AdultAge ? age : null;


    public void SetPassword (string password) =>
        Password = password;

    public class Builder
    {
        public static User Create(string name, string email) =>
            new(name, email);
    }
}
