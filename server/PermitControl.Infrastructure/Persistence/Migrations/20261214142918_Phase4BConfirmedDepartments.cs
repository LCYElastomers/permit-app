using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace PermitControl.Infrastructure.Persistence.Migrations
{
    /// <inheritdoc />
    public partial class Phase4BConfirmedDepartments : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.Sql("""
                INSERT INTO department_definitions ("Id", "Code", "Name", "Description", "Enabled", "DisplayOrder", "IsPlaceholder", "CreatedAt")
                VALUES
                  ('d1000001-0001-4000-8000-000000000001', 'MECH', 'Mechanical', 'Confirmed LCY department', TRUE, 10, FALSE, TIMESTAMPTZ '2026-12-14 00:00:00+00'),
                  ('d1000001-0001-4000-8000-000000000002', 'CIVIL', 'Civil', 'Confirmed LCY department', TRUE, 20, FALSE, TIMESTAMPTZ '2026-12-14 00:00:00+00'),
                  ('d1000001-0001-4000-8000-000000000003', 'IE', 'I&E', 'Confirmed LCY department', TRUE, 30, FALSE, TIMESTAMPTZ '2026-12-14 00:00:00+00'),
                  ('d1000001-0001-4000-8000-000000000004', 'ENG', 'Engineering', 'Confirmed LCY department', TRUE, 40, FALSE, TIMESTAMPTZ '2026-12-14 00:00:00+00')
                ON CONFLICT ("Code") DO UPDATE SET
                  "Name" = EXCLUDED."Name",
                  "Description" = EXCLUDED."Description",
                  "Enabled" = TRUE,
                  "DisplayOrder" = EXCLUDED."DisplayOrder",
                  "IsPlaceholder" = FALSE,
                  "UpdatedAt" = TIMESTAMPTZ '2026-12-14 00:00:00+00';

                UPDATE department_definitions
                SET
                  "Enabled" = FALSE,
                  "UpdatedAt" = TIMESTAMPTZ '2026-12-14 00:00:00+00'
                WHERE "Code" IN ('OPS', 'MAINT', 'OTHER')
                   OR ("Code" NOT IN ('MECH', 'CIVIL', 'IE', 'ENG') AND "Enabled" = TRUE);
                """);
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.Sql("""
                UPDATE department_definitions
                SET "Enabled" = FALSE, "UpdatedAt" = TIMESTAMPTZ '2026-12-14 00:00:00+00'
                WHERE "Code" IN ('MECH', 'CIVIL', 'IE', 'ENG');
                """);
        }
    }
}
