using TruckTrack.Core.Entities;

namespace TruckTrack.Core.Repository
{
    public interface IPasswordResetTokenRepository
    {
        Task AddAsync(PasswordResetToken token);
        Task SaveChangesAsync();
        Task<PasswordResetToken?> GetByTokenHashAsync(string tokenHash);

        // Update the password and mark the token as used in one transaction.
        // Return false if the token has expired or was already used.
        Task<bool> TryResetPasswordAsync(PasswordResetToken token, string newPasswordHash, DateTime usedAt);
    }
}
