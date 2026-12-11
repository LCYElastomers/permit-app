namespace PermitControl.Domain;

/// <summary>
/// Plant equipment row synchronized from WMS_DATA.dbo.EQUIPMENTS.
/// Authoritative identifier is EQUIPMENTNO (EquipmentNumber).
/// </summary>
public sealed class OpfEquipment
{
    public Guid Id { get; set; }
    public string EquipmentNumber { get; set; } = "";
    public string? Description { get; set; }
    public string? FunctLocation { get; set; }
    public bool Active { get; set; } = true;
    public DateTimeOffset SyncedAt { get; set; }
}

/// <summary>
/// Singleton (Id = 1) sanitized integration status written by the equipment connector.
/// Never stores credentials or connection strings.
/// </summary>
public sealed class OpfEquipmentIntegrationStatus
{
    public int Id { get; set; } = 1;
    public string SqlServerConnectionState { get; set; } = "UNKNOWN";
    public string CatalogState { get; set; } = "NEVER_SYNCED";
    public DateTimeOffset? LastSuccessfulRefreshAt { get; set; }
    public int EquipmentCount { get; set; }
    public string? LastErrorCode { get; set; }
    public string? LastErrorSummary { get; set; }
    public DateTimeOffset? LastCheckAt { get; set; }
    public DateTimeOffset? LastAttemptAt { get; set; }
    public DateTimeOffset UpdatedAt { get; set; }
}

public sealed class OpfEquipmentSyncRun
{
    public Guid Id { get; set; }
    public string Kind { get; set; } = "";
    public string Outcome { get; set; } = "";
    public int RowsRead { get; set; }
    public int RowsUpserted { get; set; }
    public string? ErrorCode { get; set; }
    public string? ErrorSummary { get; set; }
    public DateTimeOffset StartedAt { get; set; }
    public DateTimeOffset? CompletedAt { get; set; }
}

public sealed class OpfEquipmentCommand
{
    public Guid Id { get; set; }
    public string Kind { get; set; } = "";
    public string Status { get; set; } = OpfEquipmentCommandStatus.Pending;
    public Guid? RequestedBy { get; set; }
    public DateTimeOffset RequestedAt { get; set; }
    public DateTimeOffset? StartedAt { get; set; }
    public DateTimeOffset? CompletedAt { get; set; }
    public string? ResultCode { get; set; }
    public string? ResultSummary { get; set; }
}

public static class OpfEquipmentCommandKinds
{
    public const string Check = "CHECK";
    public const string Refresh = "REFRESH";
}

public static class OpfEquipmentCommandStatus
{
    public const string Pending = "PENDING";
    public const string Running = "RUNNING";
    public const string Succeeded = "SUCCEEDED";
    public const string Failed = "FAILED";
}

public static class OpfEquipmentConnectionStates
{
    public const string Unknown = "UNKNOWN";
    public const string Connected = "CONNECTED";
    public const string Unreachable = "UNREACHABLE";
    public const string NotConfigured = "NOT_CONFIGURED";
    public const string CertificateError = "CERTIFICATE_ERROR";
    public const string PermissionDenied = "PERMISSION_DENIED";
}

public static class OpfEquipmentCatalogStates
{
    public const string NeverSynced = "NEVER_SYNCED";
    public const string Current = "CURRENT";
    public const string Stale = "STALE";
    public const string SyncFailed = "SYNC_FAILED";
}

/// <summary>
/// Source query contract for WMS_DATA equipment. Connector-only; never used in API handlers.
/// </summary>
public static class OpfEquipmentSource
{
    public const string Database = "WMS_DATA";
    public const string Table = "dbo.EQUIPMENTS";
    public const string NumberColumn = "EQUIPMENTNO";
    public const string DescriptionColumn = "DESCRIPTION";
    public const string FunctLocationColumn = "FUNCTLOCATION";

    public const string ListSql =
        """
        SELECT
            LTRIM(RTRIM(EQUIPMENTNO)) AS EquipmentNumber,
            LTRIM(RTRIM(DESCRIPTION)) AS Description,
            LTRIM(RTRIM(FUNCTLOCATION)) AS FunctLocation
        FROM dbo.EQUIPMENTS
        WHERE EQUIPMENTNO IS NOT NULL
          AND LTRIM(RTRIM(EQUIPMENTNO)) <> N''
        ORDER BY EQUIPMENTNO
        """;

    public const string PingSql = "SELECT 1";
}

public readonly record struct OpfEquipmentSourceRow(
    string EquipmentNumber,
    string? Description,
    string? FunctLocation);
