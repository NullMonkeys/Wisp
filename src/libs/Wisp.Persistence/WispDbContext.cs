using System.Reflection;

using Microsoft.EntityFrameworkCore;

using Wisp.Persistence.Common;
using Wisp.Persistence.Entities;

namespace Wisp.Persistence;

public sealed class WispDbContext(DbContextOptions<WispDbContext> options) : DbContext(options)
{
    public DbSet<Guild> Guilds => Set<Guild>();
    public DbSet<GuildMemberSnapshot> GuildMemberSnapshots => Set<GuildMemberSnapshot>();

    public DbSet<TempVoice> TempVoice => Set<TempVoice>();
    public DbSet<TempVoicePreference> TempVoicePreferences => Set<TempVoicePreference>();
    public DbSet<TempChannel> TempChannels => Set<TempChannel>();

    public DbSet<JoinRoles> JoinRoles => Set<JoinRoles>();

    protected override void OnModelCreating(ModelBuilder modelBuilder)
    {
        base.OnModelCreating(modelBuilder);
        modelBuilder.ApplyConfigurationsFromAssembly(Assembly.GetExecutingAssembly());
    }

    protected override void ConfigureConventions(ModelConfigurationBuilder configurationBuilder)
    {
        base.ConfigureConventions(configurationBuilder);
        configurationBuilder.Properties<ulong>().HaveConversion<long>();
    }

    public override Task<int> SaveChangesAsync(
        bool acceptAllChangesOnSuccess,
        CancellationToken cancellationToken = default)
    {
        TouchModifiedEntities();
        return base.SaveChangesAsync(acceptAllChangesOnSuccess, cancellationToken);
    }

    public override Task<int> SaveChangesAsync(CancellationToken cancellationToken = new())
    {
        TouchModifiedEntities();
        return base.SaveChangesAsync(cancellationToken);
    }

    private void TouchModifiedEntities()
    {
        foreach (var entry in ChangeTracker.Entries<Entity>())
        {
            if (entry.State == EntityState.Modified)
                entry.Entity.Touch();
        }
    }
}