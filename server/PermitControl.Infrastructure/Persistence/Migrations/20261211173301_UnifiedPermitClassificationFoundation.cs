using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

#pragma warning disable CA1814 // Prefer jagged arrays over multidimensional

namespace PermitControl.Infrastructure.Persistence.Migrations
{
    /// <inheritdoc />
    public partial class UnifiedPermitClassificationFoundation : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.CreateTable(
                name: "classification_definitions",
                columns: table => new
                {
                    Id = table.Column<Guid>(type: "uuid", nullable: false),
                    Code = table.Column<string>(type: "character varying(40)", maxLength: 40, nullable: false),
                    Name = table.Column<string>(type: "character varying(160)", maxLength: 160, nullable: false),
                    TitleFragment = table.Column<string>(type: "character varying(80)", maxLength: 80, nullable: false),
                    DisplayOrder = table.Column<int>(type: "integer", nullable: false),
                    Enabled = table.Column<bool>(type: "boolean", nullable: false),
                    IsSpecialty = table.Column<bool>(type: "boolean", nullable: false),
                    CreatedAt = table.Column<DateTimeOffset>(type: "timestamptz", nullable: false),
                    UpdatedAt = table.Column<DateTimeOffset>(type: "timestamptz", nullable: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_classification_definitions", x => x.Id);
                });

            migrationBuilder.CreateTable(
                name: "permit_classifications",
                columns: table => new
                {
                    Id = table.Column<Guid>(type: "uuid", nullable: false),
                    PermitId = table.Column<Guid>(type: "uuid", nullable: false),
                    PermitRevision = table.Column<int>(type: "integer", nullable: false),
                    ClassificationCode = table.Column<string>(type: "character varying(40)", maxLength: 40, nullable: false),
                    DisplayOrder = table.Column<int>(type: "integer", nullable: false),
                    Source = table.Column<string>(type: "character varying(40)", maxLength: 40, nullable: false),
                    CreatedAt = table.Column<DateTimeOffset>(type: "timestamptz", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_permit_classifications", x => x.Id);
                    table.ForeignKey(
                        name: "FK_permit_classifications_permits_PermitId",
                        column: x => x.PermitId,
                        principalTable: "permits",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                });

            migrationBuilder.InsertData(
                table: "classification_definitions",
                columns: new[] { "Id", "Code", "CreatedAt", "DisplayOrder", "Enabled", "IsSpecialty", "Name", "TitleFragment", "UpdatedAt" },
                values: new object[,]
                {
                    { new Guid("c1000001-0000-4000-8000-000000000001"), "EXCAVATION", new DateTimeOffset(new DateTime(2026, 12, 11, 0, 0, 0, 0, DateTimeKind.Unspecified), new TimeSpan(0, 0, 0, 0, 0)), 10, true, true, "Excavation", "EXCAVATION", null },
                    { new Guid("c1000002-0000-4000-8000-000000000002"), "HOT_WORK", new DateTimeOffset(new DateTime(2026, 12, 11, 0, 0, 0, 0, DateTimeKind.Unspecified), new TimeSpan(0, 0, 0, 0, 0)), 20, true, true, "Hot Work", "HOT WORK", null },
                    { new Guid("c1000003-0000-4000-8000-000000000003"), "CONFINED_SPACE", new DateTimeOffset(new DateTime(2026, 12, 11, 0, 0, 0, 0, DateTimeKind.Unspecified), new TimeSpan(0, 0, 0, 0, 0)), 30, true, true, "Confined Space", "CONFINED SPACE", null },
                    { new Guid("c1000004-0000-4000-8000-000000000004"), "OPENING_BLINDING", new DateTimeOffset(new DateTime(2026, 12, 11, 0, 0, 0, 0, DateTimeKind.Unspecified), new TimeSpan(0, 0, 0, 0, 0)), 40, true, true, "Opening / Blinding", "OPENING / BLINDING", null },
                    { new Guid("c1000005-0000-4000-8000-000000000005"), "LIVE_ELECTRICAL", new DateTimeOffset(new DateTime(2026, 12, 11, 0, 0, 0, 0, DateTimeKind.Unspecified), new TimeSpan(0, 0, 0, 0, 0)), 50, true, true, "Live Electrical", "LIVE ELECTRICAL", null },
                    { new Guid("c1000006-0000-4000-8000-000000000006"), "GENERAL_WORK", new DateTimeOffset(new DateTime(2026, 12, 11, 0, 0, 0, 0, DateTimeKind.Unspecified), new TimeSpan(0, 0, 0, 0, 0)), 100, true, false, "General Work", "GENERAL WORK", null }
                });

            migrationBuilder.InsertData(
                table: "permit_policies",
                columns: new[] { "Key", "Enabled" },
                values: new object[] { "RequirePinForLifecycleSignOff", true });

            migrationBuilder.CreateIndex(
                name: "IX_classification_definitions_Code",
                table: "classification_definitions",
                column: "Code",
                unique: true);

            migrationBuilder.CreateIndex(
                name: "IX_classification_definitions_DisplayOrder",
                table: "classification_definitions",
                column: "DisplayOrder");

            migrationBuilder.CreateIndex(
                name: "IX_permit_classifications_ClassificationCode",
                table: "permit_classifications",
                column: "ClassificationCode");

            migrationBuilder.CreateIndex(
                name: "IX_permit_classifications_PermitId_PermitRevision_Classificati~",
                table: "permit_classifications",
                columns: new[] { "PermitId", "PermitRevision", "ClassificationCode" },
                unique: true);

            migrationBuilder.CreateIndex(
                name: "IX_permit_classifications_PermitId_PermitRevision_DisplayOrder",
                table: "permit_classifications",
                columns: new[] { "PermitId", "PermitRevision", "DisplayOrder" });
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropTable(
                name: "classification_definitions");

            migrationBuilder.DropTable(
                name: "permit_classifications");

            migrationBuilder.DeleteData(
                table: "permit_policies",
                keyColumn: "Key",
                keyValue: "RequirePinForLifecycleSignOff");
        }
    }
}
