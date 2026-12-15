using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace Wisp.Persistence.Migrations;

/// <inheritdoc />
public partial class _20261215134833_RemoveJoinRoles : Migration
{
    /// <inheritdoc />
    protected override void Up(MigrationBuilder migrationBuilder)
    {
        migrationBuilder.DropTable(
            name: "join_roles");
    }

    /// <inheritdoc />
    protected override void Down(MigrationBuilder migrationBuilder)
    {
        migrationBuilder.CreateTable(
            name: "join_roles",
            columns: table => new
            {
                guild_id = table.Column<long>(type: "bigint", nullable: false),
                created_at = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: false),
                enabled = table.Column<bool>(type: "boolean", nullable: false),
                role_ids = table.Column<long[]>(type: "bigint[]", nullable: false),
                updated_at = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: false)
            },
            constraints: table =>
            {
                table.PrimaryKey("pk_join_roles", x => x.guild_id);
                table.ForeignKey(
                    name: "fk_join_roles_guilds_guild_id",
                    column: x => x.guild_id,
                    principalTable: "guilds",
                    principalColumn: "id",
                    onDelete: ReferentialAction.Cascade);
            });
    }
}
