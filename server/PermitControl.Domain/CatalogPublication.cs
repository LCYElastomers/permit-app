namespace PermitControl.Domain;

public sealed record CatalogSnapshotRow(
    string Catalog,
    string Code,
    string Name,
    bool Enabled,
    bool IsPlaceholder,
    int DisplayOrder = 0,
    string? Classification = null,
    string? Description = null);

public sealed record RuleSnapshot(string ConditionCode, string ConditionValue, string Action, string ActionTarget, bool Enabled);

public sealed record FieldSnapshot(string Code, bool Enabled);

/// <summary>
/// Publication checks for safety catalogs. Catalogs offer choices. Rules decide
/// what is required. This validator does not execute expressions.
/// </summary>
public static class CatalogPublicationRules
{
    public const string Hazards = "HAZARD";
    public const string Controls = "CONTROL";
    public const string Ppe = "PPE";
    public const string FireExtinguishers = "FIRE_EXTINGUISHER";
    public const string WorkPlatforms = "WORK_PLATFORM";
    public const string Departments = "DEPARTMENT";
    public const string WorkActivities = "WORK_ACTIVITY";

    public static string? Validate(
        IReadOnlyList<CatalogSnapshotRow> catalogs,
        IReadOnlyList<RuleSnapshot> rules,
        IReadOnlyList<FieldSnapshot> fields)
    {
        var duplicate = catalogs
            .GroupBy(item => $"{item.Catalog}\u001f{item.Code}", StringComparer.OrdinalIgnoreCase)
            .FirstOrDefault(group => group.Count() > 1);
        if (duplicate is not null) return "catalog-duplicate-code";

        if (catalogs.Any(item =>
                item.Catalog.Equals(WorkActivities, StringComparison.OrdinalIgnoreCase)
                && !item.Enabled
                && WorkActivityMapping.IsProtectedActivity(item.Code)))
        {
            return "classification-activity-protected";
        }

        var enabledFields = fields.Where(item => item.Enabled).Select(item => item.Code).ToHashSet(StringComparer.OrdinalIgnoreCase);
        var modules = Enum.GetNames<PermitModuleKind>().ToHashSet(StringComparer.OrdinalIgnoreCase);
        var classifications = Enum.GetNames<PermitType>().ToHashSet(StringComparer.OrdinalIgnoreCase);

        foreach (var rule in rules.Where(item => item.Enabled))
        {
            if (CatalogRules.Rule(rule.Action, rule.ConditionCode, rule.ConditionValue, rule.ActionTarget) is { } invalid)
                return invalid;

            var action = rule.Action.Trim().ToUpperInvariant();
            var condition = rule.ConditionCode.Trim().ToUpperInvariant();
            var target = rule.ActionTarget.Trim();
            if (action == "REQUIRE_MODULE" && !modules.Contains(target)) return "rule-module-missing";
            if (action is "SHOW_FIELD" or "REQUIRE_FIELD")
            {
                var field = fields.FirstOrDefault(item => item.Code.Equals(target, StringComparison.OrdinalIgnoreCase));
                if (field is null) return "rule-field-missing";
                if (action == "REQUIRE_FIELD" && !field.Enabled) return "rule-target-disabled";
            }

            if (condition == "CLASSIFICATION" && !classifications.Contains(rule.ConditionValue.Trim()))
                return "rule-classification-missing";

            if (CatalogFor(condition) is { } catalog)
            {
                var expected = CanonicalCode(catalog, rule.ConditionValue);
                var match = catalogs.FirstOrDefault(item =>
                    item.Catalog.Equals(catalog, StringComparison.OrdinalIgnoreCase)
                    && CanonicalCode(catalog, item.Code).Equals(expected, StringComparison.OrdinalIgnoreCase));
                if (match is null) return "rule-catalog-missing";
                if (action.StartsWith("REQUIRE", StringComparison.Ordinal) && (!match.Enabled || match.IsPlaceholder))
                    return "rule-catalog-disabled";
            }

            if (action is "REQUIRE_CONTROL" or "REQUIRE_PPE")
            {
                var catalogName = action == "REQUIRE_CONTROL" ? Controls : Ppe;
                var match = catalogs.FirstOrDefault(item =>
                    item.Catalog.Equals(catalogName, StringComparison.OrdinalIgnoreCase)
                    && item.Code.Equals(target, StringComparison.OrdinalIgnoreCase));
                if (match is null) return "rule-catalog-missing";
                if (!match.Enabled || match.IsPlaceholder) return "rule-catalog-disabled";
            }
        }

        if (HasFieldCycle(rules)) return "rule-cycle";
        return null;
    }

    /// <summary>
    /// A published snapshot is the production source. Built-in defaults are not
    /// substituted when the snapshot is missing or when a publication exists.
    /// </summary>
    public static bool ConfigurationReady(int publishedVersion, int snapshotCount) =>
        publishedVersion > 0 && snapshotCount > 0;

    public static bool MaySubstituteBuiltInDefaults(int publishedVersion, int snapshotCount) => false;

    private static string CanonicalCode(string catalog, string code)
    {
        if (catalog.Equals(Hazards, StringComparison.OrdinalIgnoreCase) && PlantSafetyCatalogs.IsWorkingAtHeightsHazard(code))
            return PlantSafetyCatalogs.WorkingAtHeightsCode;
        return code.Trim();
    }

    private static string? CatalogFor(string condition) => condition switch
    {
        "HAZARD" => Hazards,
        "CONTROL" => Controls,
        "PPE_SELECTED" => Ppe,
        "ACTIVITY" => WorkActivities,
        _ => null,
    };

    private static bool HasFieldCycle(IReadOnlyList<RuleSnapshot> rules)
    {
        var edges = new Dictionary<string, List<string>>(StringComparer.OrdinalIgnoreCase);
        foreach (var rule in rules.Where(item => item.Enabled))
        {
            if (!rule.ConditionCode.Equals("ANSWER", StringComparison.OrdinalIgnoreCase)) continue;
            if (rule.Action is not ("SHOW_FIELD" or "REQUIRE_FIELD")) continue;
            var parts = rule.ConditionValue.Split('=', 2);
            if (parts.Length != 2 || string.IsNullOrWhiteSpace(parts[0])) continue;
            var from = parts[0].Trim();
            var to = rule.ActionTarget.Trim();
            if (!edges.TryGetValue(from, out var list))
            {
                list = [];
                edges[from] = list;
            }
            list.Add(to);
        }

        var visiting = new HashSet<string>(StringComparer.OrdinalIgnoreCase);
        var visited = new HashSet<string>(StringComparer.OrdinalIgnoreCase);
        foreach (var node in edges.Keys)
        {
            if (Visit(node)) return true;
        }
        return false;

        bool Visit(string node)
        {
            if (visiting.Contains(node)) return true;
            if (!visited.Add(node)) return false;
            visiting.Add(node);
            if (edges.TryGetValue(node, out var next))
            {
                foreach (var target in next)
                {
                    if (Visit(target)) return true;
                }
            }
            visiting.Remove(node);
            return false;
        }
    }
}
