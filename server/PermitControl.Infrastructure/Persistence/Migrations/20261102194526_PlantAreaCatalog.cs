using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace PermitControl.Infrastructure.Persistence.Migrations
{
    /// <inheritdoc />
    public partial class PlantAreaCatalog : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.AddColumn<string>(
                name: "OtherAreaDescription",
                table: "permits",
                type: "character varying(120)",
                maxLength: 120,
                nullable: true);

            migrationBuilder.AddColumn<int>(
                name: "DisplayOrder",
                table: "areas",
                type: "integer",
                nullable: false,
                defaultValue: 0);

            migrationBuilder.CreateIndex(
                name: "IX_areas_DisplayOrder_Name",
                table: "areas",
                columns: new[] { "DisplayOrder", "Name" });

            // Reconcile the stakeholder-confirmed Area catalog without duplicating names.
            // Existing exact-name rows keep their UUID. Missing rows receive stable seed UUIDs.
            migrationBuilder.Sql(
                """
                UPDATE areas SET "DisplayOrder" = 1, "Enabled" = TRUE, "UpdatedAt" = TIMESTAMPTZ '2026-11-02 00:00:00+00' WHERE "Name" = '100';
                INSERT INTO areas ("Id", "Name", "Enabled", "DisplayOrder", "UpdatedAt")
                SELECT 'aa000100-0000-4000-8000-000000000100', '100', TRUE, 1, TIMESTAMPTZ '2026-11-02 00:00:00+00'
                WHERE NOT EXISTS (SELECT 1 FROM areas WHERE "Name" = '100');

                UPDATE areas SET "DisplayOrder" = 2, "Enabled" = TRUE, "UpdatedAt" = TIMESTAMPTZ '2026-11-02 00:00:00+00' WHERE "Name" = '200';
                INSERT INTO areas ("Id", "Name", "Enabled", "DisplayOrder", "UpdatedAt")
                SELECT 'aa000200-0000-4000-8000-000000000200', '200', TRUE, 2, TIMESTAMPTZ '2026-11-02 00:00:00+00'
                WHERE NOT EXISTS (SELECT 1 FROM areas WHERE "Name" = '200');

                UPDATE areas SET "DisplayOrder" = 3, "Enabled" = TRUE, "UpdatedAt" = TIMESTAMPTZ '2026-11-02 00:00:00+00' WHERE "Name" = '300';
                INSERT INTO areas ("Id", "Name", "Enabled", "DisplayOrder", "UpdatedAt")
                SELECT 'aa000300-0000-4000-8000-000000000300', '300', TRUE, 3, TIMESTAMPTZ '2026-11-02 00:00:00+00'
                WHERE NOT EXISTS (SELECT 1 FROM areas WHERE "Name" = '300');

                UPDATE areas SET "DisplayOrder" = 4, "Enabled" = TRUE, "UpdatedAt" = TIMESTAMPTZ '2026-11-02 00:00:00+00' WHERE "Name" = '400';
                INSERT INTO areas ("Id", "Name", "Enabled", "DisplayOrder", "UpdatedAt")
                SELECT 'aa000400-0000-4000-8000-000000000400', '400', TRUE, 4, TIMESTAMPTZ '2026-11-02 00:00:00+00'
                WHERE NOT EXISTS (SELECT 1 FROM areas WHERE "Name" = '400');

                UPDATE areas SET "DisplayOrder" = 5, "Enabled" = TRUE, "UpdatedAt" = TIMESTAMPTZ '2026-11-02 00:00:00+00' WHERE "Name" = '500';
                INSERT INTO areas ("Id", "Name", "Enabled", "DisplayOrder", "UpdatedAt")
                SELECT 'aa000500-0000-4000-8000-000000000500', '500', TRUE, 5, TIMESTAMPTZ '2026-11-02 00:00:00+00'
                WHERE NOT EXISTS (SELECT 1 FROM areas WHERE "Name" = '500');

                UPDATE areas SET "DisplayOrder" = 6, "Enabled" = TRUE, "UpdatedAt" = TIMESTAMPTZ '2026-11-02 00:00:00+00' WHERE "Name" = '600';
                INSERT INTO areas ("Id", "Name", "Enabled", "DisplayOrder", "UpdatedAt")
                SELECT 'aa000600-0000-4000-8000-000000000600', '600', TRUE, 6, TIMESTAMPTZ '2026-11-02 00:00:00+00'
                WHERE NOT EXISTS (SELECT 1 FROM areas WHERE "Name" = '600');

                UPDATE areas SET "DisplayOrder" = 7, "Enabled" = TRUE, "UpdatedAt" = TIMESTAMPTZ '2026-11-02 00:00:00+00' WHERE "Name" = '700';
                INSERT INTO areas ("Id", "Name", "Enabled", "DisplayOrder", "UpdatedAt")
                SELECT 'aa000700-0000-4000-8000-000000000700', '700', TRUE, 7, TIMESTAMPTZ '2026-11-02 00:00:00+00'
                WHERE NOT EXISTS (SELECT 1 FROM areas WHERE "Name" = '700');

                UPDATE areas SET "DisplayOrder" = 8, "Enabled" = TRUE, "UpdatedAt" = TIMESTAMPTZ '2026-11-02 00:00:00+00' WHERE "Name" = '800';
                INSERT INTO areas ("Id", "Name", "Enabled", "DisplayOrder", "UpdatedAt")
                SELECT 'aa000800-0000-4000-8000-000000000800', '800', TRUE, 8, TIMESTAMPTZ '2026-11-02 00:00:00+00'
                WHERE NOT EXISTS (SELECT 1 FROM areas WHERE "Name" = '800');

                UPDATE areas SET "DisplayOrder" = 9, "Enabled" = TRUE, "UpdatedAt" = TIMESTAMPTZ '2026-11-02 00:00:00+00' WHERE "Name" = '900';
                INSERT INTO areas ("Id", "Name", "Enabled", "DisplayOrder", "UpdatedAt")
                SELECT 'aa000900-0000-4000-8000-000000000900', '900', TRUE, 9, TIMESTAMPTZ '2026-11-02 00:00:00+00'
                WHERE NOT EXISTS (SELECT 1 FROM areas WHERE "Name" = '900');

                UPDATE areas SET "DisplayOrder" = 10, "Enabled" = TRUE, "UpdatedAt" = TIMESTAMPTZ '2026-11-02 00:00:00+00' WHERE "Name" = 'Plant Admin';
                INSERT INTO areas ("Id", "Name", "Enabled", "DisplayOrder", "UpdatedAt")
                SELECT 'aa000a01-0000-4000-8000-000000000a01', 'Plant Admin', TRUE, 10, TIMESTAMPTZ '2026-11-02 00:00:00+00'
                WHERE NOT EXISTS (SELECT 1 FROM areas WHERE "Name" = 'Plant Admin');

                UPDATE areas SET "DisplayOrder" = 11, "Enabled" = TRUE, "UpdatedAt" = TIMESTAMPTZ '2026-11-02 00:00:00+00' WHERE "Name" = 'Reaction Lab';
                INSERT INTO areas ("Id", "Name", "Enabled", "DisplayOrder", "UpdatedAt")
                SELECT 'aa000a02-0000-4000-8000-000000000a02', 'Reaction Lab', TRUE, 11, TIMESTAMPTZ '2026-11-02 00:00:00+00'
                WHERE NOT EXISTS (SELECT 1 FROM areas WHERE "Name" = 'Reaction Lab');

                UPDATE areas SET "DisplayOrder" = 12, "Enabled" = TRUE, "UpdatedAt" = TIMESTAMPTZ '2026-11-02 00:00:00+00' WHERE "Name" = 'QC Lab';
                INSERT INTO areas ("Id", "Name", "Enabled", "DisplayOrder", "UpdatedAt")
                SELECT 'aa000a03-0000-4000-8000-000000000a03', 'QC Lab', TRUE, 12, TIMESTAMPTZ '2026-11-02 00:00:00+00'
                WHERE NOT EXISTS (SELECT 1 FROM areas WHERE "Name" = 'QC Lab');

                UPDATE areas SET "DisplayOrder" = 13, "Enabled" = TRUE, "UpdatedAt" = TIMESTAMPTZ '2026-11-02 00:00:00+00' WHERE "Name" = 'West Admin';
                INSERT INTO areas ("Id", "Name", "Enabled", "DisplayOrder", "UpdatedAt")
                SELECT 'aa000a04-0000-4000-8000-000000000a04', 'West Admin', TRUE, 13, TIMESTAMPTZ '2026-11-02 00:00:00+00'
                WHERE NOT EXISTS (SELECT 1 FROM areas WHERE "Name" = 'West Admin');

                UPDATE areas SET "DisplayOrder" = 14, "Enabled" = TRUE, "UpdatedAt" = TIMESTAMPTZ '2026-11-02 00:00:00+00' WHERE "Name" = 'Product Warehouse';
                INSERT INTO areas ("Id", "Name", "Enabled", "DisplayOrder", "UpdatedAt")
                SELECT 'aa000a05-0000-4000-8000-000000000a05', 'Product Warehouse', TRUE, 14, TIMESTAMPTZ '2026-11-02 00:00:00+00'
                WHERE NOT EXISTS (SELECT 1 FROM areas WHERE "Name" = 'Product Warehouse');

                UPDATE areas SET "DisplayOrder" = 15, "Enabled" = TRUE, "UpdatedAt" = TIMESTAMPTZ '2026-11-02 00:00:00+00' WHERE "Name" = 'Other';
                INSERT INTO areas ("Id", "Name", "Enabled", "DisplayOrder", "UpdatedAt")
                SELECT 'aa000a06-0000-4000-8000-000000000a06', 'Other', TRUE, 15, TIMESTAMPTZ '2026-11-02 00:00:00+00'
                WHERE NOT EXISTS (SELECT 1 FROM areas WHERE "Name" = 'Other');

                UPDATE areas
                SET "Enabled" = FALSE, "UpdatedAt" = TIMESTAMPTZ '2026-11-02 00:00:00+00'
                WHERE "Enabled" = TRUE
                  AND "Name" NOT IN (
                    '100', '200', '300', '400', '500', '600', '700', '800', '900',
                    'Plant Admin', 'Reaction Lab', 'QC Lab', 'West Admin', 'Product Warehouse', 'Other'
                  );
                """);
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropIndex(
                name: "IX_areas_DisplayOrder_Name",
                table: "areas");

            migrationBuilder.DropColumn(
                name: "OtherAreaDescription",
                table: "permits");

            migrationBuilder.DropColumn(
                name: "DisplayOrder",
                table: "areas");
        }
    }
}
