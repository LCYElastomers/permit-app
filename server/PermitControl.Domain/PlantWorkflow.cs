namespace PermitControl.Domain;

/// <summary>
/// Confirmed plant permitting process. Preparation and sign-off lead to one
/// authorize-and-issue step. Closed permits are what enter administrative review.
/// </summary>
public static class PlantWorkflow
{
    public const string EquipmentOwnerRole = "EQUIPMENT_OWNER";
    public const string EquipmentReady = "EQUIPMENT_READY";
    public const string CloseoutOwner = "CLOSEOUT_EQUIPMENT_OWNER";
    public const string CloseoutReceiver = "CLOSEOUT_PERMIT_RECEIVER";
    public const string CloseoutAuthorizer = "CLOSEOUT_PERMIT_AUTHORIZER";

    public static readonly string[] SuspensionReasons =
    [
        "EMERGENCY",
        "EVACUATION",
        "UNSAFE_CONDITION",
        "PROCESS_CHANGE",
        "SAFETY_CONTROL_LOST",
        "OTHER",
    ];

    public static IReadOnlyList<(string Code, string Label, bool AllowNotApplicable)> CloseoutItems { get; } =
    [
        ("WORK_COMPLETED", "Work completed", false),
        ("WORK_AREA_RESTORED", "Work area restored", false),
        ("TOOLS_REMOVED", "Tools/material removed", false),
        ("TEMPORARY_PROTECTION", "Temporary protection removed or accounted for", true),
        ("EQUIPMENT_SAFE", "Equipment/process returned to safe condition", false),
        ("ISOLATION_DISPOSITION", "Isolation/LOTO disposition complete", true),
        ("PERMIT_SPECIFIC", "Permit-specific closeout requirements complete", true),
    ];

    public static IReadOnlyList<string> MissingForIssue(
        Permit permit,
        string? areaName,
        int hazardCount,
        int controlCount,
        int ppeCount,
        bool atmosphereReady,
        IReadOnlyList<PermitApproval> approvals,
        IReadOnlyCollection<PermitModuleKind> modules,
        IReadOnlyCollection<QualificationType> qualified,
        IReadOnlyList<string>? requirementBlockers = null)
    {
        var gaps = new List<string>();
        if (permit.AreaId is null) gaps.Add("Area");
        else if (PlantAreas.IsOther(areaName) && string.IsNullOrWhiteSpace(permit.OtherAreaDescription)) gaps.Add("Other Area Description");
        if (permit.EquipmentId is null && string.IsNullOrWhiteSpace(permit.EquipmentTag)) gaps.Add("Equipment");
        gaps.AddRange(PermitPreparation.Blocking(permit.PermitType, permit.JobDescription, permit.WorkOrder, hazardCount, ppeCount));
        if (controlCount < 1) gaps.Add("Controls");
        if (!atmosphereReady && PermitPreparation.RequiredModules(permit.PermitType).Contains(nameof(PermitModuleKind.ATMOSPHERIC_MONITORING)))
            gaps.Add("Atmospheric Monitoring");
        if (!approvals.Any(item => item.Decision == EquipmentReady && item.PermitRevision == permit.CurrentRevision)) gaps.Add("Equipment Owner");
        if (!approvals.Any(item => item.Decision == "ACCEPTED" && item.PermitRevision == permit.CurrentRevision)) gaps.Add("Permit Receiver");
        if (SpecialtyRequirements.Missing(permit.PermitType, modules, qualified).Count > 0) gaps.Add("Specialty qualifications");
        if (requirementBlockers is { Count: > 0 })
        {
            foreach (var blocker in requirementBlockers)
            {
                // Lifecycle already tracks Hazards/Controls/PPE counts — keep field/module-specific blockers.
                if (blocker is "Hazards" or "Controls" or "PPE") continue;
                if (!gaps.Contains(blocker, StringComparer.OrdinalIgnoreCase)) gaps.Add(blocker);
            }
        }
        return gaps;
    }

    public static bool ReadyToIssue(
        Permit permit,
        string? areaName,
        int hazardCount,
        int controlCount,
        int ppeCount,
        bool atmosphereReady,
        IReadOnlyList<PermitApproval> approvals,
        IReadOnlyCollection<PermitModuleKind> modules,
        IReadOnlyCollection<QualificationType> qualified,
        IReadOnlyList<string>? requirementBlockers = null) =>
        MissingForIssue(permit, areaName, hazardCount, controlCount, ppeCount, atmosphereReady, approvals, modules, qualified, requirementBlockers).Count == 0;

    public static CommandResult AssignEquipmentOwner(Permit permit, User assignee, User actor, IReadOnlyCollection<string> roles, DateTimeOffset now)
    {
        if (!PermitCapabilities.Has(roles, nameof(AppRole.PERMIT_AUTHORIZER))) return new CommandResult("capability-required");
        if (!assignee.Enabled) return new CommandResult("user-disabled");
        if (permit.Status is not (PermitStatus.DRAFT or PermitStatus.PENDING_REVIEW or PermitStatus.AUTHORIZED)) return new CommandResult("lifecycle-conflict");
        var participant = new PermitParticipant
        {
            Id = Guid.NewGuid(),
            PermitId = permit.Id,
            RoleName = EquipmentOwnerRole,
            UserId = assignee.Id,
            DisplayName = assignee.DisplayName,
        };
        permit.UpdatedAt = now;
        var recorded = LifecycleCommands.Record(permit, actor, nameof(AppRole.PERMIT_AUTHORIZER), "EQUIPMENT_OWNER_ASSIGNED", PermitEventType.PERMIT_UPDATED, now, null);
        return recorded with { Participant = participant };
    }

    public static CommandResult AcknowledgeEquipment(Permit permit, User actor, UserCredential credential, IReadOnlyCollection<string> roles, IReadOnlyList<PermitParticipant> participants, string pin, int revision, DateTimeOffset now, IPinHasher hasher, Guid? deviceId)
    {
        if (permit.Status is not (PermitStatus.DRAFT or PermitStatus.PENDING_REVIEW or PermitStatus.AUTHORIZED)) return new CommandResult("lifecycle-conflict");
        if (permit.CurrentRevision != revision) return new CommandResult("revision-conflict");
        var assigned = participants.LastOrDefault(item => item.RoleName == EquipmentOwnerRole && item.UserId is not null);
        if (assigned is null || assigned.UserId != actor.Id) return new CommandResult("equipment-owner-required");
        var pinError = LifecycleCommands.Confirmed(credential, pin, now, hasher, deviceId);
        if (pinError.Error is not null) return pinError;
        permit.UpdatedAt = now;
        return LifecycleCommands.Record(permit, actor, EquipmentOwnerRole, EquipmentReady, PermitEventType.PERMIT_UPDATED, now, deviceId);
    }

    public static CommandResult Issue(
        Permit permit,
        User actor,
        UserCredential credential,
        IReadOnlyCollection<string> roles,
        IReadOnlyList<PermitApproval> approvals,
        IReadOnlyCollection<PermitModuleKind> modules,
        IReadOnlyCollection<QualificationType> qualified,
        string? areaName,
        int hazardCount,
        int controlCount,
        int ppeCount,
        bool atmosphereReady,
        string pin,
        int revision,
        DateTimeOffset now,
        IPinHasher hasher,
        Guid? deviceId,
        IReadOnlyList<string>? requirementBlockers = null)
    {
        if (!PermitCapabilities.Has(roles, nameof(AppRole.PERMIT_AUTHORIZER))) return new CommandResult("capability-required");
        if (permit.Status is not (PermitStatus.DRAFT or PermitStatus.PENDING_REVIEW)) return new CommandResult("lifecycle-conflict");
        if (permit.CurrentRevision != revision) return new CommandResult("revision-conflict");
        if (!ReadyToIssue(permit, areaName, hazardCount, controlCount, ppeCount, atmosphereReady, approvals, modules, qualified, requirementBlockers))
            return new CommandResult("permit-not-ready");
        var pinError = LifecycleCommands.Confirmed(credential, pin, now, hasher, deviceId);
        if (pinError.Error is not null) return pinError;
        permit.Status = PermitStatus.ACTIVE;
        permit.ActivatedAt = now;
        permit.UpdatedAt = now;
        if (permit.CreatedBy is null) permit.CreatedBy = actor.Id;
        return LifecycleCommands.Record(permit, actor, nameof(AppRole.PERMIT_AUTHORIZER), "ISSUED", PermitEventType.PERMIT_ISSUED, now, deviceId);
    }

    public static CommandResult Suspend(Permit permit, User actor, UserCredential credential, IReadOnlyCollection<string> roles, string reason, string pin, int revision, DateTimeOffset now, IPinHasher hasher, Guid? deviceId)
    {
        if (!PermitCapabilities.Has(roles, nameof(AppRole.PERMIT_AUTHORIZER))) return new CommandResult("capability-required");
        if (permit.Status != PermitStatus.ACTIVE) return new CommandResult("lifecycle-conflict");
        if (permit.CurrentRevision != revision) return new CommandResult("revision-conflict");
        if (string.IsNullOrWhiteSpace(reason) || !SuspensionReasons.Contains(reason.Trim())) return new CommandResult("suspension-reason-required");
        var pinError = LifecycleCommands.Confirmed(credential, pin, now, hasher, deviceId);
        if (pinError.Error is not null) return pinError;
        permit.Status = PermitStatus.SUSPENDED;
        permit.UpdatedAt = now;
        var recorded = LifecycleCommands.Record(permit, actor, nameof(AppRole.PERMIT_AUTHORIZER), "SUSPENDED", PermitEventType.PERMIT_SUSPENDED, now, deviceId);
        return recorded with
        {
            Suspension = new PermitSuspension
            {
                Id = Guid.NewGuid(),
                PermitId = permit.Id,
                EventId = recorded.Event?.Id,
                Reason = reason.Trim(),
                SuspendedAt = now,
                SuspendedBy = actor.Id,
            },
        };
    }

    public static CommandResult Reauthorize(Permit permit, User actor, UserCredential credential, IReadOnlyCollection<string> roles, string pin, int revision, DateTimeOffset now, IPinHasher hasher, Guid? deviceId)
    {
        if (!PermitCapabilities.Has(roles, nameof(AppRole.PERMIT_AUTHORIZER))) return new CommandResult("capability-required");
        if (permit.Status != PermitStatus.SUSPENDED) return new CommandResult("lifecycle-conflict");
        if (permit.CurrentRevision != revision) return new CommandResult("revision-conflict");
        var pinError = LifecycleCommands.Confirmed(credential, pin, now, hasher, deviceId);
        if (pinError.Error is not null) return pinError;
        permit.Status = PermitStatus.ACTIVE;
        permit.UpdatedAt = now;
        return LifecycleCommands.Record(permit, actor, nameof(AppRole.PERMIT_AUTHORIZER), "REAUTHORIZED", PermitEventType.PERMIT_REAUTHORIZED, now, deviceId);
    }

    public static CommandResult SignCloseout(Permit permit, User actor, UserCredential credential, IReadOnlyCollection<string> roles, IReadOnlyList<PermitParticipant> participants, string role, string pin, int revision, DateTimeOffset now, IPinHasher hasher, Guid? deviceId)
    {
        if (permit.Status is not (PermitStatus.ACTIVE or PermitStatus.SUSPENDED)) return new CommandResult("lifecycle-conflict");
        if (permit.CurrentRevision != revision) return new CommandResult("revision-conflict");
        string decision;
        string acting;
        if (role == EquipmentOwnerRole)
        {
            var assigned = participants.LastOrDefault(item => item.RoleName == EquipmentOwnerRole);
            if (assigned?.UserId != actor.Id) return new CommandResult("equipment-owner-required");
            decision = CloseoutOwner;
            acting = EquipmentOwnerRole;
        }
        else if (role == nameof(AppRole.CRAFT_RECEIVER))
        {
            if (!PermitCapabilities.Has(roles, nameof(AppRole.CRAFT_RECEIVER))) return new CommandResult("capability-required");
            decision = CloseoutReceiver;
            acting = nameof(AppRole.CRAFT_RECEIVER);
        }
        else
        {
            return new CommandResult("closeout-role-invalid");
        }

        var pinError = LifecycleCommands.Confirmed(credential, pin, now, hasher, deviceId);
        if (pinError.Error is not null) return pinError;
        permit.UpdatedAt = now;
        return LifecycleCommands.Record(permit, actor, acting, decision, PermitEventType.PERMIT_UPDATED, now, deviceId);
    }

    public static CommandResult Close(
        Permit permit,
        User actor,
        UserCredential credential,
        IReadOnlyCollection<string> roles,
        IReadOnlyList<PermitApproval> approvals,
        IReadOnlyDictionary<string, (bool Completed, bool NotApplicable)> checklist,
        string? notes,
        string pin,
        int revision,
        DateTimeOffset now,
        IPinHasher hasher,
        Guid? deviceId)
    {
        if (!PermitCapabilities.Has(roles, nameof(AppRole.PERMIT_AUTHORIZER))) return new CommandResult("capability-required");
        if (permit.Status is not (PermitStatus.ACTIVE or PermitStatus.SUSPENDED)) return new CommandResult("lifecycle-conflict");
        if (permit.CurrentRevision != revision) return new CommandResult("revision-conflict");
        if (notes is { Length: > 500 }) return new CommandResult("comments-invalid");
        foreach (var item in CloseoutItems)
        {
            checklist.TryGetValue(item.Code, out var answer);
            var satisfied = answer.Completed || (item.AllowNotApplicable && answer.NotApplicable);
            if (!satisfied) return new CommandResult("closeout-incomplete");
        }

        bool Signed(string decision) => approvals.Any(item => item.Decision == decision && item.PermitRevision == permit.CurrentRevision);
        if (!Signed(CloseoutOwner) || !Signed(CloseoutReceiver)) return new CommandResult("closeout-signoff-required");
        var pinError = LifecycleCommands.Confirmed(credential, pin, now, hasher, deviceId);
        if (pinError.Error is not null) return pinError;
        permit.Status = PermitStatus.CLOSED;
        permit.ClosedAt = now;
        permit.AdminReviewState = PermitAdminReviewState.AWAITING_REVIEW;
        permit.UpdatedAt = now;
        var recorded = LifecycleCommands.Record(permit, actor, nameof(AppRole.PERMIT_AUTHORIZER), CloseoutAuthorizer, PermitEventType.PERMIT_CLOSED, now, deviceId);
        var items = CloseoutItems.Select(item =>
        {
            checklist.TryGetValue(item.Code, out var answer);
            return new PermitCloseoutItem
            {
                Id = Guid.NewGuid(),
                PermitId = permit.Id,
                Code = item.Code,
                Completed = answer.Completed,
                NotApplicable = answer.NotApplicable,
            };
        }).ToArray();
        return recorded with
        {
            Closure = new PermitClosure
            {
                Id = Guid.NewGuid(),
                PermitId = permit.Id,
                ClosedAt = now,
                ClosedBy = actor.Id,
                Notes = string.IsNullOrWhiteSpace(notes) ? null : notes.Trim(),
            },
            CloseoutItems = items,
        };
    }

    public static CommandResult MarkReviewed(Permit permit, User actor, UserCredential credential, IReadOnlyCollection<string> roles, string pin, int revision, DateTimeOffset now, IPinHasher hasher, Guid? deviceId)
    {
        if (!PermitCapabilities.Has(roles, nameof(AppRole.CLOSED_PERMIT_REVIEWER))) return new CommandResult("capability-required");
        if (permit.Status != PermitStatus.CLOSED) return new CommandResult("lifecycle-conflict");
        if (permit.AdminReviewState != PermitAdminReviewState.AWAITING_REVIEW) return new CommandResult("review-not-waiting");
        if (permit.CurrentRevision != revision) return new CommandResult("revision-conflict");
        var pinError = LifecycleCommands.Confirmed(credential, pin, now, hasher, deviceId);
        if (pinError.Error is not null) return pinError;
        permit.AdminReviewState = PermitAdminReviewState.REVIEWED;
        permit.ReviewedAt = now;
        permit.ReviewedBy = actor.Id;
        permit.UpdatedAt = now;
        return LifecycleCommands.Record(permit, actor, nameof(AppRole.CLOSED_PERMIT_REVIEWER), "REVIEWED", PermitEventType.PERMIT_REVIEWED, now, deviceId);
    }

    public static CommandResult CopyForNewWork(Permit source, string permitNumber, User actor, IReadOnlyCollection<string> roles, IReadOnlyList<PermitHazard> hazards, IReadOnlyList<PermitControlRecord> controls, IReadOnlyList<PermitPpe> ppe, DateTimeOffset now)
    {
        if (!PermitCapabilities.Has(roles, nameof(AppRole.PERMIT_AUTHORIZER))) return new CommandResult("capability-required");
        if (string.IsNullOrWhiteSpace(permitNumber)) return new CommandResult("permit-number-required");
        var copy = new Permit
        {
            Id = Guid.NewGuid(),
            PermitNumber = permitNumber.Trim(),
            PermitType = source.PermitType,
            Status = PermitStatus.DRAFT,
            AreaId = source.AreaId,
            EquipmentId = source.EquipmentId,
            EquipmentTag = source.EquipmentTag,
            OtherAreaDescription = source.OtherAreaDescription,
            WorkOrder = source.WorkOrder,
            JobDescription = source.JobDescription,
            CompanyType = source.CompanyType,
            ContractorId = source.ContractorId,
            CreatedBy = actor.Id,
            CreatedAt = now,
            UpdatedAt = now,
            CurrentRevision = 1,
            AdminReviewState = PermitAdminReviewState.NONE,
        };
        return new CommandResult(
            null,
            Copied: copy,
            CopiedHazards: hazards.Select(item => new PermitHazard { Id = Guid.NewGuid(), PermitId = copy.Id, Label = item.Label }).ToArray(),
            CopiedControls: controls.Select(item => new PermitControlRecord { Id = Guid.NewGuid(), PermitId = copy.Id, Label = item.Label }).ToArray(),
            CopiedPpe: ppe.Select(item => new PermitPpe { Id = Guid.NewGuid(), PermitId = copy.Id, Label = item.Label }).ToArray());
    }
}
