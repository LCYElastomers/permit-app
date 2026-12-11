namespace PermitControl.Domain;

public sealed record ReadinessTarget(string Code, string Label, string Stage, string Mode, string Section, string? Qualification);

/// <summary>
/// One routing table for readiness blockers. Permit Detail and review both consume the same codes.
/// </summary>
public static class ReadinessCatalog
{
    private static readonly ReadinessTarget[] Targets =
    [
        new("SCOPE", "Scope", "authorization", "scope", "Scope", null),
        new("WORK_ORDER", "Work order", "authorization", "scope", "Scope", null),
        new("HAZARDS", "Hazards", "authorization", "hazards", "Hazards", null),
        new("CONTROLS", "Controls", "authorization", "controls", "Controls", null),
        new("PPE", "PPE", "authorization", "ppe", "PPE", null),
        new("ATMOSPHERIC_MONITORING", "Atmospheric Monitoring", "authorization", "atmosphere", "Atmospheric Monitoring", null),
        new("FIRE_WATCH", "Fire Watch", "activation", "person", "Fire Watch", nameof(QualificationType.FIRE_WATCH)),
        new("GAS_TESTER", "Gas Tester", "activation", "person", "Gas Tester", nameof(QualificationType.GAS_TESTER)),
        new("ATTENDANT", "Attendant", "activation", "person", "Attendant", nameof(QualificationType.ATTENDANT)),
        new("AUTHORIZED_ENTRANT", "Authorized Entrant", "activation", "person", "Authorized Entrant", nameof(QualificationType.AUTHORIZED_ENTRANT)),
        new("COMPETENT_PERSON", "Competent Person", "activation", "person", "Competent Person", nameof(QualificationType.COMPETENT_PERSON)),
        new("QUALIFIED_ELECTRICAL_WORKER", "Qualified Electrical Worker", "activation", "person", "Qualified Electrical Worker", nameof(QualificationType.QUALIFIED_ELECTRICAL_WORKER)),
        new("SAFETY_WATCH", "Safety Watch", "activation", "person", "Safety Watch", nameof(QualificationType.SAFETY_WATCH)),
    ];

    public static ReadinessTarget? Find(string? code) =>
        Targets.FirstOrDefault(item => string.Equals(item.Code, code, StringComparison.OrdinalIgnoreCase));

    public static IReadOnlyList<ReadinessTarget> ForType(PermitType type)
    {
        var codes = new List<string> { "SCOPE", "WORK_ORDER", "HAZARDS", "CONTROLS", "PPE" };
        var modules = PermitPreparation.RequiredModules(type);
        if (modules.Contains(nameof(PermitModuleKind.ATMOSPHERIC_MONITORING))) codes.Add("ATMOSPHERIC_MONITORING");
        if (type == PermitType.HOT_WORK) codes.Add("FIRE_WATCH");
        if (type is PermitType.HOT_WORK or PermitType.CONFINED_SPACE) codes.Add("GAS_TESTER");
        if (type == PermitType.CONFINED_SPACE)
        {
            codes.Add("ATTENDANT");
            codes.Add("AUTHORIZED_ENTRANT");
        }

        if (type == PermitType.EXCAVATION) codes.Add("COMPETENT_PERSON");
        if (type == PermitType.LIVE_ELECTRICAL) codes.Add("QUALIFIED_ELECTRICAL_WORKER");
        return codes.Select(code => Find(code)!).ToArray();
    }
}

/// <summary>
/// Atmospheric monitoring statements already collected by the permit types.
/// These are module facts, not gas-test readings.
/// </summary>
public static class AtmosphericMonitoring
{
    public static IReadOnlyList<(string Name, string Label)> Facts(PermitType type) => type switch
    {
        PermitType.CONFINED_SPACE => [("atmospheric", "Atmospheric testing"), ("continuous", "Continuous / periodic monitoring")],
        PermitType.HOT_WORK => [("initialTest", "Initial atmosphere test"), ("retests", "Periodic atmosphere retests")],
        _ => [],
    };

    public static bool Satisfied(PermitType type, IEnumerable<(string Name, string Value)> facts) =>
        Facts(type).All(item => facts.Any(fact => fact.Name == item.Name && !string.IsNullOrWhiteSpace(fact.Value)));
}

public static class ReadinessCommands
{
    public static CommandResult Apply(
        Permit permit,
        string code,
        string? value,
        User? assignee,
        bool assigneeQualified,
        bool acknowledgeAuthorization,
        User actor,
        IReadOnlyCollection<string> roles,
        DateTimeOffset now,
        Guid? deviceId,
        IReadOnlyList<(string Name, string? Value)>? fields = null,
        IReadOnlyList<PermitModuleFact>? existingFacts = null)
    {
        if (permit.Status == PermitStatus.ACTIVE) return new CommandResult("active-correction-blocked");
        var target = ReadinessCatalog.Find(code);
        if (target is null) return new CommandResult("readiness-unknown");
        if (!PermitCapabilities.Has(roles, nameof(AppRole.REQUESTER)) && !PermitCapabilities.Has(roles, nameof(AppRole.PERMIT_AUTHORIZER)))
            return new CommandResult("capability-required");
        if (permit.Status is not (PermitStatus.PENDING_REVIEW or PermitStatus.AUTHORIZED or PermitStatus.DRAFT))
            return new CommandResult("lifecycle-conflict");
        if (permit.Status == PermitStatus.AUTHORIZED && !acknowledgeAuthorization)
            return new CommandResult("authorization-impact");

        var text = value?.Trim() ?? "";
        var atmosphereWrites = new List<PermitModuleFact>();
        var atmosphereEdits = new List<(PermitModuleFact Fact, string Text)>();
        if (target.Mode == "person")
        {
            if (assignee is null || !assignee.Enabled) return new CommandResult("assignee-required");
            if (!assigneeQualified) return new CommandResult("qualification-required");
        }
        else if (target.Code is "ATMOSPHERIC_MONITORING")
        {
            var known = AtmosphericMonitoring.Facts(permit.PermitType);
            var incoming = (fields ?? [])
                .Where(item => !string.IsNullOrWhiteSpace(item.Value))
                .GroupBy(item => item.Name?.Trim() ?? "", StringComparer.Ordinal)
                .Select(group => group.Last())
                .ToArray();
            if (known.Count == 0 || incoming.Length == 0) return new CommandResult("atmosphere-field-required");
            foreach (var field in incoming)
            {
                var name = field.Name?.Trim() ?? "";
                if (!known.Any(item => item.Name == name)) return new CommandResult("atmosphere-field-invalid");
                var statement = field.Value!.Trim();
                if (statement.Length > 500) return new CommandResult("atmosphere-value-invalid");
                var existing = existingFacts?.FirstOrDefault(item => item.ModuleKind == PermitModuleKind.ATMOSPHERIC_MONITORING && item.Name == name);
                if (existing is not null) atmosphereEdits.Add((existing, statement));
                else
                {
                    atmosphereWrites.Add(new PermitModuleFact
                    {
                        Id = Guid.NewGuid(),
                        PermitId = permit.Id,
                        ModuleKind = PermitModuleKind.ATMOSPHERIC_MONITORING,
                        Name = name,
                        Value = statement,
                    });
                }
            }
        }
        else if (string.IsNullOrWhiteSpace(text))
        {
            return new CommandResult("readiness-value-required");
        }

        var payload = PermitEventPayloads.Readiness(target.Code);
        PermitRevision? revision = null;
        PermitEvent? returned = null;
        if (permit.Status == PermitStatus.AUTHORIZED)
        {
            var correction = LifecycleCommands.ReturnForCorrection(permit, actor, roles, permit.CurrentRevision, now, deviceId);
            if (correction.Error is not null) return correction;
            revision = correction.Revision;
            returned = correction.Event;
            if (returned is not null) returned.Payload = payload;
        }

        foreach (var edit in atmosphereEdits) edit.Fact.Value = edit.Text;

        PermitHazard? hazard = null;
        PermitControlRecord? control = null;
        PermitPpe? ppe = null;
        PermitParticipant? participant = null;
        if (target.Mode == "person")
        {
            participant = new PermitParticipant
            {
                Id = Guid.NewGuid(),
                PermitId = permit.Id,
                RoleName = target.Qualification ?? target.Code,
                UserId = assignee!.Id,
                DisplayName = assignee.DisplayName,
            };
        }
        else if (target.Code is "SCOPE")
        {
            permit.JobDescription = text;
        }
        else if (target.Code is "WORK_ORDER")
        {
            permit.WorkOrder = text;
        }
        else if (target.Code is "HAZARDS")
        {
            hazard = new PermitHazard { Id = Guid.NewGuid(), PermitId = permit.Id, Label = text };
        }
        else if (target.Code is "CONTROLS")
        {
            control = new PermitControlRecord { Id = Guid.NewGuid(), PermitId = permit.Id, Label = text };
        }
        else if (target.Code is "PPE")
        {
            ppe = new PermitPpe { Id = Guid.NewGuid(), PermitId = permit.Id, Label = text };
        }

        permit.UpdatedAt = now;
        var updated = returned ?? new PermitEvent
        {
            Id = Guid.NewGuid(),
            PermitId = permit.Id,
            PermitRevision = permit.CurrentRevision,
            EventType = PermitEventType.PERMIT_UPDATED,
            OccurredAt = now,
            RecordedAt = now,
            UserId = actor.Id,
            DeviceId = deviceId,
            SyncSource = SyncSource.SERVER,
            Payload = payload,
            PermitUserCodeSnapshot = actor.PermitUserCode,
            DisplayNameSnapshot = actor.DisplayName,
            JobTitleSnapshot = actor.JobTitle,
            ActingRole = PermitCapabilities.Has(roles, nameof(AppRole.PERMIT_AUTHORIZER)) ? nameof(AppRole.PERMIT_AUTHORIZER) : nameof(AppRole.REQUESTER),
            WindowsUsernameSnapshot = actor.WindowsUsername,
        };
        return new CommandResult(null, Event: updated, Revision: revision, Hazard: hazard, Control: control, AddedPpe: ppe, Participant: participant, ModuleFacts: atmosphereWrites);
    }
}
