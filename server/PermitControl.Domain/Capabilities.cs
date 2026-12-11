namespace PermitControl.Domain;

public static class PermitCapabilities
{
    private static readonly HashSet<string> GrantedBySuperAdmin =
    [
        nameof(AppRole.ADMIN),
        nameof(AppRole.REQUESTER),
        nameof(AppRole.PERMIT_AUTHORIZER),
        nameof(AppRole.SHIFT_SUPERVISOR),
        nameof(AppRole.CRAFT_RECEIVER),
        nameof(AppRole.SAFETY),
        nameof(AppRole.VIEWER),
        nameof(AppRole.CLOSED_PERMIT_REVIEWER),
        nameof(AppRole.SUPER_ADMIN),
    ];

    public static bool Has(IEnumerable<string> roles, string capability)
    {
        var held = roles as IReadOnlySet<string> ?? roles.ToHashSet(StringComparer.Ordinal);
        if (held.Contains(nameof(AppRole.SUPER_ADMIN)) && GrantedBySuperAdmin.Contains(capability))
        {
            return true;
        }

        if (capability == nameof(AppRole.CLOSED_PERMIT_REVIEWER) && held.Contains(nameof(AppRole.SAFETY)))
        {
            return true;
        }

        return held.Contains(capability);
    }

    public static bool Known(string role) => Enum.TryParse<AppRole>(role, out var parsed) && Enum.IsDefined(parsed);
}

public static class WindowsAccounts
{
    public static (string? Domain, string Username) Normalize(string? domain, string? username)
    {
        var raw = (username ?? "").Trim();
        var split = raw.Split('\\', 2);
        if (split.Length == 2)
        {
            domain = split[0];
            raw = split[1];
        }

        raw = raw.Trim();
        var user = raw.ToLowerInvariant();
        var normalizedDomain = string.IsNullOrWhiteSpace(domain) ? null : domain.Trim().ToLowerInvariant();
        return (normalizedDomain, user);
    }

    public static bool UsernameMatches(User user, string username) =>
        string.Equals(user.WindowsUsername, username, StringComparison.OrdinalIgnoreCase);

    public static bool DomainMatches(User user, string? domain)
    {
        if (domain is null) return true;
        if (string.IsNullOrWhiteSpace(user.WindowsDomain)) return true;
        return string.Equals(user.WindowsDomain, domain, StringComparison.OrdinalIgnoreCase);
    }
}

public static class UserCodes
{
    public const int Width = 4;
    public const string AllocateSql =
        """
        INSERT INTO user_code_counters ("Id", "LastValue")
        VALUES (1, 1)
        ON CONFLICT ("Id") DO UPDATE
        SET "LastValue" = user_code_counters."LastValue" + 1
        RETURNING "LastValue"
        """;

    public static string Format(int sequence)
    {
        if (sequence < 1) throw new ArgumentOutOfRangeException(nameof(sequence));
        return $"PCU-{sequence.ToString().PadLeft(Width, '0')}";
    }
}

/// <summary>
/// User directory search. A numeric term matches a Permit Control ID only when it
/// is the full four-digit suffix, so a short number does not match every nearby code.
/// </summary>
public static class UserDirectorySearch
{
    public static bool Matches(string? permitUserCode, string? displayName, string? windowsUsername, string? jobTitle, string? term)
    {
        if (string.IsNullOrWhiteSpace(term)) return true;
        var needle = term.Trim();
        return CodeMatches(permitUserCode, needle)
            || Contains(displayName, needle)
            || Contains(windowsUsername, needle)
            || Contains(jobTitle, needle);
    }

    public static bool CodeMatches(string? permitUserCode, string term)
    {
        if (string.IsNullOrWhiteSpace(permitUserCode)) return false;
        var needle = term.Trim();
        if (needle.Length == 0) return false;
        if (needle.All(char.IsDigit))
            return needle.Length >= UserCodes.Width && permitUserCode.EndsWith(needle, StringComparison.OrdinalIgnoreCase);
        return permitUserCode.Contains(needle, StringComparison.OrdinalIgnoreCase);
    }

    private static bool Contains(string? value, string term) =>
        !string.IsNullOrEmpty(value) && value.Contains(term, StringComparison.OrdinalIgnoreCase);
}

public static class PermitPolicies
{
    public const string AllowSelfAuthorization = "AllowSelfAuthorization";

    /// <summary>
    /// When true (default during transition), lifecycle sign-offs still require PIN.
    /// When false, EXPLICIT_SESSION_CONFIRMATION is allowed per SignOffAssurance.
    /// PIN enrollment, recovery, and shared-device switching remain available either way.
    /// </summary>
    public const string RequirePinForLifecycleSignOff = SignOffAssurance.RequirePinForLifecycleSignOff;
}

public static class EquipmentIntegrationCapabilities
{
    /// <summary>Admin-only CHECK CONNECTION / REFRESH EQUIPMENT.</summary>
    public const string Manage = "EQUIPMENT_INTEGRATION_MANAGE";
}
