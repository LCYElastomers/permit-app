using Microsoft.AspNetCore.Mvc;
using PermitControl.Application;
using PermitControl.Infrastructure.Identity;

namespace PermitControl.Api.Controllers;

[ApiController]
[Route("api/v1/permits")]
public sealed class PermitLifecycleController(IDatabaseAvailability database, IPlantDirectory directory) : ControllerBase
{
    [HttpGet]
    public async Task<ActionResult<IReadOnlyList<PermitLifecycleView>>> List(string? status, CancellationToken cancellationToken)
    {
        if (!database.IsConfigured) return StatusCode(StatusCodes.Status503ServiceUnavailable, new { error = "database-not-configured" });
        return Ok(await directory.ListPermitsAsync(status, cancellationToken));
    }

    [HttpGet("{id:guid}")]
    public async Task<ActionResult<PermitLifecycleView>> Get(Guid id, CancellationToken cancellationToken)
    {
        if (!database.IsConfigured) return StatusCode(StatusCodes.Status503ServiceUnavailable, new { error = "database-not-configured" });
        var permit = await directory.GetPermitAsync(id, cancellationToken);
        return permit is null ? NotFound(new { error = "permit-not-found" }) : Ok(permit);
    }

    [HttpPost("{id:guid}/submit")]
    public Task<ActionResult> Submit(Guid id, [FromBody] LifecycleRequest request, CancellationToken cancellationToken) =>
        Act(() => directory.SubmitAsync(Token(), id, request.DeviceId, cancellationToken));

    [HttpPost("{id:guid}/issue")]
    public Task<ActionResult> Issue(Guid id, [FromBody] LifecycleConfirmRequest request, CancellationToken cancellationToken) =>
        Act(() => directory.IssueAsync(Token(), id, request.Pin, request.Revision, request.DeviceId, request.ConfirmationMethod, cancellationToken));

    [HttpPost("{id:guid}/equipment-owner")]
    public Task<ActionResult> AssignEquipmentOwner(Guid id, [FromBody] AssigneeRequest request, CancellationToken cancellationToken) =>
        Act(() => directory.AssignEquipmentOwnerAsync(Token(), id, request.AssigneeId, cancellationToken));

    [HttpPost("{id:guid}/permit-receiver")]
    public Task<ActionResult> AssignPermitReceiver(Guid id, [FromBody] AssigneeRequest request, CancellationToken cancellationToken) =>
        Act(() => directory.AssignPermitReceiverAsync(Token(), id, request.AssigneeId, cancellationToken));

    [HttpPost("{id:guid}/supervisor-on-duty")]
    public Task<ActionResult> AssignSupervisorOnDuty(Guid id, [FromBody] AssigneeRequest request, CancellationToken cancellationToken) =>
        Act(() => directory.AssignSupervisorOnDutyAsync(Token(), id, request.AssigneeId, cancellationToken));

    [HttpPost("{id:guid}/equipment-owner/acknowledge")]
    public Task<ActionResult> AcknowledgeEquipment(Guid id, [FromBody] LifecycleConfirmRequest request, CancellationToken cancellationToken) =>
        Act(() => directory.AcknowledgeEquipmentAsync(Token(), id, request.Pin, request.Revision, request.DeviceId, request.ConfirmationMethod, cancellationToken));

    [HttpPost("{id:guid}/specialty/acknowledge")]
    public Task<ActionResult> AcknowledgeSpecialty(Guid id, [FromBody] SpecialtySignOffRequest request, CancellationToken cancellationToken) =>
        Act(() => directory.AcknowledgeSpecialtyAsync(Token(), id, request.Qualification, request.Pin, request.Revision, request.DeviceId, request.ConfirmationMethod, cancellationToken));

    [HttpPost("{id:guid}/reauthorize")]
    public Task<ActionResult> Reauthorize(Guid id, [FromBody] LifecycleConfirmRequest request, CancellationToken cancellationToken) =>
        Act(() => directory.ReauthorizeAsync(Token(), id, request.Pin, request.Revision, request.DeviceId, request.ConfirmationMethod, cancellationToken));

    [HttpPost("{id:guid}/suspend")]
    public Task<ActionResult> Suspend(Guid id, [FromBody] SuspendPermitRequest request, CancellationToken cancellationToken) =>
        Act(() => directory.SuspendPermitAsync(Token(), id, request.Reason, request.Pin, request.Revision, request.DeviceId, request.ConfirmationMethod, cancellationToken));

    [HttpPost("{id:guid}/closeout/sign")]
    public Task<ActionResult> SignCloseout(Guid id, [FromBody] CloseoutSignRequest request, CancellationToken cancellationToken) =>
        Act(() => directory.SignCloseoutAsync(Token(), id, request.Role, request.Pin, request.Revision, request.DeviceId, request.ConfirmationMethod, cancellationToken));

    [HttpPost("{id:guid}/close")]
    public Task<ActionResult> Close(Guid id, [FromBody] ClosePermitRequest request, CancellationToken cancellationToken) =>
        Act(() => directory.ClosePermitAsync(Token(), id, request.Checklist, request.Notes, request.Pin, request.Revision, request.DeviceId, request.ConfirmationMethod, cancellationToken));

    [HttpPost("{id:guid}/copy")]
    public async Task<ActionResult> Copy(Guid id, CancellationToken cancellationToken)
    {
        if (!database.IsConfigured) return StatusCode(StatusCodes.Status503ServiceUnavailable, new { error = "database-not-configured" });
        try
        {
            var (error, permitId) = await directory.CopyForNewWorkAsync(Token(), id, cancellationToken);
            return error is not null ? Status(error) : Ok(new { permitId });
        }
        catch (DirectoryRejected rejected)
        {
            return Status(rejected.Code);
        }
    }

    [HttpPost("{id:guid}/review")]
    public Task<ActionResult> Review(Guid id, [FromBody] LifecycleConfirmRequest request, CancellationToken cancellationToken) =>
        Act(() => directory.MarkReviewedAsync(Token(), id, request.Pin, request.Revision, request.DeviceId, request.ConfirmationMethod, cancellationToken));

    [HttpPost("{id:guid}/authorize")]
    public Task<ActionResult> Authorize(Guid id, [FromBody] PinLifecycleRequest request, CancellationToken cancellationToken) =>
        Act(() => directory.AuthorizeAsync(Token(), id, request.Pin, request.Revision, request.DeviceId, cancellationToken));

    [HttpPost("{id:guid}/accept")]
    public Task<ActionResult> Accept(Guid id, [FromBody] LifecycleConfirmRequest request, CancellationToken cancellationToken) =>
        Act(() => directory.AcceptAsync(Token(), id, request.Pin, request.Revision, request.DeviceId, request.ConfirmationMethod, cancellationToken));

    [HttpPost("{id:guid}/shift-supervisor/acknowledge")]
    public Task<ActionResult> AcknowledgeShiftSupervisor(Guid id, [FromBody] LifecycleConfirmRequest request, CancellationToken cancellationToken) =>
        Act(() => directory.AcknowledgeShiftSupervisorAsync(Token(), id, request.Pin, request.Revision, request.DeviceId, request.ConfirmationMethod, request.ClaimedSignerUserId, cancellationToken));

    [HttpPost("{id:guid}/sign-off")]
    public Task<ActionResult> RecordManualSignOff(Guid id, [FromBody] ManualSignOffRequest request, CancellationToken cancellationToken) =>
        Act(() => directory.RecordManualSignOffAsync(Token(), id, request.Role, request.Revision, request.DeviceId, request.SignatureStrokes, request.ClaimedSignerUserId, cancellationToken));

    [HttpPost("{id:guid}/return-for-correction")]
    public Task<ActionResult> ReturnForCorrection(Guid id, [FromBody] RevisionRequest request, CancellationToken cancellationToken) =>
        Act(() => directory.ReturnForCorrectionAsync(Token(), id, request.Revision, request.DeviceId, cancellationToken));

    [HttpPost("{id:guid}/withdraw-authorization")]
    public Task<ActionResult> WithdrawAuthorization(Guid id, [FromBody] WithdrawAuthorizationRequest request, CancellationToken cancellationToken) =>
        Act(() => directory.WithdrawAuthorizationAsync(Token(), id, request.Pin, request.Revision, request.Reason, request.Comments, request.DeviceId, cancellationToken));

    [HttpPost("{id:guid}/readiness")]
    public async Task<ActionResult<PermitLifecycleView>> CorrectReadiness(Guid id, [FromBody] ReadinessCorrectionRequest request, CancellationToken cancellationToken)
    {
        if (!database.IsConfigured) return StatusCode(StatusCodes.Status503ServiceUnavailable, new { error = "database-not-configured" });
        try
        {
            var fields = request.Fields?.Select(item => new ReadinessFieldEdit(item.Name, item.Value)).ToArray();
            var error = await directory.CorrectReadinessAsync(Token(), id, request.Code, request.Value, request.AssigneeId, request.AcknowledgeAuthorization, request.DeviceId, fields, cancellationToken);
            if (error is not null) return Status(error);
            var permit = await directory.GetPermitAsync(id, cancellationToken);
            return permit is null ? NotFound(new { error = "permit-not-found" }) : Ok(permit);
        }
        catch (DirectoryRejected rejected)
        {
            return Status(rejected.Code);
        }
    }

    [HttpGet("/api/v1/users/eligible")]
    public async Task<ActionResult<IReadOnlyList<EligibleAssignee>>> Eligible(string qualification, CancellationToken cancellationToken)
    {
        if (!database.IsConfigured) return StatusCode(StatusCodes.Status503ServiceUnavailable, new { error = "database-not-configured" });
        try
        {
            return Ok(await directory.EligibleAssigneesAsync(Token(), qualification, cancellationToken));
        }
        catch (DirectoryRejected rejected)
        {
            return Status(rejected.Code);
        }
    }

    [HttpPost("{id:guid}/activate")]
    public Task<ActionResult> Activate(Guid id, [FromBody] ActivateRequest request, CancellationToken cancellationToken) =>
        Act(() => directory.ActivateAsync(Token(), id, request.Pin, request.Revision, request.ActingRole, request.DeviceId, cancellationToken));

    private string? Token() => Request.Headers.Authorization.ToString();

    private async Task<ActionResult> Act(Func<Task<string?>> action)
    {
        if (!database.IsConfigured) return StatusCode(StatusCodes.Status503ServiceUnavailable, new { error = "database-not-configured" });
        try
        {
            var error = await action();
            return error is null ? NoContent() : Status(error);
        }
        catch (DirectoryRejected rejected)
        {
            return Status(rejected.Code);
        }
    }

    private ActionResult Status(string code) => code switch
    {
        "session-required" or "pin-not-accepted" => Unauthorized(new { error = code }),
        "capability-required" => StatusCode(StatusCodes.Status403Forbidden, new { error = code }),
        _ => BadRequest(new { error = code }),
    };
}

public sealed record LifecycleRequest(Guid? DeviceId);
public sealed record RevisionRequest(int Revision, Guid? DeviceId);
public sealed record PinLifecycleRequest(string Pin, int Revision, Guid? DeviceId);
public sealed record LifecycleConfirmRequest(int Revision, Guid? DeviceId, string? Pin = null, string? ConfirmationMethod = null, string? SignatureStrokes = null, Guid? ClaimedSignerUserId = null);
public sealed record ManualSignOffRequest(int Revision, Guid? DeviceId, string Role, string SignatureStrokes, Guid? ClaimedSignerUserId = null);
public sealed record SpecialtySignOffRequest(string Qualification, int Revision, Guid? DeviceId, string? Pin = null, string? ConfirmationMethod = null);
public sealed record ActivateRequest(string Pin, int Revision, string? ActingRole, Guid? DeviceId);
public sealed record WithdrawAuthorizationRequest(string Pin, int Revision, string? Reason, string? Comments, Guid? DeviceId);
public sealed record AssigneeRequest(Guid AssigneeId);
public sealed record SuspendPermitRequest(string Reason, int Revision, Guid? DeviceId, string? Pin = null, string? ConfirmationMethod = null);
public sealed record CloseoutSignRequest(string Role, int Revision, Guid? DeviceId, string? Pin = null, string? ConfirmationMethod = null);
public sealed record ClosePermitRequest(IReadOnlyList<CloseoutAnswer> Checklist, string? Notes, int Revision, Guid? DeviceId, string? Pin = null, string? ConfirmationMethod = null);
public sealed record ReadinessFieldRequest(string Name, string? Value);
public sealed record ReadinessCorrectionRequest(string Code, string? Value, Guid? AssigneeId, bool AcknowledgeAuthorization, Guid? DeviceId, IReadOnlyList<ReadinessFieldRequest>? Fields = null);
