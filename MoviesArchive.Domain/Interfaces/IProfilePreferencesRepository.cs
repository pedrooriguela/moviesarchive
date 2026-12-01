using MoviesArchive.Domain.Models.Users.Dtos;

namespace MoviesArchive.Domain.Interfaces;

public interface IProfilePreferencesRepository
{
    Task<UserPreferencesDto?> GetAsync(Guid userId);
    Task<UserPreferencesDto?> UpdateAsync(Guid userId, UserPreferencesDto preferences);
    Task<UserPreferencesDto?> UpdateAppearanceAsync(Guid userId, UserAppearanceRequestDto appearance);
}
