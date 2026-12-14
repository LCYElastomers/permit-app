namespace PermitControl.Domain;

/// <summary>
/// Published field/rule pack evaluated by client and server.
/// Placeholders never satisfy production readiness.
/// </summary>
public sealed record PublishedFieldDefinition(
    string Code,
    string Label,
    string FieldType,
    string? ModuleKind,
    string PermitType,
    bool Required,
    int DisplayOrder,
    bool Enabled,
    bool IsPlaceholder,
    IReadOnlyList<PublishedFieldChoice> Choices);

public sealed record PublishedFieldChoice(
    string Code,
    string Label,
    int DisplayOrder,
    bool Enabled,
    bool IsPlaceholder);

public sealed record PublishedRule(
    string ConditionCode,
    string ConditionValue,
    string Action,
    string ActionTarget,
    bool Enabled);

public sealed record PublishedFormPack(
    int ConfigurationVersion,
    IReadOnlyList<PublishedFieldDefinition> Fields,
    IReadOnlyList<PublishedRule> Rules);

public sealed record FormCatalogItem(
    string Code,
    string Name,
    string Classification,
    bool IsPlaceholder,
    bool Enabled,
    int DisplayOrder);

/// <summary>
/// Runtime evaluation of published form rules. Deterministic and offline-capable.
/// </summary>
public static class ConditionalFormEngine
{
    public const string Yes = "true";
    public const string No = "false";

    public static bool ConditionMet(
        PublishedRule rule,
        PermitRequirementInput input,
        ClassificationSet classifications,
        IReadOnlyCollection<PermitModuleKind> modules)
    {
        if (!rule.Enabled) return false;
        var code = rule.ConditionCode.Trim().ToUpperInvariant();
        var expected = rule.ConditionValue.Trim();
        return code switch
        {
            "HAZARD" => input.Hazards.Any(item =>
                string.Equals(item, expected, StringComparison.OrdinalIgnoreCase)
                || (PlantSafetyCatalogs.IsWorkingAtHeightsHazard(expected) && PlantSafetyCatalogs.IsWorkingAtHeightsHazard(item))),
            "CONTROL" => input.Controls.Any(item => string.Equals(item, expected, StringComparison.OrdinalIgnoreCase)),
            "ACTIVITY" => input.Activities.Any(item => string.Equals(item, expected, StringComparison.OrdinalIgnoreCase)),
            "CLASSIFICATION" => classifications.Applicable.Any(item =>
                string.Equals(item.Code.ToString(), expected, StringComparison.OrdinalIgnoreCase)),
            "MODULE" => modules.Any(item => string.Equals(item.ToString(), expected, StringComparison.OrdinalIgnoreCase)),
            "ANSWER" => AnswerMatches(input.Answers, expected),
            "PPE_SELECTED" => input.SelectedPpe.Any(item => string.Equals(item, expected, StringComparison.OrdinalIgnoreCase)),
            "ALWAYS" => true,
            _ => false,
        };
    }

    public static PermitRequirementResult Evaluate(
        PermitRequirementInput input,
        PublishedFormPack? pack = null,
        IReadOnlyList<ClassificationDefinition>? classificationCatalog = null,
        IReadOnlyList<FormCatalogItem>? ppeCatalog = null)
    {
        pack ??= PublishedFormPacks.Default;
        var selected = input.SelectedClassifications.Count > 0
            ? input.SelectedClassifications
            : [PermitType.GENERAL_WORK];
        var classifications = PermitClassificationModel.Resolve(selected, classificationCatalog);
        var modules = new HashSet<PermitModuleKind>(PermitRequirementContract.UnionModules(classifications.Applicable.Select(item => item.Code)));
        if (input.Hazards.Any(PlantSafetyCatalogs.IsWorkingAtHeightsHazard))
            modules.Add(PermitModuleKind.WORKING_AT_HEIGHT);
        if (input.Activities.Any(item => string.Equals(item, WorkActivityMapping.ControlOfHazardousEnergy, StringComparison.Ordinal)))
            modules.Add(PermitModuleKind.LOTO_ISOLATION);

        var visible = new HashSet<string>(StringComparer.OrdinalIgnoreCase);
        var requiredFields = new HashSet<string>(StringComparer.OrdinalIgnoreCase);
        var requiredControls = new HashSet<string>(StringComparer.OrdinalIgnoreCase);
        var mandatoryPpe = new HashSet<string>(StringComparer.OrdinalIgnoreCase);
        var qualifications = new HashSet<QualificationType>();

        ApplyRules(pack, input, classifications, modules, visible, requiredFields, requiredControls, mandatoryPpe, qualifications);

        // Module/classification-scoped fields become visible when applicable.
        foreach (var field in pack.Fields.Where(item => item.Enabled))
        {
            if (!FieldAppliesToClassification(field, classifications)) continue;
            if (!FieldAppliesToModule(field, modules)) continue;
            // Cleaning-material style fields stay hidden until an ANSWER rule shows them.
            if (IsAnswerDependentOnly(field, pack)) continue;
            visible.Add(field.Code);
        }

        // Re-apply SHOW/REQUIRE after modules settle (e.g. WaH fields).
        ApplyRules(pack, input, classifications, modules, visible, requiredFields, requiredControls, mandatoryPpe, qualifications);

        foreach (var field in pack.Fields.Where(item => item.Enabled && item.Required))
        {
            if (visible.Contains(field.Code)) requiredFields.Add(field.Code);
        }

        // Drop required markers for fields that are not visible.
        requiredFields.RemoveWhere(code => !visible.Contains(code));
        // Ignore rules that target fields removed from the active pack (legacy published rules).
        requiredFields.RemoveWhere(code =>
            !pack.Fields.Any(item => item.Enabled && item.Code.Equals(code, StringComparison.OrdinalIgnoreCase)));
        visible.RemoveWhere(code =>
            !pack.Fields.Any(item => item.Enabled && item.Code.Equals(code, StringComparison.OrdinalIgnoreCase)));

        var blockers = new List<string>();
        if (input.Hazards.Count < 1) blockers.Add("Hazards");
        if (input.Controls.Count < 1) blockers.Add("Controls");
        foreach (var control in requiredControls)
        {
            if (!input.Controls.Any(item => string.Equals(item, control, StringComparison.OrdinalIgnoreCase)))
                blockers.Add($"Control:{control}");
        }

        var approvedMandatoryPpe = mandatoryPpe
            .Where(code => !IsPlaceholderPpe(code, ppeCatalog))
            .ToArray();
        foreach (var ppe in approvedMandatoryPpe)
        {
            if (!input.SelectedPpe.Any(item => string.Equals(item, ppe, StringComparison.OrdinalIgnoreCase)))
                blockers.Add($"PPE:{ppe}");
        }

        // Plant Standard PPE (auto-applied) or other approved selections satisfy the PPE gate.
        // Placeholder-only selections do not. Catalog presence alone is not readiness.
        var catalog = ppeCatalog is { Count: > 0 }
            ? ppeCatalog
            : [.. PublishedFormPacks.DefaultPlantStandardPpe, .. PublishedFormPacks.DefaultAdditionalPpe];
        var plantStandardCodes = catalog
            .Where(item => item.Classification.Equals("PLANT_STANDARD", StringComparison.OrdinalIgnoreCase) && item.Enabled && !item.IsPlaceholder)
            .Select(item => item.Code)
            .ToArray();
        var plantStandardApplied = plantStandardCodes.Length > 0
            && plantStandardCodes.All(code => input.SelectedPpe.Any(item => item.Equals(code, StringComparison.OrdinalIgnoreCase)));
        var selectedApproved = input.SelectedPpe.Count(code => !IsPlaceholderPpe(code, catalog));
        if (!plantStandardApplied && selectedApproved < 1)
            blockers.Add("PPE");

        foreach (var fieldCode in requiredFields)
        {
            var field = pack.Fields.FirstOrDefault(item => item.Code.Equals(fieldCode, StringComparison.OrdinalIgnoreCase));
            if (field is null || !visible.Contains(fieldCode)) continue;
            if (field.IsPlaceholder || AnswerUsesPlaceholderChoice(input.Answers, field))
            {
                blockers.Add($"Field:{fieldCode}");
                continue;
            }
            if (!AnswerSatisfied(input.Answers, field))
                blockers.Add($"Field:{fieldCode}");
        }

        foreach (var missing in SpecialtyRequirements.Missing(classifications.Primary, modules, []))
            qualifications.Add(missing);

        return new PermitRequirementResult(
            Classifications: classifications,
            DisplayTitle: PermitClassificationModel.DisplayTitle(classifications, classificationCatalog),
            RequiredModules: modules.OrderBy(item => item.ToString(), StringComparer.Ordinal).ToArray(),
            RequiredFields: requiredFields.OrderBy(item => item, StringComparer.Ordinal).ToArray(),
            VisibleFields: visible.OrderBy(item => item, StringComparer.Ordinal).ToArray(),
            RequiredControls: requiredControls.OrderBy(item => item, StringComparer.Ordinal).ToArray(),
            MandatoryPpe: approvedMandatoryPpe.OrderBy(item => item, StringComparer.Ordinal).ToArray(),
            RequiredQualifications: qualifications.OrderBy(item => item.ToString(), StringComparer.Ordinal).ToArray(),
            RequiredSignOffRoles:
            [
                nameof(AppRole.CRAFT_RECEIVER),
                PlantWorkflow.EquipmentOwnerRole,
                nameof(AppRole.PERMIT_AUTHORIZER),
            ],
            ReadinessBlockers: blockers);
    }

    public static bool? ParseYesNo(string? value)
    {
        if (string.IsNullOrWhiteSpace(value)) return null;
        if (value.Equals(Yes, StringComparison.OrdinalIgnoreCase) || value.Equals("yes", StringComparison.OrdinalIgnoreCase)) return true;
        if (value.Equals(No, StringComparison.OrdinalIgnoreCase) || value.Equals("no", StringComparison.OrdinalIgnoreCase)) return false;
        return null;
    }

    private static void ApplyRules(
        PublishedFormPack pack,
        PermitRequirementInput input,
        ClassificationSet classifications,
        HashSet<PermitModuleKind> modules,
        HashSet<string> visible,
        HashSet<string> requiredFields,
        HashSet<string> requiredControls,
        HashSet<string> mandatoryPpe,
        HashSet<QualificationType> qualifications)
    {
        foreach (var rule in pack.Rules.Where(item => item.Enabled))
        {
            if (!ConditionMet(rule, input, classifications, modules)) continue;
            var action = rule.Action.Trim().ToUpperInvariant();
            var target = rule.ActionTarget.Trim();
            switch (action)
            {
                case "REQUIRE_MODULE":
                    if (Enum.TryParse<PermitModuleKind>(target, out var module) && Enum.IsDefined(module))
                        modules.Add(module);
                    break;
                case "SHOW_FIELD":
                    visible.Add(target);
                    break;
                case "REQUIRE_FIELD":
                    visible.Add(target);
                    requiredFields.Add(target);
                    break;
                case "REQUIRE_CONTROL":
                    requiredControls.Add(target);
                    break;
                case "REQUIRE_PPE":
                    mandatoryPpe.Add(target);
                    break;
                case "REQUIRE_QUALIFICATION":
                    if (Enum.TryParse<QualificationType>(target, out var qualification) && Enum.IsDefined(qualification))
                        qualifications.Add(qualification);
                    break;
            }
        }
    }

    private static bool IsAnswerDependentOnly(PublishedFieldDefinition field, PublishedFormPack pack)
    {
        // Fields introduced only via ANSWER / PPE_SELECTED / CONTROL rules stay hidden until gated.
        static bool IsGate(string code) =>
            code.Equals("ANSWER", StringComparison.OrdinalIgnoreCase)
            || code.Equals("PPE_SELECTED", StringComparison.OrdinalIgnoreCase)
            || code.Equals("CONTROL", StringComparison.OrdinalIgnoreCase)
            || code.Equals("CLASSIFICATION", StringComparison.OrdinalIgnoreCase)
            || code.Equals("HAZARD", StringComparison.OrdinalIgnoreCase);

        var gated = pack.Rules.Any(rule =>
            rule.Enabled
            && IsGate(rule.ConditionCode)
            && rule.ActionTarget.Equals(field.Code, StringComparison.OrdinalIgnoreCase)
            && (rule.Action.Equals("SHOW_FIELD", StringComparison.OrdinalIgnoreCase)
                || rule.Action.Equals("REQUIRE_FIELD", StringComparison.OrdinalIgnoreCase)));
        if (!gated) return false;
        var otherShow = pack.Rules.Any(rule =>
            rule.Enabled
            && !IsGate(rule.ConditionCode)
            && rule.ActionTarget.Equals(field.Code, StringComparison.OrdinalIgnoreCase)
            && (rule.Action.Equals("SHOW_FIELD", StringComparison.OrdinalIgnoreCase)
                || rule.Action.Equals("REQUIRE_FIELD", StringComparison.OrdinalIgnoreCase)));
        return !otherShow;
    }

    private static bool FieldAppliesToClassification(PublishedFieldDefinition field, ClassificationSet set)
    {
        if (string.IsNullOrWhiteSpace(field.PermitType) || field.PermitType.Equals("ANY", StringComparison.OrdinalIgnoreCase))
            return true;
        if (field.PermitType.Equals(nameof(PermitType.GENERAL_WORK), StringComparison.OrdinalIgnoreCase))
            return true;
        return set.Applicable.Any(item => string.Equals(item.Code.ToString(), field.PermitType, StringComparison.OrdinalIgnoreCase));
    }

    private static bool FieldAppliesToModule(PublishedFieldDefinition field, IReadOnlyCollection<PermitModuleKind> modules)
    {
        if (string.IsNullOrWhiteSpace(field.ModuleKind)) return true;
        return modules.Any(item => string.Equals(item.ToString(), field.ModuleKind, StringComparison.OrdinalIgnoreCase));
    }

    private static bool AnswerMatches(IReadOnlyDictionary<string, string> answers, string expected)
    {
        // Format: fieldCode=value (value may appear in multi-select lists)
        var parts = expected.Split('=', 2);
        if (parts.Length != 2) return false;
        if (!answers.TryGetValue(parts[0], out var value) || string.IsNullOrWhiteSpace(value)) return false;
        var wanted = parts[1].Trim();
        if (value.Trim().Equals(wanted, StringComparison.OrdinalIgnoreCase)) return true;
        return value.Split(',', StringSplitOptions.RemoveEmptyEntries | StringSplitOptions.TrimEntries)
            .Any(item => item.Equals(wanted, StringComparison.OrdinalIgnoreCase));
    }

    private static bool AnswerSatisfied(IReadOnlyDictionary<string, string> answers, PublishedFieldDefinition field)
    {
        answers.TryGetValue(field.Code, out var raw);
        if (field.FieldType.Equals("YES_NO", StringComparison.OrdinalIgnoreCase))
            return ParseYesNo(raw) is not null;
        return !string.IsNullOrWhiteSpace(raw);
    }

    private static bool AnswerUsesPlaceholderChoice(IReadOnlyDictionary<string, string> answers, PublishedFieldDefinition field)
    {
        if (!answers.TryGetValue(field.Code, out var raw) || string.IsNullOrWhiteSpace(raw)) return false;
        var selected = raw.Split(',', StringSplitOptions.RemoveEmptyEntries | StringSplitOptions.TrimEntries);
        return selected.Any(code => field.Choices.Any(choice =>
            choice.Code.Equals(code, StringComparison.OrdinalIgnoreCase) && choice.IsPlaceholder));
    }

    private static bool IsPlaceholderPpe(string code, IReadOnlyList<FormCatalogItem>? catalog)
    {
        var source = catalog is { Count: > 0 }
            ? catalog
            : [.. PublishedFormPacks.DefaultPlantStandardPpe, .. PublishedFormPacks.DefaultAdditionalPpe];
        var match = source.FirstOrDefault(item => item.Code.Equals(code, StringComparison.OrdinalIgnoreCase));
        if (match is not null) return match.IsPlaceholder;
        // Unknown free-text PPE (legacy draft) is treated as unconfirmed until catalog-approved.
        return false;
    }
}
