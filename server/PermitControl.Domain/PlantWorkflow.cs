namespace PermitControl.Domain;

/// <summary>
/// Confirmed plant permitting process. Preparation and sign-off lead to one
/// authorize-and-issue step. Closed permits are what enter administrative review.
/// </summary>
public static class PlantWorkflow
{
    public const string EquipmentOwnerRole = "EQUIPMENT_OWNER";
    public const string EquipmentReady = "EQUIPMENT_READY";
    public const string ShiftSupervisorAcknowledged = "SHIFT_SUPERVISOR_ACKNOWLEDGED";
    public const string PermitReceiverRole = nameof(AppRole.CRAFT_RECEIVER);
    public const string CraftParticipantRole = "Craft / Permit Receiver";
    public const string SupervisorOnDutyRole = "SUPERVISOR_ON_DUTY";
    public const string PermitAuthorizerRole = nameof(AppRole.PERMIT_AUTHORIZER);
    public const string ShiftSupervisorParticipantRole = PlantShiftSupervisors.ParticipantRole;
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

    public static SignOffConfirmation PinConfirmation(string pin, Guid? sessionId = null) =>
        new(pin, SignOffConfirmationMethod.PIN, sessionId, RequirePinPolicy: true);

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
        IReadOnlyList<string>? requirementBlockers = null,
        IReadOnlyList<PermitParticipant>? participants = null)
    {
        var gaps = new List<string>();
        if (permit.AreaId is null) gaps.Add("Area");
        else if (PlantAreas.IsOther(areaName) && string.IsNullOrWhiteSpace(permit.OtherAreaDescription)) gaps.Add("Other Area Description");
        if (permit.EquipmentId is null && string.IsNullOrWhiteSpace(permit.EquipmentTag)) gaps.Add("Equipment");
        gaps.AddRange(PermitPreparation.Blocking(permit.PermitType, permit.JobDescription, permit.WorkOrder, hazardCount, ppeCount));
        if (controlCount < 1) gaps.Add("Controls");
        if (!atmosphereReady && PermitPreparation.RequiredModules(permit.PermitType).Contains(nameof(PermitModuleKind.ATMOSPHERIC_MONITORING)))
            gaps.Add("Atmospheric Monitoring");
        if (!HasDecision(approvals, permit.CurrentRevision, EquipmentReady)) gaps.Add("Equipment Owner");
        if (!HasDecision(approvals, permit.CurrentRevision, "ACCEPTED")) gaps.Add("Permit Receiver");
        if (participants?.Any(item =>
                item.RoleName == ShiftSupervisorParticipantRole
                && !string.IsNullOrWhiteSpace(item.DisplayName)) == true
            && !HasDecision(approvals, permit.CurrentRevision, ShiftSupervisorAcknowledged))
            gaps.Add("Shift Supervisor");
        if (SpecialtyRequirements.Missing(permit.PermitType, modules, qualified).Count > 0) gaps.Add("Specialty qualifications");
        foreach (var qualification in SpecialtyRequirements.Required(permit.PermitType, modules))
        {
            if (!HasDecision(approvals, permit.CurrentRevision, SpecialtyRequirements.AcknowledgementDecision(qualification)))
                gaps.Add(SpecialtyRequirements.AcknowledgementGap(qualification));
        }

        if (requirementBlockers is { Count: > 0 })
        {
            foreach (var blocker in requirementBlockers)
            {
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

    public static string? IssueBlockMessage(string gap) => gap switch
    {
        "Equipment Owner" => "Equipment Owner sign-off required.",
        "Permit Receiver" => "Permit Receiver sign-off required.",
        "Specialty qualifications" => "Specialty qualifications incomplete.",
        "Controls" => "Required controls incomplete.",
        "Atmospheric Monitoring" => "Atmospheric monitoring incomplete.",
        _ when gap.EndsWith("acknowledgement", StringComparison.OrdinalIgnoreCase) => $"{gap} required.",
        _ when gap.StartsWith("Field:", StringComparison.OrdinalIgnoreCase) => "Required specialty field incomplete.",
        _ when gap.Equals("PPE", StringComparison.OrdinalIgnoreCase) || gap.Contains("PPE", StringComparison.OrdinalIgnoreCase) => "Required PPE incomplete.",
        _ => $"{gap} required.",
    };

    public static CommandResult EnsureAuthorizerParticipant(Permit permit, User authorizer, DateTimeOffset now)
    {
        if (!authorizer.Enabled) return new CommandResult("user-disabled");
        var participant = new PermitParticipant
        {
            Id = Guid.NewGuid(),
            PermitId = permit.Id,
            RoleName = PermitAuthorizerRole,
            UserId = authorizer.Id,
            DisplayName = authorizer.DisplayName,
        };
        permit.UpdatedAt = now;
        if (permit.CreatedBy is null) permit.CreatedBy = authorizer.Id;
        return new CommandResult(null, Participant: participant);
    }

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

    public static CommandResult AssignPermitReceiver(Permit permit, User assignee, User actor, IReadOnlyCollection<string> roles, DateTimeOffset now)
    {
        if (!PermitCapabilities.Has(roles, nameof(AppRole.PERMIT_AUTHORIZER))) return new CommandResult("capability-required");
        if (!assignee.Enabled) return new CommandResult("user-disabled");
        if (permit.Status is not (PermitStatus.DRAFT or PermitStatus.PENDING_REVIEW or PermitStatus.AUTHORIZED)) return new CommandResult("lifecycle-conflict");
        var participant = new PermitParticipant
        {
            Id = Guid.NewGuid(),
            PermitId = permit.Id,
            RoleName = PermitReceiverRole,
            UserId = assignee.Id,
            DisplayName = assignee.DisplayName,
        };
        permit.UpdatedAt = now;
        var recorded = LifecycleCommands.Record(permit, actor, nameof(AppRole.PERMIT_AUTHORIZER), "PERMIT_RECEIVER_ASSIGNED", PermitEventType.PERMIT_UPDATED, now, null);
        return recorded with { Participant = participant };
    }

    public static CommandResult AssignSupervisorOnDuty(Permit permit, User assignee, User actor, IReadOnlyCollection<string> roles, DateTimeOffset now)
    {
        if (!PermitCapabilities.Has(roles, nameof(AppRole.PERMIT_AUTHORIZER))) return new CommandResult("capability-required");
        if (!assignee.Enabled) return new CommandResult("user-disabled");
        if (permit.Status is not (PermitStatus.DRAFT or PermitStatus.PENDING_REVIEW or PermitStatus.AUTHORIZED or PermitStatus.ACTIVE)) return new CommandResult("lifecycle-conflict");
        var participant = new PermitParticipant
        {
            Id = Guid.NewGuid(),
            PermitId = permit.Id,
            RoleName = SupervisorOnDutyRole,
            UserId = assignee.Id,
            DisplayName = assignee.DisplayName,
        };
        permit.UpdatedAt = now;
        var recorded = LifecycleCommands.Record(permit, actor, nameof(AppRole.PERMIT_AUTHORIZER), "SUPERVISOR_ON_DUTY_ASSIGNED", PermitEventType.PERMIT_UPDATED, now, null);
        return recorded with { Participant = participant };
    }

    public static CommandResult AssignSpecialty(
        Permit permit,
        User assignee,
        QualificationType qualification,
        User actor,
        IReadOnlyCollection<string> roles,
        DateTimeOffset now)
    {
        if (!PermitCapabilities.Has(roles, nameof(AppRole.PERMIT_AUTHORIZER))) return new CommandResult("capability-required");
        if (!assignee.Enabled) return new CommandResult("user-disabled");
        if (permit.Status is not (PermitStatus.DRAFT or PermitStatus.PENDING_REVIEW or PermitStatus.AUTHORIZED)) return new CommandResult("lifecycle-conflict");
        var participant = new PermitParticipant
        {
            Id = Guid.NewGuid(),
            PermitId = permit.Id,
            RoleName = SpecialtyRequirements.RoleName(qualification),
            UserId = assignee.Id,
            DisplayName = assignee.DisplayName,
        };
        permit.UpdatedAt = now;
        var recorded = LifecycleCommands.Record(permit, actor, nameof(AppRole.PERMIT_AUTHORIZER), $"{qualification}_ASSIGNED", PermitEventType.PERMIT_UPDATED, now, null);
        return recorded with { Participant = participant };
    }

    public static CommandResult AcknowledgeEquipment(
        Permit permit,
        User actor,
        UserCredential credential,
        IReadOnlyCollection<string> roles,
        IReadOnlyList<PermitParticipant> participants,
        SignOffConfirmation confirmation,
        int revision,
        DateTimeOffset now,
        IPinHasher hasher,
        Guid? deviceId)
    {
        _ = roles;
        if (permit.Status is not (PermitStatus.DRAFT or PermitStatus.PENDING_REVIEW or PermitStatus.AUTHORIZED)) return new CommandResult("lifecycle-conflict");
        if (permit.CurrentRevision != revision) return new CommandResult("revision-conflict");
        var assigned = participants.LastOrDefault(item => item.RoleName == EquipmentOwnerRole && item.UserId is not null);
        if (assigned is null || assigned.UserId != actor.Id) return new CommandResult("equipment-owner-required");
        var confirmed = LifecycleCommands.Confirm(credential, confirmation, actor.Id, now, hasher, deviceId);
        if (confirmed.Error is not null) return confirmed;
        permit.UpdatedAt = now;
        return LifecycleCommands.Record(permit, actor, EquipmentOwnerRole, EquipmentReady, PermitEventType.PERMIT_UPDATED, now, deviceId, confirmation.Method, confirmation.SessionId);
    }

    public static CommandResult AcceptReceiver(
        Permit permit,
        User actor,
        UserCredential credential,
        IReadOnlyCollection<string> roles,
        IReadOnlyList<PermitParticipant> participants,
        IReadOnlyList<PermitApproval> approvals,
        SignOffConfirmation confirmation,
        int revision,
        DateTimeOffset now,
        IPinHasher hasher,
        Guid? deviceId)
    {
        var canAcceptAsReceiver = PermitCapabilities.Has(roles, nameof(AppRole.CRAFT_RECEIVER));
        var canRecordOnBehalf = PermitCapabilities.Has(roles, nameof(AppRole.PERMIT_AUTHORIZER));
        if (permit.Status is not (PermitStatus.DRAFT or PermitStatus.PENDING_REVIEW or PermitStatus.AUTHORIZED)) return new CommandResult("lifecycle-conflict");
        if (permit.CurrentRevision != revision) return new CommandResult("revision-conflict");
        // Plant Authorize & Issue path requires Equipment Owner before Receiver.
        // Classic AUTHORIZED path keeps historical Accept without that gate.
        if (permit.Status is PermitStatus.DRAFT or PermitStatus.PENDING_REVIEW
            && !HasDecision(approvals, permit.CurrentRevision, EquipmentReady))
            return new CommandResult("equipment-owner-signoff-required");
        var assigned = participants.LastOrDefault(item => item.RoleName == PermitReceiverRole && item.UserId is not null);
        var namedCraft = participants.LastOrDefault(item =>
            item.RoleName == CraftParticipantRole
            || (item.RoleName == PermitReceiverRole && item.UserId is null));
        var craftName = namedCraft?.DisplayName?.Trim();
        if (assigned is not null)
        {
            if (!canAcceptAsReceiver) return new CommandResult("capability-required");
            if (assigned.UserId != actor.Id) return new CommandResult("permit-receiver-required");
        }
        else if (!string.IsNullOrWhiteSpace(craftName))
        {
            // Named free-text craft requires an in-person signature. The facilitating session is not the signer.
            if (!canAcceptAsReceiver && !canRecordOnBehalf) return new CommandResult("capability-required");
        }
        else if (!canAcceptAsReceiver)
        {
            return new CommandResult("capability-required");
        }
        string? displayOverride = null;
        string? jobTitleOverride = null;
        var onBehalf = assigned is null
            && !string.IsNullOrWhiteSpace(craftName)
            && !string.Equals(craftName, actor.DisplayName, StringComparison.OrdinalIgnoreCase);
        if (onBehalf)
        {
            var manual = PersonnelSignOffs.ValidateManualCapture(actor.Id, confirmation.ClaimedSignerUserId, confirmation.Method, confirmation.SignatureStrokes);
            if (manual is not null) return new CommandResult(manual);
            displayOverride = craftName;
            jobTitleOverride = CraftParticipantRole;
        }
        var confirmed = LifecycleCommands.Confirm(credential, confirmation, actor.Id, now, hasher, deviceId);
        if (confirmed.Error is not null) return confirmed;
        permit.UpdatedAt = now;

        var recorded = LifecycleCommands.Record(
            permit,
            actor,
            PermitReceiverRole,
            "ACCEPTED",
            PermitEventType.PERMIT_ACCEPTED,
            now,
            deviceId,
            confirmation.Method,
            confirmation.SessionId,
            displayOverride,
            jobTitleOverride,
            attributeToActor: !onBehalf);
        if (onBehalf)
        {
            var capture = PersonnelSignOffs.Capture(permit, CraftParticipantRole, craftName!, actor.Id, confirmation.SignatureStrokes!, now);
            recorded = recorded with { Signature = capture.Signature, SignatureArtifact = capture.Artifact };
        }
        if (assigned is null)
        {
            recorded = recorded with
            {
                Participant = new PermitParticipant
                {
                    Id = Guid.NewGuid(),
                    PermitId = permit.Id,
                    RoleName = PermitReceiverRole,
                    UserId = onBehalf ? null : actor.Id,
                    DisplayName = onBehalf ? craftName! : actor.DisplayName,
                },
            };
        }

        return recorded;
    }

    public static CommandResult AcknowledgeShiftSupervisor(
        Permit permit,
        User actor,
        UserCredential credential,
        IReadOnlyCollection<string> roles,
        IReadOnlyList<PermitParticipant> participants,
        SignOffConfirmation confirmation,
        int revision,
        DateTimeOffset now,
        IPinHasher hasher,
        Guid? deviceId)
    {
        _ = roles;
        if (permit.Status is not (PermitStatus.DRAFT or PermitStatus.PENDING_REVIEW or PermitStatus.AUTHORIZED)) return new CommandResult("lifecycle-conflict");
        if (permit.CurrentRevision != revision) return new CommandResult("revision-conflict");
        var assigned = participants.LastOrDefault(item => item.RoleName == ShiftSupervisorParticipantRole && item.UserId is not null);
        if (assigned is null) return new CommandResult("shift-supervisor-required");
        if (assigned.UserId != actor.Id) return new CommandResult("signer-mismatch");
        if (confirmation.ClaimedSignerUserId is Guid claimed && claimed != Guid.Empty && claimed != actor.Id)
            return new CommandResult("signer-mismatch");
        if (confirmation.Method == SignOffConfirmationMethod.IN_PERSON_SIGNATURE)
            return new CommandResult("use-authenticated-signoff");
        var confirmed = LifecycleCommands.Confirm(credential, confirmation, actor.Id, now, hasher, deviceId);
        if (confirmed.Error is not null) return confirmed;
        permit.UpdatedAt = now;
        return LifecycleCommands.Record(
            permit,
            actor,
            ShiftSupervisorParticipantRole,
            ShiftSupervisorAcknowledged,
            PermitEventType.PERMIT_UPDATED,
            now,
            deviceId,
            confirmation.Method,
            confirmation.SessionId,
            assigned.DisplayName,
            "Shift Supervisor");
    }

    public static CommandResult RecordManualSignOff(
        Permit permit,
        User actor,
        UserCredential credential,
        IReadOnlyCollection<string> roles,
        IReadOnlyList<PermitParticipant> participants,
        IReadOnlyList<PermitApproval> approvals,
        string role,
        SignOffConfirmation confirmation,
        int revision,
        DateTimeOffset now,
        IPinHasher hasher,
        Guid? deviceId)
    {
        if (!PermitCapabilities.Has(roles, nameof(AppRole.PERMIT_AUTHORIZER)))
            return new CommandResult("capability-required");
        if (permit.Status is not (PermitStatus.DRAFT or PermitStatus.PENDING_REVIEW or PermitStatus.AUTHORIZED))
            return new CommandResult("lifecycle-conflict");
        if (permit.CurrentRevision != revision) return new CommandResult("revision-conflict");
        var resolved = ResolveManualRole(role, participants);
        if (resolved.Error is not null) return new CommandResult(resolved.Error);
        if (resolved.AssignedUserId == actor.Id) return new CommandResult("use-authenticated-signoff");
        if (resolved.Decision == "ACCEPTED"
            && permit.Status is PermitStatus.DRAFT or PermitStatus.PENDING_REVIEW
            && !HasDecision(approvals, permit.CurrentRevision, EquipmentReady))
            return new CommandResult("equipment-owner-signoff-required");
        var manual = PersonnelSignOffs.ValidateManualCapture(actor.Id, confirmation.ClaimedSignerUserId, confirmation.Method, confirmation.SignatureStrokes);
        if (manual is not null) return new CommandResult(manual);
        var confirmed = LifecycleCommands.Confirm(credential, confirmation, actor.Id, now, hasher, deviceId);
        if (confirmed.Error is not null) return confirmed;
        permit.UpdatedAt = now;
        var recorded = LifecycleCommands.Record(
            permit,
            actor,
            resolved.ActingRole,
            resolved.Decision,
            resolved.EventType,
            now,
            deviceId,
            confirmation.Method,
            confirmation.SessionId,
            resolved.PrintedName,
            resolved.Responsibility,
            attributeToActor: false);
        var capture = PersonnelSignOffs.Capture(permit, resolved.ActingRole, resolved.PrintedName, actor.Id, confirmation.SignatureStrokes!, now);
        return recorded with { Signature = capture.Signature, SignatureArtifact = capture.Artifact };
    }

    private readonly record struct ManualRole(
        string? Error,
        string Decision,
        string ActingRole,
        string PrintedName,
        string Responsibility,
        PermitEventType EventType,
        Guid? AssignedUserId);

    private static ManualRole ResolveManualRole(string role, IReadOnlyList<PermitParticipant> participants)
    {
        var key = role.Trim();
        if (key.Equals("CRAFT_RECEIVER", StringComparison.OrdinalIgnoreCase)
            || key.Equals(CraftParticipantRole, StringComparison.OrdinalIgnoreCase))
        {
            var named = participants.LastOrDefault(item =>
                item.RoleName == CraftParticipantRole || (item.RoleName == PermitReceiverRole && item.UserId is null));
            if (string.IsNullOrWhiteSpace(named?.DisplayName))
                return new ManualRole("craft-name-required", "", "", "", "", default, null);
            return new ManualRole(null, "ACCEPTED", PermitReceiverRole, named!.DisplayName!.Trim(), CraftParticipantRole, PermitEventType.PERMIT_ACCEPTED, named.UserId);
        }

        if (key.Equals(ShiftSupervisorParticipantRole, StringComparison.OrdinalIgnoreCase))
        {
            var named = participants.LastOrDefault(item => item.RoleName == ShiftSupervisorParticipantRole);
            if (string.IsNullOrWhiteSpace(named?.DisplayName))
                return new ManualRole("shift-supervisor-required", "", "", "", "", default, null);
            return new ManualRole(null, ShiftSupervisorAcknowledged, ShiftSupervisorParticipantRole, named!.DisplayName!.Trim(), "Shift Supervisor", PermitEventType.PERMIT_UPDATED, named.UserId);
        }

        if (key.Equals(EquipmentOwnerRole, StringComparison.OrdinalIgnoreCase))
        {
            var named = participants.LastOrDefault(item => item.RoleName == EquipmentOwnerRole);
            if (named is null) return new ManualRole("equipment-owner-required", "", "", "", "", default, null);
            var printed = string.IsNullOrWhiteSpace(named.DisplayName) ? "Equipment Owner" : named.DisplayName.Trim();
            return new ManualRole(null, EquipmentReady, EquipmentOwnerRole, printed, "Equipment Owner", PermitEventType.PERMIT_UPDATED, named.UserId);
        }

        if (Enum.TryParse<QualificationType>(key, true, out var qualification) && Enum.IsDefined(qualification))
        {
            var roleName = SpecialtyRequirements.RoleName(qualification);
            var named = participants.LastOrDefault(item => item.RoleName == roleName);
            if (string.IsNullOrWhiteSpace(named?.DisplayName))
                return new ManualRole("specialty-assignee-required", "", "", "", "", default, null);
            return new ManualRole(null, SpecialtyRequirements.AcknowledgementDecision(qualification), roleName, named!.DisplayName!.Trim(), roleName, PermitEventType.PERMIT_UPDATED, named.UserId);
        }

        return new ManualRole("specialty-not-applicable", "", "", "", "", default, null);
    }

    public static CommandResult AcknowledgeSpecialty(
        Permit permit,
        User actor,
        UserCredential credential,
        IReadOnlyCollection<string> roles,
        IReadOnlyList<PermitParticipant> participants,
        IReadOnlyList<PermitApproval> approvals,
        IReadOnlyCollection<PermitModuleKind> modules,
        QualificationType qualification,
        SignOffConfirmation confirmation,
        int revision,
        DateTimeOffset now,
        IPinHasher hasher,
        Guid? deviceId)
    {
        _ = roles;
        if (permit.Status is not (PermitStatus.DRAFT or PermitStatus.PENDING_REVIEW or PermitStatus.AUTHORIZED)) return new CommandResult("lifecycle-conflict");
        if (permit.CurrentRevision != revision) return new CommandResult("revision-conflict");
        if (!SpecialtyRequirements.Required(permit.PermitType, modules).Contains(qualification)) return new CommandResult("specialty-not-applicable");
        if (!HasDecision(approvals, permit.CurrentRevision, EquipmentReady)) return new CommandResult("equipment-owner-signoff-required");
        var role = SpecialtyRequirements.RoleName(qualification);
        var assigned = participants.LastOrDefault(item => item.RoleName == role && item.UserId is not null);
        if (assigned is null || assigned.UserId != actor.Id) return new CommandResult("specialty-assignee-required");
        var confirmed = LifecycleCommands.Confirm(credential, confirmation, actor.Id, now, hasher, deviceId);
        if (confirmed.Error is not null) return confirmed;
        permit.UpdatedAt = now;
        return LifecycleCommands.Record(
            permit,
            actor,
            role,
            SpecialtyRequirements.AcknowledgementDecision(qualification),
            PermitEventType.PERMIT_UPDATED,
            now,
            deviceId,
            confirmation.Method,
            confirmation.SessionId);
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
        SignOffConfirmation confirmation,
        int revision,
        DateTimeOffset now,
        IPinHasher hasher,
        Guid? deviceId,
        IReadOnlyList<string>? requirementBlockers = null,
        IReadOnlyList<PermitParticipant>? participants = null)
    {
        if (!PermitCapabilities.Has(roles, nameof(AppRole.PERMIT_AUTHORIZER))) return new CommandResult("capability-required");
        if (permit.Status is not (PermitStatus.DRAFT or PermitStatus.PENDING_REVIEW)) return new CommandResult("lifecycle-conflict");
        if (permit.CurrentRevision != revision) return new CommandResult("revision-conflict");
        var gaps = MissingForIssue(permit, areaName, hazardCount, controlCount, ppeCount, atmosphereReady, approvals, modules, qualified, requirementBlockers, participants);
        if (gaps.Count > 0) return new CommandResult(IssueErrorCode(gaps[0]));
        var confirmed = LifecycleCommands.Confirm(credential, confirmation, actor.Id, now, hasher, deviceId);
        if (confirmed.Error is not null) return confirmed;
        permit.Status = PermitStatus.ACTIVE;
        permit.ActivatedAt = now;
        permit.UpdatedAt = now;
        if (permit.CreatedBy is null) permit.CreatedBy = actor.Id;
        var recorded = LifecycleCommands.Record(permit, actor, nameof(AppRole.PERMIT_AUTHORIZER), "ISSUED", PermitEventType.PERMIT_ISSUED, now, deviceId, confirmation.Method, confirmation.SessionId);
        var authorizer = EnsureAuthorizerParticipant(permit, actor, now);
        return recorded with { Participant = authorizer.Participant };
    }

    public static CommandResult Suspend(Permit permit, User actor, UserCredential credential, IReadOnlyCollection<string> roles, string reason, SignOffConfirmation confirmation, int revision, DateTimeOffset now, IPinHasher hasher, Guid? deviceId)
    {
        if (!PermitCapabilities.Has(roles, nameof(AppRole.PERMIT_AUTHORIZER))) return new CommandResult("capability-required");
        if (permit.Status != PermitStatus.ACTIVE) return new CommandResult("lifecycle-conflict");
        if (permit.CurrentRevision != revision) return new CommandResult("revision-conflict");
        if (string.IsNullOrWhiteSpace(reason) || !SuspensionReasons.Contains(reason.Trim())) return new CommandResult("suspension-reason-required");
        var confirmed = LifecycleCommands.Confirm(credential, confirmation, actor.Id, now, hasher, deviceId);
        if (confirmed.Error is not null) return confirmed;
        permit.Status = PermitStatus.SUSPENDED;
        permit.UpdatedAt = now;
        var recorded = LifecycleCommands.Record(permit, actor, nameof(AppRole.PERMIT_AUTHORIZER), "SUSPENDED", PermitEventType.PERMIT_SUSPENDED, now, deviceId, confirmation.Method, confirmation.SessionId);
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

    public static CommandResult Reauthorize(Permit permit, User actor, UserCredential credential, IReadOnlyCollection<string> roles, SignOffConfirmation confirmation, int revision, DateTimeOffset now, IPinHasher hasher, Guid? deviceId)
    {
        if (!PermitCapabilities.Has(roles, nameof(AppRole.PERMIT_AUTHORIZER))) return new CommandResult("capability-required");
        if (permit.Status != PermitStatus.SUSPENDED) return new CommandResult("lifecycle-conflict");
        if (permit.CurrentRevision != revision) return new CommandResult("revision-conflict");
        var confirmed = LifecycleCommands.Confirm(credential, confirmation, actor.Id, now, hasher, deviceId);
        if (confirmed.Error is not null) return confirmed;
        permit.Status = PermitStatus.ACTIVE;
        permit.UpdatedAt = now;
        return LifecycleCommands.Record(permit, actor, nameof(AppRole.PERMIT_AUTHORIZER), "REAUTHORIZED", PermitEventType.PERMIT_REAUTHORIZED, now, deviceId, confirmation.Method, confirmation.SessionId);
    }

    public static CommandResult SignCloseout(Permit permit, User actor, UserCredential credential, IReadOnlyCollection<string> roles, IReadOnlyList<PermitParticipant> participants, string role, SignOffConfirmation confirmation, int revision, DateTimeOffset now, IPinHasher hasher, Guid? deviceId)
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

        var confirmed = LifecycleCommands.Confirm(credential, confirmation, actor.Id, now, hasher, deviceId);
        if (confirmed.Error is not null) return confirmed;
        permit.UpdatedAt = now;
        return LifecycleCommands.Record(permit, actor, acting, decision, PermitEventType.PERMIT_UPDATED, now, deviceId, confirmation.Method, confirmation.SessionId);
    }

    public static CommandResult Close(
        Permit permit,
        User actor,
        UserCredential credential,
        IReadOnlyCollection<string> roles,
        IReadOnlyList<PermitApproval> approvals,
        IReadOnlyDictionary<string, (bool Completed, bool NotApplicable)> checklist,
        string? notes,
        SignOffConfirmation confirmation,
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
        var confirmed = LifecycleCommands.Confirm(credential, confirmation, actor.Id, now, hasher, deviceId);
        if (confirmed.Error is not null) return confirmed;
        permit.Status = PermitStatus.CLOSED;
        permit.ClosedAt = now;
        permit.AdminReviewState = PermitAdminReviewState.AWAITING_REVIEW;
        permit.UpdatedAt = now;
        var recorded = LifecycleCommands.Record(permit, actor, nameof(AppRole.PERMIT_AUTHORIZER), CloseoutAuthorizer, PermitEventType.PERMIT_CLOSED, now, deviceId, confirmation.Method, confirmation.SessionId);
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

    public static CommandResult MarkReviewed(Permit permit, User actor, UserCredential credential, IReadOnlyCollection<string> roles, SignOffConfirmation confirmation, int revision, DateTimeOffset now, IPinHasher hasher, Guid? deviceId)
    {
        if (!PermitCapabilities.Has(roles, nameof(AppRole.CLOSED_PERMIT_REVIEWER))) return new CommandResult("capability-required");
        if (permit.Status != PermitStatus.CLOSED) return new CommandResult("lifecycle-conflict");
        if (permit.AdminReviewState != PermitAdminReviewState.AWAITING_REVIEW) return new CommandResult("review-not-waiting");
        if (permit.CurrentRevision != revision) return new CommandResult("revision-conflict");
        var confirmed = LifecycleCommands.Confirm(credential, confirmation, actor.Id, now, hasher, deviceId);
        if (confirmed.Error is not null) return confirmed;
        permit.AdminReviewState = PermitAdminReviewState.REVIEWED;
        permit.ReviewedAt = now;
        permit.ReviewedBy = actor.Id;
        permit.UpdatedAt = now;
        return LifecycleCommands.Record(permit, actor, nameof(AppRole.CLOSED_PERMIT_REVIEWER), "REVIEWED", PermitEventType.PERMIT_REVIEWED, now, deviceId, confirmation.Method, confirmation.SessionId);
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

    private static bool HasDecision(IReadOnlyList<PermitApproval> approvals, int revision, string decision) =>
        approvals.Any(item => item.Decision == decision && item.PermitRevision == revision && item.InvalidatedAt is null);

    private static string IssueErrorCode(string gap) => gap switch
    {
        "Equipment Owner" => "equipment-owner-signoff-required",
        "Permit Receiver" => "permit-receiver-signoff-required",
        "Shift Supervisor" => "shift-supervisor-signoff-required",
        "Specialty qualifications" => "specialty-incomplete",
        _ when gap.Contains("acknowledgement", StringComparison.OrdinalIgnoreCase) => "specialty-signoff-required",
        _ when gap.StartsWith("Field:", StringComparison.OrdinalIgnoreCase) => "permit-not-ready",
        "Controls" or "Atmospheric Monitoring" or "Area" or "Equipment" or "Other Area Description" => "permit-not-ready",
        _ => "permit-not-ready",
    };
}
