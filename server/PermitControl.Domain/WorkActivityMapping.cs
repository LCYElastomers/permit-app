namespace PermitControl.Domain;

/// <summary>
/// Stable work-activity codes → specialty classifications / modules.
/// Ambiguous activities stay selected without inventing safety semantics.
/// </summary>
public static class WorkActivityMapping
{
    public const string Entry = "ENTRY";
    public const string HotWork = "HOT_WORK";
    public const string ControlOfHazardousEnergy = "CONTROL_OF_HAZARDOUS_ENERGY";
    public const string LineBreak = "LINE_BREAK";
    public const string ConfinedSpace = "CONFINED_SPACE";
    public const string Excavation = "EXCAVATION";
    public const string LiveElectrical = "LIVE_ELECTRICAL";
    public const string OpeningBlinding = "OPENING_BLINDING";

    public static readonly IReadOnlyList<string> Codes =
    [
        Entry,
        HotWork,
        ControlOfHazardousEnergy,
        LineBreak,
        ConfinedSpace,
        Excavation,
        LiveElectrical,
        OpeningBlinding,
    ];

    public static IReadOnlyList<string> Normalize(IEnumerable<string>? activities)
    {
        if (activities is null) return [];
        var set = new HashSet<string>(StringComparer.Ordinal);
        foreach (var raw in activities)
        {
            var code = raw?.Trim();
            if (string.IsNullOrEmpty(code)) continue;
            if (Codes.Contains(code, StringComparer.Ordinal)) set.Add(code);
        }

        return Codes.Where(set.Contains).ToArray();
    }

    /// <summary>
    /// Direct specialty mappings only. ENTRY and LINE_BREAK intentionally do not map.
    /// </summary>
    public static IReadOnlyList<PermitType> ClassificationsFrom(IEnumerable<string>? activities)
    {
        var codes = new List<PermitType>();
        foreach (var activity in Normalize(activities))
        {
            switch (activity)
            {
                case HotWork: codes.Add(PermitType.HOT_WORK); break;
                case ConfinedSpace: codes.Add(PermitType.CONFINED_SPACE); break;
                case Excavation: codes.Add(PermitType.EXCAVATION); break;
                case LiveElectrical: codes.Add(PermitType.LIVE_ELECTRICAL); break;
                case OpeningBlinding: codes.Add(PermitType.OPENING_BLINDING); break;
            }
        }

        return codes;
    }

    /// <summary>
    /// Work Activities are the selectable catalog stored in work_types.
    /// These codes drive classification and cannot be disabled without a rejected save.
    /// </summary>
    public static bool IsProtectedActivity(string? code) =>
        !string.IsNullOrWhiteSpace(code) && Codes.Contains(code.Trim(), StringComparer.OrdinalIgnoreCase);

    public static bool RequiresLotoIsolation(IEnumerable<string>? activities) =>
        Normalize(activities).Contains(ControlOfHazardousEnergy, StringComparer.Ordinal);

    public static IReadOnlyList<(string Code, string Name, string Description, int Order)> Catalog { get; } =
    [
        (Entry, "Entry", "Recorded for review. Does not assign a specialty classification.", 10),
        (HotWork, "Hot Work", "Activates the Hot Work classification.", 20),
        (ControlOfHazardousEnergy, "Control of Hazardous Energy", "Activates the LOTO isolation module.", 30),
        (LineBreak, "Line Break", "Recorded for review. Does not assign a specialty classification.", 40),
        (ConfinedSpace, "Confined Space", "Activates the Confined Space classification.", 50),
        (Excavation, "Excavation", "Activates the Excavation classification.", 60),
        (LiveElectrical, "Live Electrical Work", "Activates the Live Electrical classification.", 70),
        (OpeningBlinding, "Opening & Blinding", "Activates the Opening & Blinding classification.", 80),
    ];

    public static IReadOnlyList<string> Unresolved(IEnumerable<string>? activities) =>
        Normalize(activities)
            .Where(code => code is Entry or LineBreak)
            .ToArray();
}
