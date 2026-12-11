namespace PermitControl.Domain;

/// <summary>
/// Built-in Phase 3 form pack used when no higher published version is available.
/// Placeholder catalogs are development-only and never silently satisfy production readiness.
/// </summary>
public static class PublishedFormPacks
{
    public const int DefaultVersion = 1;

    public static IReadOnlyList<FormCatalogItem> DefaultAdditionalPpe { get; } =
    [
        Item("RESPIRATORY", "Respiratory Protection", "ADDITIONAL", true, 10),
        Item("GOGGLES", "Goggles", "ADDITIONAL", true, 20),
        Item("FACE_SHIELD", "Face Shield", "ADDITIONAL", true, 30),
        Item("CHEMICAL_SUIT", "Chemical Suit", "ADDITIONAL", true, 40),
        Item("CHEMICAL_GLOVES", "Chemical Gloves", "ADDITIONAL", true, 50),
        Item("CHEMICAL_BOOTS", "Chemical Boots", "ADDITIONAL", true, 60),
        Item("WELDING_HOOD", "Welding Hood", "ADDITIONAL", true, 70),
        Item("WELDING_GLOVES", "Welding Gloves", "ADDITIONAL", true, 80),
        Item("FALL_PROTECTION", "Fall Protection", "ADDITIONAL", true, 90),
        Item("ARC_RATED", "Arc-Rated PPE", "ADDITIONAL", true, 100),
    ];

    /// <summary>Plant Standard PPE baseline is pending Safety approval — empty until confirmed.</summary>
    public static IReadOnlyList<FormCatalogItem> DefaultPlantStandardPpe { get; } = [];

    public static IReadOnlyList<FormCatalogItem> DefaultMaterials { get; } =
    [
        Item("MAT_PLACEHOLDER_A", "Material Option A (DEVELOPMENT PLACEHOLDER)", "MATERIAL", true, 10),
        Item("MAT_PLACEHOLDER_B", "Material Option B (DEVELOPMENT PLACEHOLDER)", "MATERIAL", true, 20),
        Item("OTHER", "Other", "MATERIAL", false, 900),
    ];

    public static IReadOnlyList<FormCatalogItem> DefaultDepartments { get; } =
    [
        Item("OPS", "Operations", "DEPARTMENT", true, 10),
        Item("MAINT", "Maintenance", "DEPARTMENT", true, 20),
        Item("ENG", "Engineering", "DEPARTMENT", true, 30),
        Item("OTHER", "Other", "DEPARTMENT", false, 900),
    ];

    public static IReadOnlyList<FormCatalogItem> DefaultFireExtinguishers { get; } =
    [
        Item("ABC", "ABC Dry Chemical (DEVELOPMENT PLACEHOLDER)", "FIRE_EXTINGUISHER", true, 10),
        Item("CO2", "CO2 (DEVELOPMENT PLACEHOLDER)", "FIRE_EXTINGUISHER", true, 20),
        Item("OTHER", "Other", "FIRE_EXTINGUISHER", false, 900),
    ];

    public static PublishedFormPack Default { get; } = BuildDefault();

    private static PublishedFormPack BuildDefault()
    {
        var wahChoices = new PublishedFieldChoice[]
        {
            Choice("OPTION_A", "Option A (DEVELOPMENT PLACEHOLDER)", 10, true),
            Choice("OPTION_B", "Option B (DEVELOPMENT PLACEHOLDER)", 20, true),
            Choice("OPTION_C", "Option C (DEVELOPMENT PLACEHOLDER)", 30, true),
            Choice("OPTION_D", "Option D (DEVELOPMENT PLACEHOLDER)", 40, true),
            Choice("OTHER", "Other", 90, false),
        };

        var fields = new List<PublishedFieldDefinition>
        {
            Field("EQUIPMENT_IN_SERVICE", "Is equipment in service?", "YES_NO", null, "GENERAL_WORK", false, 10),
            Field("WAH_PLATFORM", "Work platform", "SINGLE_SELECT", "WORKING_AT_HEIGHT", "ANY", true, 100, false, wahChoices),
            Field("WAH_PLATFORM_OTHER", "Specify work platform", "TEXT", "WORKING_AT_HEIGHT", "ANY", true, 105),
            Field("WAH_FALL_PROTECTION", "Fall protection method", "TEXT", "WORKING_AT_HEIGHT", "ANY", true, 110),
            Field("WAH_ADDITIONAL_PPE", "Additional PPE for working at heights", "MULTI_SELECT", "WORKING_AT_HEIGHT", "ANY", false, 120),
            Field("WAH_CONTROLS", "Applicable controls for working at heights", "MULTI_SELECT", "WORKING_AT_HEIGHT", "ANY", false, 130),
            Field("VESSEL_VENTED", "Has the vessel been vented or drained?", "YES_NO", "HOT_WORK", "HOT_WORK", false, 200),
            Field("VESSEL_BLINDED", "Has the vessel been blinded?", "YES_NO", "HOT_WORK", "HOT_WORK", false, 210),
            Field("BLIND_LIST_VERIFIED", "Has the blind list been verified?", "YES_NO", "HOT_WORK", "HOT_WORK", false, 220),
            Field("VESSEL_CLEANED", "Has the vessel been cleaned or steamed?", "YES_NO", "HOT_WORK", "HOT_WORK", false, 230),
            Field("CLEANING_MATERIAL", "Cleaning material used", "TEXT", "HOT_WORK", "HOT_WORK", true, 240),
            Field("CS_VESSEL_VENTED", "Has the vessel been vented or drained?", "YES_NO", "CONFINED_SPACE", "CONFINED_SPACE", false, 300),
            Field("CS_VESSEL_BLINDED", "Has the vessel been blinded?", "YES_NO", "CONFINED_SPACE", "CONFINED_SPACE", false, 310),
            Field("CS_BLIND_LIST_VERIFIED", "Has the blind list been verified?", "YES_NO", "CONFINED_SPACE", "CONFINED_SPACE", false, 320),
            Field("CS_VESSEL_CLEANED", "Has the vessel been cleaned or steamed?", "YES_NO", "CONFINED_SPACE", "CONFINED_SPACE", false, 330),
            Field("CS_CLEANING_MATERIAL", "Cleaning material used", "TEXT", "CONFINED_SPACE", "CONFINED_SPACE", true, 340),
            Field("FIRE_EXTINGUISHER_TYPE", "Fire extinguisher type", "CATALOG_PICKER", "HOT_WORK", "HOT_WORK", false, 250, true),
            Field("MATERIALS", "Materials", "MULTI_SELECT", null, "GENERAL_WORK", false, 50),
            Field("MATERIAL_OTHER", "Specify material", "TEXT", null, "GENERAL_WORK", true, 51),
            Field("OB_VESSEL_VENTED", "Has the vessel been vented or drained?", "YES_NO", "OPENING_BLINDING", "OPENING_BLINDING", false, 400),
            Field("OB_VESSEL_BLINDED", "Has the vessel been blinded?", "YES_NO", "OPENING_BLINDING", "OPENING_BLINDING", false, 410),
            Field("OB_BLIND_LIST_VERIFIED", "Has the blind list been verified?", "YES_NO", "OPENING_BLINDING", "OPENING_BLINDING", false, 420),
            Field("OB_VESSEL_CLEANED", "Has the vessel been cleaned or steamed?", "YES_NO", "OPENING_BLINDING", "OPENING_BLINDING", false, 430),
            Field("OB_CLEANING_MATERIAL", "Cleaning material used", "TEXT", "OPENING_BLINDING", "OPENING_BLINDING", true, 440),
        };

        var rules = new List<PublishedRule>
        {
            Rule("HAZARD", "fall", "REQUIRE_MODULE", "WORKING_AT_HEIGHT"),
            Rule("HAZARD", "fall", "SHOW_FIELD", "WAH_PLATFORM"),
            Rule("HAZARD", "fall", "REQUIRE_FIELD", "WAH_PLATFORM"),
            Rule("HAZARD", "fall", "SHOW_FIELD", "WAH_FALL_PROTECTION"),
            Rule("HAZARD", "fall", "REQUIRE_FIELD", "WAH_FALL_PROTECTION"),
            Rule("HAZARD", "fall", "SHOW_FIELD", "WAH_ADDITIONAL_PPE"),
            Rule("HAZARD", "fall", "SHOW_FIELD", "WAH_CONTROLS"),
            Rule("ANSWER", "WAH_PLATFORM=OTHER", "SHOW_FIELD", "WAH_PLATFORM_OTHER"),
            Rule("ANSWER", "WAH_PLATFORM=OTHER", "REQUIRE_FIELD", "WAH_PLATFORM_OTHER"),
            Rule("ANSWER", "VESSEL_CLEANED=true", "SHOW_FIELD", "CLEANING_MATERIAL"),
            Rule("ANSWER", "VESSEL_CLEANED=true", "REQUIRE_FIELD", "CLEANING_MATERIAL"),
            Rule("ANSWER", "CS_VESSEL_CLEANED=true", "SHOW_FIELD", "CS_CLEANING_MATERIAL"),
            Rule("ANSWER", "CS_VESSEL_CLEANED=true", "REQUIRE_FIELD", "CS_CLEANING_MATERIAL"),
            Rule("ANSWER", "OB_VESSEL_CLEANED=true", "SHOW_FIELD", "OB_CLEANING_MATERIAL"),
            Rule("ANSWER", "OB_VESSEL_CLEANED=true", "REQUIRE_FIELD", "OB_CLEANING_MATERIAL"),
            Rule("ANSWER", "MATERIALS=OTHER", "SHOW_FIELD", "MATERIAL_OTHER"),
            Rule("ANSWER", "MATERIALS=OTHER", "REQUIRE_FIELD", "MATERIAL_OTHER"),
            Rule("CLASSIFICATION", "HOT_WORK", "SHOW_FIELD", "FIRE_EXTINGUISHER_TYPE"),
        };

        return new PublishedFormPack(DefaultVersion, fields, rules);
    }

    private static FormCatalogItem Item(string code, string name, string classification, bool placeholder, int order) =>
        new(code, name, classification, placeholder, true, order);

    private static PublishedFieldChoice Choice(string code, string label, int order, bool placeholder) =>
        new(code, label, order, true, placeholder);

    private static PublishedFieldDefinition Field(
        string code,
        string label,
        string type,
        string? module,
        string permitType,
        bool required,
        int order,
        bool placeholder = false,
        IReadOnlyList<PublishedFieldChoice>? choices = null) =>
        new(code, label, type, module, permitType, required, order, true, placeholder, choices ?? []);

    private static PublishedRule Rule(string conditionCode, string conditionValue, string action, string target) =>
        new(conditionCode, conditionValue, action, target, true);
}
