namespace PermitControl.Domain;

/// <summary>
/// How a lifecycle sign-off was confirmed. PIN remains available during transition.
/// </summary>
public enum SignOffConfirmationMethod
{
    /// <summary>Legacy / fallback six-digit PIN verification.</summary>
    PIN,

    /// <summary>
    /// Authenticated session user explicitly confirmed the decision without a PIN prompt.
    /// </summary>
    EXPLICIT_SESSION_CONFIRMATION,

    /// <summary>
    /// In-person stroke captured for a person who is not the facilitating session user.
    /// The signer user id stays empty. The facilitating user is recorded separately.
    /// </summary>
    IN_PERSON_SIGNATURE,
}

/// <summary>
/// Confirmation input for a lifecycle decision. Policy selects PIN vs explicit session.
/// </summary>
public sealed record SignOffConfirmation(
    string? Pin,
    SignOffConfirmationMethod Method,
    Guid? SessionId,
    bool RequirePinPolicy,
    bool PinInfrastructureAvailable = true,
    string? SignatureStrokes = null,
    Guid? ClaimedSignerUserId = null);

/// <summary>
/// Accountable sign-off attributes that must be recorded for every decision.
/// </summary>
public sealed record SignOffAttribution(
    Guid PermitId,
    int PermitRevision,
    Guid ActorUserId,
    string PermitUserCode,
    string DisplayName,
    string ActingRole,
    string? WindowsUsername,
    Guid? SessionId,
    SignOffConfirmationMethod ConfirmationMethod,
    DateTimeOffset DecidedAt,
    string Decision);

/// <summary>
/// Phase 1 sign-off security design. Lifecycle still calls PIN today; this contract
/// defines the replacement path and invariants. Do not remove server authentication.
/// </summary>
public static class SignOffAssurance
{
    /// <summary>
    /// When false, routine lifecycle sign-offs may use EXPLICIT_SESSION_CONFIRMATION.
    /// PIN infrastructure stays for enrollment, recovery, shared-device switch, and fallback.
    /// </summary>
    public const string RequirePinForLifecycleSignOff = "RequirePinForLifecycleSignOff";

    public static bool ActorMaySign(Guid sessionUserId, Guid claimedSignerUserId) =>
        sessionUserId != Guid.Empty
        && claimedSignerUserId != Guid.Empty
        && sessionUserId == claimedSignerUserId;

    public static string? ValidateAttribution(SignOffAttribution attribution)
    {
        if (attribution.PermitId == Guid.Empty) return "permit-required";
        if (attribution.PermitRevision < 1) return "revision-conflict";
        if (attribution.ActorUserId == Guid.Empty) return "session-required";
        if (string.IsNullOrWhiteSpace(attribution.ActingRole)) return "acting-role-required";
        if (string.IsNullOrWhiteSpace(attribution.Decision)) return "decision-required";
        if (string.IsNullOrWhiteSpace(attribution.PermitUserCode)) return "user-code-required";
        if (string.IsNullOrWhiteSpace(attribution.DisplayName)) return "display-name-required";
        return null;
    }

    /// <summary>
    /// Safety invariants that must hold before AUTHORIZE &amp; ISSUE may set ACTIVE.
    /// AI suggestions cannot independently satisfy these gates.
    /// </summary>
    public static IReadOnlyList<string> IssueInvariants { get; } =
    [
        "applicable-required-fields-complete",
        "applicable-modules-satisfied",
        "required-ppe-complete",
        "required-controls-complete",
        "required-personnel-assigned",
        "required-operational-signoffs-complete",
        "permit-authorizer-has-authority",
        "authoritative-server-accepts-issuance",
    ];

    public static bool ConfirmationAllowed(
        SignOffConfirmationMethod method,
        bool requirePinPolicy,
        bool pinInfrastructureAvailable)
    {
        if (method == SignOffConfirmationMethod.IN_PERSON_SIGNATURE) return true;
        if (method == SignOffConfirmationMethod.PIN) return pinInfrastructureAvailable;
        if (requirePinPolicy) return false;
        return method == SignOffConfirmationMethod.EXPLICIT_SESSION_CONFIRMATION;
    }
}
