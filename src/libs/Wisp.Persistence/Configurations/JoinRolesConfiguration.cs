using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

using Wisp.Persistence.Entities;

namespace Wisp.Persistence.Configurations;

internal sealed class JoinRolesConfiguration : IEntityTypeConfiguration<JoinRoles>
{
    public void Configure(EntityTypeBuilder<JoinRoles> builder)
    {
        builder.ToTable("join_roles");
        builder.HasKey(x => x.GuildId);

        builder
            .PrimitiveCollection(x => x.RoleIds)
            .ElementType(e => e.HasConversion<long>());

        builder
            .HasOne(x => x.Guild)
            .WithOne()
            .HasForeignKey<JoinRoles>(x => x.GuildId)
            .OnDelete(DeleteBehavior.Cascade);
    }
}
