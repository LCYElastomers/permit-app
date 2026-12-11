using Microsoft.AspNetCore.Mvc;
using PermitControl.Application;

namespace PermitControl.Api.Controllers;

/// <summary>
/// Plant equipment catalog and sanitized OPF connector status from PostgreSQL only.
/// Does not open WMS_DATA. SQL Server outages do not affect /api/v1/health/ready.
/// </summary>
[ApiController]
[Route("api/v1/equipment")]
public sealed class EquipmentController(IDatabaseAvailability database, IOpfEquipmentCatalog catalog) : ControllerBase
{
    [HttpGet]
    public async Task<ActionResult<OpfEquipmentListResponse>> List(
        [FromQuery] string? q,
        [FromQuery] int page = 1,
        [FromQuery] int pageSize = 50,
        [FromQuery] bool includeInactive = false,
        CancellationToken cancellationToken = default)
    {
        if (Unavailable() is { } unavailable) return unavailable;
        return Ok(await catalog.ListAsync(q, page, pageSize, includeInactive, cancellationToken));
    }

    [HttpGet("status")]
    public async Task<ActionResult<OpfEquipmentIntegrationStatusView>> Status(CancellationToken cancellationToken)
    {
        if (Unavailable() is { } unavailable) return unavailable;
        return Ok(await catalog.StatusAsync(cancellationToken));
    }

    [HttpPost("check")]
    public async Task<ActionResult<OpfEquipmentCommandAccepted>> Check(CancellationToken cancellationToken)
    {
        if (Unavailable() is { } unavailable) return unavailable;
        var (error, command) = await catalog.RequestCheckAsync(Token(), cancellationToken);
        return CommandResult(error, command);
    }

    [HttpPost("refresh")]
    public async Task<ActionResult<OpfEquipmentCommandAccepted>> Refresh(CancellationToken cancellationToken)
    {
        if (Unavailable() is { } unavailable) return unavailable;
        var (error, command) = await catalog.RequestRefreshAsync(Token(), cancellationToken);
        return CommandResult(error, command);
    }

    [HttpGet("commands/{id:guid}")]
    public async Task<ActionResult<OpfEquipmentCommandView>> Command(Guid id, CancellationToken cancellationToken)
    {
        if (Unavailable() is { } unavailable) return unavailable;
        var (error, command) = await catalog.GetCommandAsync(Token(), id, cancellationToken);
        if (error == "session-required") return Unauthorized(new { error });
        if (error == "capability-required") return StatusCode(StatusCodes.Status403Forbidden, new { error });
        if (error == "not-found" || command is null) return NotFound(new { error = "not-found" });
        return Ok(command);
    }

    private ActionResult<OpfEquipmentCommandAccepted> CommandResult(string? error, OpfEquipmentCommandAccepted? command)
    {
        if (error == "session-required") return Unauthorized(new { error });
        if (error == "capability-required") return StatusCode(StatusCodes.Status403Forbidden, new { error });
        if (command is null) return BadRequest(new { error = error ?? "request-failed" });
        return Accepted(command);
    }

    private ObjectResult? Unavailable() =>
        database.IsConfigured
            ? null
            : StatusCode(StatusCodes.Status503ServiceUnavailable, new { error = "database-not-configured" });

    private string? Token() => Request.Headers.Authorization.ToString();
}
