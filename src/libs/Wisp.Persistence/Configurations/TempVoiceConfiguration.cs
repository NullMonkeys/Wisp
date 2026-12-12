using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

using Wisp.Persistence.Entities;

namespace Wisp.Persistence.Configurations;

internal sealed class TempVoiceConfiguration : IEntityTypeConfiguration<TempVoice>
{
    public void Configure(EntityTypeBuilder<TempVoice> builder)
    {
        builder.ToTable("temp_voice");

        builder.HasKey(x => x.GuildId);
        builder.HasIndex(x => x.ChannelId).IsUnique();

        builder
            .HasOne(x => x.Guild)
            .WithOne()
            .HasForeignKey<TempVoice>(x => x.GuildId)
            .OnDelete(DeleteBehavior.Cascade);
    }
}
