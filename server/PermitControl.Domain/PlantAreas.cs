namespace PermitControl.Domain;

/// <summary>
/// Stakeholder-confirmed plant Area catalog. Relational identity is the Area UUID.
/// Display names and order are fixed for the Permit Control Area picker.
/// </summary>
public static class PlantAreas
{
    public const string OtherName = "Other";
    public const int OtherDescriptionMaxLength = 120;

    public static readonly Guid Area100 = Guid.Parse("aa000100-0000-4000-8000-000000000100");
    public static readonly Guid Area200 = Guid.Parse("aa000200-0000-4000-8000-000000000200");
    public static readonly Guid Area300 = Guid.Parse("aa000300-0000-4000-8000-000000000300");
    public static readonly Guid Area400 = Guid.Parse("aa000400-0000-4000-8000-000000000400");
    public static readonly Guid Area500 = Guid.Parse("aa000500-0000-4000-8000-000000000500");
    public static readonly Guid Area600 = Guid.Parse("aa000600-0000-4000-8000-000000000600");
    public static readonly Guid Area700 = Guid.Parse("aa000700-0000-4000-8000-000000000700");
    public static readonly Guid Area800 = Guid.Parse("aa000800-0000-4000-8000-000000000800");
    public static readonly Guid Area900 = Guid.Parse("aa000900-0000-4000-8000-000000000900");
    public static readonly Guid PlantAdmin = Guid.Parse("aa000a01-0000-4000-8000-000000000a01");
    public static readonly Guid ReactionLab = Guid.Parse("aa000a02-0000-4000-8000-000000000a02");
    public static readonly Guid QcLab = Guid.Parse("aa000a03-0000-4000-8000-000000000a03");
    public static readonly Guid WestAdmin = Guid.Parse("aa000a04-0000-4000-8000-000000000a04");
    public static readonly Guid ProductWarehouse = Guid.Parse("aa000a05-0000-4000-8000-000000000a05");
    public static readonly Guid Other = Guid.Parse("aa000a06-0000-4000-8000-000000000a06");

    public static IReadOnlyList<(Guid Id, string Name, int DisplayOrder)> Confirmed { get; } =
    [
        (Area100, "100", 1),
        (Area200, "200", 2),
        (Area300, "300", 3),
        (Area400, "400", 4),
        (Area500, "500", 5),
        (Area600, "600", 6),
        (Area700, "700", 7),
        (Area800, "800", 8),
        (Area900, "900", 9),
        (PlantAdmin, "Plant Admin", 10),
        (ReactionLab, "Reaction Lab", 11),
        (QcLab, "QC Lab", 12),
        (WestAdmin, "West Admin", 13),
        (ProductWarehouse, "Product Warehouse", 14),
        (Other, OtherName, 15),
    ];

    /// <summary>
    /// Development and sample Area names that are not part of the confirmed plant catalog.
    /// </summary>
    public static IReadOnlyList<string> LegacySampleNames { get; } =
    [
        "Unit 1",
        "Unit 2",
        "Tank Farm",
        "Wastewater",
        "Utilities",
        "Dock",
        "Flare",
        "Warehouse",
    ];

    public static bool IsOther(string? areaName) =>
        string.Equals(areaName?.Trim(), OtherName, StringComparison.Ordinal);

    public static bool IsConfirmed(string? areaName) =>
        Confirmed.Any(item => string.Equals(item.Name, areaName?.Trim(), StringComparison.Ordinal));

    public static bool TryGetConfirmed(string? areaName, out Guid id, out int displayOrder)
    {
        var name = areaName?.Trim() ?? "";
        foreach (var item in Confirmed)
        {
            if (!string.Equals(item.Name, name, StringComparison.Ordinal)) continue;
            id = item.Id;
            displayOrder = item.DisplayOrder;
            return true;
        }

        id = Guid.Empty;
        displayOrder = 0;
        return false;
    }

    public static string Format(string? areaName, string? otherDescription)
    {
        var name = string.IsNullOrWhiteSpace(areaName) ? "" : areaName.Trim();
        if (!IsOther(name)) return name;
        var detail = otherDescription?.Trim() ?? "";
        return string.IsNullOrEmpty(detail) ? OtherName : $"{OtherName} · {detail}";
    }

    public static string? NormalizeOtherDescription(string? value, out string? error)
    {
        var trimmed = value?.Trim() ?? "";
        if (trimmed.Length > OtherDescriptionMaxLength)
        {
            error = "other-area-description-too-long";
            return null;
        }

        error = null;
        return string.IsNullOrEmpty(trimmed) ? null : trimmed;
    }
}
