using Microsoft.AspNetCore.Mvc;
using PermitControl.Application;
using PermitControl.Infrastructure.Catalog;

namespace PermitControl.Api.Controllers;

/// <summary>
/// Published form pack + Phase 3 catalogs for offline cache refresh.
/// Does not gate local draft rendering — clients use last-known-good cache.
/// </summary>
[ApiController]
[Route("api/v1/forms")]
public sealed class FormsController(IDatabaseAvailability database, PublishedFormPackService forms) : ControllerBase
{
    [HttpGet("published")]
    public async Task<ActionResult<PublishedFormPackView>> Published(CancellationToken cancellationToken)
    {
        if (Unavailable() is { } unavailable) return unavailable;
        var pack = await forms.GetPublishedAsync(cancellationToken);
        var catalogs = await forms.GetCatalogsAsync(cancellationToken);
        return Ok(new PublishedFormPackView(pack.ConfigurationVersion, pack.Fields, pack.Rules, catalogs));
    }

    private ObjectResult? Unavailable() =>
        database.IsConfigured
            ? null
            : StatusCode(StatusCodes.Status503ServiceUnavailable, new { error = "database-not-configured" });
}
