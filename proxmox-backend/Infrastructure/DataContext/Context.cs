using Microsoft.AspNetCore.Identity.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore;
using ProxmoxProvisioner.API.Domain.Entities;
using ProxmoxProvisioner.API.Models;

namespace ProxmoxProvisioner.API.Infrastructure.DataContext;

public class ApplicationDbContext : IdentityDbContext<AppUser, AppRole, string>
{
    public DbSet<PveServer> Servers => Set<PveServer>();
    public DbSet<DatabaseRecord> Databases => Set<DatabaseRecord>();
    public DbSet<BackupJob> BackupJobs => Set<BackupJob>();
    public DbSet<WgClient> WgClients => Set<WgClient>();

    public ApplicationDbContext(DbContextOptions<ApplicationDbContext> options) : base(options)
    {
    }

    protected override void OnModelCreating(ModelBuilder builder)
    {
        base.OnModelCreating(builder);

        builder.Entity<AppUser>().ToTable("dbs000_user");
        builder.Entity<AppRole>().ToTable("dbs000_role");
        builder.Entity<Microsoft.AspNetCore.Identity.IdentityUserRole<string>>().ToTable("dbs000_user_role");
        builder.Entity<Microsoft.AspNetCore.Identity.IdentityUserClaim<string>>().ToTable("dbs000_user_claim");
        builder.Entity<Microsoft.AspNetCore.Identity.IdentityUserLogin<string>>().ToTable("dbs000_user_login");
        builder.Entity<Microsoft.AspNetCore.Identity.IdentityUserToken<string>>().ToTable("dbs000_user_token");
        builder.Entity<Microsoft.AspNetCore.Identity.IdentityRoleClaim<string>>().ToTable("dbs000_role_claim");

        builder.Entity<PveServer>()
            .HasIndex(server => new { server.IsActive, server.Code });

        builder.Entity<PveServer>()
            .HasIndex(server => new { server.IsActive, server.OwnerId });

        builder.Entity<PveServer>()
            .HasIndex(server => server.ProxmoxVmid)
            .IsUnique()
            .HasFilter("pveserver_isactive = true");

        builder.Entity<DatabaseRecord>()
            .HasIndex(db => new { db.IsActive, db.Name });

        builder.Entity<DatabaseRecord>()
            .HasIndex(db => new { db.IsActive, db.OwnerId });

        builder.Entity<BackupJob>()
            .HasIndex(bj => new { bj.DatabaseName, bj.Status });

        builder.Entity<WgClient>()
            .HasIndex(client => new { client.IsActive, client.OwnerId });

        builder.Entity<WgClient>()
            .HasIndex(client => client.WgClientId)
            .IsUnique()
            .HasFilter("wgclient_isactive = true");
    }
}
