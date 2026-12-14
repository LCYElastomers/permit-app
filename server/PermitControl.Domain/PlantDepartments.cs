namespace PermitControl.Domain;

/// <summary>
/// Confirmed LCY department catalog for Permit Company Type = LCY.
/// </summary>
public static class PlantDepartments
{
    public static IReadOnlyList<(string Code, string Name, int Order)> Confirmed { get; } =
    [
        ("MECH", "Mechanical", 10),
        ("CIVIL", "Civil", 20),
        ("IE", "I&E", 30),
        ("ENG", "Engineering", 40),
    ];

    public static IReadOnlySet<string> ActiveCodes { get; } =
        Confirmed.Select(item => item.Code).ToHashSet(StringComparer.OrdinalIgnoreCase);

    public static bool IsActiveCode(string? code) =>
        !string.IsNullOrWhiteSpace(code) && ActiveCodes.Contains(code.Trim());

    public static string? DisplayName(string? code)
    {
        if (string.IsNullOrWhiteSpace(code)) return null;
        var match = Confirmed.FirstOrDefault(item =>
            string.Equals(item.Code, code.Trim(), StringComparison.OrdinalIgnoreCase));
        return string.IsNullOrEmpty(match.Code) ? null : match.Name;
    }

    public static string CompanyLabel(string? departmentCode)
    {
        var name = DisplayName(departmentCode);
        return name is null ? "" : $"LCY - {name}";
    }

    public static string? FactValue(IEnumerable<ModuleFactInput>? facts, string name) =>
        facts?.FirstOrDefault(item =>
            string.Equals(item.Name, name, StringComparison.OrdinalIgnoreCase)
            && !string.IsNullOrWhiteSpace(item.Value))
            ?.Value?.Trim();
}
