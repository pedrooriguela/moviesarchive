using MoviesArchive.Domain.Models.Users;

namespace MoviesArchive.Domain.Interfaces;

public interface IUserRepository
{
    Task AddAsync(User user);
    Task<bool> UpdateAsync(Guid id, string name, string password);
    Task<bool> UpdateProfileAsync(Guid id, string name);
    Task<bool> SetBirthDateAsync(Guid id, DateOnly birthDate);
    Task<bool> UpdateProfilePhotoAsync(Guid id, byte[] photoData, string contentType);
    Task<bool> RemoveProfilePhotoAsync(Guid id);
    Task<bool> UpdateProfileCoverAsync(Guid id, byte[] coverData, string contentType);
    Task<bool> RemoveProfileCoverAsync(Guid id);
    Task<bool> Delete(Guid id);
    Task<bool> AnonymizeAsync(Guid id, string unusablePasswordHash);
    Task<User?> GetByIdAsync(Guid id);
    Task<User?> GetByUsernameAsync(string username);
    Task<User?> GetByEmailAsync(string email);
    Task UpdatePasswordResetTokenAsync(Guid id, string? token, DateTime? expiresAt);
    Task<User?> GetByPasswordResetTokenAsync(string token);

    // Painel do administrador: busca por nome ou e-mail (sem as contas anonimizadas)
    Task<List<User>> SearchAsync(string? query, bool onlyAdmins, int limit);
    Task<bool> SetAdminAsync(Guid id, bool isAdmin);
}
