namespace PermitControl.Domain;

/// <summary>
/// Confirmed Shift Supervisor roster for unified Permit creation.
/// Reuses directory UserIds where people already exist. Name-only entries
/// have no UserId (do not fabricate identities).
/// </summary>
public static class PlantShiftSupervisors
{
    public const string ParticipantRole = "SHIFT_SUPERVISOR";
    public const string GroupSupervisors = "SHIFT SUPERVISORS";
    public const string GroupStepUps = "STEP-UPS";

    public sealed record Entry(
        string Code,
        string DisplayName,
        string Group,
        Guid? UserId,
        string? PermitUserCode);

    public static IReadOnlyList<Entry> Roster { get; } =
    [
        new("MIKE", "Mike Distefano", GroupSupervisors, DirectorySeed.Mike, "PCU-0003"),
        new("BRIAN", "Brian Schroeder", GroupSupervisors, null, null),
        new("JOHN", "John Fugere", GroupSupervisors, DirectorySeed.John, "PCU-0005"),
        new("TOMMY", "Tommy Pantoja", GroupSupervisors, DirectorySeed.Tommy, "PCU-0004"),
        new("ANGIE", "Angie Balderaz", GroupStepUps, DirectorySeed.Angie, "PCU-0008"),
        new("MYRAL", "Myral Niemtschk", GroupStepUps, DirectorySeed.Myral, "PCU-0007"),
        new("CODY", "Cody Stanfill", GroupStepUps, DirectorySeed.Cody, "PCU-0006"),
        new("MANUEL", "Manuel Morales", GroupStepUps, null, null),
    ];

    public static IReadOnlyList<string> MissingDirectoryIdentities { get; } =
        Roster.Where(item => item.UserId is null).Select(item => item.DisplayName).ToArray();

    public static Entry? ByCode(string? code) =>
        string.IsNullOrWhiteSpace(code)
            ? null
            : Roster.FirstOrDefault(item => string.Equals(item.Code, code.Trim(), StringComparison.OrdinalIgnoreCase));

    public static Entry? ByDisplayName(string? name) =>
        string.IsNullOrWhiteSpace(name)
            ? null
            : Roster.FirstOrDefault(item => string.Equals(item.DisplayName, name.Trim(), StringComparison.OrdinalIgnoreCase));

    public static bool IsApproved(string? codeOrName) =>
        ByCode(codeOrName) is not null || ByDisplayName(codeOrName) is not null;
}
