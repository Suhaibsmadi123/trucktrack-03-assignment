using Microsoft.EntityFrameworkCore;
using TruckTrack.Core.Entities;

namespace TruckTrack.Infra.Data;

public class AppDbContext(DbContextOptions<AppDbContext> options) : DbContext(options)
{
    public DbSet<Role> Roles => Set<Role>();
    public DbSet<User> Users => Set<User>();
    public DbSet<PasswordResetToken> PasswordResetTokens => Set<PasswordResetToken>();
    public DbSet<Customer> Customers => Set<Customer>();
    public DbSet<Zone> Zones => Set<Zone>();
    public DbSet<Truck> Trucks => Set<Truck>();
    public DbSet<Trip> Trips => Set<Trip>();
    public DbSet<TripStop> TripStops => Set<TripStop>();
    public DbSet<LocationPing> LocationPings => Set<LocationPing>();
    public DbSet<Alert> Alerts => Set<Alert>();
    public DbSet<Notification> Notifications => Set<Notification>();
    public DbSet<AuditLog> AuditLogs => Set<AuditLog>();

    protected override void OnModelCreating(ModelBuilder modelBuilder)
    {
        modelBuilder.ApplyConfigurationsFromAssembly(typeof(AppDbContext).Assembly);
    }

    protected override void OnConfiguring(DbContextOptionsBuilder optionsBuilder)
    {
        optionsBuilder.UseSeeding((context, _) =>
        {
            if (!context.Set<Role>().Any())
            {
                context.Set<Role>().AddRange(
                    new Role { Name = RoleNames.Admin },
                    new Role { Name = RoleNames.Dispatcher },
                    new Role { Name = RoleNames.Driver }
                );
                context.SaveChanges();
            }

            DatabaseSeeder.Seed(context);
        });
    }
}