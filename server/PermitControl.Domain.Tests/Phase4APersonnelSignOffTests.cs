using PermitControl.Domain;

namespace PermitControl.Domain.Tests;

public sealed class Phase4APersonnelSignOffTests
{
    private const string Pin = "246810";
    private const string Stroke = "12,40 18,44 30,50";
    private static readonly DateTimeOffset Now = new(2026, 12, 14, 16, 0, 0, TimeSpan.Zero);

    [Fact]
    public void Shift_supervisor_sign_off_is_required_when_that_person_is_on_the_permit()
    {
        var world = Ready();
        var permit = Prepared(world);
        var participants = new List<PermitParticipant>
        {
            new()
            {
                Id = Guid.NewGuid(),
                PermitId = permit.Id,
                RoleName = PlantWorkflow.ShiftSupervisorParticipantRole,
                DisplayName = "Mike Distefano",
            },
        };
        var gaps = PlantWorkflow.MissingForIssue(permit, "Unit 1", 1, 1, 1, true, [], [PermitModuleKind.CORE], [], null, participants);
        Assert.Contains("Shift Supervisor", gaps);
    }

    [Fact]
    public void Typed_craft_name_is_not_a_signature()
    {
        var (permit, actor, credential, roles, participants, approvals) = CraftPermit();
        var typedName = new SignOffConfirmation(null, SignOffConfirmationMethod.EXPLICIT_SESSION_CONFIRMATION, Guid.NewGuid(), false);
        var result = PlantWorkflow.RecordManualSignOff(
            permit, actor, credential, roles, participants, approvals, "CRAFT_RECEIVER", typedName, 1, Now, Argon2PinHasher.Interactive, null);
        Assert.Equal("signature-required", result.Error);
        Assert.NotEqual(PermitStatus.ACTIVE, permit.Status);
    }

    [Fact]
    public void In_person_craft_signature_is_stored_for_the_named_person_and_revision()
    {
        var (permit, actor, credential, roles, participants, approvals) = CraftPermit();
        var result = PlantWorkflow.RecordManualSignOff(
            permit, actor, credential, roles, participants, approvals, "CRAFT_RECEIVER", InPerson(null), 1, Now, Argon2PinHasher.Interactive, null);
        Assert.Null(result.Error);
        Assert.NotNull(result.Signature);
        Assert.NotNull(result.SignatureArtifact);
        Assert.Equal(permit.Id, result.Signature!.PermitId);
        Assert.Equal(permit.CurrentRevision, result.Signature.PermitRevision);
        Assert.Equal("Joe Smith", result.Signature.PrintedName);
        Assert.Null(result.Signature.SignerUserId);
        Assert.Equal(actor.Id, result.Signature.FacilitatingUserId);
        Assert.Equal(nameof(SignOffConfirmationMethod.IN_PERSON_SIGNATURE), result.Signature.ConfirmationMethod);
        Assert.Equal(Stroke, result.SignatureArtifact!.StrokeData);
        Assert.Null(result.Approval!.UserId);
        Assert.True(string.IsNullOrEmpty(result.Event!.Payload));
        Assert.DoesNotContain("Joe Smith", result.Event.Payload ?? "");
        Assert.NotEqual(PermitStatus.ACTIVE, permit.Status);
    }

    [Fact]
    public void Equipment_owner_and_specialty_personnel_can_sign_in_person_when_named()
    {
        var world = Ready();
        Assert.Null(world.Enroll(DirectorySeed.Cody, Pin, Pin, Now));
        var permit = Prepared(world);
        Assert.Null(world.AssignEquipmentOwner(permit.Id, DirectorySeed.Cody, DirectorySeed.Bobby, Now));
        world.Participants.Add(new PermitParticipant
        {
            Id = Guid.NewGuid(),
            PermitId = permit.Id,
            RoleName = nameof(QualificationType.FIRE_WATCH),
            DisplayName = "Pat Lee",
        });
        var actor = world.Users.First(item => item.Id == DirectorySeed.Bobby);
        var participants = world.Participants.Where(item => item.PermitId == permit.Id).ToList();
        var owner = PlantWorkflow.RecordManualSignOff(
            permit, actor, world.Credentials.First(item => item.UserId == actor.Id), world.RolesOf(actor.Id),
            participants, [], PlantWorkflow.EquipmentOwnerRole, InPerson(null), 1, Now, Argon2PinHasher.Interactive, null);
        Assert.Null(owner.Error);
        Assert.Equal(PlantWorkflow.EquipmentReady, owner.Approval!.Decision);
        Assert.Null(owner.Signature!.SignerUserId);

        var specialty = PlantWorkflow.RecordManualSignOff(
            permit, actor, world.Credentials.First(item => item.UserId == actor.Id), world.RolesOf(actor.Id),
            participants, [], nameof(QualificationType.FIRE_WATCH), InPerson(null), 1, Now, Argon2PinHasher.Interactive, null);
        Assert.Null(specialty.Error);
        Assert.Equal("FIRE_WATCH_ACKNOWLEDGED", specialty.Approval!.Decision);
        Assert.Equal("Pat Lee", specialty.Signature!.PrintedName);
    }

    [Fact]
    public void Informational_fields_do_not_require_signatures()
    {
        Assert.False(PersonnelSignOffs.InformationalFieldRequiresSignature("company"));
        Assert.False(PersonnelSignOffs.InformationalFieldRequiresSignature("department"));
        Assert.False(PersonnelSignOffs.InformationalFieldRequiresSignature("departmentCode"));
    }

    [Fact]
    public void Material_change_invalidates_current_revision_sign_offs_and_keeps_the_rows()
    {
        var approval = new PermitApproval
        {
            Id = Guid.NewGuid(),
            Decision = "ACCEPTED",
            PermitRevision = 1,
            DisplayNameSnapshot = "Joe Smith",
        };
        var signature = new PermitSignature
        {
            Id = Guid.NewGuid(),
            PermitId = Guid.NewGuid(),
            PermitRevision = 1,
            Role = PlantWorkflow.CraftParticipantRole,
            PrintedName = "Joe Smith",
            SignedAt = Now,
        };
        var older = new PermitSignature
        {
            Id = Guid.NewGuid(),
            PermitRevision = 0,
            PrintedName = "Historical",
            SignedAt = Now.AddDays(-1),
        };
        Assert.True(PersonnelSignOffs.InvalidateCurrentRevision([approval], [signature, older], 1, Now) >= 2);
        Assert.Equal(Now, approval.InvalidatedAt);
        Assert.Equal(Now, signature.InvalidatedAt);
        Assert.Null(older.InvalidatedAt);

        var world = Ready();
        var permit = Prepared(world);
        var gaps = PlantWorkflow.MissingForIssue(permit, "Unit 1", 1, 1, 1, true, [approval], [PermitModuleKind.CORE], []);
        Assert.Contains("Permit Receiver", gaps);
    }

    [Fact]
    public void Missing_sign_off_blocks_issue_and_the_authorizer_signs_last()
    {
        var (permit, actor, credential, roles, participants, approvals) = CraftPermit();
        var blocked = PlantWorkflow.Issue(
            permit, actor, credential, roles, approvals, [PermitModuleKind.CORE], [], "Unit 1", 1, 1, 1, true,
            SessionConfirmation(), 1, Now, Argon2PinHasher.Interactive, null);
        Assert.Equal("permit-receiver-signoff-required", blocked.Error);
        Assert.Equal(PermitStatus.DRAFT, permit.Status);

        var signed = PlantWorkflow.RecordManualSignOff(
            permit, actor, credential, roles, participants, approvals, "CRAFT_RECEIVER", InPerson(null), 1, Now, Argon2PinHasher.Interactive, null);
        Assert.Null(signed.Error);
        approvals.Add(signed.Approval!);
        var issued = PlantWorkflow.Issue(
            permit, actor, credential, roles, approvals, [PermitModuleKind.CORE], [], "Unit 1", 1, 1, 1, true,
            SessionConfirmation(), 1, Now.AddMinutes(1), Argon2PinHasher.Interactive, null);
        Assert.Null(issued.Error);
        Assert.Equal(PermitStatus.ACTIVE, permit.Status);
        Assert.Equal("WORK AUTHORIZED", PermitDocumentStatus.Describe(permit.Status).Authority);
        Assert.Equal(PermitEventType.PERMIT_ISSUED, issued.Event!.EventType);
        Assert.NotEqual(PermitEventType.PERMIT_SUBMITTED, issued.Event.EventType);
    }

    [Fact]
    public void Server_rejects_a_forged_signer_identity()
    {
        var (permit, actor, credential, roles, participants, approvals) = CraftPermit();
        var forged = PlantWorkflow.RecordManualSignOff(
            permit, actor, credential, roles, participants, approvals, "CRAFT_RECEIVER",
            InPerson(DirectorySeed.Cody), 1, Now, Argon2PinHasher.Interactive, null);
        Assert.Equal("signer-mismatch", forged.Error);

        var facilitator = PlantWorkflow.RecordManualSignOff(
            permit, actor, credential, roles, participants, approvals, "CRAFT_RECEIVER",
            InPerson(actor.Id), 1, Now, Argon2PinHasher.Interactive, null);
        Assert.Equal("facilitator-is-not-the-signer", facilitator.Error);
    }

    [Fact]
    public void Pdf_shows_the_current_revision_sign_off_without_technical_ids()
    {
        var permitId = Guid.NewGuid();
        var sessionId = Guid.NewGuid();
        var source = new AuthoritativeGeneralWork
        {
            Permit = new Permit
            {
                Id = permitId,
                PermitNumber = "PTW-2026-00142",
                PermitType = PermitType.GENERAL_WORK,
                Status = PermitStatus.ACTIVE,
                CurrentRevision = 2,
                JobDescription = "Work",
                WorkOrder = "WO-1",
                ActivatedAt = Now,
            },
            Approvals =
            [
                new PermitApproval
                {
                    Decision = "ACCEPTED",
                    DisplayNameSnapshot = "Joe Smith",
                    JobTitleSnapshot = "Craft / Permit Receiver",
                    ConfirmationMethod = nameof(SignOffConfirmationMethod.IN_PERSON_SIGNATURE),
                    DecidedAt = Now,
                    PermitRevision = 2,
                    SessionId = sessionId,
                },
                new PermitApproval
                {
                    Decision = "ACCEPTED",
                    DisplayNameSnapshot = "Old Receiver",
                    DecidedAt = Now.AddDays(-1),
                    PermitRevision = 1,
                },
                new PermitApproval
                {
                    Decision = "ISSUED",
                    DisplayNameSnapshot = "Bobby Fitzgerald",
                    PermitUserCodeSnapshot = "0001",
                    ActingRole = "PERMIT_AUTHORIZER",
                    DecidedAt = Now,
                    PermitRevision = 2,
                },
            ],
            Participants =
            [
                new PermitParticipant { RoleName = PlantWorkflow.CraftParticipantRole, DisplayName = "Joe Smith" },
            ],
        };
        var document = GeneralWorkDocuments.Compose(source, Guid.NewGuid(), Now);
        var craft = document.Presentation.People.Single(item => item.Role == "CRAFT / PERMIT RECEIVER");
        Assert.Contains(craft.Lines, line => line.Contains("Joe Smith", StringComparison.Ordinal));
        Assert.Contains(craft.Lines, line => line.Contains("In-person signature", StringComparison.Ordinal));
        Assert.Contains(craft.Lines, line => line.Contains("2026", StringComparison.Ordinal));
        Assert.DoesNotContain(craft.Lines, line => line.Contains("Old Receiver", StringComparison.Ordinal));
        Assert.DoesNotContain(craft.Lines, line => line.Contains(permitId.ToString(), StringComparison.Ordinal));
        Assert.DoesNotContain(craft.Lines, line => line.Contains(sessionId.ToString(), StringComparison.Ordinal));
        Assert.True(SignOffAssurance.ConfirmationAllowed(SignOffConfirmationMethod.IN_PERSON_SIGNATURE, false, true));
        Assert.True(SignOffAssurance.ConfirmationAllowed(SignOffConfirmationMethod.EXPLICIT_SESSION_CONFIRMATION, false, true));
    }

    private static SignOffConfirmation InPerson(Guid? claimed) =>
        new(null, SignOffConfirmationMethod.IN_PERSON_SIGNATURE, Guid.NewGuid(), false, true, Stroke, claimed);

    private static SignOffConfirmation SessionConfirmation() =>
        new(null, SignOffConfirmationMethod.EXPLICIT_SESSION_CONFIRMATION, Guid.NewGuid(), false);

    private static (Permit Permit, User Actor, UserCredential Credential, IReadOnlyList<string> Roles, List<PermitParticipant> Participants, List<PermitApproval> Approvals) CraftPermit()
    {
        var world = Ready();
        Assert.Null(world.Enroll(DirectorySeed.Cody, Pin, Pin, Now));
        var permit = Prepared(world);
        Assert.Null(world.AssignEquipmentOwner(permit.Id, DirectorySeed.Cody, DirectorySeed.Bobby, Now));
        Assert.Null(world.AcknowledgeEquipment(permit.Id, DirectorySeed.Cody, Pin, 1, Now));
        world.Participants.Add(new PermitParticipant
        {
            Id = Guid.NewGuid(),
            PermitId = permit.Id,
            RoleName = PlantWorkflow.CraftParticipantRole,
            DisplayName = "Joe Smith",
        });
        var actor = world.Users.First(item => item.Id == DirectorySeed.Bobby);
        return (
            permit,
            actor,
            world.Credentials.First(item => item.UserId == actor.Id),
            world.RolesOf(actor.Id),
            world.Participants.Where(item => item.PermitId == permit.Id).ToList(),
            world.Approvals.Where(item => item.PermitId == permit.Id).ToList());
    }

    private static DirectoryWorld Ready()
    {
        var world = DirectoryWorld.Bootstrap();
        Assert.Null(world.Enroll(DirectorySeed.Bobby, Pin, Pin, Now));
        return world;
    }

    private static Permit Prepared(DirectoryWorld world)
    {
        var permit = world.AddPermit(PermitType.GENERAL_WORK, "Inspect the pump", "WO-42", [PermitModuleKind.CORE]);
        permit.CreatedBy = DirectorySeed.Bobby;
        permit.AreaId = Guid.NewGuid();
        permit.EquipmentTag = "P-210";
        world.Controls.Add(new PermitControlRecord { Id = Guid.NewGuid(), PermitId = permit.Id, Label = "Barricade" });
        world.Ppe.Add(new PermitPpe { Id = Guid.NewGuid(), PermitId = permit.Id, Label = "Hard hat" });
        world.Hazards.Add(new PermitHazard { Id = Guid.NewGuid(), PermitId = permit.Id, Label = "Line break" });
        return permit;
    }
}
