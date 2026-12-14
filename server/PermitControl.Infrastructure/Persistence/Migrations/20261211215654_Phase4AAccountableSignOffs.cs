using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace PermitControl.Infrastructure.Persistence.Migrations
{
    /// <inheritdoc />
    public partial class Phase4AAccountableSignOffs : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.AddColumn<string>(
                name: "ConfirmationMethod",
                table: "permit_events",
                type: "character varying(40)",
                maxLength: 40,
                nullable: true);

            migrationBuilder.AddColumn<Guid>(
                name: "SessionId",
                table: "permit_events",
                type: "uuid",
                nullable: true);

            migrationBuilder.AddColumn<string>(
                name: "ConfirmationMethod",
                table: "permit_approvals",
                type: "character varying(40)",
                maxLength: 40,
                nullable: true);

            migrationBuilder.AddColumn<Guid>(
                name: "SessionId",
                table: "permit_approvals",
                type: "uuid",
                nullable: true);

            // Phase 4A cutover: enable explicit-session confirmation once replacement sign-off is deployed.
            migrationBuilder.Sql(
                """
                INSERT INTO permit_policies ("Key", "Enabled")
                VALUES ('RequirePinForLifecycleSignOff', FALSE)
                ON CONFLICT ("Key") DO UPDATE SET "Enabled" = FALSE;
                """);
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.Sql(
                """
                UPDATE permit_policies
                SET "Enabled" = TRUE
                WHERE "Key" = 'RequirePinForLifecycleSignOff';
                """);

            migrationBuilder.DropColumn(
                name: "ConfirmationMethod",
                table: "permit_events");

            migrationBuilder.DropColumn(
                name: "SessionId",
                table: "permit_events");

            migrationBuilder.DropColumn(
                name: "ConfirmationMethod",
                table: "permit_approvals");

            migrationBuilder.DropColumn(
                name: "SessionId",
                table: "permit_approvals");
        }
    }
}
