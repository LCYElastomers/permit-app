using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace PermitControl.Infrastructure.Persistence.Migrations
{
    /// <inheritdoc />
    public partial class Phase4APersonnelSignOffs : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.AddColumn<DateTimeOffset>(
                name: "InvalidatedAt",
                table: "permit_approvals",
                type: "timestamptz",
                nullable: true);

            migrationBuilder.CreateTable(
                name: "permit_signature_artifacts",
                columns: table => new
                {
                    Id = table.Column<Guid>(type: "uuid", nullable: false),
                    MediaType = table.Column<string>(type: "character varying(80)", maxLength: 80, nullable: false),
                    StrokeData = table.Column<string>(type: "text", nullable: false),
                    CapturedAt = table.Column<DateTimeOffset>(type: "timestamptz", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_permit_signature_artifacts", x => x.Id);
                });

            migrationBuilder.CreateTable(
                name: "permit_signatures",
                columns: table => new
                {
                    Id = table.Column<Guid>(type: "uuid", nullable: false),
                    PermitId = table.Column<Guid>(type: "uuid", nullable: false),
                    PermitRevision = table.Column<int>(type: "integer", nullable: false),
                    Role = table.Column<string>(type: "character varying(80)", maxLength: 80, nullable: false),
                    PrintedName = table.Column<string>(type: "character varying(160)", maxLength: 160, nullable: false),
                    SignerUserId = table.Column<Guid>(type: "uuid", nullable: true),
                    FacilitatingUserId = table.Column<Guid>(type: "uuid", nullable: false),
                    SignedAt = table.Column<DateTimeOffset>(type: "timestamptz", nullable: false),
                    ConfirmationMethod = table.Column<string>(type: "character varying(40)", maxLength: 40, nullable: false),
                    ArtifactId = table.Column<Guid>(type: "uuid", nullable: true),
                    InvalidatedAt = table.Column<DateTimeOffset>(type: "timestamptz", nullable: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_permit_signatures", x => x.Id);
                    table.ForeignKey(
                        name: "FK_permit_signatures_permit_signature_artifacts_ArtifactId",
                        column: x => x.ArtifactId,
                        principalTable: "permit_signature_artifacts",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "FK_permit_signatures_permits_PermitId",
                        column: x => x.PermitId,
                        principalTable: "permits",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "FK_permit_signatures_users_FacilitatingUserId",
                        column: x => x.FacilitatingUserId,
                        principalTable: "users",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "FK_permit_signatures_users_SignerUserId",
                        column: x => x.SignerUserId,
                        principalTable: "users",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                });

            migrationBuilder.CreateIndex(
                name: "IX_permit_signatures_ArtifactId",
                table: "permit_signatures",
                column: "ArtifactId");

            migrationBuilder.CreateIndex(
                name: "IX_permit_signatures_FacilitatingUserId",
                table: "permit_signatures",
                column: "FacilitatingUserId");

            migrationBuilder.CreateIndex(
                name: "IX_permit_signatures_PermitId_PermitRevision_Role",
                table: "permit_signatures",
                columns: new[] { "PermitId", "PermitRevision", "Role" });

            migrationBuilder.CreateIndex(
                name: "IX_permit_signatures_SignerUserId",
                table: "permit_signatures",
                column: "SignerUserId");
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropTable(
                name: "permit_signatures");

            migrationBuilder.DropTable(
                name: "permit_signature_artifacts");

            migrationBuilder.DropColumn(
                name: "InvalidatedAt",
                table: "permit_approvals");
        }
    }
}
