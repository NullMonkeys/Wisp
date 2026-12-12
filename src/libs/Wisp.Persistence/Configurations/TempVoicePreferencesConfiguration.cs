using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

using Wisp.Persistence.Entities;

namespace Wisp.Persistence.Configurations;

internal sealed class TempVoicePreferencesConfiguration : IEntityTypeConfiguration<TempVoicePreference>
{
    public void Configure(EntityTypeBuilder<TempVoicePreference> builder)
    {
        builder.ToTable("temp_voice_preferences");
        builder.HasKey(x => new { x.GuildId, x.UserId });

        builder.Property(x => x.Name).HasMaxLength(100);
        builder.ComplexCollection(x => x.Overwrites, b => b.ToJson());

        builder
            .HasOne<Guild>()
            .WithMany()
            .HasForeignKey(x => x.GuildId)
            .OnDelete(DeleteBehavior.Cascade);
    }
}
