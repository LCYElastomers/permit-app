using Microsoft.EntityFrameworkCore;
using PermitControl.Application;
using PermitControl.Domain;
using PermitControl.Infrastructure.Persistence;

namespace PermitControl.Infrastructure.OpfCatalog;

/// <summary>
/// Serves OPF equipment catalog and sanitized status from PostgreSQL only.
/// Never opens WMS_DATA. CHECK/REFRESH enqueue commands for the connector worker.
/// </summary>
public sealed class OpfEquipmentCatalogService(PermitDbContext database) : IOpfEquipmentCatalog
{
    public async Task<OpfEquipmentListResponse> ListAsync(string? query, int page, int pageSize, bool includeInactive, CancellationToken cancellationToken)
    {
        page = page < 1 ? 1 : page;
        pageSize = pageSize is < 1 or > 500 ? 50 : pageSize;
        var status = await EnsureStatusAsync(cancellationToken);
        var rows = database.OpfEquipment.AsNoTracking().AsQueryable();
        if (!includeInactive) rows = rows.Where(item => item.Active);
        var term = query?.Trim();
        if (!string.IsNullOrEmpty(term))
        {
            var pattern = $"%{EscapeLike(term)}%";
            rows = rows.Where(item =>
                EF.Functions.ILike(item.EquipmentNumber, pattern)
                || (item.Description != null && EF.Functions.ILike(item.Description, pattern))
                || (item.FunctLocation != null && EF.Functions.ILike(item.FunctLocation, pattern)));
        }

        var total = await rows.CountAsync(cancellationToken);
        var items = await rows
            .OrderBy(item => item.EquipmentNumber)
            .Skip((page - 1) * pageSize)
            .Take(pageSize)
            .Select(item => new OpfEquipmentListItem(
                item.Id,
                item.EquipmentNumber,
                item.Description,
                item.FunctLocation,
                item.Active,
                item.SyncedAt))
            .ToListAsync(cancellationToken);
        return new OpfEquipmentListResponse(
            items,
            total,
            page,
            pageSize,
            status.CatalogState,
            status.LastSuccessfulRefreshAt);
    }

    public async Task<OpfEquipmentIntegrationStatusView> StatusAsync(CancellationToken cancellationToken)
    {
        var status = await EnsureStatusAsync(cancellationToken);
        return ToView(status);
    }

    public Task<(string? Error, OpfEquipmentCommandAccepted? Command)> RequestCheckAsync(string? authorization, CancellationToken cancellationToken) =>
        EnqueueAsync(authorization, OpfEquipmentCommandKinds.Check, cancellationToken);

    public Task<(string? Error, OpfEquipmentCommandAccepted? Command)> RequestRefreshAsync(string? authorization, CancellationToken cancellationToken) =>
        EnqueueAsync(authorization, OpfEquipmentCommandKinds.Refresh, cancellationToken);

    public async Task<(string? Error, OpfEquipmentCommandView? Command)> GetCommandAsync(string? authorization, Guid commandId, CancellationToken cancellationToken)
    {
        var auth = await AuthorizeAdminAsync(authorization, cancellationToken);
        if (auth.Error is not null) return (auth.Error, null);
        var row = await database.OpfEquipmentCommands.AsNoTracking().FirstOrDefaultAsync(item => item.Id == commandId, cancellationToken);
        if (row is null) return ("not-found", null);
        return (null, new OpfEquipmentCommandView(
            row.Id,
            row.Kind,
            row.Status,
            row.ResultCode,
            row.ResultSummary,
            row.RequestedAt,
            row.CompletedAt));
    }

    private async Task<(string? Error, OpfEquipmentCommandAccepted? Command)> EnqueueAsync(string? authorization, string kind, CancellationToken cancellationToken)
    {
        var auth = await AuthorizeAdminAsync(authorization, cancellationToken);
        if (auth.Error is not null) return (auth.Error, null);
        var now = DateTimeOffset.UtcNow;
        var command = new OpfEquipmentCommand
        {
            Id = Guid.NewGuid(),
            Kind = kind,
            Status = OpfEquipmentCommandStatus.Pending,
            RequestedBy = auth.UserId,
            RequestedAt = now,
        };
        database.OpfEquipmentCommands.Add(command);
        await database.SaveChangesAsync(cancellationToken);
        return (null, new OpfEquipmentCommandAccepted(command.Id, command.Kind, command.Status));
    }

    private async Task<(string? Error, Guid? UserId)> AuthorizeAdminAsync(string? authorization, CancellationToken cancellationToken)
    {
        if (string.IsNullOrWhiteSpace(authorization)) return ("session-required", null);
        var raw = authorization.StartsWith("Bearer ", StringComparison.OrdinalIgnoreCase)
            ? authorization[7..].Trim()
            : authorization.Trim();
        var hash = SessionTokens.Hash(raw);
        var now = DateTimeOffset.UtcNow;
        var session = await database.UserSessions.AsNoTracking()
            .FirstOrDefaultAsync(item => item.TokenHash == hash && item.RevokedAt == null && item.ExpiresAt > now, cancellationToken);
        if (session is null) return ("session-required", null);
        var user = await database.Users.AsNoTracking().FirstOrDefaultAsync(item => item.Id == session.UserId && item.Enabled, cancellationToken);
        if (user is null) return ("session-required", null);
        var roles = await database.UserRoles.Where(item => item.UserId == user.Id)
            .Join(database.Roles, membership => membership.RoleId, role => role.Id, (_, role) => role.Name)
            .ToListAsync(cancellationToken);
        if (!PermitCapabilities.Has(roles, nameof(AppRole.ADMIN))
            && !PermitCapabilities.Has(roles, nameof(AppRole.SUPER_ADMIN)))
        {
            return ("capability-required", null);
        }

        return (null, user.Id);
    }

    private async Task<OpfEquipmentIntegrationStatus> EnsureStatusAsync(CancellationToken cancellationToken)
    {
        var status = await database.OpfEquipmentIntegrationStatuses.FirstOrDefaultAsync(item => item.Id == 1, cancellationToken);
        if (status is not null) return status;
        status = new OpfEquipmentIntegrationStatus
        {
            Id = 1,
            SqlServerConnectionState = OpfEquipmentConnectionStates.Unknown,
            CatalogState = OpfEquipmentCatalogStates.NeverSynced,
            UpdatedAt = DateTimeOffset.UtcNow,
        };
        database.OpfEquipmentIntegrationStatuses.Add(status);
        await database.SaveChangesAsync(cancellationToken);
        return status;
    }

    private static OpfEquipmentIntegrationStatusView ToView(OpfEquipmentIntegrationStatus status) =>
        new(
            status.SqlServerConnectionState,
            status.CatalogState,
            status.LastSuccessfulRefreshAt,
            status.EquipmentCount,
            status.LastErrorSummary,
            status.LastCheckAt,
            status.LastAttemptAt,
            ConnectorConfigured: status.SqlServerConnectionState != OpfEquipmentConnectionStates.NotConfigured);

    private static string EscapeLike(string value) =>
        value.Replace("\\", "\\\\", StringComparison.Ordinal)
            .Replace("%", "\\%", StringComparison.Ordinal)
            .Replace("_", "\\_", StringComparison.Ordinal);
}
