using Microsoft.EntityFrameworkCore;
using Npgsql;
using TruckTrack.Core.Entities;
using TruckTrack.Core.Exceptions;
using TruckTrack.Core.Repository;
using TruckTrack.Infra.Data;

namespace TruckTrack.Infra.Repository
{
    public class UserRepository(AppDbContext db) : IUserRepository
    {
        public async Task<User?> GetByEmailAsync(string email)
        {
            var normalizedEmail = email.Trim().ToLower();
            return await db.Users.AsNoTracking().Include(u => u.Role)
                .FirstOrDefaultAsync(u => u.Email.ToLower() == normalizedEmail);
        }

        public async Task<User?> GetByIdAsync(int id)
        {
            return await db.Users.Include(u => u.Role).FirstOrDefaultAsync(u => u.Id == id);
        }

        public async Task<List<User>> GetAllUsersAsync()
        {
            return await db.Users
                .AsNoTracking()
                .Include(u => u.Role)
                .OrderBy(u => u.Id)
                .ToListAsync();
        }

        public async Task<List<User>> SearchUsersAsync(string searchTerm)
        {
            var normalizedSearchTerm = searchTerm.Trim().ToLower();

            return await db.Users
                .AsNoTracking()
                .Include(u => u.Role)
                .Where(u =>
                    u.FullName.ToLower().Contains(normalizedSearchTerm) ||
                    u.Email.ToLower().Contains(normalizedSearchTerm) ||
                    u.PhoneNumber.Contains(normalizedSearchTerm))
                .OrderBy(u => u.Id)
                .ToListAsync();
        }

        // this returns only the role not the uses as well.
        public async Task<Role?> GetRoleByNameAsync(string roleName)
        {
            var normalizedRoleName = roleName.Trim().ToLower();
            return await db.Roles.FirstOrDefaultAsync(role => role.Name.ToLower() == normalizedRoleName);
        }

        public async Task AddAsync(User user)
        {
            await db.Users.AddAsync(user);
        }

        public async Task SaveChangesAsync()
        {
            try
            {
                await db.SaveChangesAsync();
            }
            catch (DbUpdateException ex) when (ex.InnerException is PostgresException
                { SqlState: PostgresErrorCodes.UniqueViolation, ConstraintName: "IX_Users_Email" })
            {
                // Another request may have saved the same email after our initial check.
                throw new ConflictException("A user with this email already exists.");
            }
        }
        public async Task<bool> LicenceNumberExistsAsync(string licenceNumber, int exceptUserId)
            => await db.Users.AnyAsync(u => u.LicenceNumber == licenceNumber && u.Id != exceptUserId);

        // get users with specific role. [their IDs] the ones that are active.
        public async Task<List<int>> GetActiveUserIdsByRoleAsync(string roleName)
        {
            return await db.Users
                .AsNoTracking()
                .Where(u => u.IsActive && u.Role.Name == roleName)
                .Select(u => u.Id)
                .ToListAsync();
        }
        public async Task<List<User>> GetDriversAsync()
{
    return await db.Users
        .AsNoTracking()
        .Where(u => u.Role.Name == RoleNames.Driver)
        .OrderBy(u => u.FullName)
        .ThenBy(u => u.Id)
        .ToListAsync();
}
    }
}
