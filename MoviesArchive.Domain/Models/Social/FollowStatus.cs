using System.Text.Json.Serialization;

namespace MoviesArchive.Domain.Models.Social;

// Situação de quem vê em relação a outra pessoa
[JsonConverter(typeof(JsonStringEnumConverter))]
public enum FollowStatus
{
    // Não segue
    None,

    // Pediu para seguir um perfil privado e espera resposta
    Requested,

    // Segue
    Following
}
