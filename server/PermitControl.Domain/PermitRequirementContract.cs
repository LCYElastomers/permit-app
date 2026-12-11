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
/// Shared requirement evaluator. Classification + published form rules (Phase 3).
/// Placeholders never auto-satisfy readiness.
/// </summary>
public static class PermitRequirementContract
{
    public static PermitRequirementResult Evaluate(
        PermitRequirementInput input,
        IReadOnlyList<ClassificationDefinition>? classificationCatalog = null,
        PublishedFormPack? formPack = null,
        IReadOnlyList<FormCatalogItem>? ppeCatalog = null) =>
        ConditionalFormEngine.Evaluate(input, formPack, classificationCatalog, ppeCatalog);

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
