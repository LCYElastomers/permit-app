using Microsoft.EntityFrameworkCore;
using PermitControl.Domain;
using PermitControl.Infrastructure.Persistence;

namespace PermitControl.EquipmentConnector;

/// <summary>
/// Independent WMS_DATA → PostgreSQL equipment catalog synchronizer.
/// Never exposed through Permit Control API request handlers.
/// </summary>
public sealed class EquipmentSyncWorker(
    IServiceScopeFactory scopes,
    WmsEquipmentReader reader,
    IConfiguration configuration,
    ILogger<EquipmentSyncWorker> log) : BackgroundService
{
    protected override async Task ExecuteAsync(CancellationToken stoppingToken)
    {
        var poll = TimeSpan.FromSeconds(Math.Clamp(configuration.GetValue("EquipmentConnector:PollSeconds", 5), 1, 60));
        var schedule = TimeSpan.FromMinutes(Math.Clamp(configuration.GetValue("EquipmentConnector:RefreshMinutes", 60), 5, 24 * 60));
        log.LogInformation("Equipment connector started. Poll={Poll}s Schedule={Schedule}m Configured={Configured}",
            poll.TotalSeconds, schedule.TotalMinutes, reader.IsConfigured);

        while (!stoppingToken.IsCancellationRequested)
        {
            try
            {
                await using var scope = scopes.CreateAsyncScope();
                var database = scope.ServiceProvider.GetRequiredService<PermitDbContext>();
                await EnsureStatusRowAsync(database, stoppingToken);
                var handled = await ProcessPendingCommandsAsync(database, stoppingToken);
                if (!handled)
                {
                    await MaybeScheduledRefreshAsync(database, schedule, stoppingToken);
                }
            }
            catch (OperationCanceledException) when (stoppingToken.IsCancellationRequested)
            {
                break;
            }
            catch (Exception exception)
            {
                log.LogError(exception, "Equipment connector cycle failed");
            }

            try
            {
                await Task.Delay(poll, stoppingToken);
            }
            catch (OperationCanceledException) when (stoppingToken.IsCancellationRequested)
            {
                break;
            }
        }
    }

    private async Task<bool> ProcessPendingCommandsAsync(PermitDbContext database, CancellationToken cancellationToken)
    {
        var command = await database.OpfEquipmentCommands
            .Where(item => item.Status == OpfEquipmentCommandStatus.Pending)
            .OrderBy(item => item.RequestedAt)
            .FirstOrDefaultAsync(cancellationToken);
        if (command is null) return false;

        command.Status = OpfEquipmentCommandStatus.Running;
        command.StartedAt = DateTimeOffset.UtcNow;
        await database.SaveChangesAsync(cancellationToken);

        if (command.Kind == OpfEquipmentCommandKinds.Check)
        {
            var outcome = await RunCheckAsync(database, cancellationToken);
            Complete(command, outcome.Succeeded, outcome.ErrorCode, outcome.ErrorSummary);
        }
        else if (command.Kind == OpfEquipmentCommandKinds.Refresh)
        {
            var outcome = await RunRefreshAsync(database, "MANUAL", cancellationToken);
            Complete(command, outcome.Succeeded, outcome.ErrorCode, outcome.ErrorSummary);
        }
        else
        {
            Complete(command, false, "opf-unknown-command", "Unsupported equipment command.");
        }

        await database.SaveChangesAsync(cancellationToken);
        return true;
    }

    private async Task MaybeScheduledRefreshAsync(PermitDbContext database, TimeSpan schedule, CancellationToken cancellationToken)
    {
        var status = await database.OpfEquipmentIntegrationStatuses.FirstAsync(item => item.Id == 1, cancellationToken);
        var due = status.LastSuccessfulRefreshAt is null
            || DateTimeOffset.UtcNow - status.LastSuccessfulRefreshAt >= schedule
            || (status.CatalogState == OpfEquipmentCatalogStates.SyncFailed
                && status.LastAttemptAt is { } attempted
                && DateTimeOffset.UtcNow - attempted >= TimeSpan.FromMinutes(5));
        if (!due) return;
        _ = await RunRefreshAsync(database, "SCHEDULED", cancellationToken);
        await database.SaveChangesAsync(cancellationToken);
    }

    private async Task<(bool Succeeded, string? ErrorCode, string? ErrorSummary)> RunCheckAsync(
        PermitDbContext database,
        CancellationToken cancellationToken)
    {
        var now = DateTimeOffset.UtcNow;
        var (state, errorCode, errorSummary) = await reader.CheckAsync(cancellationToken);
        var status = await database.OpfEquipmentIntegrationStatuses.FirstAsync(item => item.Id == 1, cancellationToken);
        status.SqlServerConnectionState = state;
        status.LastCheckAt = now;
        status.LastAttemptAt = now;
        status.UpdatedAt = now;
        if (state != OpfEquipmentConnectionStates.Connected)
        {
            status.LastErrorCode = errorCode;
            status.LastErrorSummary = errorSummary;
        }
        else if (status.CatalogState != OpfEquipmentCatalogStates.SyncFailed)
        {
            status.LastErrorCode = null;
            status.LastErrorSummary = null;
        }

        database.OpfEquipmentSyncRuns.Add(new OpfEquipmentSyncRun
        {
            Id = Guid.NewGuid(),
            Kind = "CHECK",
            Outcome = state == OpfEquipmentConnectionStates.Connected ? "SUCCEEDED" : "FAILED",
            RowsRead = 0,
            RowsUpserted = 0,
            ErrorCode = errorCode,
            ErrorSummary = errorSummary,
            StartedAt = now,
            CompletedAt = DateTimeOffset.UtcNow,
        });
        return (state == OpfEquipmentConnectionStates.Connected, errorCode, errorSummary);
    }

    private async Task<(bool Succeeded, string? ErrorCode, string? ErrorSummary)> RunRefreshAsync(
        PermitDbContext database,
        string kind,
        CancellationToken cancellationToken)
    {
        var started = DateTimeOffset.UtcNow;
        var status = await database.OpfEquipmentIntegrationStatuses.FirstAsync(item => item.Id == 1, cancellationToken);
        status.LastAttemptAt = started;
        status.UpdatedAt = started;

        var (state, errorCode, errorSummary, rows) = await reader.ListAsync(cancellationToken);
        status.SqlServerConnectionState = state;
        status.LastCheckAt = started;

        if (state != OpfEquipmentConnectionStates.Connected)
        {
            status.CatalogState = status.LastSuccessfulRefreshAt is null
                ? OpfEquipmentCatalogStates.NeverSynced
                : OpfEquipmentCatalogStates.SyncFailed;
            status.LastErrorCode = errorCode;
            status.LastErrorSummary = errorSummary;
            status.UpdatedAt = DateTimeOffset.UtcNow;
            database.OpfEquipmentSyncRuns.Add(new OpfEquipmentSyncRun
            {
                Id = Guid.NewGuid(),
                Kind = kind,
                Outcome = "FAILED",
                RowsRead = 0,
                RowsUpserted = 0,
                ErrorCode = errorCode,
                ErrorSummary = errorSummary,
                StartedAt = started,
                CompletedAt = DateTimeOffset.UtcNow,
            });
            return (false, errorCode, errorSummary);
        }

        var upserted = await UpsertCatalogAsync(database, rows, started, cancellationToken);
        status.EquipmentCount = await database.OpfEquipment.CountAsync(item => item.Active, cancellationToken);
        status.LastSuccessfulRefreshAt = started;
        status.CatalogState = OpfEquipmentCatalogStates.Current;
        status.LastErrorCode = null;
        status.LastErrorSummary = null;
        status.UpdatedAt = DateTimeOffset.UtcNow;
        database.OpfEquipmentSyncRuns.Add(new OpfEquipmentSyncRun
        {
            Id = Guid.NewGuid(),
            Kind = kind,
            Outcome = "SUCCEEDED",
            RowsRead = rows.Count,
            RowsUpserted = upserted,
            StartedAt = started,
            CompletedAt = DateTimeOffset.UtcNow,
        });
        log.LogInformation("Equipment refresh {Kind} read {Read} upserted {Upserted}", kind, rows.Count, upserted);
        return (true, null, null);
    }

    private static async Task<int> UpsertCatalogAsync(
        PermitDbContext database,
        IReadOnlyList<OpfEquipmentSourceRow> rows,
        DateTimeOffset syncedAt,
        CancellationToken cancellationToken)
    {
        var existing = await database.OpfEquipment.ToDictionaryAsync(
            item => item.EquipmentNumber,
            StringComparer.OrdinalIgnoreCase,
            cancellationToken);
        var seen = new HashSet<string>(StringComparer.OrdinalIgnoreCase);
        var upserted = 0;
        foreach (var row in rows)
        {
            if (!seen.Add(row.EquipmentNumber)) continue;
            if (existing.TryGetValue(row.EquipmentNumber, out var current))
            {
                current.Description = Truncate(row.Description, 500);
                current.FunctLocation = Truncate(row.FunctLocation, 160);
                current.Active = true;
                current.SyncedAt = syncedAt;
            }
            else
            {
                database.OpfEquipment.Add(new OpfEquipment
                {
                    Id = Guid.NewGuid(),
                    EquipmentNumber = Truncate(row.EquipmentNumber, 80)!,
                    Description = Truncate(row.Description, 500),
                    FunctLocation = Truncate(row.FunctLocation, 160),
                    Active = true,
                    SyncedAt = syncedAt,
                });
            }

            upserted++;
        }

        foreach (var item in existing.Values)
        {
            if (seen.Contains(item.EquipmentNumber)) continue;
            if (!item.Active) continue;
            item.Active = false;
            item.SyncedAt = syncedAt;
        }

        return upserted;
    }

    private static void Complete(OpfEquipmentCommand command, bool succeeded, string? errorCode, string? errorSummary)
    {
        command.Status = succeeded ? OpfEquipmentCommandStatus.Succeeded : OpfEquipmentCommandStatus.Failed;
        command.CompletedAt = DateTimeOffset.UtcNow;
        command.ResultCode = errorCode;
        command.ResultSummary = errorSummary;
    }

    private static async Task EnsureStatusRowAsync(PermitDbContext database, CancellationToken cancellationToken)
    {
        if (await database.OpfEquipmentIntegrationStatuses.AnyAsync(item => item.Id == 1, cancellationToken)) return;
        database.OpfEquipmentIntegrationStatuses.Add(new OpfEquipmentIntegrationStatus
        {
            Id = 1,
            SqlServerConnectionState = OpfEquipmentConnectionStates.Unknown,
            CatalogState = OpfEquipmentCatalogStates.NeverSynced,
            UpdatedAt = DateTimeOffset.UtcNow,
        });
        await database.SaveChangesAsync(cancellationToken);
    }

    private static string? Truncate(string? value, int max)
    {
        if (value is null) return null;
        var trimmed = value.Trim();
        if (trimmed.Length == 0) return null;
        return trimmed.Length <= max ? trimmed : trimmed[..max];
    }
}
