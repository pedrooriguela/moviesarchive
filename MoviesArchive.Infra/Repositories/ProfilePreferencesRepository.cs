using Microsoft.EntityFrameworkCore;
using MoviesArchive.Domain.Interfaces;
using MoviesArchive.Domain.Models.Users;
using MoviesArchive.Domain.Models.Users.Dtos;
using MoviesArchive.Infra.Database;

namespace MoviesArchive.Infra.Repositories;

public sealed class ProfilePreferencesRepository(MoviesArchiveDbContext db) : IProfilePreferencesRepository
{
    public async Task<UserPreferencesDto?> GetAsync(Guid userId)
    {
        var user = await db.Users.AsNoTracking()
            .FirstOrDefaultAsync(u => u.Id == userId && u.Name != ReservedUserNames.Removed);
        return user == null ? null : ToDto(user);
    }

    public async Task<UserPreferencesDto?> UpdateAsync(Guid userId, UserPreferencesDto preferences)
    {
        await using var transaction = await db.Database.BeginTransactionAsync();
        var users = await db.Users.FromSqlInterpolated($"SELECT * FROM \"Users\" WHERE \"Id\" = {userId} FOR UPDATE")
            .ToListAsync();
        var user = users.SingleOrDefault();
        if (user == null || user.IsRemoved) return null;
        // Middleware may have loaded the same user before the row lock was acquired.
        await db.Entry(user).ReloadAsync();
        if (user.IsRemoved) return null;

        user.DisplayName = NullIfBlank(preferences.DisplayName);
        user.Bio = NullIfBlank(preferences.Bio);
        user.FavoriteGenres = preferences.FavoriteGenres.Distinct(StringComparer.Ordinal).ToArray();
        user.AvatarBackgroundColor = preferences.AvatarBackgroundColor.ToUpperInvariant();
        user.CoverPositionX = preferences.CoverPositionX;
        user.CoverPositionY = preferences.CoverPositionY;
        user.ThemeKey = preferences.ThemeKey;
        user.FontScale = preferences.FontScale;
        user.ProfileAccentColor = preferences.ProfileAccentColor.ToUpperInvariant();
        user.ShowListCovers = preferences.ShowListCovers;
        user.ShowWatchlistPreview = preferences.ShowWatchlistPreview;
        user.PhotoVisibility = preferences.PhotoVisibility;
        user.CoverVisibility = preferences.CoverVisibility;
        user.BioVisibility = preferences.BioVisibility;
        user.GenresVisibility = preferences.GenresVisibility;
        user.BirthdayVisibility = preferences.BirthdayVisibility;
        user.ReviewsVisibility = preferences.ReviewsVisibility;
        user.ListsVisibility = preferences.ListsVisibility;
        user.WatchlistVisibility = preferences.WatchlistVisibility;
        user.ConnectionsVisibility = preferences.ConnectionsVisibility;
        user.ActivityVisibility = preferences.ActivityVisibility;

        if (preferences.ApplyPrivacyPreset)
            ProfilePrivacyPolicy.ApplyPreset(user, preferences.IsPrivate);
        else
            ProfilePrivacyPolicy.Synchronize(user);

        await db.SaveChangesAsync();
        await transaction.CommitAsync();
        return ToDto(user);
    }

    public async Task<UserPreferencesDto?> UpdateAppearanceAsync(Guid userId, UserAppearanceRequestDto appearance)
    {
        await using var transaction = await db.Database.BeginTransactionAsync();
        var users = await db.Users.FromSqlInterpolated($"SELECT * FROM \"Users\" WHERE \"Id\" = {userId} FOR UPDATE")
            .ToListAsync();
        var user = users.SingleOrDefault();
        if (user == null) return null;
        await db.Entry(user).ReloadAsync();
        if (user.IsRemoved) return null;
        if (appearance.ThemeKey != null) user.ThemeKey = appearance.ThemeKey;
        if (appearance.FontScale != null) user.FontScale = appearance.FontScale;
        await db.SaveChangesAsync();
        await transaction.CommitAsync();
        return ToDto(user);
    }

    private static string? NullIfBlank(string? value) => string.IsNullOrWhiteSpace(value) ? null : value.Trim();

    private static UserPreferencesDto ToDto(User user) => new()
    {
        DisplayName = user.DisplayName, Bio = user.Bio, FavoriteGenres = user.FavoriteGenres,
        AvatarBackgroundColor = user.AvatarBackgroundColor, CoverPositionX = user.CoverPositionX,
        CoverPositionY = user.CoverPositionY, ThemeKey = user.ThemeKey, FontScale = user.FontScale,
        ProfileAccentColor = user.ProfileAccentColor, IsPrivate = user.IsPrivate,
        ProfileState = ProfilePrivacyPolicy.GetState(user),
        ShowListCovers = user.ShowListCovers, ShowWatchlistPreview = user.ShowWatchlistPreview,
        PhotoVisibility = user.PhotoVisibility, CoverVisibility = user.CoverVisibility,
        BioVisibility = user.BioVisibility, GenresVisibility = user.GenresVisibility,
        BirthdayVisibility = user.BirthdayVisibility, ReviewsVisibility = user.ReviewsVisibility,
        ListsVisibility = user.ListsVisibility, WatchlistVisibility = user.WatchlistVisibility,
        ConnectionsVisibility = user.ConnectionsVisibility, ActivityVisibility = user.ActivityVisibility,
    };
}
