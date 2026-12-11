using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace PermitControl.Infrastructure.Persistence.Migrations
{
    /// <inheritdoc />
    public partial class PlantPermittingWorkflow : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.AddColumn<string>(
                name: "Classification",
                table: "ppe_definitions",
                type: "character varying(40)",
                maxLength: 40,
                nullable: false,
                defaultValue: "ADDITIONAL");

            migrationBuilder.AddColumn<string>(
                name: "AdminReviewState",
                table: "permits",
                type: "character varying(40)",
                maxLength: 40,
                nullable: false,
                defaultValue: "NONE");

            migrationBuilder.AddColumn<string>(
                name: "EquipmentTag",
                table: "permits",
                type: "character varying(80)",
                maxLength: 80,
                nullable: true);

            migrationBuilder.AddColumn<DateTimeOffset>(
                name: "ReviewedAt",
                table: "permits",
                type: "timestamptz",
                nullable: true);

            migrationBuilder.AddColumn<Guid>(
                name: "ReviewedBy",
                table: "permits",
                type: "uuid",
                nullable: true);

            migrationBuilder.CreateTable(
                name: "permit_closeout_items",
                columns: table => new
                {
                    Id = table.Column<Guid>(type: "uuid", nullable: false),
                    PermitId = table.Column<Guid>(type: "uuid", nullable: false),
                    Code = table.Column<string>(type: "character varying(40)", maxLength: 40, nullable: false),
                    Completed = table.Column<bool>(type: "boolean", nullable: false),
                    NotApplicable = table.Column<bool>(type: "boolean", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_permit_closeout_items", x => x.Id);
                    table.ForeignKey(
                        name: "FK_permit_closeout_items_permits_PermitId",
                        column: x => x.PermitId,
                        principalTable: "permits",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                });

            migrationBuilder.UpdateData(
                table: "permit_policies",
                keyColumn: "Key",
                keyValue: "AllowSelfAuthorization",
                column: "Enabled",
                value: true);

            migrationBuilder.InsertData(
                table: "roles",
                columns: new[] { "Id", "Name" },
                values: new object[] { new Guid("a0000009-0000-4000-8000-000000000009"), "CLOSED_PERMIT_REVIEWER" });

            migrationBuilder.CreateIndex(
                name: "IX_permit_closeout_items_PermitId_Code",
                table: "permit_closeout_items",
                columns: new[] { "PermitId", "Code" },
                unique: true);
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropTable(
                name: "permit_closeout_items");

            migrationBuilder.DeleteData(
                table: "roles",
                keyColumn: "Id",
                keyValue: new Guid("a0000009-0000-4000-8000-000000000009"));

            migrationBuilder.DropColumn(
                name: "Classification",
                table: "ppe_definitions");

            migrationBuilder.DropColumn(
                name: "AdminReviewState",
                table: "permits");

            migrationBuilder.DropColumn(
                name: "EquipmentTag",
                table: "permits");

            migrationBuilder.DropColumn(
                name: "ReviewedAt",
                table: "permits");

            migrationBuilder.DropColumn(
                name: "ReviewedBy",
                table: "permits");

            migrationBuilder.UpdateData(
                table: "permit_policies",
                keyColumn: "Key",
                keyValue: "AllowSelfAuthorization",
                column: "Enabled",
                value: false);
        }
    }
}
