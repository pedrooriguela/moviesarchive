namespace MoviesArchive.Domain.Models.Users;

public static class ProfilePrivacyPolicy
{
    public sealed record Section(string Key, Func<User, string> Read, Action<User, string> Write, string PrivateDefault);

    public static readonly IReadOnlyList<Section> Sections =
    [
        new("photo", u => u.PhotoVisibility, (u, v) => u.PhotoVisibility = v, ProfileVisibility.Public),
        new("cover", u => u.CoverVisibility, (u, v) => u.CoverVisibility = v, ProfileVisibility.Public),
        new("bio", u => u.BioVisibility, (u, v) => u.BioVisibility = v, ProfileVisibility.Public),
        new("genres", u => u.GenresVisibility, (u, v) => u.GenresVisibility = v, ProfileVisibility.Private),
        new("birthday", u => u.BirthdayVisibility, (u, v) => u.BirthdayVisibility = v, ProfileVisibility.Particular),
        new("reviews", u => u.ReviewsVisibility, (u, v) => u.ReviewsVisibility = v, ProfileVisibility.Private),
        new("lists", u => u.ListsVisibility, (u, v) => u.ListsVisibility = v, ProfileVisibility.Private),
        new("watchlist", u => u.WatchlistVisibility, (u, v) => u.WatchlistVisibility = v, ProfileVisibility.Particular),
        new("connections", u => u.ConnectionsVisibility, (u, v) => u.ConnectionsVisibility = v, ProfileVisibility.Private),
        new("activity", u => u.ActivityVisibility, (u, v) => u.ActivityVisibility = v, ProfileVisibility.Private),
    ];

    public static void ApplyPreset(User user, bool isPrivate)
    {
        foreach (var section in Sections)
        {
            if (section.Read(user) == ProfileVisibility.Particular)
                continue;
            section.Write(user, isPrivate ? section.PrivateDefault : ProfileVisibility.Public);
        }
        Synchronize(user);
    }

    public static string GetState(User user) =>
        Sections.Any(section => section.Read(user) == ProfileVisibility.Private) ? ProfileVisibility.Private :
        Sections.All(section => section.Read(user) == ProfileVisibility.Particular) ? ProfileVisibility.Particular :
        ProfileVisibility.Public;

    // Particular permite seguir imediatamente, sem liberar suas seções para terceiros.
    public static void Synchronize(User user) =>
        user.IsPrivate = GetState(user) == ProfileVisibility.Private;
}
