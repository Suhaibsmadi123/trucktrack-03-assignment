namespace TruckTrack.Core.Security
{
    public interface IPasswordResetTokenService
    {
        string GenerateToken();
        string HashToken(string token);
    }
}
