using PermitControl.Domain;

namespace PermitControl.Domain.Tests;

public sealed class Phase4ASignOffTests
{
    private const string Pin = "246810";
    private static readonly DateTimeOffset Now = new(2026, 12, 11, 15, 0, 0, TimeSpan.Zero);

    [Fact]
    public void Explicit_session_confirmation_allowed_only_when_policy_disabled()
    {
        Assert.False(SignOffAssurance.ConfirmationAllowed(
            SignOffConfirmationMethod.EXPLICIT_SESSION_CONFIRMATION,
            requirePinPolicy: true,
            pinInfrastructureAvailable: true));
        Assert.True(SignOffAssurance.ConfirmationAllowed(
            SignOffConfirmationMethod.EXPLICIT_SESSION_CONFIRMATION,
            requirePinPolicy: false,
            pinInfrastructureAvailable: true));
        Assert.True(SignOffAssurance.ConfirmationAllowed(
            SignOffConfirmationMethod.PIN,
            requirePinPolicy: true,
            pinInfrastructureAvailable: true));
    }

    [Fact]
    public void Actor_may_only_sign_as_session_user()
    {
        var a = Guid.NewGuid();
        var b = Guid.NewGuid();
        Assert.True(SignOffAssurance.ActorMaySign(a, a));
        Assert.False(SignOffAssurance.ActorMaySign(a, b));
        Assert.False(SignOffAssurance.ActorMaySign(Guid.Empty, a));
    }

    [Fact]
    public void Authorizer_capability_required_for_issue()
    {
        var world = Ready();
        Assert.Null(world.Enroll(DirectorySeed.Cody, Pin, Pin, Now));
        world.Membership.RemoveAll(item => item.UserId == DirectorySeed.Cody && item.RoleId == DirectorySeed.PermitAuthorizer);
        var permit = Prepared(world);
        Assert.Null(world.AssignEquipmentOwner(permit.Id, DirectorySeed.Cody, DirectorySeed.Bobby, Now));
        Assert.Null(world.AcknowledgeEquipment(permit.Id, DirectorySeed.Cody, Pin, 1, Now));
        Assert.Null(world.Accept(permit.Id, DirectorySeed.Bobby, Pin, 1, Now.AddMinutes(1)));
        Assert.Equal("capability-required", world.Issue(permit.Id, DirectorySeed.Cody, Pin, 1, Now.AddMinutes(2)));
        Assert.Null(world.Issue(permit.Id, DirectorySeed.Bobby, Pin, 1, Now.AddMinutes(2)));
        Assert.Equal(PermitStatus.ACTIVE, permit.Status);
        Assert.Equal("WORK AUTHORIZED", PermitDocumentStatus.Describe(permit.Status).Authority);
    }

    [Fact]
    public void Receiver_cannot_accept_before_equipment_owner()
    {
        var world = Ready();
        Assert.Null(world.Enroll(DirectorySeed.Cody, Pin, Pin, Now));
        var permit = Prepared(world);
        Assert.Null(world.AssignEquipmentOwner(permit.Id, DirectorySeed.Cody, DirectorySeed.Bobby, Now));
        Assert.Equal("equipment-owner-signoff-required", world.Accept(permit.Id, DirectorySeed.Bobby, Pin, 1, Now));
        Assert.Null(world.AcknowledgeEquipment(permit.Id, DirectorySeed.Cody, Pin, 1, Now));
        Assert.Null(world.Accept(permit.Id, DirectorySeed.Bobby, Pin, 1, Now.AddMinutes(1)));
    }

    [Fact]
    public void Non_owner_cannot_acknowledge_equipment()
    {
        var world = Ready();
        Assert.Null(world.Enroll(DirectorySeed.Cody, Pin, Pin, Now));
        var permit = Prepared(world);
        Assert.Null(world.AssignEquipmentOwner(permit.Id, DirectorySeed.Cody, DirectorySeed.Bobby, Now));
        Assert.Equal("equipment-owner-required", world.AcknowledgeEquipment(permit.Id, DirectorySeed.Bobby, Pin, 1, Now));
    }

    [Fact]
    public void Missing_ppe_blocks_issuance()
    {
        var world = Ready();
        Assert.Null(world.Enroll(DirectorySeed.Cody, Pin, Pin, Now));
        var permit = PreparedWithoutPpe(world);
        Assert.Null(world.AssignEquipmentOwner(permit.Id, DirectorySeed.Cody, DirectorySeed.Bobby, Now));
        Assert.Null(world.AcknowledgeEquipment(permit.Id, DirectorySeed.Cody, Pin, 1, Now));
        Assert.Null(world.Accept(permit.Id, DirectorySeed.Bobby, Pin, 1, Now.AddMinutes(1)));
        Assert.Equal("permit-not-ready", world.Issue(permit.Id, DirectorySeed.Bobby, Pin, 1, Now.AddMinutes(2)));
        Assert.Equal(PermitStatus.DRAFT, permit.Status);
    }

    [Fact]
    public void Hot_work_requires_fire_watch_acknowledgement()
    {
        var world = Ready();
        Assert.Null(world.Enroll(DirectorySeed.Cody, Pin, Pin, Now));
        var permit = Prepared(world, PermitType.HOT_WORK, PermitModuleKind.HOT_WORK, PermitModuleKind.FIRE_WATCH);
        Assert.Null(world.AssignEquipmentOwner(permit.Id, DirectorySeed.Cody, DirectorySeed.Bobby, Now));
        Assert.Null(world.AcknowledgeEquipment(permit.Id, DirectorySeed.Cody, Pin, 1, Now));
        Assert.Null(world.Accept(permit.Id, DirectorySeed.Bobby, Pin, 1, Now.AddMinutes(1)));
        var gaps = PlantWorkflow.MissingForIssue(
            permit,
            "Unit 1",
            1,
            1,
            1,
            true,
            world.Approvals.Where(item => item.PermitId == permit.Id).ToList(),
            [PermitModuleKind.HOT_WORK, PermitModuleKind.FIRE_WATCH],
            []);
        Assert.Contains("Fire Watch acknowledgement", gaps);
        Assert.Contains("Specialty qualifications", gaps);
    }

    [Fact]
    public void Explicit_confirmation_records_method_on_approval()
    {
        var world = Ready();
        Assert.Null(world.Enroll(DirectorySeed.Cody, Pin, Pin, Now));
        var permit = Prepared(world);
        Assert.Null(world.AssignEquipmentOwner(permit.Id, DirectorySeed.Cody, DirectorySeed.Bobby, Now));
        var confirmation = new SignOffConfirmation(
            null,
            SignOffConfirmationMethod.EXPLICIT_SESSION_CONFIRMATION,
            Guid.NewGuid(),
            RequirePinPolicy: false);
        var result = PlantWorkflow.AcknowledgeEquipment(
            permit,
            world.Users.First(item => item.Id == DirectorySeed.Cody),
            world.Credentials.First(item => item.UserId == DirectorySeed.Cody),
            world.RolesOf(DirectorySeed.Cody),
            world.Participants.Where(item => item.PermitId == permit.Id).ToList(),
            confirmation,
            1,
            Now,
            Argon2PinHasher.Interactive,
            null);
        Assert.Null(result.Error);
        Assert.NotNull(result.Approval);
        Assert.Equal(nameof(SignOffConfirmationMethod.EXPLICIT_SESSION_CONFIRMATION), result.Approval!.ConfirmationMethod);
        Assert.Equal(confirmation.SessionId, result.Approval.SessionId);
    }

    [Fact]
    public void Issue_from_draft_does_not_require_pending_review()
    {
        var world = Ready();
        Assert.Null(world.Enroll(DirectorySeed.Cody, Pin, Pin, Now));
        var permit = Prepared(world);
        Assert.Equal(PermitStatus.DRAFT, permit.Status);
        Assert.Null(world.AssignEquipmentOwner(permit.Id, DirectorySeed.Cody, DirectorySeed.Bobby, Now));
        Assert.Null(world.AcknowledgeEquipment(permit.Id, DirectorySeed.Cody, Pin, 1, Now));
        Assert.Null(world.Accept(permit.Id, DirectorySeed.Bobby, Pin, 1, Now.AddMinutes(1)));
        Assert.Null(world.Issue(permit.Id, DirectorySeed.Bobby, Pin, 1, Now.AddMinutes(2)));
        Assert.Equal(PermitStatus.ACTIVE, permit.Status);
        Assert.DoesNotContain(world.Events, item => item.PermitId == permit.Id && item.EventType == PermitEventType.PERMIT_SUBMITTED);
        Assert.Contains(world.Events, item => item.PermitId == permit.Id && item.EventType == PermitEventType.PERMIT_ISSUED);
    }

    [Fact]
    public void Pdf_people_prefer_issued_over_authorized()
    {
        var source = new AuthoritativeGeneralWork
        {
            Permit = new Permit
            {
                Id = Guid.NewGuid(),
                PermitNumber = "PTW-2026-00142",
                PermitType = PermitType.GENERAL_WORK,
                Status = PermitStatus.ACTIVE,
                CurrentRevision = 1,
                JobDescription = "Work",
                WorkOrder = "WO-1",
                ActivatedAt = Now,
            },
            Approvals =
            [
                new PermitApproval
                {
                    Decision = "ISSUED",
                    DisplayNameSnapshot = "Bobby Fitzgerald",
                    PermitUserCodeSnapshot = "0001",
                    ActingRole = "PERMIT_AUTHORIZER",
                    DecidedAt = Now,
                    PermitRevision = 1,
                },
                new PermitApproval
                {
                    Decision = "EQUIPMENT_READY",
                    DisplayNameSnapshot = "Jamie Smith",
                    DecidedAt = Now,
                    PermitRevision = 1,
                },
                new PermitApproval
                {
                    Decision = "ACCEPTED",
                    DisplayNameSnapshot = "Alex Jones",
                    DecidedAt = Now,
                    PermitRevision = 1,
                },
            ],
            Participants = [],
            Hazards = [],
            Controls = [],
            Ppe = [],
            Modules = [],
            ModuleFacts = [],
        };
        var document = GeneralWorkDocuments.Compose(source, Guid.NewGuid(), Now);
        Assert.True(document.Contains("PERMIT AUTHORIZER"));
        Assert.True(document.Contains("Bobby Fitzgerald"));
        Assert.True(document.Contains("EQUIPMENT OWNER"));
        Assert.True(document.Contains("Jamie Smith"));
        Assert.True(document.Contains("Alex Jones"));
        Assert.Equal("WORK AUTHORIZED", PermitDocumentStatus.Describe(PermitStatus.ACTIVE).Authority);
    }

    private static DirectoryWorld Ready()
    {
        var world = DirectoryWorld.Bootstrap();
        Assert.Null(world.Enroll(DirectorySeed.Bobby, Pin, Pin, Now));
        return world;
    }

    private static Permit Prepared(
        DirectoryWorld world,
        PermitType type = PermitType.GENERAL_WORK,
        params PermitModuleKind[] modules)
    {
        var kinds = modules.Length == 0 ? new[] { PermitModuleKind.CORE } : modules;
        var permit = world.AddPermit(type, "Inspect the pump", "WO-42", kinds);
        permit.CreatedBy = DirectorySeed.Bobby;
        permit.AreaId = Guid.NewGuid();
        permit.EquipmentTag = "P-210";
        world.Controls.Add(new PermitControlRecord { Id = Guid.NewGuid(), PermitId = permit.Id, Label = "Barricade" });
        world.Ppe.Add(new PermitPpe { Id = Guid.NewGuid(), PermitId = permit.Id, Label = "Hard hat" });
        world.Hazards.Add(new PermitHazard { Id = Guid.NewGuid(), PermitId = permit.Id, Label = "Line break" });
        return permit;
    }

    private static Permit PreparedWithoutPpe(DirectoryWorld world)
    {
        var permit = Prepared(world);
        world.Ppe.RemoveAll(item => item.PermitId == permit.Id);
        return permit;
    }
}
