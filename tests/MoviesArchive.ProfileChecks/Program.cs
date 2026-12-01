using Microsoft.AspNetCore.Authorization;
using System.ComponentModel.DataAnnotations;
using MoviesArchive.Api.Controllers;
using MoviesArchive.Domain.Models.Users;
using MoviesArchive.Domain.Models.Users.Dtos;
using MoviesArchive.Domain.Models.Social.Dtos;

var assertions = 0;
void Check(bool condition, string description)
{
    if (!condition) throw new InvalidOperationException(description);
    assertions++;
}

var user = new User("pessoa", "pessoa@exemplo.com");
Check(user.IsPrivate, "Defaults with private sections must require approval.");
Check(user.PhotoVisibility == "public" && user.CoverVisibility == "public" && user.BioVisibility == "public",
    "Identity defaults remain public to signed-in visitors.");
Check(user.BirthdayVisibility == "particular" && user.WatchlistVisibility == "particular",
    "Birthday and watchlist default to owner-only.");

foreach (var visibility in new[] { "public", "private", "particular" })
{
    Check(ProfileVisibility.Access(visibility, true, false) == "visible", "Owner can always see their own data.");
    Check(ProfileVisibility.CanView(visibility, false, true) == (visibility != "particular"),
        "Approved followers still cannot read Particular sections.");
}
Check(ProfileVisibility.Access("public", false, false) == "visible", "Public section overrides general private profile.");
Check(ProfileVisibility.Access("private", false, false) == "private", "Unapproved visitor sees private placeholder.");
Check(ProfileVisibility.Access("particular", false, false) == "empty", "Particular appears normally empty.");
Check(!ProfileVisibility.IsValid("unknown") && !ProfileVisibility.IsValid(null), "Unknown visibility must be rejected.");

user.ReviewsVisibility = "particular";
user.PhotoVisibility = "particular";
ProfilePrivacyPolicy.ApplyPreset(user, false);
Check(!user.IsPrivate, "Public preset removes all non-Particular private sections.");
Check(user.ReviewsVisibility == "particular" && user.PhotoVisibility == "particular", "Public preset preserves Particular choices.");
Check(user.ListsVisibility == "public" && user.ConnectionsVisibility == "public", "Public preset opens remaining sections.");
user.CoverVisibility = "particular";
ProfilePrivacyPolicy.ApplyPreset(user, true);
Check(user.IsPrivate, "Private preset requires approval.");
Check(user.PhotoVisibility == "particular" && user.CoverVisibility == "particular" && user.ReviewsVisibility == "particular",
    "Private preset also preserves all Particular choices.");
Check(user.ListsVisibility == "private" && user.ConnectionsVisibility == "private" && user.ActivityVisibility == "private",
    "Private preset restores the agreed mixed defaults.");
Check(user.BioVisibility == "public", "Bio remains public under the private preset.");

foreach (var section in ProfilePrivacyPolicy.Sections) section.Write(user, "public");
user.PhotoVisibility = "private";
ProfilePrivacyPolicy.Synchronize(user);
Check(user.IsPrivate, "Even one private section requires manual follower approval.");
Check(user.ListsVisibility == "public" && user.ReviewsVisibility == "public", "Automatic classification must not reset other sections.");
user.PhotoVisibility = "public";
ProfilePrivacyPolicy.Synchronize(user);
Check(!user.IsPrivate, "Removing the last private section makes the profile public.");
foreach (var section in ProfilePrivacyPolicy.Sections) section.Write(user, "particular");
ProfilePrivacyPolicy.Synchronize(user);
Check(!user.IsPrivate && ProfilePrivacyPolicy.GetState(user) == "particular", "All-Particular classifies as Particular with immediate follow.");
ProfilePrivacyPolicy.ApplyPreset(user, true);
Check(!user.IsPrivate && ProfilePrivacyPolicy.GetState(user) == "particular" && ProfilePrivacyPolicy.Sections.All(s => s.Read(user) == "particular"),
    "Manual private preset cannot reopen an all-Particular profile.");
user.ReviewsVisibility = "private";
ProfilePrivacyPolicy.Synchronize(user);
Check(user.IsPrivate && ProfilePrivacyPolicy.GetState(user) == "private" && user.ListsVisibility == "particular",
    "Changing one Particular section to Private exits Particular without resetting the others.");
user.ReviewsVisibility = "public";
ProfilePrivacyPolicy.Synchronize(user);
Check(!user.IsPrivate && ProfilePrivacyPolicy.GetState(user) == "public" && user.ListsVisibility == "particular",
    "Changing the only non-Particular section to Public classifies the profile as Public.");

foreach (var methodName in new[] { "GetProfilePhotoAsync", "GetProfileCoverAsync" })
{
    var method = typeof(UserController).GetMethod(methodName)!;
    Check(method.IsDefined(typeof(AuthorizeAttribute), true) && !method.IsDefined(typeof(AllowAnonymousAttribute), true),
        "Profile media must require a signed-in user even when Public.");
}

foreach (var responseType in new[] { typeof(UserProfileDto), typeof(UserSummaryDto) })
{
    var fields = responseType.GetProperties().Select(property => property.Name).ToArray();
    Check(!fields.Any(field => new[] { "Email", "BirthDate", "Password", "PasswordResetToken", "Token" }.Contains(field)),
        "Public profile and community responses cannot expose email, full birth date or credentials.");
}

foreach (var email in new[] { "a@b.c", "nome@dominio.com", "nome@sub.dominio.com" })
    Check(UserLoginIdentifiers.IsEmail(email), "Login recognizes the agreed full email format.");
foreach (var identifier in new[] { "pessoa", "pessoa@dominio", "@dominio.com", "pessoa@.com", "a@b.", "a@@b.c", "a b@c.d" })
    Check(!UserLoginIdentifiers.IsEmail(identifier), "Incomplete/invalid emails cannot be email identifiers.");
var signup = new CreateUserRequestDto { Name = "nome@dominio.com", Email = "a@b", Password = "abc123", BirthDate = new DateOnly(2000, 1, 1) };
var errors = new List<ValidationResult>();
Check(!Validator.TryValidateObject(signup, new ValidationContext(signup), errors, true) &&
    errors.Any(e => e.MemberNames.Contains("Name")) && errors.Any(e => e.MemberNames.Contains("Email")),
    "Signup rejects both email-shaped usernames and email without a suffix.");
var update = new UpdateUserProfileRequestDto { Name = "nome@dominio.com" };
Check(!Validator.TryValidateObject(update, new ValidationContext(update), [], true), "Editing a username applies the same rule.");

await SocialChecks.RunAsync(Check);
await AuthChecks.RunAsync(Check);
Console.WriteLine($"OK: {assertions} verificações de privacidade, comunidade e autenticação.");
