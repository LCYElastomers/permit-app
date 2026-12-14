using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace PermitControl.Infrastructure.Persistence.Migrations
{
    /// <inheritdoc />
    public partial class Phase3ApprovedSafetyCatalogs : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.CreateTable(
                name: "work_platform_definitions",
                columns: table => new
                {
                    Id = table.Column<Guid>(type: "uuid", nullable: false),
                    Code = table.Column<string>(type: "character varying(40)", maxLength: 40, nullable: false),
                    Name = table.Column<string>(type: "character varying(160)", maxLength: 160, nullable: false),
                    Description = table.Column<string>(type: "character varying(500)", maxLength: 500, nullable: true),
                    Enabled = table.Column<bool>(type: "boolean", nullable: false),
                    DisplayOrder = table.Column<int>(type: "integer", nullable: false),
                    IsPlaceholder = table.Column<bool>(type: "boolean", nullable: false, defaultValue: false),
                    CreatedAt = table.Column<DateTimeOffset>(type: "timestamptz", nullable: false),
                    UpdatedAt = table.Column<DateTimeOffset>(type: "timestamptz", nullable: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_work_platform_definitions", x => x.Id);
                });

            migrationBuilder.CreateIndex(
                name: "IX_work_platform_definitions_Code",
                table: "work_platform_definitions",
                column: "Code",
                unique: true);

            // Stakeholder-approved catalogs (idempotent upsert by Code). Do not delete historical rows.
            migrationBuilder.Sql("""
                INSERT INTO hazard_definitions ("Id", "Code", "Name", "Description", "Enabled", "DisplayOrder", "IsPlaceholder", "CreatedAt")
                VALUES
                ('a1000001-0001-4000-8000-000000000001', 'CHEMICAL_EXPOSURE', 'Potential chemical exposure', 'Approved from hazards.xlsx', TRUE, 10, FALSE, TIMESTAMPTZ '2026-12-11 00:00:00+00'),
                ('a1000001-0001-4000-8000-000000000002', 'STANDING_WATER', 'Standing water', 'Approved from hazards.xlsx', TRUE, 20, FALSE, TIMESTAMPTZ '2026-12-11 00:00:00+00'),
                ('a1000001-0001-4000-8000-000000000003', 'FLAMMABLE_ATMOSPHERE', 'Flammable atmosphere', 'Approved from hazards.xlsx', TRUE, 30, FALSE, TIMESTAMPTZ '2026-12-11 00:00:00+00'),
                ('a1000001-0001-4000-8000-000000000004', 'PRESSURIZED_EQUIPMENT', 'Pressurized equipment', 'Approved from hazards.xlsx', TRUE, 40, FALSE, TIMESTAMPTZ '2026-12-11 00:00:00+00'),
                ('a1000001-0001-4000-8000-000000000005', 'OXYGEN_ATMOSPHERE', 'Oxygen deficient or oxygen enriched atmosphere', 'Approved from hazards.xlsx', TRUE, 50, FALSE, TIMESTAMPTZ '2026-12-11 00:00:00+00'),
                ('a1000001-0001-4000-8000-000000000006', 'STORED_MECHANICAL_ENERGY', 'Stored mechanical energy', 'Approved from hazards.xlsx', TRUE, 60, FALSE, TIMESTAMPTZ '2026-12-11 00:00:00+00'),
                ('a1000001-0001-4000-8000-000000000007', 'HOT_SURFACES', 'Hot Surfaces', 'Approved from hazards.xlsx', TRUE, 70, FALSE, TIMESTAMPTZ '2026-12-11 00:00:00+00'),
                ('a1000001-0001-4000-8000-000000000008', 'SLIP_TRIP_FALLS', 'Slip, trip, falls', 'Approved from hazards.xlsx', TRUE, 80, FALSE, TIMESTAMPTZ '2026-12-11 00:00:00+00'),
                ('a1000001-0001-4000-8000-000000000009', 'FALLING_OBJECTS', 'Falling objects', 'Approved from hazards.xlsx', TRUE, 90, FALSE, TIMESTAMPTZ '2026-12-11 00:00:00+00'),
                ('a1000001-0001-4000-8000-00000000000a', 'OVERHEAD_WORK', 'Overhead work', 'Approved from hazards.xlsx', TRUE, 100, FALSE, TIMESTAMPTZ '2026-12-11 00:00:00+00'),
                ('a1000001-0001-4000-8000-00000000000b', 'CONGESTED_WORK', 'Congested work environment', 'Approved from hazards.xlsx', TRUE, 110, FALSE, TIMESTAMPTZ '2026-12-11 00:00:00+00'),
                ('a1000001-0001-4000-8000-00000000000c', 'EXCESSIVE_NOISE', 'Excessive noise', 'Approved from hazards.xlsx', TRUE, 120, FALSE, TIMESTAMPTZ '2026-12-11 00:00:00+00'),
                ('a1000001-0001-4000-8000-00000000000d', 'HEAT_STRESS', 'Heat stress', 'Approved from hazards.xlsx', TRUE, 130, FALSE, TIMESTAMPTZ '2026-12-11 00:00:00+00'),
                ('a1000001-0001-4000-8000-00000000000e', 'COLD_STRESS', 'Cold stress', 'Approved from hazards.xlsx', TRUE, 140, FALSE, TIMESTAMPTZ '2026-12-11 00:00:00+00'),
                ('a1000001-0001-4000-8000-00000000000f', 'INADEQUATE_LIGHTING', 'Inadequate lighting', 'Approved from hazards.xlsx', TRUE, 150, FALSE, TIMESTAMPTZ '2026-12-11 00:00:00+00'),
                ('a1000001-0001-4000-8000-000000000010', 'RESTRICTED_ACCESS', 'Restricted access or egress', 'Approved from hazards.xlsx', TRUE, 160, FALSE, TIMESTAMPTZ '2026-12-11 00:00:00+00'),
                ('a1000001-0001-4000-8000-000000000011', 'VEHICLE_TRAFFIC', 'Vehicle or mobile equipment traffic', 'Approved from hazards.xlsx', TRUE, 170, FALSE, TIMESTAMPTZ '2026-12-11 00:00:00+00'),
                ('a1000001-0001-4000-8000-000000000012', 'PINCH_POINTS', 'Pinch Points', 'Approved from hazards.xlsx', TRUE, 180, FALSE, TIMESTAMPTZ '2026-12-11 00:00:00+00'),
                ('a1000001-0001-4000-8000-000000000013', 'ROTATING_EQUIPMENT', 'Rotating equipment or moving machinery', 'Approved from hazards.xlsx', TRUE, 190, FALSE, TIMESTAMPTZ '2026-12-11 00:00:00+00'),
                ('a1000001-0001-4000-8000-000000000014', 'SHARP_EDGES', 'Sharp edges', 'Approved from hazards.xlsx', TRUE, 200, FALSE, TIMESTAMPTZ '2026-12-11 00:00:00+00'),
                ('a1000001-0001-4000-8000-000000000015', 'FALLING_SHIFTING_MATERIALS', 'Falling or shifting materials', 'Approved from hazards.xlsx', TRUE, 210, FALSE, TIMESTAMPTZ '2026-12-11 00:00:00+00'),
                ('a1000001-0001-4000-8000-000000000016', 'MANUAL_MATERIAL_HANDLING', 'Manual material handling', 'Approved from hazards.xlsx', TRUE, 220, FALSE, TIMESTAMPTZ '2026-12-11 00:00:00+00'),
                ('a1000001-0001-4000-8000-000000000017', 'ERGONOMIC_HAZARDS', 'Ergonomic or repetitive-motion hazards', 'Approved from hazards.xlsx', TRUE, 230, FALSE, TIMESTAMPTZ '2026-12-11 00:00:00+00'),
                ('a1000001-0001-4000-8000-000000000018', 'DEFECTIVE_EQUIPMENT', 'Defective or damaged equipment', 'Approved from hazards.xlsx', TRUE, 240, FALSE, TIMESTAMPTZ '2026-12-11 00:00:00+00'),
                ('a1000001-0001-4000-8000-000000000019', 'SIMOPS', 'Simultaneous operations (SIMOPS)', 'Approved from hazards.xlsx', TRUE, 250, FALSE, TIMESTAMPTZ '2026-12-11 00:00:00+00'),
                ('a1000001-0001-4000-8000-00000000001a', 'NEAR_ACTIVE_PROCESS', 'Work near active process equipment', 'Approved from hazards.xlsx', TRUE, 260, FALSE, TIMESTAMPTZ '2026-12-11 00:00:00+00'),
                ('a1000001-0001-4000-8000-00000000001b', 'SAFETY_CRITICAL_IMPACT', 'Potential impact to safety critical equipment', 'Approved from hazards.xlsx', TRUE, 270, FALSE, TIMESTAMPTZ '2026-12-11 00:00:00+00'),
                ('a1000001-0001-4000-8000-00000000001c', 'ENVIRONMENTAL_IMPACTS', 'Environmental impacts', 'Approved from hazards.xlsx', TRUE, 280, FALSE, TIMESTAMPTZ '2026-12-11 00:00:00+00'),
                ('a1000001-0001-4000-8000-00000000001d', 'FALL', 'Working at Heights', 'Replaces operator-facing Fall terminology; stable code FALL', TRUE, 290, FALSE, TIMESTAMPTZ '2026-12-11 00:00:00+00'),
                ('a1000001-0001-4000-8000-00000000001e', 'OTHER', 'Other', 'Manual other hazard', TRUE, 900, FALSE, TIMESTAMPTZ '2026-12-11 00:00:00+00')
                ON CONFLICT ("Code") DO UPDATE SET
                  "Name" = EXCLUDED."Name",
                  "Description" = EXCLUDED."Description",
                  "Enabled" = TRUE,
                  "DisplayOrder" = EXCLUDED."DisplayOrder",
                  "IsPlaceholder" = FALSE,
                  "UpdatedAt" = TIMESTAMPTZ '2026-12-11 00:00:00+00';

                UPDATE hazard_definitions
                SET "Enabled" = FALSE, "UpdatedAt" = TIMESTAMPTZ '2026-12-11 00:00:00+00'
                WHERE "Code" IN ('ATMOSPHERIC', 'STORED_ENERGY', 'FIRE_HOT_WORK', 'ENGULFMENT', 'EXCAVATION_CAVE_IN', 'UNDERGROUND_UTILITIES', 'TRAFFIC', 'WATER', 'ELECTRICAL')
                  AND "Code" NOT IN (
                    'CHEMICAL_EXPOSURE','STANDING_WATER','FLAMMABLE_ATMOSPHERE','PRESSURIZED_EQUIPMENT','OXYGEN_ATMOSPHERE',
                    'STORED_MECHANICAL_ENERGY','HOT_SURFACES','SLIP_TRIP_FALLS','FALLING_OBJECTS','OVERHEAD_WORK','CONGESTED_WORK',
                    'EXCESSIVE_NOISE','HEAT_STRESS','COLD_STRESS','INADEQUATE_LIGHTING','RESTRICTED_ACCESS','VEHICLE_TRAFFIC',
                    'PINCH_POINTS','ROTATING_EQUIPMENT','SHARP_EDGES','FALLING_SHIFTING_MATERIALS','MANUAL_MATERIAL_HANDLING',
                    'ERGONOMIC_HAZARDS','DEFECTIVE_EQUIPMENT','SIMOPS','NEAR_ACTIVE_PROCESS','SAFETY_CRITICAL_IMPACT',
                    'ENVIRONMENTAL_IMPACTS','FALL','OTHER'
                  );

                INSERT INTO ppe_definitions ("Id", "Code", "Name", "Description", "Enabled", "DisplayOrder", "Classification", "IsPlaceholder", "CreatedAt")
                VALUES
                ('b2000001-0001-4000-8000-000000000001', 'HARD_HAT', 'Hard Hat', 'Plant Standard PPE', TRUE, 10, 'PLANT_STANDARD', FALSE, TIMESTAMPTZ '2026-12-11 00:00:00+00'),
                ('b2000001-0001-4000-8000-000000000002', 'SAFETY_GLASSES', 'Safety Glasses', 'Plant Standard PPE', TRUE, 20, 'PLANT_STANDARD', FALSE, TIMESTAMPTZ '2026-12-11 00:00:00+00'),
                ('b2000001-0001-4000-8000-000000000003', 'FR_CLOTHING', 'FR Clothing', 'Plant Standard PPE', TRUE, 30, 'PLANT_STANDARD', FALSE, TIMESTAMPTZ '2026-12-11 00:00:00+00'),
                ('b2000001-0001-4000-8000-000000000004', 'STEEL_TOE_BOOTS', 'Steel-Toe Boots', 'Plant Standard PPE', TRUE, 40, 'PLANT_STANDARD', FALSE, TIMESTAMPTZ '2026-12-11 00:00:00+00'),
                ('b2000001-0001-4000-8000-000000000005', 'GLOVES', 'Gloves', 'Plant Standard PPE', TRUE, 50, 'PLANT_STANDARD', FALSE, TIMESTAMPTZ '2026-12-11 00:00:00+00'),
                ('b2000001-0001-4000-8000-000000000006', 'HEARING_PROTECTION', 'Hearing Protection', 'Plant Standard PPE', TRUE, 60, 'PLANT_STANDARD', FALSE, TIMESTAMPTZ '2026-12-11 00:00:00+00'),
                ('b2000001-0001-4000-8000-000000000011', 'RESPIRATORY', 'Respiratory Protection', 'Additional PPE', TRUE, 110, 'ADDITIONAL', FALSE, TIMESTAMPTZ '2026-12-11 00:00:00+00'),
                ('b2000001-0001-4000-8000-000000000012', 'GOGGLES', 'Goggles', 'Additional PPE', TRUE, 120, 'ADDITIONAL', FALSE, TIMESTAMPTZ '2026-12-11 00:00:00+00'),
                ('b2000001-0001-4000-8000-000000000013', 'FACE_SHIELD', 'Face Shield', 'Additional PPE', TRUE, 130, 'ADDITIONAL', FALSE, TIMESTAMPTZ '2026-12-11 00:00:00+00'),
                ('b2000001-0001-4000-8000-000000000014', 'CHEMICAL_SUIT', 'Chemical Suit', 'Additional PPE', TRUE, 140, 'ADDITIONAL', FALSE, TIMESTAMPTZ '2026-12-11 00:00:00+00'),
                ('b2000001-0001-4000-8000-000000000015', 'CHEMICAL_GLOVES', 'Chemical Gloves', 'Additional PPE', TRUE, 150, 'ADDITIONAL', FALSE, TIMESTAMPTZ '2026-12-11 00:00:00+00'),
                ('b2000001-0001-4000-8000-000000000016', 'CHEMICAL_BOOTS', 'Chemical Boots', 'Additional PPE', TRUE, 160, 'ADDITIONAL', FALSE, TIMESTAMPTZ '2026-12-11 00:00:00+00')
                ON CONFLICT ("Code") DO UPDATE SET
                  "Name" = EXCLUDED."Name",
                  "Description" = EXCLUDED."Description",
                  "Enabled" = TRUE,
                  "DisplayOrder" = EXCLUDED."DisplayOrder",
                  "Classification" = EXCLUDED."Classification",
                  "IsPlaceholder" = FALSE,
                  "UpdatedAt" = TIMESTAMPTZ '2026-12-11 00:00:00+00';

                UPDATE ppe_definitions
                SET "Enabled" = FALSE, "UpdatedAt" = TIMESTAMPTZ '2026-12-11 00:00:00+00'
                WHERE "Code" IN ('WELDING_HOOD', 'WELDING_GLOVES', 'FALL_PROTECTION', 'ARC_RATED');

                INSERT INTO fire_extinguisher_definitions ("Id", "Code", "Name", "Description", "Enabled", "DisplayOrder", "IsPlaceholder", "CreatedAt")
                VALUES
                ('c3000001-0001-4000-8000-000000000001', 'CO2', 'CO₂', 'Approved fire extinguisher type', TRUE, 10, FALSE, TIMESTAMPTZ '2026-12-11 00:00:00+00'),
                ('c3000001-0001-4000-8000-000000000002', 'DRY_CHEMICAL_MULTIPURPOSE', 'Dry Chemical Multipurpose', 'Approved fire extinguisher type', TRUE, 20, FALSE, TIMESTAMPTZ '2026-12-11 00:00:00+00')
                ON CONFLICT ("Code") DO UPDATE SET
                  "Name" = EXCLUDED."Name",
                  "Description" = EXCLUDED."Description",
                  "Enabled" = TRUE,
                  "DisplayOrder" = EXCLUDED."DisplayOrder",
                  "IsPlaceholder" = FALSE,
                  "UpdatedAt" = TIMESTAMPTZ '2026-12-11 00:00:00+00';

                UPDATE fire_extinguisher_definitions
                SET "Enabled" = FALSE, "UpdatedAt" = TIMESTAMPTZ '2026-12-11 00:00:00+00'
                WHERE "Code" IN ('ABC', 'OTHER') AND "Code" NOT IN ('CO2', 'DRY_CHEMICAL_MULTIPURPOSE');

                INSERT INTO work_platform_definitions ("Id", "Code", "Name", "Description", "Enabled", "DisplayOrder", "IsPlaceholder", "CreatedAt")
                VALUES
                ('d4000001-0001-4000-8000-000000000001', 'JLG', 'JLG', 'Working at Heights platform', TRUE, 10, FALSE, TIMESTAMPTZ '2026-12-11 00:00:00+00'),
                ('d4000001-0001-4000-8000-000000000002', 'SCISSOR_LIFT', 'Scissor Lift', 'Working at Heights platform', TRUE, 20, FALSE, TIMESTAMPTZ '2026-12-11 00:00:00+00'),
                ('d4000001-0001-4000-8000-000000000003', 'PERSONNEL_BASKET', 'Personnel Basket', 'Working at Heights platform', TRUE, 30, FALSE, TIMESTAMPTZ '2026-12-11 00:00:00+00'),
                ('d4000001-0001-4000-8000-000000000004', 'LADDER', 'Ladder', 'Working at Heights platform', TRUE, 40, FALSE, TIMESTAMPTZ '2026-12-11 00:00:00+00'),
                ('d4000001-0001-4000-8000-000000000005', 'SCAFFOLD', 'Scaffold', 'Working at Heights platform', TRUE, 50, FALSE, TIMESTAMPTZ '2026-12-11 00:00:00+00'),
                ('d4000001-0001-4000-8000-000000000006', 'OTHER', 'Other', 'Requires manual description', TRUE, 90, FALSE, TIMESTAMPTZ '2026-12-11 00:00:00+00')
                ON CONFLICT ("Code") DO UPDATE SET
                  "Name" = EXCLUDED."Name",
                  "Description" = EXCLUDED."Description",
                  "Enabled" = TRUE,
                  "DisplayOrder" = EXCLUDED."DisplayOrder",
                  "IsPlaceholder" = FALSE,
                  "UpdatedAt" = TIMESTAMPTZ '2026-12-11 00:00:00+00';

                INSERT INTO control_definitions ("Id", "Code", "Name", "Description", "Enabled", "DisplayOrder", "IsPlaceholder", "CreatedAt")
                VALUES
                ('e5000001-0001-4000-8000-000000000001', 'FIRE_EXTINGUISHER', 'Fire Extinguisher', 'Control — reveals extinguisher type', TRUE, 200, FALSE, TIMESTAMPTZ '2026-12-11 00:00:00+00'),
                ('e5000001-0001-4000-8000-000000000002', 'FALL_PROTECTION_HARNESS', 'Fall Protection Harness', 'Protection/control item for Working at Heights', TRUE, 210, FALSE, TIMESTAMPTZ '2026-12-11 00:00:00+00')
                ON CONFLICT ("Code") DO UPDATE SET
                  "Name" = EXCLUDED."Name",
                  "Description" = EXCLUDED."Description",
                  "Enabled" = TRUE,
                  "DisplayOrder" = EXCLUDED."DisplayOrder",
                  "IsPlaceholder" = FALSE,
                  "UpdatedAt" = TIMESTAMPTZ '2026-12-11 00:00:00+00';
                """);
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropTable(
                name: "work_platform_definitions");
        }
    }
}
