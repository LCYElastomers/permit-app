using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using PermitControl.Application;
using PermitControl.Domain;
using PermitControl.Infrastructure.Persistence;

namespace PermitControl.Api.Controllers;

/// <summary>
/// Archive listing filtered by structured classification codes (MATCH_ANY default).
/// Never filters by title substring.
/// </summary>
[ApiController]
[Route("api/v1/archive")]
public sealed class ArchiveController(IDatabaseAvailability database, PermitDbContext db) : ControllerBase
{
    [HttpGet]
    public async Task<IActionResult> List(
        [FromQuery] string? classifications,
        [FromQuery] string? match,
        CancellationToken cancellationToken)
    {
        if (!database.IsConfigured)
        {
            return StatusCode(StatusCodes.Status503ServiceUnavailable, new { error = "database-not-configured" });
        }

        var mode = string.Equals(match, "MATCH_ALL", StringComparison.OrdinalIgnoreCase)
            ? ClassificationMatchMode.MATCH_ALL
            : ClassificationMatchMode.MATCH_ANY;
        var filters = ParseCodes(classifications);
        var closed = await db.Permits.AsNoTracking()
            .Where(item => item.Status == PermitStatus.CLOSED || item.Status == PermitStatus.CANCELLED)
            .OrderByDescending(item => item.UpdatedAt)
            .Take(500)
            .Select(item => new
            {
                item.Id,
                item.PermitNumber,
                item.PermitType,
                item.Status,
                item.CurrentRevision,
                item.JobDescription,
                item.WorkOrder,
                item.UpdatedAt,
            })
            .ToListAsync(cancellationToken);

        var ids = closed.Select(item => item.Id).ToArray();
        var rows = await db.PermitClassifications.AsNoTracking()
            .Where(item => ids.Contains(item.PermitId))
            .ToListAsync(cancellationToken);
        var byPermit = rows.GroupBy(item => item.PermitId).ToDictionary(group => group.Key, group => group.ToList());

        var items = closed
            .Select(item =>
            {
                var heldRows = byPermit.GetValueOrDefault(item.Id) ?? [];
                var set = heldRows.Count > 0
                    ? PermitClassificationModel.FromRows(heldRows.Where(row => row.PermitRevision == item.CurrentRevision))
                    : PermitClassificationModel.FromLegacyPermitType(item.PermitType);
                var held = set.Applicable.Select(code => code.Code).ToArray();
                return new
                {
                    item.Id,
                    item.PermitNumber,
                    PermitType = set.Primary.ToString(),
                    Classifications = held.Select(code => code.ToString()).ToArray(),
                    Title = PermitClassificationModel.DisplayTitle(set),
                    item.Status,
                    item.JobDescription,
                    item.WorkOrder,
                    item.UpdatedAt,
                    Match = filters.Length == 0
                        || PermitClassificationModel.MatchesArchiveFilter(held, filters, mode),
                };
            })
            .Where(item => item.Match)
            .Select(item => new
            {
                item.Id,
                item.PermitNumber,
                item.PermitType,
                item.Classifications,
                item.Title,
                Status = item.Status.ToString(),
                item.JobDescription,
                item.WorkOrder,
                item.UpdatedAt,
            })
            .ToList();

        return Ok(new { match = mode.ToString(), items });
    }

    private static PermitType[] ParseCodes(string? raw)
    {
        if (string.IsNullOrWhiteSpace(raw)) return [];
        return raw.Split(',', StringSplitOptions.RemoveEmptyEntries | StringSplitOptions.TrimEntries)
            .Select(code => PermitClassificationModel.TryParse(code, out var type) ? type : (PermitType?)null)
            .Where(code => code is not null)
            .Select(code => code!.Value)
            .Distinct()
            .ToArray();
    }
}
