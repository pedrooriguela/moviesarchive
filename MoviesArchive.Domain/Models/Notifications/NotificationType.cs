using System.Text.Json.Serialization;

namespace MoviesArchive.Domain.Models.Notifications;

// O que aconteceu: com algo que o usuário escreveu, com um convite do plano familiar ou com seguidores
[JsonConverter(typeof(JsonStringEnumConverter))]
public enum NotificationType
{
    // Alguém curtiu a avaliação do usuário
    ReviewLiked,

    // Alguém curtiu uma resposta do usuário
    ReplyLiked,

    // Alguém respondeu à avaliação do usuário
    ReviewReplied,

    // Alguém respondeu a uma resposta do usuário
    ReplyReplied,

    // O titular de um plano familiar convidou o usuário
    PlanInviteReceived,

    // Quem o usuário (titular) convidou aceitou o convite
    PlanInviteAccepted,

    // Quem o usuário (titular) convidou recusou o convite
    PlanInviteDeclined,

    // Alguém começou a seguir o usuário (perfil público)
    NewFollower,

    // Alguém pediu para seguir o usuário (perfil privado); dá para aceitar ou recusar pelo sino
    FollowRequested,

    // O usuário pediu para seguir alguém de perfil privado e foi aceito
    FollowAccepted
}

public static class NotificationTypeExtensions
{
    public static bool IsAboutPlan(this NotificationType type) =>
        type is NotificationType.PlanInviteReceived
            or NotificationType.PlanInviteAccepted
            or NotificationType.PlanInviteDeclined;

    public static bool IsAboutFollow(this NotificationType type) =>
        type is NotificationType.NewFollower
            or NotificationType.FollowRequested
            or NotificationType.FollowAccepted;
}
