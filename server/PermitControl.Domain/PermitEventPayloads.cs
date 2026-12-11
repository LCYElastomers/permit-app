using System.Text.Json;
using System.Text.Json.Serialization;

namespace PermitControl.Domain;

public sealed record ReadinessCorrectionPayload(string RequirementCode, string CorrectionType);

/// <summary>
/// Serializer for permit_events.payload. The column is jsonb, so every stored value is serializer output.
/// </summary>
public static class PermitEventPayloads
{
    public static readonly JsonSerializerOptions Json = new()
    {
        PropertyNamingPolicy = JsonNamingPolicy.CamelCase,
        DefaultIgnoreCondition = JsonIgnoreCondition.WhenWritingNull,
    };

    public static string Readiness(string requirementCode) =>
        JsonSerializer.Serialize(new ReadinessCorrectionPayload(requirementCode, "READINESS_CORRECTION"), Json);
}
