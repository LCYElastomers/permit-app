using PermitControl.Domain;

namespace PermitControl.Domain.Tests;

public sealed class PlantSafetyCatalogTests
{
    [Fact]
    public void Hazards_workbook_list_includes_working_at_heights_with_stable_fall_code()
    {
        Assert.Contains(PlantSafetyCatalogs.Hazards, item => item.Code == "FALL" && item.Name == "Working at Heights");
        Assert.Contains(PlantSafetyCatalogs.Hazards, item => item.Name == "Potential chemical exposure");
        Assert.Contains(PlantSafetyCatalogs.Hazards, item => item.Name == "Stored mechanical energy");
        Assert.True(PlantSafetyCatalogs.IsWorkingAtHeightsHazard("fall"));
        Assert.True(PlantSafetyCatalogs.IsWorkingAtHeightsHazard("FALL"));
    }

    [Fact]
    public void Plant_standard_ppe_auto_applied_satisfies_ppe_gate()
    {
        var ppe = PlantSafetyCatalogs.PlantStandardPpe.Select(item => item.Code).ToArray();
        var result = PermitRequirementContract.Evaluate(
            new PermitRequirementInput(
                Activities: [],
                Hazards: ["CHEMICAL_EXPOSURE"],
                Controls: ["JSA"],
                SelectedPpe: ppe,
                Answers: new Dictionary<string, string>(),
                SelectedClassifications: [PermitType.GENERAL_WORK],
                FormConfigurationVersion: 2,
                ClassificationCatalogVersion: 1),
            ppeCatalog: [.. PublishedFormPacks.DefaultPlantStandardPpe, .. PublishedFormPacks.DefaultAdditionalPpe]);

        Assert.DoesNotContain("PPE", result.ReadinessBlockers);
    }

    [Fact]
    public void Respiratory_selection_requires_apr_or_asr()
    {
        var result = PermitRequirementContract.Evaluate(
            new PermitRequirementInput(
                Activities: [],
                Hazards: ["CHEMICAL_EXPOSURE"],
                Controls: ["JSA"],
                SelectedPpe: [.. PlantSafetyCatalogs.PlantStandardPpe.Select(item => item.Code), "RESPIRATORY"],
                Answers: new Dictionary<string, string>(),
                SelectedClassifications: [PermitType.GENERAL_WORK],
                FormConfigurationVersion: 2,
                ClassificationCatalogVersion: 1));

        Assert.Contains("RESPIRATORY_TYPE", result.VisibleFields);
        Assert.Contains("Field:RESPIRATORY_TYPE", result.ReadinessBlockers);
    }

    [Fact]
    public void Fire_extinguisher_control_reveals_type_picker()
    {
        var result = PermitRequirementContract.Evaluate(
            new PermitRequirementInput(
                Activities: [],
                Hazards: ["FLAMMABLE_ATMOSPHERE"],
                Controls: ["FIRE_EXTINGUISHER"],
                SelectedPpe: PlantSafetyCatalogs.PlantStandardPpe.Select(item => item.Code).ToArray(),
                Answers: new Dictionary<string, string>(),
                SelectedClassifications: [PermitType.GENERAL_WORK],
                FormConfigurationVersion: 2,
                ClassificationCatalogVersion: 1));

        Assert.Contains("FIRE_EXTINGUISHER_TYPE", result.VisibleFields);
    }

    [Fact]
    public void Wah_platforms_are_approved_not_option_placeholders()
    {
        var platform = PublishedFormPacks.Default.Fields.Single(item => item.Code == "WAH_PLATFORM");
        Assert.DoesNotContain(platform.Choices, item => item.Code.StartsWith("OPTION_", StringComparison.Ordinal));
        Assert.Contains(platform.Choices, item => item.Code == "JLG");
        Assert.Contains(platform.Choices, item => item.Code == "OTHER");
    }

    [Fact]
    public void Working_at_heights_activates_from_fall_code()
    {
        var result = PermitRequirementContract.Evaluate(
            new PermitRequirementInput(
                Activities: [],
                Hazards: ["FALL"],
                Controls: ["JSA"],
                SelectedPpe: PlantSafetyCatalogs.PlantStandardPpe.Select(item => item.Code).ToArray(),
                Answers: new Dictionary<string, string>(),
                SelectedClassifications: [PermitType.GENERAL_WORK],
                FormConfigurationVersion: 2,
                ClassificationCatalogVersion: 1));

        Assert.Contains(PermitModuleKind.WORKING_AT_HEIGHT, result.RequiredModules);
        Assert.Contains("WAH_PLATFORM", result.RequiredFields);
        Assert.Contains("WAH_FALL_PROTECTION_HARNESS", result.VisibleFields);
    }
}
