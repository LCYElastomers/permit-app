namespace PermitControl.Domain;

/// <summary>
/// Shared input contract for Classification Engine, Conditional Form Engine,
/// and Readiness Evaluation. Client and server must evaluate the same approved
/// inputs — do not maintain contradictory React-only classification logic.
/// </summary>
public sealed record PermitRequirementInput(
    IReadOnlyList<string> Activities,
    IReadOnlyList<string> Hazards,
    IReadOnlyList<string> Controls,
    IReadOnlyList<string> SelectedPpe,
    IReadOnlyDictionary<string, string> Answers,
    IReadOnlyList<PermitType> SelectedClassifications,
    int? FormConfigurationVersion,
    int ClassificationCatalogVersion);

/// <summary>
/// Deterministic requirement outputs consumed by readiness and UI.
/// </summary>
public sealed record PermitRequirementResult(
    ClassificationSet Classifications,
    string DisplayTitle,
    IReadOnlyList<PermitModuleKind> RequiredModules,
    IReadOnlyList<string> RequiredFields,
    IReadOnlyList<string> VisibleFields,
    IReadOnlyList<string> RequiredControls,
    IReadOnlyList<string> MandatoryPpe,
    IReadOnlyList<QualificationType> RequiredQualifications,
    IReadOnlyList<string> RequiredSignOffRoles,
    IReadOnlyList<string> ReadinessBlockers);

/// <summary>
/// Phase 1 foundation evaluator. Classification set + title are authoritative here.
/// Module/field/PPE rule expansion remains delegated to existing composition helpers
/// until Phase 2–3 wire published permit_rules. Placeholders never auto-satisfy readiness.
/// </summary>
public static class PermitRequirementContract
{
    public static PermitRequirementResult Evaluate(
        PermitRequirementInput input,
        IReadOnlyList<ClassificationDefinition>? classificationCatalog = null)
    {
        var selected = input.SelectedClassifications.Count > 0
            ? input.SelectedClassifications
            : [PermitType.GENERAL_WORK];
        var classifications = PermitClassificationModel.Resolve(selected, classificationCatalog);
        var modules = UnionModules(classifications.Applicable.Select(item => item.Code));
        var title = PermitClassificationModel.DisplayTitle(classifications, classificationCatalog);
        var blockers = new List<string>();
        if (input.Hazards.Count < 1) blockers.Add("Hazards");
        if (input.Controls.Count < 1) blockers.Add("Controls");
        if (input.SelectedPpe.Count < 1) blockers.Add("PPE");

        return new PermitRequirementResult(
            Classifications: classifications,
            DisplayTitle: title,
            RequiredModules: modules,
            RequiredFields: [],
            VisibleFields: [],
            RequiredControls: [],
            MandatoryPpe: [],
            RequiredQualifications: SpecialtyRequirements.Missing(
                classifications.Primary,
                modules,
                []),
            RequiredSignOffRoles:
            [
                nameof(AppRole.CRAFT_RECEIVER),
                PlantWorkflow.EquipmentOwnerRole,
                nameof(AppRole.PERMIT_AUTHORIZER),
            ],
            ReadinessBlockers: blockers);
    }

    public static IReadOnlyList<PermitModuleKind> UnionModules(IEnumerable<PermitType> classifications)
    {
        var kinds = new HashSet<PermitModuleKind>();
        foreach (var type in classifications.Distinct())
        {
            foreach (var module in PermitModuleComposition.For(type)) kinds.Add(module.Kind);
        }

        if (kinds.Count == 0)
        {
            foreach (var module in PermitModuleComposition.For(PermitType.GENERAL_WORK)) kinds.Add(module.Kind);
        }

        return kinds.OrderBy(item => item.ToString(), StringComparer.Ordinal).ToArray();
    }
}
