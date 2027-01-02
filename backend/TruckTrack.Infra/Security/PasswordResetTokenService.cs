using System.Security.Cryptography;
using System.Text;
using TruckTrack.Core.Security;

namespace TruckTrack.Infra.Security
{
    public class PasswordResetTokenService : IPasswordResetTokenService
    {
        public string GenerateToken()
        {
            return Convert.ToHexString(RandomNumberGenerator.GetBytes(32)).ToLowerInvariant();
        }

        public string HashToken(string token)
        {
            var hash = SHA256.HashData(Encoding.UTF8.GetBytes(token));
            return Convert.ToHexString(hash).ToLowerInvariant();
        }
    }
}
