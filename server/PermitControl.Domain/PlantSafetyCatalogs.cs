namespace PermitControl.Domain;

/// <summary>
/// Stakeholder-approved plant safety catalogs (Phase 3).
/// Stable codes; human-readable names. Working at Heights keeps code FALL for compatibility.
/// </summary>
public static class PlantSafetyCatalogs
{
    public const string WorkingAtHeightsCode = "FALL";
    public const string WorkingAtHeightsName = "Working at Heights";

    public static bool IsWorkingAtHeightsHazard(string? code)
    {
        if (string.IsNullOrWhiteSpace(code)) return false;
        var value = code.Trim();
        return value.Equals("fall", StringComparison.OrdinalIgnoreCase)
            || value.Equals(WorkingAtHeightsCode, StringComparison.OrdinalIgnoreCase)
            || value.Equals("working_at_heights", StringComparison.OrdinalIgnoreCase)
            || value.Equals("WORKING_AT_HEIGHTS", StringComparison.OrdinalIgnoreCase)
            || value.Equals(WorkingAtHeightsName, StringComparison.OrdinalIgnoreCase);
    }

    /// <summary>Approved hazard choices from docs/hazards.xlsx plus Working at Heights and Other.</summary>
    public static IReadOnlyList<(string Code, string Name, int Order)> Hazards { get; } =
    [
        ("CHEMICAL_EXPOSURE", "Potential chemical exposure", 10),
        ("STANDING_WATER", "Standing water", 20),
        ("FLAMMABLE_ATMOSPHERE", "Flammable atmosphere", 30),
        ("PRESSURIZED_EQUIPMENT", "Pressurized equipment", 40),
        ("OXYGEN_ATMOSPHERE", "Oxygen deficient or oxygen enriched atmosphere", 50),
        ("STORED_MECHANICAL_ENERGY", "Stored mechanical energy", 60),
        ("HOT_SURFACES", "Hot Surfaces", 70),
        ("SLIP_TRIP_FALLS", "Slip, trip, falls", 80),
        ("FALLING_OBJECTS", "Falling objects", 90),
        ("OVERHEAD_WORK", "Overhead work", 100),
        ("CONGESTED_WORK", "Congested work environment", 110),
        ("EXCESSIVE_NOISE", "Excessive noise", 120),
        ("HEAT_STRESS", "Heat stress", 130),
        ("COLD_STRESS", "Cold stress", 140),
        ("INADEQUATE_LIGHTING", "Inadequate lighting", 150),
        ("RESTRICTED_ACCESS", "Restricted access or egress", 160),
        ("VEHICLE_TRAFFIC", "Vehicle or mobile equipment traffic", 170),
        ("PINCH_POINTS", "Pinch Points", 180),
        ("ROTATING_EQUIPMENT", "Rotating equipment or moving machinery", 190),
        ("SHARP_EDGES", "Sharp edges", 200),
        ("FALLING_SHIFTING_MATERIALS", "Falling or shifting materials", 210),
        ("MANUAL_MATERIAL_HANDLING", "Manual material handling", 220),
        ("ERGONOMIC_HAZARDS", "Ergonomic or repetitive-motion hazards", 230),
        ("DEFECTIVE_EQUIPMENT", "Defective or damaged equipment", 240),
        ("SIMOPS", "Simultaneous operations (SIMOPS)", 250),
        ("NEAR_ACTIVE_PROCESS", "Work near active process equipment", 260),
        ("SAFETY_CRITICAL_IMPACT", "Potential impact to safety critical equipment", 270),
        ("ENVIRONMENTAL_IMPACTS", "Environmental impacts", 280),
        (WorkingAtHeightsCode, WorkingAtHeightsName, 290),
        ("OTHER", "Other", 900),
    ];

    /// <summary>
    /// Hazard choices the Permit form offered before hazards.xlsx.
    /// fall and other are the same selections as FALL and OTHER and are not repeated.
    /// These stay selectable. They are not development placeholders.
    /// </summary>
    public static IReadOnlyList<(string Code, string Name, int Order)> PreviouslySelectableHazards { get; } =
    [
        ("atmospheric", "Atmospheric", 1010),
        ("stored energy", "Stored Energy", 1020),
        ("chemical exposure", "Chemical Exposure", 1030),
        ("fire/hot work", "Fire / Hot Work", 1040),
        ("engulfment", "Engulfment", 1050),
        ("excavation/cave-in", "Excavation / Cave-In", 1060),
        ("underground utilities", "Underground Utilities", 1070),
        ("traffic", "Traffic", 1080),
        ("water", "Water", 1090),
        ("electrical", "Electrical", 1100),
    ];

    public static IReadOnlyList<(string Code, string Name, int Order)> PlantStandardPpe { get; } =
    [
        ("HARD_HAT", "Hard Hat", 10),
        ("SAFETY_GLASSES", "Safety Glasses", 20),
        ("FR_CLOTHING", "FR Clothing", 30),
        ("STEEL_TOE_BOOTS", "Steel-Toe Boots", 40),
        ("GLOVES", "Gloves", 50),
        ("HEARING_PROTECTION", "Hearing Protection", 60),
    ];

    public static IReadOnlyList<(string Code, string Name, int Order)> AdditionalPpe { get; } =
    [
        ("RESPIRATORY", "Respiratory Protection", 10),
        ("GOGGLES", "Goggles", 20),
        ("FACE_SHIELD", "Face Shield", 30),
        ("CHEMICAL_SUIT", "Chemical Suit", 40),
        ("CHEMICAL_GLOVES", "Chemical Gloves", 50),
        ("CHEMICAL_BOOTS", "Chemical Boots", 60),
    ];

    /// <summary>Previous additional PPE candidates no longer in the approved selectable set.</summary>
    public static IReadOnlyList<string> ObsoleteAdditionalPpeCodes { get; } =
    [
        "WELDING_HOOD",
        "WELDING_GLOVES",
        "FALL_PROTECTION",
        "ARC_RATED",
    ];

    public static IReadOnlyList<(string Code, string Name, int Order)> FireExtinguisherTypes { get; } =
    [
        ("CO2", "CO₂", 10),
        ("DRY_CHEMICAL_MULTIPURPOSE", "Dry Chemical Multipurpose", 20),
    ];

    public static IReadOnlyList<(string Code, string Name, int Order)> WorkPlatforms { get; } =
    [
        ("JLG", "JLG", 10),
        ("SCISSOR_LIFT", "Scissor Lift", 20),
        ("PERSONNEL_BASKET", "Personnel Basket", 30),
        ("LADDER", "Ladder", 40),
        ("SCAFFOLD", "Scaffold", 50),
        ("OTHER", "Other", 90),
    ];

    public static IReadOnlyList<(string Code, string Name, int Order)> ControlsAdditions { get; } =
    [
        ("FIRE_EXTINGUISHER", "Fire Extinguisher", 200),
        ("FALL_PROTECTION_HARNESS", "Fall Protection Harness", 210),
    ];

    /// <summary>
    /// Selectable controls, using the codes Permit creation already stores.
    /// A control is available for selection. It is mandatory only when an approved rule says so.
    /// Fire extinguisher types are a separate catalog, not PPE.
    /// </summary>
    public static IReadOnlyList<(string Code, string Name, int Order)> Controls { get; } =
    [
        ("JSA", "JSA", 10),
        ("SOP", "SOP", 20),
        ("LOTO", "LOTO", 30),
        ("barricades", "Barricades", 40),
        ("ventilation", "Ventilation", 50),
        ("monitoring", "Monitoring", 60),
        ("fire watch", "Fire Watch", 70),
        ("rescue", "Rescue", 80),
        ("PPE", "PPE", 90),
        ("FIRE_EXTINGUISHER", "Fire Extinguisher", 200),
        ("FALL_PROTECTION_HARNESS", "Fall Protection Harness", 210),
        ("other controls", "Other Controls", 900),
    ];

    public static FormCatalogItem[] ToFormItems(
        IEnumerable<(string Code, string Name, int Order)> rows,
        string classification,
        bool placeholder = false) =>
        rows.Select(row => new FormCatalogItem(row.Code, row.Name, classification, placeholder, true, row.Order)).ToArray();
}
