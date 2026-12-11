namespace PermitControl.Application;

public sealed record OpfEquipmentListItem(
    Guid Id,
    string EquipmentNumber,
    string? Description,
    string? FunctLocation,
    bool Active,
    DateTimeOffset SyncedAt);

public sealed record OpfEquipmentListResponse(
    IReadOnlyList<OpfEquipmentListItem> Items,
    int Total,
    int Page,
    int PageSize,
    string CatalogState,
    DateTimeOffset? LastSuccessfulRefreshAt);

public sealed record OpfEquipmentIntegrationStatusView(
    string SqlServerConnection,
    string EquipmentCatalogStatus,
    DateTimeOffset? LastSuccessfulRefresh,
    int EquipmentCount,
    string? LastError,
    DateTimeOffset? LastCheckAt,
    DateTimeOffset? LastAttemptAt,
    bool ConnectorConfigured);

public sealed record OpfEquipmentCommandAccepted(
    Guid CommandId,
    string Kind,
    string Status);

public sealed record OpfEquipmentCommandView(
    Guid CommandId,
    string Kind,
    string Status,
    string? ResultCode,
    string? ResultSummary,
    DateTimeOffset RequestedAt,
    DateTimeOffset? CompletedAt);

public interface IOpfEquipmentCatalog
{
    Task<OpfEquipmentListResponse> ListAsync(string? query, int page, int pageSize, bool includeInactive, CancellationToken cancellationToken);
    Task<OpfEquipmentIntegrationStatusView> StatusAsync(CancellationToken cancellationToken);
    Task<(string? Error, OpfEquipmentCommandAccepted? Command)> RequestCheckAsync(string? authorization, CancellationToken cancellationToken);
    Task<(string? Error, OpfEquipmentCommandAccepted? Command)> RequestRefreshAsync(string? authorization, CancellationToken cancellationToken);
    Task<(string? Error, OpfEquipmentCommandView? Command)> GetCommandAsync(string? authorization, Guid commandId, CancellationToken cancellationToken);
}
