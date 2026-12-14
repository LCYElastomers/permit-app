namespace PermitControl.Domain;

/// <summary>
/// Sign-offs derived from the people already named on the permit.
/// Company and department stay informational. A typed name is not a signature.
/// </summary>
public static class PersonnelSignOffs
{
    public const string Attestation =
        "I have reviewed the Permit scope, hazards, controls, and applicable requirements.";

    public static string? ValidateManualCapture(
        Guid sessionUserId,
        Guid? claimedSignerUserId,
        SignOffConfirmationMethod method,
        string? strokes)
    {
        if (sessionUserId == Guid.Empty) return "session-required";
        if (claimedSignerUserId is Guid claimed && claimed != Guid.Empty)
        {
            if (claimed != sessionUserId) return "signer-mismatch";
            return "facilitator-is-not-the-signer";
        }

        if (method != SignOffConfirmationMethod.IN_PERSON_SIGNATURE) return "signature-required";
        if (!HasStroke(strokes)) return "signature-required";
        return null;
    }

    public static bool HasStroke(string? strokes) =>
        !string.IsNullOrWhiteSpace(strokes) && strokes.Length >= 8 && strokes.Contains(',');

    public static (PermitSignature Signature, PermitSignatureArtifact Artifact) Capture(
        Permit permit,
        string role,
        string printedName,
        Guid facilitatingUserId,
        string strokes,
        DateTimeOffset signedAt)
    {
        var artifact = new PermitSignatureArtifact
        {
            Id = Guid.NewGuid(),
            MediaType = "application/json",
            StrokeData = strokes,
            CapturedAt = signedAt,
        };
        var signature = new PermitSignature
        {
            Id = Guid.NewGuid(),
            PermitId = permit.Id,
            PermitRevision = permit.CurrentRevision,
            Role = role,
            PrintedName = printedName.Trim(),
            SignerUserId = null,
            FacilitatingUserId = facilitatingUserId,
            SignedAt = signedAt,
            ConfirmationMethod = nameof(SignOffConfirmationMethod.IN_PERSON_SIGNATURE),
            ArtifactId = artifact.Id,
        };
        return (signature, artifact);
    }

    public static int InvalidateCurrentRevision(
        IEnumerable<PermitApproval> approvals,
        IEnumerable<PermitSignature> signatures,
        int revision,
        DateTimeOffset now)
    {
        var count = 0;
        foreach (var approval in approvals)
        {
            if (approval.PermitRevision != revision || approval.InvalidatedAt is not null) continue;
            if (!IsOperationalSignOff(approval.Decision)) continue;
            approval.InvalidatedAt = now;
            count++;
        }

        foreach (var signature in signatures)
        {
            if (signature.PermitRevision != revision || signature.InvalidatedAt is not null) continue;
            signature.InvalidatedAt = now;
            count++;
        }

        return count;
    }

    public static bool IsOperationalSignOff(string? decision) =>
        decision is "EQUIPMENT_READY" or "ACCEPTED" or PlantWorkflow.ShiftSupervisorAcknowledged
        || (decision?.EndsWith("_ACKNOWLEDGED", StringComparison.Ordinal) ?? false);

    public static bool InformationalFieldRequiresSignature(string field) =>
        field.Equals("company", StringComparison.OrdinalIgnoreCase)
        || field.Equals("department", StringComparison.OrdinalIgnoreCase)
        || field.Equals("departmentCode", StringComparison.OrdinalIgnoreCase)
            ? false
            : false;
}
