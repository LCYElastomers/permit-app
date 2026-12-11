namespace PermitControl.Domain;

/// <summary>
/// Archive filter mode for multi-classification queries.
/// MATCH_ANY is the product default.
/// </summary>
public enum ClassificationMatchMode
{
    MATCH_ANY,
    MATCH_ALL,
}

/// <summary>
/// How a classification row was produced for a permit revision.
/// </summary>
public enum ClassificationSource
{
    ENGINE,
    MANUAL_CORRECTION,
    MIGRATION,
    LEGACY_PERMIT_TYPE,
}

/// <summary>
/// Admin-configurable classification catalog row. DisplayOrder determines
/// primary classification and deterministic title order. Clients must not
/// invent a different order.
/// </summary>
public sealed class ClassificationDefinition
{
    public Guid Id { get; set; }
    public string Code { get; set; } = "";
    public string Name { get; set; } = "";
    public string TitleFragment { get; set; } = "";
    public int DisplayOrder { get; set; }
    public bool Enabled { get; set; } = true;
    public bool IsSpecialty { get; set; }
    public DateTimeOffset CreatedAt { get; set; }
    public DateTimeOffset? UpdatedAt { get; set; }
}

/// <summary>
/// Authoritative classification attached to a permit revision.
/// Structured rows are authoritative; the display title is derived.
/// </summary>
public sealed class PermitClassification
{
    public Guid Id { get; set; }
    public Guid PermitId { get; set; }
    public int PermitRevision { get; set; }
    public string ClassificationCode { get; set; } = "";
    public int DisplayOrder { get; set; }
    public ClassificationSource Source { get; set; } = ClassificationSource.ENGINE;
    public DateTimeOffset CreatedAt { get; set; }
    public Permit? Permit { get; set; }
}

/// <summary>
/// One ordered classification code with its configured rank.
/// </summary>
public readonly record struct ClassificationAssignment(PermitType Code, int DisplayOrder);

/// <summary>
/// Resolved primary + applicable set used across sync, PDF, readiness, and UI.
/// </summary>
public sealed record ClassificationSet(
    PermitType Primary,
    IReadOnlyList<ClassificationAssignment> Applicable);

/// <summary>
/// Deterministic multi-classification model. No COMBINED_WORK code exists.
/// </summary>
public static class PermitClassificationModel
{
    public const ClassificationMatchMode DefaultArchiveMatch = ClassificationMatchMode.MATCH_ANY;

    /// <summary>
    /// Built-in ranks used when Administration has not customized ordering.
    /// Lower DisplayOrder wins for primary and appears earlier in the title.
    /// </summary>
    public static IReadOnlyList<ClassificationDefinition> DefaultCatalog { get; } =
    [
        Definition(PermitType.EXCAVATION, "Excavation", "EXCAVATION", 10, specialty: true),
        Definition(PermitType.HOT_WORK, "Hot Work", "HOT WORK", 20, specialty: true),
        Definition(PermitType.CONFINED_SPACE, "Confined Space", "CONFINED SPACE", 30, specialty: true),
        Definition(PermitType.OPENING_BLINDING, "Opening / Blinding", "OPENING / BLINDING", 40, specialty: true),
        Definition(PermitType.LIVE_ELECTRICAL, "Live Electrical", "LIVE ELECTRICAL", 50, specialty: true),
        Definition(PermitType.GENERAL_WORK, "General Work", "GENERAL WORK", 100, specialty: false),
    ];

    public static bool IsKnown(string code) =>
        Enum.TryParse<PermitType>(code, ignoreCase: false, out var parsed) && Enum.IsDefined(parsed);

    public static bool TryParse(string code, out PermitType type)
    {
        type = default;
        if (!Enum.TryParse(code, ignoreCase: false, out type) || !Enum.IsDefined(type)) return false;
        return true;
    }

    public static int Rank(PermitType code, IReadOnlyList<ClassificationDefinition>? catalog = null)
    {
        var rows = catalog is { Count: > 0 } ? catalog : DefaultCatalog;
        var match = rows.FirstOrDefault(item => string.Equals(item.Code, code.ToString(), StringComparison.Ordinal));
        return match?.DisplayOrder ?? DefaultRank(code);
    }

    public static string TitleFragment(PermitType code, IReadOnlyList<ClassificationDefinition>? catalog = null)
    {
        var rows = catalog is { Count: > 0 } ? catalog : DefaultCatalog;
        var match = rows.FirstOrDefault(item => string.Equals(item.Code, code.ToString(), StringComparison.Ordinal));
        if (match is not null && !string.IsNullOrWhiteSpace(match.TitleFragment)) return match.TitleFragment.Trim();
        return DefaultFragment(code);
    }

    /// <summary>
    /// Builds an ordered applicable set. Duplicate codes collapse.
    /// DisplayOrder always comes from the catalog, never checkbox order.
    /// </summary>
    public static ClassificationSet Resolve(
        IEnumerable<PermitType> selected,
        IReadOnlyList<ClassificationDefinition>? catalog = null)
    {
        var distinct = selected.Distinct().ToArray();
        if (distinct.Length == 0) distinct = [PermitType.GENERAL_WORK];

        var ordered = distinct
            .Select(code => new ClassificationAssignment(code, Rank(code, catalog)))
            .OrderBy(item => item.DisplayOrder)
            .ThenBy(item => item.Code.ToString(), StringComparer.Ordinal)
            .ToArray();

        var specialties = ordered.Where(item => item.Code != PermitType.GENERAL_WORK).ToArray();
        var primary = specialties.Length > 0 ? specialties[0].Code : PermitType.GENERAL_WORK;
        return new ClassificationSet(primary, ordered);
    }

    public static ClassificationSet FromLegacyPermitType(
        PermitType permitType,
        IReadOnlyList<ClassificationDefinition>? catalog = null) =>
        Resolve([permitType], catalog);

    public static ClassificationSet FromRows(
        IEnumerable<PermitClassification> rows,
        IReadOnlyList<ClassificationDefinition>? catalog = null)
    {
        var codes = new List<PermitType>();
        foreach (var row in rows)
        {
            if (TryParse(row.ClassificationCode, out var code)) codes.Add(code);
        }

        return Resolve(codes, catalog);
    }

    /// <summary>
    /// Codes that participate in the human-facing title.
    /// Specialty classifications suppress GENERAL_WORK in the title.
    /// </summary>
    public static IReadOnlyList<PermitType> TitleCodes(ClassificationSet set)
    {
        var specialties = set.Applicable
            .Where(item => item.Code != PermitType.GENERAL_WORK)
            .Select(item => item.Code)
            .ToArray();
        return specialties.Length > 0 ? specialties : [PermitType.GENERAL_WORK];
    }

    public static string DisplayTitle(ClassificationSet set, IReadOnlyList<ClassificationDefinition>? catalog = null)
    {
        var fragments = TitleCodes(set).Select(code => TitleFragment(code, catalog)).ToArray();
        return $"{string.Join(" / ", fragments)} PERMIT";
    }

    public static string ShortTitle(ClassificationSet set, IReadOnlyList<ClassificationDefinition>? catalog = null) =>
        string.Join(" / ", TitleCodes(set).Select(code => TitleFragment(code, catalog)));

    /// <summary>
    /// Compatibility: permits.PermitType stores the primary classification.
    /// </summary>
    public static PermitType CompatibilityPermitType(ClassificationSet set) => set.Primary;

    public static bool MatchesArchiveFilter(
        IEnumerable<PermitType> permitClassifications,
        IEnumerable<PermitType> selectedFilters,
        ClassificationMatchMode mode = ClassificationMatchMode.MATCH_ANY)
    {
        var held = permitClassifications.ToHashSet();
        var filters = selectedFilters.Distinct().ToArray();
        if (filters.Length == 0) return true;
        return mode == ClassificationMatchMode.MATCH_ALL
            ? filters.All(held.Contains)
            : filters.Any(held.Contains);
    }

    public static IReadOnlyList<PermitClassification> Materialize(
        Guid permitId,
        int revision,
        ClassificationSet set,
        ClassificationSource source,
        DateTimeOffset now) =>
        set.Applicable.Select(item => new PermitClassification
        {
            Id = Guid.NewGuid(),
            PermitId = permitId,
            PermitRevision = revision,
            ClassificationCode = item.Code.ToString(),
            DisplayOrder = item.DisplayOrder,
            Source = source,
            CreatedAt = now,
        }).ToArray();

    private static ClassificationDefinition Definition(
        PermitType code,
        string name,
        string fragment,
        int order,
        bool specialty) =>
        new()
        {
            Id = StableId(code),
            Code = code.ToString(),
            Name = name,
            TitleFragment = fragment,
            DisplayOrder = order,
            Enabled = true,
            IsSpecialty = specialty,
            CreatedAt = new DateTimeOffset(2026, 12, 11, 0, 0, 0, TimeSpan.Zero),
        };

    private static Guid StableId(PermitType code) => code switch
    {
        PermitType.EXCAVATION => Guid.Parse("c1000001-0000-4000-8000-000000000001"),
        PermitType.HOT_WORK => Guid.Parse("c1000002-0000-4000-8000-000000000002"),
        PermitType.CONFINED_SPACE => Guid.Parse("c1000003-0000-4000-8000-000000000003"),
        PermitType.OPENING_BLINDING => Guid.Parse("c1000004-0000-4000-8000-000000000004"),
        PermitType.LIVE_ELECTRICAL => Guid.Parse("c1000005-0000-4000-8000-000000000005"),
        _ => Guid.Parse("c1000006-0000-4000-8000-000000000006"),
    };

    private static int DefaultRank(PermitType code) => code switch
    {
        PermitType.EXCAVATION => 10,
        PermitType.HOT_WORK => 20,
        PermitType.CONFINED_SPACE => 30,
        PermitType.OPENING_BLINDING => 40,
        PermitType.LIVE_ELECTRICAL => 50,
        _ => 100,
    };

    private static string DefaultFragment(PermitType code) => code switch
    {
        PermitType.GENERAL_WORK => "GENERAL WORK",
        PermitType.HOT_WORK => "HOT WORK",
        PermitType.CONFINED_SPACE => "CONFINED SPACE",
        PermitType.OPENING_BLINDING => "OPENING / BLINDING",
        PermitType.EXCAVATION => "EXCAVATION",
        PermitType.LIVE_ELECTRICAL => "LIVE ELECTRICAL",
        _ => "PERMIT TO WORK",
    };
}
