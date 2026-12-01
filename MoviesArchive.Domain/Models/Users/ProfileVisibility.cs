namespace MoviesArchive.Domain.Models.Users;

public static class ProfileVisibility
{
    public const string Public = "public";
    public const string Private = "private";
    public const string Particular = "particular";

    public static bool IsValid(string? value) => value is Public or Private or Particular;

    // Public means authenticated users; endpoints must require authentication as well.
    public static bool CanView(string visibility, bool isOwner, bool approvedFollower) =>
        isOwner || visibility == Public || (visibility == Private && approvedFollower);

    public static string Access(string visibility, bool isOwner, bool approvedFollower) =>
        CanView(visibility, isOwner, approvedFollower) ? "visible" :
        visibility == Private ? "private" : "empty";
}
