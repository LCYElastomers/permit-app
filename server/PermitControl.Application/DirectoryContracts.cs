using PermitControl.Domain;

namespace PermitControl.Application;

public interface IPlantDirectory
{
    Task<IdentityBootstrap> OpenWindowsAsync(string? domain, string? username, CancellationToken cancellationToken);
    Task<SessionStart> ConfirmAsync(Guid userId, string pin, Guid? deviceId, CancellationToken cancellationToken);
    Task<UserProfileView?> CurrentAsync(string? token, CancellationToken cancellationToken);
    Task<string?> EnrollAsync(string? token, string pin, string confirm, Guid? deviceId, CancellationToken cancellationToken);
    Task<string?> ChangePinAsync(string? token, string currentPin, string nextPin, string confirm, Guid? deviceId, CancellationToken cancellationToken);
    Task<IReadOnlyList<UserProfileView>> ListUsersAsync(string? token, string? search, bool? enabled, CancellationToken cancellationToken);
    Task<UserProfileView?> GetUserAsync(string? token, Guid userId, CancellationToken cancellationToken);
    Task<(string? Error, UserProfileView? User)> CreateUserAsync(string? token, UserProfileEdit edit, CancellationToken cancellationToken);
    Task<string?> UpdateUserAsync(string? token, Guid userId, UserProfileEdit edit, CancellationToken cancellationToken);
    Task<string?> SetRolesAsync(string? token, Guid userId, IReadOnlyList<string> roles, string? pin, Guid? deviceId, CancellationToken cancellationToken);
    Task<string?> AddQualificationAsync(string? token, Guid userId, string qualification, CancellationToken cancellationToken);
    Task<string?> RequirePinChangeAsync(string? token, Guid userId, string pin, Guid? deviceId, CancellationToken cancellationToken);
    Task<string?> ResetEnrollmentAsync(string? token, Guid userId, string pin, Guid? deviceId, string? reason, CancellationToken cancellationToken);
    Task<string?> UnlockAsync(string? token, Guid userId, string pin, Guid? deviceId, CancellationToken cancellationToken);
    Task<string?> SetEnabledAsync(string? token, Guid userId, bool enabled, string? pin, Guid? deviceId, CancellationToken cancellationToken);
    Task<(string? Error, UserProfileView? User)> UpdateOwnProfileAsync(string? token, SelfProfileEdit edit, CancellationToken cancellationToken);
    Task<IReadOnlyList<PermitLifecycleView>> ListPermitsAsync(string? status, CancellationToken cancellationToken);
    Task<PermitLifecycleView?> GetPermitAsync(Guid permitId, CancellationToken cancellationToken);
    Task<string?> SubmitAsync(string? token, Guid permitId, Guid? deviceId, CancellationToken cancellationToken);
    Task<string?> AuthorizeAsync(string? token, Guid permitId, string pin, int revision, Guid? deviceId, CancellationToken cancellationToken);
    Task<string?> AcceptAsync(string? token, Guid permitId, string? pin, int revision, Guid? deviceId, string? confirmationMethod, CancellationToken cancellationToken);
    Task<string?> AcknowledgeShiftSupervisorAsync(string? token, Guid permitId, string? pin, int revision, Guid? deviceId, string? confirmationMethod, Guid? claimedSignerUserId, CancellationToken cancellationToken);
    Task<string?> RecordManualSignOffAsync(string? token, Guid permitId, string role, int revision, Guid? deviceId, string signatureStrokes, Guid? claimedSignerUserId, CancellationToken cancellationToken);
    Task<string?> ActivateAsync(string? token, Guid permitId, string pin, int revision, string? actingRole, Guid? deviceId, CancellationToken cancellationToken);
    Task<string?> ReturnForCorrectionAsync(string? token, Guid permitId, int revision, Guid? deviceId, CancellationToken cancellationToken);
    Task<string?> WithdrawAuthorizationAsync(string? token, Guid permitId, string pin, int revision, string? reason, string? comments, Guid? deviceId, CancellationToken cancellationToken);
    Task<string?> CorrectReadinessAsync(string? token, Guid permitId, string code, string? value, Guid? assigneeId, bool acknowledgeAuthorization, Guid? deviceId, IReadOnlyList<ReadinessFieldEdit>? fields, CancellationToken cancellationToken);
    Task<string?> IssueAsync(string? token, Guid permitId, string? pin, int revision, Guid? deviceId, string? confirmationMethod, CancellationToken cancellationToken);
    Task<string?> AssignEquipmentOwnerAsync(string? token, Guid permitId, Guid assigneeId, CancellationToken cancellationToken);
    Task<string?> AssignPermitReceiverAsync(string? token, Guid permitId, Guid assigneeId, CancellationToken cancellationToken);
    Task<string?> AssignSupervisorOnDutyAsync(string? token, Guid permitId, Guid assigneeId, CancellationToken cancellationToken);
    Task<string?> AcknowledgeEquipmentAsync(string? token, Guid permitId, string? pin, int revision, Guid? deviceId, string? confirmationMethod, CancellationToken cancellationToken);
    Task<string?> AcknowledgeSpecialtyAsync(string? token, Guid permitId, string qualification, string? pin, int revision, Guid? deviceId, string? confirmationMethod, CancellationToken cancellationToken);
    Task<string?> SuspendPermitAsync(string? token, Guid permitId, string reason, string? pin, int revision, Guid? deviceId, string? confirmationMethod, CancellationToken cancellationToken);
    Task<string?> SignCloseoutAsync(string? token, Guid permitId, string role, string? pin, int revision, Guid? deviceId, string? confirmationMethod, CancellationToken cancellationToken);
    Task<string?> ClosePermitAsync(string? token, Guid permitId, IReadOnlyList<CloseoutAnswer> checklist, string? notes, string? pin, int revision, Guid? deviceId, string? confirmationMethod, CancellationToken cancellationToken);
    Task<string?> MarkReviewedAsync(string? token, Guid permitId, string? pin, int revision, Guid? deviceId, string? confirmationMethod, CancellationToken cancellationToken);
    Task<string?> ReauthorizeAsync(string? token, Guid permitId, string? pin, int revision, Guid? deviceId, string? confirmationMethod, CancellationToken cancellationToken);
    Task<(string? Error, Guid? PermitId)> CopyForNewWorkAsync(string? token, Guid permitId, CancellationToken cancellationToken);
    Task<IReadOnlyList<EligibleAssignee>> EligibleAssigneesAsync(string? token, string qualification, CancellationToken cancellationToken);
    Task<bool> LifecycleRequiresPinAsync(CancellationToken cancellationToken);
}

public sealed record IdentityBootstrap(string Kind, SessionStart? Session, IReadOnlyList<UserChoice> Choices);
public sealed record UserChoice(Guid Id, string PermitUserCode, string DisplayName, string JobTitle);
public sealed record SessionStart(string Token, UserProfileView User);
public sealed record UserProfileEdit(string DisplayName, string? WindowsDomain, string WindowsUsername, string PersonnelReference, string PersonnelCode, string JobTitle, string? Department, bool Enabled, IReadOnlyList<string> Roles, string? Email = null, string? MobilePhone = null, string? AlternatePhone = null, bool UpdateContact = false);
public sealed record NotificationPreferenceEdit(string Channel, string Topic, bool Enabled);
public sealed record SelfProfileEdit(string? Email, string? MobilePhone, string? AlternatePhone, IReadOnlyList<NotificationPreferenceEdit> Preferences);
public sealed record ApprovalView(string ActingRole, string DisplayName, string PermitUserCode, string? JobTitle, DateTimeOffset? At, string Decision = "", int Revision = 0, Guid? UserId = null);
public sealed record AuthorizationHistoryEntry(int Revision, string Action, string DisplayName, DateTimeOffset? At, string? PermitUserCode, Guid? UserId, string? Reason = null);
public sealed record AssignedReadiness(string Qualification, string DisplayName);
public sealed record ReadinessFieldEdit(string Name, string? Value);
public sealed record AtmosphereFactView(string Name, string Label, string Value);
public sealed record CloseoutAnswer(string Code, bool Completed, bool NotApplicable);
public sealed record CloseoutItemView(string Code, string Label, bool Completed, bool NotApplicable, bool AllowNotApplicable);
public sealed record EligibleAssignee(Guid Id, string DisplayName, string JobTitle, string Qualification, string Status);
public sealed record PermitLifecycleView(Guid Id, string PermitNumber, string PermitType, string Status, int Revision, string JobDescription, string WorkOrder, string? AreaName, IReadOnlyList<string> Hazards, IReadOnlyList<string> Controls, IReadOnlyList<string> Ppe, IReadOnlyList<string> Modules, IReadOnlyList<ApprovalView> Approvals, IReadOnlyList<string> Missing, string? EquipmentTag, Guid? CreatedBy, bool AllowSelfAuthorization, IReadOnlyList<AuthorizationHistoryEntry>? AuthorizationHistory = null, bool AtmosphericRecorded = false, IReadOnlyList<AssignedReadiness>? Assignments = null, IReadOnlyList<AtmosphereFactView>? AtmosphereFacts = null, string? AdminReviewState = null, string? EquipmentOwner = null, string? PermitReceiver = null, IReadOnlyList<CloseoutItemView>? Closeout = null, string? OtherAreaDescription = null);
