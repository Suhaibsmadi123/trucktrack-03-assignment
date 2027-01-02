using Microsoft.EntityFrameworkCore;
using TruckTrack.Core.Entities;
using TruckTrack.Core.Repository;
using TruckTrack.Infra.Data;

namespace TruckTrack.Infra.Repository
{
    public class PasswordResetTokenRepository(AppDbContext db) : IPasswordResetTokenRepository
    {
        public async Task AddAsync(PasswordResetToken token)
        {
            await db.PasswordResetTokens.AddAsync(token);
        }

        public async Task SaveChangesAsync()
        {
            await db.SaveChangesAsync();
        }

        public async Task<PasswordResetToken?> GetByTokenHashAsync(string tokenHash)
        {
            return await db.PasswordResetTokens
                .AsNoTracking()
                .FirstOrDefaultAsync(token => token.TokenHash == tokenHash);
        }

        public async Task<bool> TryResetPasswordAsync(PasswordResetToken token, string newPasswordHash, DateTime usedAt)
        {
            await using var transaction = await db.Database.BeginTransactionAsync();

            // Check and consume the token in one update so two requests cannot use it twice.
            var tokenUpdated = await db.PasswordResetTokens
                .Where(t => t.Id == token.Id && t.UserId == token.UserId && t.TokenHash == token.TokenHash
                    && t.UsedAt == null && t.ExpiresAt > usedAt)
                .ExecuteUpdateAsync(s => s.SetProperty(t => t.UsedAt, usedAt));

            if (tokenUpdated == 0)
                return false;

            var userUpdated = await db.Users
                .Where(user => user.Id == token.UserId && user.IsActive)
                .ExecuteUpdateAsync(s => s
                    .SetProperty(user => user.PasswordHash, newPasswordHash)
                    .SetProperty(user => user.MustChangePassword, false));

            if (userUpdated == 0)
                return false;

            await transaction.CommitAsync();
            return true;
        }
    }
}
