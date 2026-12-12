using System.Runtime.CompilerServices;
using System.Text.Json;

using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.ChangeTracking;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using Microsoft.EntityFrameworkCore.Storage.ValueConversion;

using Wisp.Persistence.Entities;

namespace Wisp.Persistence.Configurations;

internal sealed class WorkflowConfiguration : IEntityTypeConfiguration<Workflow>
{
    private static readonly JsonSerializerOptions Json = new(JsonSerializerDefaults.Web);

    private static readonly ValueConverter<WorkflowGraph, string> AsJson = new(
        g => JsonSerializer.Serialize(g, Json),
        s => JsonSerializer.Deserialize<WorkflowGraph>(s, Json)!);

    private static readonly ValueComparer<WorkflowGraph> ByReference = new(
        (a, b) => ReferenceEquals(a, b),
        g => RuntimeHelpers.GetHashCode(g),
        g => g);

    public void Configure(EntityTypeBuilder<Workflow> builder)
    {
        builder.ToTable("workflows");
        builder.HasKey(x => x.Id);
        builder.Property(x => x.Name).HasMaxLength(64);
        builder.Property(x => x.Description).HasMaxLength(500);
        builder.Property(x => x.TriggerType).HasMaxLength(64);
        builder.Property(x => x.Version).IsRowVersion();
        builder.Property(x => x.Draft).HasColumnType("jsonb").HasConversion(AsJson, ByReference);
        builder.Property(x => x.Published).HasColumnType("jsonb").HasConversion(AsJson!, ByReference!);
        builder.HasIndex(x => new { x.GuildId, x.TriggerType });

        builder
            .HasOne(x => x.Guild)
            .WithMany()
            .HasForeignKey(x => x.GuildId)
            .OnDelete(DeleteBehavior.Cascade);
    }
}
