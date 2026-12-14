using PermitControl.Domain;

namespace PermitControl.Domain.Tests;

public sealed class ConditionalFormEngineTests
{
    [Fact]
    public void Yes_no_persists_true_false_and_unanswered()
    {
        Assert.Null(ConditionalFormEngine.ParseYesNo(null));
        Assert.Null(ConditionalFormEngine.ParseYesNo(""));
        Assert.True(ConditionalFormEngine.ParseYesNo("true"));
        Assert.False(ConditionalFormEngine.ParseYesNo("false"));
        Assert.True(ConditionalFormEngine.ParseYesNo("YES"));
        Assert.False(ConditionalFormEngine.ParseYesNo("NO"));
    }

    [Fact]
    public void Conditional_yes_reveals_required_cleaning_material()
    {
        var result = Evaluate(
            hazards: ["fire/hot work"],
            controls: ["JSA"],
            ppe: PlantSafetyCatalogs.PlantStandardPpe.Select(item => item.Code).ToArray(),
            classifications: [PermitType.HOT_WORK],
            answers: new Dictionary<string, string> { ["VESSEL_CLEANED"] = "true" });

        Assert.Contains("CLEANING_MATERIAL", result.VisibleFields);
        Assert.Contains("CLEANING_MATERIAL", result.RequiredFields);
        Assert.Contains("Field:CLEANING_MATERIAL", result.ReadinessBlockers);
    }

    [Fact]
    public void Conditional_no_hides_cleaning_material_and_does_not_block()
    {
        var result = Evaluate(
            hazards: ["fire/hot work"],
            controls: ["JSA"],
            ppe: PlantSafetyCatalogs.PlantStandardPpe.Select(item => item.Code).ToArray(),
            classifications: [PermitType.HOT_WORK],
            answers: new Dictionary<string, string> { ["VESSEL_CLEANED"] = "false" });

        Assert.DoesNotContain("CLEANING_MATERIAL", result.VisibleFields);
        Assert.DoesNotContain("Field:CLEANING_MATERIAL", result.ReadinessBlockers);
    }

    [Fact]
    public void Working_at_heights_activates_from_fall_hazard()
    {
        var result = Evaluate(
            hazards: ["FALL"],
            controls: ["JSA"],
            ppe: PlantSafetyCatalogs.PlantStandardPpe.Select(item => item.Code).ToArray(),
            classifications: [PermitType.GENERAL_WORK],
            answers: new Dictionary<string, string>());

        Assert.Contains(PermitModuleKind.WORKING_AT_HEIGHT, result.RequiredModules);
        Assert.Contains("WAH_PLATFORM", result.VisibleFields);
        Assert.Contains("WAH_PLATFORM", result.RequiredFields);
    }

    [Fact]
    public void Materials_are_free_text_and_not_required()
    {
        var result = Evaluate(
            hazards: ["FALL"],
            controls: ["JSA"],
            ppe: PlantSafetyCatalogs.PlantStandardPpe.Select(item => item.Code).ToArray(),
            classifications: [PermitType.GENERAL_WORK],
            answers: new Dictionary<string, string> { ["MATERIALS"] = "Solvent A\nGasket compound" });

        Assert.Contains("MATERIALS", result.VisibleFields);
        Assert.DoesNotContain("MATERIAL_OTHER", result.VisibleFields);
        Assert.DoesNotContain("Field:MATERIAL_OTHER", result.ReadinessBlockers);
        Assert.DoesNotContain("Field:MATERIALS", result.ReadinessBlockers);
        Assert.Equal("MULTILINE_TEXT", PublishedFormPacks.Default.Fields.Single(item => item.Code == "MATERIALS").FieldType);
        Assert.Empty(PublishedFormPacks.DefaultMaterials);
    }

    [Fact]
    public void Legacy_rules_targeting_removed_fields_do_not_block_readiness()
    {
        var pack = PublishedFormPacks.Default with
        {
            Rules =
            [
                ..PublishedFormPacks.Default.Rules,
                new PublishedRule("ANSWER", "MATERIALS=OTHER", "REQUIRE_FIELD", "MATERIAL_OTHER", true),
            ],
        };
        var result = ConditionalFormEngine.Evaluate(
            new PermitRequirementInput(
                Activities: [],
                Hazards: ["CHEMICAL_EXPOSURE"],
                Controls: ["JSA"],
                SelectedPpe: PlantSafetyCatalogs.PlantStandardPpe.Select(item => item.Code).ToArray(),
                Answers: new Dictionary<string, string> { ["MATERIALS"] = "OTHER" },
                SelectedClassifications: [PermitType.GENERAL_WORK],
                FormConfigurationVersion: 3,
                ClassificationCatalogVersion: 1),
            pack);

        Assert.DoesNotContain("MATERIAL_OTHER", result.VisibleFields);
        Assert.DoesNotContain("Field:MATERIAL_OTHER", result.ReadinessBlockers);
    }

    [Fact]
    public void Multi_specialty_combines_visible_requirements()
    {
        var result = Evaluate(
            hazards: ["fire/hot work", "engulfment"],
            controls: ["JSA", "monitoring"],
            ppe: PlantSafetyCatalogs.PlantStandardPpe.Select(item => item.Code).ToArray(),
            classifications: [PermitType.HOT_WORK, PermitType.CONFINED_SPACE],
            answers: new Dictionary<string, string>());

        Assert.Equal("HOT WORK / CONFINED SPACE PERMIT", result.DisplayTitle);
        Assert.Contains("VESSEL_VENTED", result.VisibleFields);
        Assert.Contains("CS_VESSEL_VENTED", result.VisibleFields);
        Assert.Contains(PermitModuleKind.HOT_WORK, result.RequiredModules);
        Assert.Contains(PermitModuleKind.CONFINED_SPACE, result.RequiredModules);
    }

    [Fact]
    public void Approved_platform_choice_satisfies_wah_platform_requirement()
    {
        var result = Evaluate(
            hazards: ["FALL"],
            controls: ["JSA"],
            ppe: PlantSafetyCatalogs.PlantStandardPpe.Select(item => item.Code).ToArray(),
            classifications: [PermitType.GENERAL_WORK],
            answers: new Dictionary<string, string>
            {
                ["WAH_PLATFORM"] = "JLG",
            });

        Assert.DoesNotContain("Field:WAH_PLATFORM", result.ReadinessBlockers);
    }

    [Fact]
    public void Server_rejects_incomplete_issue_when_field_blockers_present()
    {
        var permit = new Permit
        {
            AreaId = Guid.NewGuid(),
            EquipmentTag = "T-1",
            JobDescription = "Work",
            WorkOrder = "WO-1",
            PermitType = PermitType.HOT_WORK,
            CurrentRevision = 1,
            Status = PermitStatus.DRAFT,
        };
        var gaps = PlantWorkflow.MissingForIssue(
            permit,
            "Unit 1",
            1,
            1,
            1,
            true,
            [],
            [PermitModuleKind.HOT_WORK],
            [],
            ["Field:CLEANING_MATERIAL"]);
        Assert.Contains("Field:CLEANING_MATERIAL", gaps);
        Assert.False(PlantWorkflow.ReadyToIssue(permit, "Unit 1", 1, 1, 1, true, [], [PermitModuleKind.HOT_WORK], [], ["Field:CLEANING_MATERIAL"]));
    }

    private static PermitRequirementResult Evaluate(
        string[] hazards,
        string[] controls,
        string[] ppe,
        PermitType[] classifications,
        Dictionary<string, string> answers) =>
        PermitRequirementContract.Evaluate(new PermitRequirementInput(
            Activities: [],
            Hazards: hazards,
            Controls: controls,
            SelectedPpe: ppe,
            Answers: answers,
            SelectedClassifications: classifications,
            FormConfigurationVersion: 1,
            ClassificationCatalogVersion: 1));
}
