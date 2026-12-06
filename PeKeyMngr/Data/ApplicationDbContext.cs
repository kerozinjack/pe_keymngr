using Microsoft.AspNetCore.Identity.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore;
using PeKeyMngr.Models;

namespace PeKeyMngr.Data
{
    public class ApplicationDbContext(
       DbContextOptions<ApplicationDbContext> options, AuditActorProvider? auditActorProvider)
       : IdentityDbContext<ApplicationUser>(options)
    {
#pragma warning disable CS8618 // Non-nullable field must contain a non-null value when exiting constructor. Consider adding the 'required' modifier or declaring as nullable.
#pragma warning disable CS0108 // Member hides inherited member; missing new keyword
        public DbSet<Role> CustomRoles { get; set; }
        public DbSet<Key> Keys { get; set; }
        public DbSet<Equipment> Equipments { get; set; }
        public DbSet<Room> Rooms { get; set; }
        public DbSet<MaintenanceWindow> MaintenanceWindows { get; set; }
        public DbSet<AuditLog> AuditLogs { get; set; }
        public DbSet<KeyTransaction> KeyTransactions { get; set; }
        public DbSet<Reservation> Reservations { get; set; }
        public DbSet<IssueTicket> IssueTickets { get; set; }
#pragma warning restore CS0108 // Member hides inherited member; missing new keyword
#pragma warning restore CS8618 // Non-nullable field must contain a non-null value when exiting constructor. Consider adding the 'required' modifier or declaring as nullable.

        public override int SaveChanges(bool acceptAllChangesOnSuccess)
        {
            if (auditActorProvider is not null)
            {
                List<AuditLog> auditEntries = AuditChangeCollector.Collect(
                    this, auditActorProvider.GetActorFromRequest());
                AuditLogs.AddRange(auditEntries);
            }
            //EF core mentes
            return base.SaveChanges(acceptAllChangesOnSuccess);
        }

        public override async Task<int> SaveChangesAsync(
            bool acceptAllChangesOnSuccess, CancellationToken cancellationToken = default)
        {
            if (auditActorProvider is not null)
            {
                //bejelentkezett felhasznalo.
                string actor = await auditActorProvider.GetActorAsync();
                // esemeny
                List<AuditLog> auditEntries = await AuditChangeCollector.CollectAsync(
                    this, actor, cancellationToken);
                AuditLogs.AddRange(auditEntries);
            }
            return await base.SaveChangesAsync(acceptAllChangesOnSuccess, cancellationToken);
        }

        protected override void OnModelCreating(ModelBuilder builder)
        {
            base.OnModelCreating(builder);
            builder.Entity<ApplicationUser>()
                .HasMany(u => u.Roles)
                .WithMany()
                .UsingEntity<Dictionary<string, object>>(
                    "UserRole",
                    role => role.HasOne<Role>().WithMany().HasForeignKey("RoleId"),
                    user => user.HasOne<ApplicationUser>().WithMany().HasForeignKey("UserId"),
                    join =>
                    {
                        join.ToTable("UserRole");
                        join.HasKey("UserId", "RoleId");
                    }
            );
            builder.Entity<Key>()
                .HasMany(k => k.RequiredRoles)
                .WithMany()
                .UsingEntity(j => j.ToTable("KeyRole"));
            builder.Entity<Key>()
                .HasMany(k => k.AssignedRooms)
                .WithMany()
                .UsingEntity(j => j.ToTable("KeyRoom"));
            builder.Entity<Room>()
                .HasMany(r => r.Equipments)
                .WithMany()
                .UsingEntity(j => j.ToTable("RoomEquipment"));
            builder.Entity<MaintenanceWindow>()
                .HasMany(m => m.AffectedRooms)
                .WithMany()
                .UsingEntity(j => j.ToTable("MaintenanceRoom"));
            builder.Entity<Reservation>()
                .HasMany(r => r.Equipments)
                .WithMany()
                .UsingEntity(j => j.ToTable("ReservationEquipment"));

            builder.Entity<AuditLog>()
                .Property(x => x.LogId)
                .HasConversion(
                    id => id.ToString("D").ToLowerInvariant(),
                    value => Guid.Parse(value));
            builder.Entity<Equipment>()
                .Property(x => x.EquipmentId)
                .HasConversion(
                    id => id.ToString("D").ToLowerInvariant(),
                    value => Guid.Parse(value));
            builder.Entity<IssueTicket>()
                .Property(x => x.TicketId)
                .HasConversion(
                    id => id.ToString("D").ToLowerInvariant(),
                    value => Guid.Parse(value));
            builder.Entity<Key>()
                .Property(x => x.KeyId)
                .HasConversion(
                    id => id.ToString("D").ToLowerInvariant(),
                    value => Guid.Parse(value));
            builder.Entity<MaintenanceWindow>()
                .Property(x => x.MaintenanceWindowId)
                .HasConversion(
                    id => id.ToString("D").ToLowerInvariant(),
                    value => Guid.Parse(value));
            builder.Entity<Reservation>()
                .Property(x => x.ReservationId)
                .HasConversion(
                    id => id.ToString("D").ToLowerInvariant(),
                    value => Guid.Parse(value));
            builder.Entity<Role>()
                .Property(x => x.RoleId)
                .HasConversion(
                    id => id.ToString("D").ToLowerInvariant(),
                    value => Guid.Parse(value));
            builder.Entity<Room>()
                .Property(x => x.RoomId)
                .HasConversion(
                    id => id.ToString("D").ToLowerInvariant(),
                    value => Guid.Parse(value));
        }
    }
}