using PermitControl.Domain;

namespace PermitControl.Domain.Tests;

public sealed class CatalogPublicationTests
{
    [Fact]
    public void Built_in_defaults_never_substitute_for_a_missing_or_published_snapshot()
    {
        Assert.False(CatalogPublicationRules.MaySubstituteBuiltInDefaults(0, 0));
        Assert.False(CatalogPublicationRules.MaySubstituteBuiltInDefaults(3, 0));
        Assert.False(CatalogPublicationRules.MaySubstituteBuiltInDefaults(3, 12));
        Assert.False(CatalogPublicationRules.ConfigurationReady(0, 40));
        Assert.False(CatalogPublicationRules.ConfigurationReady(3, 0));
        Assert.True(CatalogPublicationRules.ConfigurationReady(3, 1));
    }

    [Fact]
    public void Approved_catalogs_and_default_rules_publish()
    {
        Assert.Null(CatalogPublicationRules.Validate(ApprovedCatalog(), DefaultRules(), DefaultFields()));
    }

    [Fact]
    public void Duplicate_codes_and_disabled_classification_activities_are_rejected()
    {
        var catalogs = ApprovedCatalog().ToList();
        catalogs.Add(new CatalogSnapshotRow("HAZARD", "CHEMICAL_EXPOSURE", "Duplicate", true, false));
        Assert.Equal("catalog-duplicate-code", CatalogPublicationRules.Validate(catalogs, DefaultRules(), DefaultFields()));

        var disabled = ApprovedCatalog()
            .Select(item => item.Code == "HOT_WORK" ? item with { Enabled = false } : item)
            .ToArray();
        Assert.Equal("classification-activity-protected", CatalogPublicationRules.Validate(disabled, DefaultRules(), DefaultFields()));
    }

    [Fact]
    public void A_required_rule_cannot_reference_a_disabled_catalog_value()
    {
        var catalogs = ApprovedCatalog()
            .Select(item => item.Code == "FIRE_EXTINGUISHER" && item.Catalog == "CONTROL" ? item with { Enabled = false } : item)
            .ToArray();
        var rules = DefaultRules().Append(new RuleSnapshot("HAZARD", "FALL", "REQUIRE_CONTROL", "FIRE_EXTINGUISHER", true)).ToArray();
        Assert.Equal("rule-catalog-disabled", CatalogPublicationRules.Validate(catalogs, rules, DefaultFields()));
    }

    [Fact]
    public void Circular_rules_are_rejected()
    {
        var rules = new[]
        {
            new RuleSnapshot("ANSWER", "ALPHA=true", "SHOW_FIELD", "BETA", true),
            new RuleSnapshot("ANSWER", "BETA=true", "REQUIRE_FIELD", "ALPHA", true),
        };
        var fields = new[] { new FieldSnapshot("ALPHA", true), new FieldSnapshot("BETA", true) };
        Assert.Equal("rule-cycle", CatalogPublicationRules.Validate(ApprovedCatalog(), rules, fields));
    }

    [Fact]
    public void Placeholder_catalog_values_do_not_satisfy_a_required_rule()
    {
        var catalogs = ApprovedCatalog()
            .Select(item => item.Code == "RESPIRATORY" ? item with { IsPlaceholder = true } : item)
            .ToArray();
        var rules = new[] { new RuleSnapshot("ALWAYS", "YES", "REQUIRE_PPE", "RESPIRATORY", true) };
        Assert.Equal("rule-catalog-disabled", CatalogPublicationRules.Validate(catalogs, rules, DefaultFields()));
    }

    [Fact]
    public void Safety_can_maintain_catalogs_without_user_administration()
    {
        var safety = new[] { nameof(AppRole.SAFETY) };
        Assert.Null(CatalogRules.CatalogAccess(safety, "hazards"));
        Assert.Null(CatalogRules.CatalogAccess(safety, "work-types"));
        Assert.Null(CatalogRules.CatalogAccess(safety, "departments"));
        Assert.Null(CatalogRules.PublishAccess(safety));
        Assert.Equal("capability-required", CatalogRules.CatalogAccess(safety, "users"));
        Assert.Equal("capability-required", CatalogRules.Access(safety));
        Assert.Null(CatalogRules.Access([nameof(AppRole.ADMIN)]));
    }

    [Fact]
    public void Workbook_hazard_names_are_unique_and_keep_working_at_heights()
    {
        var names = PlantSafetyCatalogs.Hazards.Select(item => item.Name).ToArray();
        Assert.Equal(names.Length, names.Distinct(StringComparer.Ordinal).Count());
        Assert.Contains(PlantSafetyCatalogs.Hazards, item => item.Code == "FALL" && item.Name == "Working at Heights");
        Assert.Contains(PlantSafetyCatalogs.Hazards, item => item.Name == "Potential chemical exposure");
        Assert.Contains(PlantSafetyCatalogs.Hazards, item => item.Name == "Environmental impacts");
        Assert.Equal(8, WorkActivityMapping.Catalog.Count);
        Assert.Contains(PlantSafetyCatalogs.Controls, item => item.Code == "FIRE_EXTINGUISHER");
        Assert.Contains(PlantSafetyCatalogs.Controls, item => item.Code == "fire watch");
        Assert.Contains(PlantSafetyCatalogs.Controls, item => item.Code == "barricades");
        Assert.Contains(PlantSafetyCatalogs.Controls, item => item.Code == "other controls");
        Assert.DoesNotContain(PlantSafetyCatalogs.Controls, item => item.Code == "BARRICADES");
        Assert.Contains(PlantSafetyCatalogs.PreviouslySelectableHazards, item => item.Code == "atmospheric");
        Assert.Contains(PlantSafetyCatalogs.PreviouslySelectableHazards, item => item.Code == "electrical");
        Assert.DoesNotContain(PlantSafetyCatalogs.PreviouslySelectableHazards, item => item.Code.Equals("fall", StringComparison.OrdinalIgnoreCase));
        var hazardCodes = PlantSafetyCatalogs.Hazards.Select(item => item.Code)
            .Concat(PlantSafetyCatalogs.PreviouslySelectableHazards.Select(item => item.Code))
            .ToArray();
        Assert.Equal(hazardCodes.Length, hazardCodes.Distinct(StringComparer.OrdinalIgnoreCase).Count());
        Assert.Contains(PlantSafetyCatalogs.FireExtinguisherTypes, item => item.Code == "CO2" && item.Name == "CO₂");
    }

    private static CatalogSnapshotRow[] ApprovedCatalog()
    {
        IEnumerable<CatalogSnapshotRow> Rows(string catalog, IEnumerable<(string Code, string Name, int Order)> items, string? classification = null) =>
            items.Select(item => new CatalogSnapshotRow(catalog, item.Code, item.Name, true, false, item.Order, classification ?? catalog));

        return
        [
            .. Rows("HAZARD", PlantSafetyCatalogs.Hazards),
            .. Rows("CONTROL", PlantSafetyCatalogs.Controls),
            .. PlantSafetyCatalogs.PlantStandardPpe.Select(item => new CatalogSnapshotRow("PPE", item.Code, item.Name, true, false, item.Order, "PLANT_STANDARD")),
            .. PlantSafetyCatalogs.AdditionalPpe.Select(item => new CatalogSnapshotRow("PPE", item.Code, item.Name, true, false, item.Order, "ADDITIONAL")),
            .. Rows("FIRE_EXTINGUISHER", PlantSafetyCatalogs.FireExtinguisherTypes),
            .. Rows("WORK_PLATFORM", PlantSafetyCatalogs.WorkPlatforms),
            .. PlantDepartments.Confirmed.Select(item => new CatalogSnapshotRow("DEPARTMENT", item.Code, item.Name, true, false, item.Order, "DEPARTMENT")),
            .. WorkActivityMapping.Catalog.Select(item => new CatalogSnapshotRow("WORK_ACTIVITY", item.Code, item.Name, true, false, item.Order, "WORK_ACTIVITY")),
        ];
    }

    private static RuleSnapshot[] DefaultRules() =>
        PublishedFormPacks.Default.Rules
            .Select(item => new RuleSnapshot(item.ConditionCode, item.ConditionValue, item.Action, item.ActionTarget, item.Enabled))
            .ToArray();

    private static FieldSnapshot[] DefaultFields() =>
        PublishedFormPacks.Default.Fields
            .Select(item => new FieldSnapshot(item.Code, item.Enabled))
            .ToArray();
}
