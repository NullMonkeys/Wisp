using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

using Wisp.Persistence.Entities;

namespace Wisp.Persistence.Configurations;

internal sealed class GuildMemberSnapshotConfiguration : IEntityTypeConfiguration<GuildMemberSnapshot>
{
    public void Configure(EntityTypeBuilder<GuildMemberSnapshot> builder)
    {
        builder.ToTable("guild_member_snapshots");
        builder.HasKey(x => new { x.GuildId, x.Date });

        builder
            .HasOne(x => x.Guild)
            .WithMany()
            .HasForeignKey(x => x.GuildId)
            .OnDelete(DeleteBehavior.Cascade);
    }
}
