namespace PermitControl.Domain;

/// <summary>
/// Built-in Phase 3 form pack used when no higher published version is available.
/// Stakeholder-approved catalogs replace development placeholders.
/// </summary>
public static class PublishedFormPacks
{
    public const int DefaultVersion = 3;

    public static IReadOnlyList<FormCatalogItem> DefaultAdditionalPpe { get; } =
        PlantSafetyCatalogs.ToFormItems(PlantSafetyCatalogs.AdditionalPpe, "ADDITIONAL");

    public static IReadOnlyList<FormCatalogItem> DefaultPlantStandardPpe { get; } =
        PlantSafetyCatalogs.ToFormItems(PlantSafetyCatalogs.PlantStandardPpe, "PLANT_STANDARD");

    /// <summary>Materials are free-text on the Permit; no selectable catalog in Phase 3.</summary>
    public static IReadOnlyList<FormCatalogItem> DefaultMaterials { get; } = [];

    public static IReadOnlyList<FormCatalogItem> DefaultDepartments { get; } =
    [
        Item("OPS", "Operations", "DEPARTMENT", true, 10),
        Item("MAINT", "Maintenance", "DEPARTMENT", true, 20),
        Item("ENG", "Engineering", "DEPARTMENT", true, 30),
        Item("OTHER", "Other", "DEPARTMENT", false, 900),
    ];

    public static IReadOnlyList<FormCatalogItem> DefaultFireExtinguishers { get; } =
        PlantSafetyCatalogs.ToFormItems(PlantSafetyCatalogs.FireExtinguisherTypes, "FIRE_EXTINGUISHER");

    public static IReadOnlyList<FormCatalogItem> DefaultWorkPlatforms { get; } =
        PlantSafetyCatalogs.ToFormItems(PlantSafetyCatalogs.WorkPlatforms, "WORK_PLATFORM");

    public static IReadOnlyList<FormCatalogItem> DefaultHazards { get; } =
        PlantSafetyCatalogs.ToFormItems(PlantSafetyCatalogs.Hazards, "HAZARD");

    public static PublishedFormPack Default { get; } = BuildDefault();

    private static PublishedFormPack BuildDefault()
    {
        var wahChoices = PlantSafetyCatalogs.WorkPlatforms
            .Select(row => Choice(row.Code, row.Name, row.Order, placeholder: false))
            .ToArray();

        var respiratoryChoices = new PublishedFieldChoice[]
        {
            Choice("APR", "APR", 10, false),
            Choice("ASR", "ASR", 20, false),
        };

        var fields = new List<PublishedFieldDefinition>
        {
            Field("EQUIPMENT_IN_SERVICE", "Is equipment in service?", "YES_NO", null, "GENERAL_WORK", false, 10),
            Field("WAH_PLATFORM", "Work platform", "SINGLE_SELECT", "WORKING_AT_HEIGHT", "ANY", true, 100, false, wahChoices),
            Field("WAH_PLATFORM_OTHER", "Specify work platform", "TEXT", "WORKING_AT_HEIGHT", "ANY", true, 105),
            Field("WAH_FALL_PROTECTION_HARNESS", "Fall Protection Harness", "CHECKBOX", "WORKING_AT_HEIGHT", "ANY", false, 108),
            Field("WAH_FALL_PROTECTION", "Fall protection method", "TEXT", "WORKING_AT_HEIGHT", "ANY", false, 110),
            Field("WAH_ADDITIONAL_PPE", "Additional PPE for working at heights", "MULTI_SELECT", "WORKING_AT_HEIGHT", "ANY", false, 120),
            Field("WAH_CONTROLS", "Applicable controls for working at heights", "MULTI_SELECT", "WORKING_AT_HEIGHT", "ANY", false, 130),
            Field("RESPIRATORY_TYPE", "Respiratory protection type", "SINGLE_SELECT", null, "ANY", true, 60, false, respiratoryChoices),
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
            Field("FIRE_EXTINGUISHER_TYPE", "Fire extinguisher type", "CATALOG_PICKER", null, "ANY", false, 250),
            Field("MATERIALS", "Materials Being Used", "MULTILINE_TEXT", null, "GENERAL_WORK", false, 50),
            Field("OB_VESSEL_VENTED", "Has the vessel been vented or drained?", "YES_NO", "OPENING_BLINDING", "OPENING_BLINDING", false, 400),
            Field("OB_VESSEL_BLINDED", "Has the vessel been blinded?", "YES_NO", "OPENING_BLINDING", "OPENING_BLINDING", false, 410),
            Field("OB_BLIND_LIST_VERIFIED", "Has the blind list been verified?", "YES_NO", "OPENING_BLINDING", "OPENING_BLINDING", false, 420),
            Field("OB_VESSEL_CLEANED", "Has the vessel been cleaned or steamed?", "YES_NO", "OPENING_BLINDING", "OPENING_BLINDING", false, 430),
            Field("OB_CLEANING_MATERIAL", "Cleaning material used", "TEXT", "OPENING_BLINDING", "OPENING_BLINDING", true, 440),
        };

        var rules = new List<PublishedRule>
        {
            Rule("HAZARD", "FALL", "REQUIRE_MODULE", "WORKING_AT_HEIGHT"),
            Rule("HAZARD", "fall", "REQUIRE_MODULE", "WORKING_AT_HEIGHT"),
            Rule("HAZARD", "FALL", "SHOW_FIELD", "WAH_PLATFORM"),
            Rule("HAZARD", "fall", "SHOW_FIELD", "WAH_PLATFORM"),
            Rule("HAZARD", "FALL", "REQUIRE_FIELD", "WAH_PLATFORM"),
            Rule("HAZARD", "fall", "REQUIRE_FIELD", "WAH_PLATFORM"),
            Rule("HAZARD", "FALL", "SHOW_FIELD", "WAH_FALL_PROTECTION_HARNESS"),
            Rule("HAZARD", "fall", "SHOW_FIELD", "WAH_FALL_PROTECTION_HARNESS"),
            Rule("HAZARD", "FALL", "SHOW_FIELD", "WAH_FALL_PROTECTION"),
            Rule("HAZARD", "fall", "SHOW_FIELD", "WAH_FALL_PROTECTION"),
            Rule("HAZARD", "FALL", "SHOW_FIELD", "WAH_ADDITIONAL_PPE"),
            Rule("HAZARD", "fall", "SHOW_FIELD", "WAH_ADDITIONAL_PPE"),
            Rule("HAZARD", "FALL", "SHOW_FIELD", "WAH_CONTROLS"),
            Rule("HAZARD", "fall", "SHOW_FIELD", "WAH_CONTROLS"),
            Rule("ANSWER", "WAH_PLATFORM=OTHER", "SHOW_FIELD", "WAH_PLATFORM_OTHER"),
            Rule("ANSWER", "WAH_PLATFORM=OTHER", "REQUIRE_FIELD", "WAH_PLATFORM_OTHER"),
            Rule("PPE_SELECTED", "RESPIRATORY", "SHOW_FIELD", "RESPIRATORY_TYPE"),
            Rule("PPE_SELECTED", "RESPIRATORY", "REQUIRE_FIELD", "RESPIRATORY_TYPE"),
            Rule("CONTROL", "FIRE_EXTINGUISHER", "SHOW_FIELD", "FIRE_EXTINGUISHER_TYPE"),
            Rule("CLASSIFICATION", "HOT_WORK", "SHOW_FIELD", "FIRE_EXTINGUISHER_TYPE"),
            Rule("ANSWER", "VESSEL_CLEANED=true", "SHOW_FIELD", "CLEANING_MATERIAL"),
            Rule("ANSWER", "VESSEL_CLEANED=true", "REQUIRE_FIELD", "CLEANING_MATERIAL"),
            Rule("ANSWER", "CS_VESSEL_CLEANED=true", "SHOW_FIELD", "CS_CLEANING_MATERIAL"),
            Rule("ANSWER", "CS_VESSEL_CLEANED=true", "REQUIRE_FIELD", "CS_CLEANING_MATERIAL"),
            Rule("ANSWER", "OB_VESSEL_CLEANED=true", "SHOW_FIELD", "OB_CLEANING_MATERIAL"),
            Rule("ANSWER", "OB_VESSEL_CLEANED=true", "REQUIRE_FIELD", "OB_CLEANING_MATERIAL"),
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
