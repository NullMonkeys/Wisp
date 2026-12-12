using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace Wisp.Persistence.Migrations;

/// <inheritdoc />
public partial class _20261212183033_AddWorkflows : Migration
{
    /// <inheritdoc />
    protected override void Up(MigrationBuilder migrationBuilder)
    {
        migrationBuilder.CreateTable(
            name: "workflows",
            columns: table => new
            {
                id = table.Column<Guid>(type: "uuid", nullable: false),
                guild_id = table.Column<long>(type: "bigint", nullable: false),
                name = table.Column<string>(type: "character varying(64)", maxLength: 64, nullable: false),
                description = table.Column<string>(type: "character varying(500)", maxLength: 500, nullable: true),
                draft = table.Column<string>(type: "jsonb", nullable: false),
                published = table.Column<string>(type: "jsonb", nullable: true),
                published_at = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: true),
                trigger_type = table.Column<string>(type: "character varying(64)", maxLength: 64, nullable: true),
                enabled = table.Column<bool>(type: "boolean", nullable: false),
                xmin = table.Column<uint>(type: "xid", rowVersion: true, nullable: false),
                created_at = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: false),
                updated_at = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: false)
            },
            constraints: table =>
            {
                table.PrimaryKey("pk_workflows", x => x.id);
                table.ForeignKey(
                    name: "fk_workflows_guilds_guild_id",
                    column: x => x.guild_id,
                    principalTable: "guilds",
                    principalColumn: "id",
                    onDelete: ReferentialAction.Cascade);
            });

        migrationBuilder.CreateTable(
            name: "workflow_runs",
            columns: table => new
            {
                id = table.Column<Guid>(type: "uuid", nullable: false),
                workflow_id = table.Column<Guid>(type: "uuid", nullable: false),
                guild_id = table.Column<long>(type: "bigint", nullable: false),
                test = table.Column<bool>(type: "boolean", nullable: false),
                status = table.Column<int>(type: "integer", nullable: false),
                summary = table.Column<string>(type: "character varying(200)", maxLength: 200, nullable: false),
                duration = table.Column<TimeSpan>(type: "interval", nullable: false),
                created_at = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: false),
                updated_at = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: false),
                steps = table.Column<string>(type: "jsonb", nullable: false)
            },
            constraints: table =>
            {
                table.PrimaryKey("pk_workflow_runs", x => x.id);
                table.ForeignKey(
                    name: "fk_workflow_runs_workflows_workflow_id",
                    column: x => x.workflow_id,
                    principalTable: "workflows",
                    principalColumn: "id",
                    onDelete: ReferentialAction.Cascade);
            });

        migrationBuilder.CreateIndex(
            name: "ix_workflow_runs_workflow_id_created_at",
            table: "workflow_runs",
            columns: new[] { "workflow_id", "created_at" });

        migrationBuilder.CreateIndex(
            name: "ix_workflows_guild_id_trigger_type",
            table: "workflows",
            columns: new[] { "guild_id", "trigger_type" });
    }

    /// <inheritdoc />
    protected override void Down(MigrationBuilder migrationBuilder)
    {
        migrationBuilder.DropTable(
            name: "workflow_runs");

        migrationBuilder.DropTable(
            name: "workflows");
    }
}
