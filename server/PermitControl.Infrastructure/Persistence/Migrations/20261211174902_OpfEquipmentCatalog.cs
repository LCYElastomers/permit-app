using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace PermitControl.Infrastructure.Persistence.Migrations
{
    /// <inheritdoc />
    public partial class OpfEquipmentCatalog : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.CreateTable(
                name: "opf_equipment",
                columns: table => new
                {
                    Id = table.Column<Guid>(type: "uuid", nullable: false),
                    EquipmentNumber = table.Column<string>(type: "character varying(80)", maxLength: 80, nullable: false),
                    Description = table.Column<string>(type: "character varying(500)", maxLength: 500, nullable: true),
                    FunctLocation = table.Column<string>(type: "character varying(160)", maxLength: 160, nullable: true),
                    Active = table.Column<bool>(type: "boolean", nullable: false),
                    SyncedAt = table.Column<DateTimeOffset>(type: "timestamptz", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_opf_equipment", x => x.Id);
                });

            migrationBuilder.CreateTable(
                name: "opf_equipment_commands",
                columns: table => new
                {
                    Id = table.Column<Guid>(type: "uuid", nullable: false),
                    Kind = table.Column<string>(type: "character varying(40)", maxLength: 40, nullable: false),
                    Status = table.Column<string>(type: "character varying(40)", maxLength: 40, nullable: false),
                    RequestedBy = table.Column<Guid>(type: "uuid", nullable: true),
                    RequestedAt = table.Column<DateTimeOffset>(type: "timestamptz", nullable: false),
                    StartedAt = table.Column<DateTimeOffset>(type: "timestamptz", nullable: true),
                    CompletedAt = table.Column<DateTimeOffset>(type: "timestamptz", nullable: true),
                    ResultCode = table.Column<string>(type: "character varying(80)", maxLength: 80, nullable: true),
                    ResultSummary = table.Column<string>(type: "character varying(200)", maxLength: 200, nullable: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_opf_equipment_commands", x => x.Id);
                });

            migrationBuilder.CreateTable(
                name: "opf_equipment_integration_status",
                columns: table => new
                {
                    Id = table.Column<int>(type: "integer", nullable: false),
                    SqlServerConnectionState = table.Column<string>(type: "character varying(40)", maxLength: 40, nullable: false),
                    CatalogState = table.Column<string>(type: "character varying(40)", maxLength: 40, nullable: false),
                    LastSuccessfulRefreshAt = table.Column<DateTimeOffset>(type: "timestamptz", nullable: true),
                    EquipmentCount = table.Column<int>(type: "integer", nullable: false),
                    LastErrorCode = table.Column<string>(type: "character varying(80)", maxLength: 80, nullable: true),
                    LastErrorSummary = table.Column<string>(type: "character varying(200)", maxLength: 200, nullable: true),
                    LastCheckAt = table.Column<DateTimeOffset>(type: "timestamptz", nullable: true),
                    LastAttemptAt = table.Column<DateTimeOffset>(type: "timestamptz", nullable: true),
                    UpdatedAt = table.Column<DateTimeOffset>(type: "timestamptz", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_opf_equipment_integration_status", x => x.Id);
                });

            migrationBuilder.CreateTable(
                name: "opf_equipment_sync_runs",
                columns: table => new
                {
                    Id = table.Column<Guid>(type: "uuid", nullable: false),
                    Kind = table.Column<string>(type: "character varying(40)", maxLength: 40, nullable: false),
                    Outcome = table.Column<string>(type: "character varying(40)", maxLength: 40, nullable: false),
                    RowsRead = table.Column<int>(type: "integer", nullable: false),
                    RowsUpserted = table.Column<int>(type: "integer", nullable: false),
                    ErrorCode = table.Column<string>(type: "character varying(80)", maxLength: 80, nullable: true),
                    ErrorSummary = table.Column<string>(type: "character varying(200)", maxLength: 200, nullable: true),
                    StartedAt = table.Column<DateTimeOffset>(type: "timestamptz", nullable: false),
                    CompletedAt = table.Column<DateTimeOffset>(type: "timestamptz", nullable: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_opf_equipment_sync_runs", x => x.Id);
                });

            migrationBuilder.InsertData(
                table: "opf_equipment_integration_status",
                columns: new[] { "Id", "CatalogState", "EquipmentCount", "LastAttemptAt", "LastCheckAt", "LastErrorCode", "LastErrorSummary", "LastSuccessfulRefreshAt", "SqlServerConnectionState", "UpdatedAt" },
                values: new object[] { 1, "NEVER_SYNCED", 0, null, null, null, null, null, "UNKNOWN", new DateTimeOffset(new DateTime(2026, 12, 11, 0, 0, 0, 0, DateTimeKind.Unspecified), new TimeSpan(0, 0, 0, 0, 0)) });

            migrationBuilder.CreateIndex(
                name: "IX_opf_equipment_Active",
                table: "opf_equipment",
                column: "Active");

            migrationBuilder.CreateIndex(
                name: "IX_opf_equipment_Description",
                table: "opf_equipment",
                column: "Description");

            migrationBuilder.CreateIndex(
                name: "IX_opf_equipment_EquipmentNumber",
                table: "opf_equipment",
                column: "EquipmentNumber",
                unique: true);

            migrationBuilder.CreateIndex(
                name: "IX_opf_equipment_commands_Status_RequestedAt",
                table: "opf_equipment_commands",
                columns: new[] { "Status", "RequestedAt" });

            migrationBuilder.CreateIndex(
                name: "IX_opf_equipment_sync_runs_StartedAt",
                table: "opf_equipment_sync_runs",
                column: "StartedAt");
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropTable(
                name: "opf_equipment");

            migrationBuilder.DropTable(
                name: "opf_equipment_commands");

            migrationBuilder.DropTable(
                name: "opf_equipment_integration_status");

            migrationBuilder.DropTable(
                name: "opf_equipment_sync_runs");
        }
    }
}
