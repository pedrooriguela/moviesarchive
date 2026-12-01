using MoviesArchive.Infra.Database;
using MoviesArchive.Domain.Interfaces;
using MoviesArchive.Domain.Models.Subscriptions;
using MoviesArchive.Domain.Models.Users;
using Microsoft.EntityFrameworkCore;


namespace MoviesArchive.Infra.Repositories;

public class UserRepository : IUserRepository
{
    private readonly MoviesArchiveDbContext _dbContext;
    public UserRepository(
        MoviesArchiveDbContext dbContext)
    {
        _dbContext = dbContext;
    }

    public async Task AddAsync(User user)
    {
        await _dbContext.AddAsync(user);
        await _dbContext.SaveChangesAsync();
    }

    public async Task<bool> UpdateAsync(Guid id, string name, string password)
    {
        var user = await GetByIdAsync(id);
        if (user == null)
            return false;

        user.Name = name;
        user.Password = password;
        _dbContext.Update(user);
        await _dbContext.SaveChangesAsync();
        return true;
    }

    public async Task UpdatePasswordResetTokenAsync(Guid id, string? token, DateTime? expiresAt)
    {
        var user = await GetByIdAsync(id)!;
        user.PasswordResetToken = token;
        user.PasswordResetExpiresAt = expiresAt;

        _dbContext.Update(user);
        await _dbContext.SaveChangesAsync();
    }

    public async Task<bool> UpdateProfileAsync(Guid id, string name)
    {
        var user = await GetByIdAsync(id);
        if (user == null)
            return false;

        user.Name = name;
        await _dbContext.SaveChangesAsync();
        return true;
    }

    public async Task<bool> UpdateProfilePhotoAsync(Guid id, byte[] photoData, string contentType)
    {
        var user = await GetByIdAsync(id);
        if (user == null)
            return false;

        user.PhotoData = photoData;
        user.PhotoContentType = contentType;
        await _dbContext.SaveChangesAsync();
        return true;
    }

    public async Task<bool> RemoveProfilePhotoAsync(Guid id)
    {
        var user = await GetByIdAsync(id);
        if (user == null)
            return false;

        user.PhotoData = null;
        user.PhotoContentType = null;
        await _dbContext.SaveChangesAsync();
        return true;
    }

    public async Task<bool> UpdateProfileCoverAsync(Guid id, byte[] coverData, string contentType)
    {
        var user = await _dbContext.Users.FirstOrDefaultAsync(p => p.Id == id);
        if (user == null || user.Name == ReservedUserNames.Removed) return false;
        user.CoverData = coverData;
        user.CoverContentType = contentType;
        await _dbContext.SaveChangesAsync();
        return true;
    }

    public async Task<bool> RemoveProfileCoverAsync(Guid id)
    {
        var user = await _dbContext.Users.FirstOrDefaultAsync(p => p.Id == id);
        if (user == null || user.Name == ReservedUserNames.Removed) return false;
        user.CoverData = null;
        user.CoverContentType = null;
        await _dbContext.SaveChangesAsync();
        return true;
    }

    public async Task<bool> Delete(Guid id)
    {
        var user = await GetByIdAsync(id);
        if (user == null)
            return false;

        // Listas, avaliações, respostas, favoritos, seguidores e histórico saem junto com o usuário:
        // as chaves estrangeiras do banco (schema.sql) são ON DELETE CASCADE
        _dbContext.Remove(user);
        await _dbContext.SaveChangesAsync();
        return true;
    }

    public async Task<bool> AnonymizeAsync(Guid id, string unusablePasswordHash)
    {
        var user = await GetByIdAsync(id);
        if (user == null)
            return false;

        await using var transaction = await _dbContext.Database.BeginTransactionAsync();

        // O que só interessa à própria pessoa é apagado (a watchlist também, mesmo se for pública).
        // Avaliações, respostas e listas públicas continuam.
        await _dbContext.Lists
            .Where(list => list.UserId == id && (!list.IsPublic || list.IsWatchlist))
            .ExecuteDeleteAsync();
        // IgnoreQueryFilters: apaga também o que estiver escondido pela classificação indicativa
        await _dbContext.WatchHistory
            .IgnoreQueryFilters()
            .Where(entry => entry.UserId == id)
            .ExecuteDeleteAsync();
        // Convites recebidos que ainda estavam pendentes deixam de valer
        await _dbContext.FamilyInvites
            .Where(invite => invite.InvitedUserId == id && invite.Status == InviteStatus.Pending)
            .ExecuteUpdateAsync(set => set
                .SetProperty(invite => invite.Status, InviteStatus.Canceled)
                .SetProperty(invite => invite.RespondedAt, (DateTimeOffset?)DateTimeOffset.UtcNow));
        await _dbContext.Database.ExecuteSqlInterpolatedAsync(
            $"DELETE FROM \"UserFavorites\" WHERE \"UserId\" = {id}");
        await _dbContext.Database.ExecuteSqlInterpolatedAsync(
            $"DELETE FROM \"UserFollowers\" WHERE \"FollowerId\" = {id} OR \"FollowingId\" = {id}");
        await _dbContext.UserBlocks
            .Where(block => block.BlockerId == id || block.BlockedId == id)
            .ExecuteDeleteAsync();
        // Ninguém mais entra nesta conta: as sessões abertas acabam
        await _dbContext.RefreshTokens
            .Where(token => token.UserId == id)
            .ExecuteDeleteAsync();
        // Avisos recebidos só interessavam à própria pessoa
        await _dbContext.Notifications
            .Where(notification => notification.UserId == id)
            .ExecuteDeleteAsync();

        // O e-mail precisa continuar único, por isso carrega o id
        user.Name = ReservedUserNames.Removed;
        user.Email = $"removido-{id:N}@removido.invalid";
        user.Password = unusablePasswordHash;
        user.PhotoData = null;
        user.PhotoContentType = null;
        user.CoverData = null;
        user.CoverContentType = null;
        user.DisplayName = null;
        user.Bio = null;
        user.FavoriteGenres = [];
        user.PasswordResetToken = null;
        user.PasswordResetExpiresAt = null;
        // Sai do plano de que fazia parte (se era titular, a assinatura já foi encerrada antes)
        user.SubscriptionId = null;

        await _dbContext.SaveChangesAsync();
        await transaction.CommitAsync();
        return true;
    }

    public async Task<bool> SetBirthDateAsync(Guid id, DateOnly birthDate)
    {
        var user = await GetByIdAsync(id);
        if (user == null)
            return false;

        user.BirthDate = birthDate;
        await _dbContext.SaveChangesAsync();
        return true;
    }

    public async Task<User?> GetByIdAsync(Guid id)
    {
        var user = await _dbContext.Users.FindAsync(id);
        return user;
    }
    
    public async Task<User?> GetByUsernameAsync(string username)
    {
        var user = await _dbContext.Users.Where(p => p.Name == username).FirstOrDefaultAsync();
        return user;
    }

    public async Task<User?> GetByEmailAsync(string email)
    {
        var normalizedEmail = email.Trim().ToUpper();
        var user = await _dbContext.Users.Where(p => p.Email.ToUpper() == normalizedEmail).FirstOrDefaultAsync();
        return user;
    }

    public async Task<User?> GetByPasswordResetTokenAsync(string token)
    {
        var user = await _dbContext.Users.Where(p => p.PasswordResetToken == token).FirstOrDefaultAsync();
        return user;
    }

    // Admins primeiro, depois por nome
    public async Task<List<User>> SearchAsync(string? query, bool onlyAdmins, int limit)
    {
        var users = _dbContext.Users
            .AsNoTracking()
            .Where(user => user.Name != ReservedUserNames.Removed);

        if (onlyAdmins)
            users = users.Where(user => user.IsAdmin);

        if (!string.IsNullOrWhiteSpace(query))
        {
            var pattern = $"%{query.Trim().Replace("\\", "\\\\").Replace("%", "\\%").Replace("_", "\\_")}%";
            users = users.Where(user =>
                EF.Functions.ILike(user.Name, pattern) || EF.Functions.ILike(user.Email, pattern));
        }

        return await users
            .OrderByDescending(user => user.IsAdmin)
            .ThenBy(user => user.Name)
            .Take(limit)
            .ToListAsync();
    }

    public async Task<bool> SetAdminAsync(Guid id, bool isAdmin)
    {
        var user = await GetByIdAsync(id);
        if (user == null || user.Name == ReservedUserNames.Removed)
            return false;

        user.IsAdmin = isAdmin;
        await _dbContext.SaveChangesAsync();
        return true;
    }
}
