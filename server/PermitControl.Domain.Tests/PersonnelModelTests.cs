using PermitControl.Domain;

namespace PermitControl.Domain.Tests;

public sealed class PersonnelModelTests
{
    private const string Pin = "246810";
    private static readonly DateTimeOffset Now = new(2026, 12, 14, 15, 0, 0, TimeSpan.Zero);

    [Fact]
    public void Shift_supervisor_roster_has_eight_people_and_reports_missing_identities()
    {
        Assert.Equal(8, PlantShiftSupervisors.Roster.Count);
        Assert.Equal(
            ["Mike Distefano", "Brian Schroeder", "John Fugere", "Tommy Pantoja", "Angie Balderaz", "Myral Niemtschk", "Cody Stanfill", "Manuel Morales"],
            PlantShiftSupervisors.Roster.Select(item => item.DisplayName).ToArray());
        Assert.Equal(["Brian Schroeder", "Manuel Morales"], PlantShiftSupervisors.MissingDirectoryIdentities);
        Assert.Equal(DirectorySeed.Mike, PlantShiftSupervisors.ByCode("MIKE")!.UserId);
        Assert.Null(PlantShiftSupervisors.ByCode("BRIAN")!.UserId);
    }

    [Fact]
    public void Create_maps_shift_supervisor_participant_not_requester()
    {
        var push = Sample("MIKE", "Jordan Peck");
        Assert.Null(GeneralWorkAcceptance.Validate(push));
        var plan = GeneralWorkAcceptance.Build(push, "PTW-2026-01001", Now);
        Assert.Contains(plan.Participants, item => item.RoleName == PlantShiftSupervisors.ParticipantRole && item.DisplayName == "Mike Distefano" && item.UserId == DirectorySeed.Mike);
        Assert.DoesNotContain(plan.Participants, item => item.RoleName == "Requester");
        Assert.Contains(plan.Participants, item => item.RoleName == PlantWorkflow.CraftParticipantRole && item.DisplayName == "Jordan Peck");
    }

    [Fact]
    public void Craft_acknowledgement_records_named_receiver_and_acting_user()
    {
        var world = DirectoryWorld.Bootstrap();
        Assert.Null(world.Enroll(DirectorySeed.Bobby, Pin, Pin, Now));
        Assert.Null(world.Enroll(DirectorySeed.Cody, Pin, Pin, Now));
        var permit = world.AddPermit(PermitType.GENERAL_WORK, "Inspect", "WO-1", PermitModuleKind.CORE);
        permit.AreaId = Guid.NewGuid();
        permit.EquipmentTag = "P-1";
        world.Controls.Add(new PermitControlRecord { Id = Guid.NewGuid(), PermitId = permit.Id, Label = "Barricade" });
        world.Participants.Add(new PermitParticipant
        {
            Id = Guid.NewGuid(),
            PermitId = permit.Id,
            RoleName = PlantWorkflow.CraftParticipantRole,
            DisplayName = "Jordan Peck",
        });
        Assert.Null(world.AssignEquipmentOwner(permit.Id, DirectorySeed.Cody, DirectorySeed.Bobby, Now));
        Assert.Null(world.AcknowledgeEquipment(permit.Id, DirectorySeed.Cody, Pin, 1, Now));
        Assert.Equal("signature-required", world.Accept(permit.Id, DirectorySeed.Bobby, Pin, 1, Now.AddMinutes(1)));
        var actor = world.Users.First(item => item.Id == DirectorySeed.Bobby);
        var result = PlantWorkflow.RecordManualSignOff(
            permit,
            actor,
            world.Credentials.First(item => item.UserId == actor.Id),
            world.RolesOf(actor.Id),
            world.Participants.Where(item => item.PermitId == permit.Id).ToList(),
            world.Approvals.Where(item => item.PermitId == permit.Id).ToList(),
            "CRAFT_RECEIVER",
            new SignOffConfirmation(null, SignOffConfirmationMethod.IN_PERSON_SIGNATURE, Guid.NewGuid(), false, true, "12,40 18,44", null),
            1,
            Now.AddMinutes(1),
            Argon2PinHasher.Interactive,
            null);
        Assert.Null(result.Error);
        Assert.Equal("Jordan Peck", result.Approval!.DisplayNameSnapshot);
        Assert.Null(result.Approval.UserId);
        Assert.Equal(PlantWorkflow.CraftParticipantRole, result.Approval.JobTitleSnapshot);
        Assert.Equal(nameof(SignOffConfirmationMethod.IN_PERSON_SIGNATURE), result.Approval.ConfirmationMethod);
        Assert.Equal(DirectorySeed.Bobby, result.Signature!.FacilitatingUserId);
        Assert.Null(result.Signature.SignerUserId);
    }

    [Fact]
    public void Pdf_prefers_shift_supervisor_and_craft_labels()
    {
        var source = new AuthoritativeGeneralWork
        {
            Permit = new Permit
            {
                Id = Guid.NewGuid(),
                PermitNumber = "PTW-2026-01002",
                PermitType = PermitType.GENERAL_WORK,
                Status = PermitStatus.ACTIVE,
                CurrentRevision = 1,
                JobDescription = "Work",
                WorkOrder = "WO-1",
            },
            Participants =
            [
                new PermitParticipant { RoleName = PlantShiftSupervisors.ParticipantRole, DisplayName = "Mike Distefano", UserId = DirectorySeed.Mike },
                new PermitParticipant { RoleName = PlantWorkflow.CraftParticipantRole, DisplayName = "Jordan Peck" },
                new PermitParticipant { RoleName = PlantWorkflow.PermitAuthorizerRole, DisplayName = "Bobby Fitzgerald", UserId = DirectorySeed.Bobby },
            ],
            Approvals =
            [
                new PermitApproval
                {
                    Decision = "ISSUED",
                    DisplayNameSnapshot = "Bobby Fitzgerald",
                    ActingRole = "PERMIT_AUTHORIZER",
                    PermitRevision = 1,
                    DecidedAt = Now,
                },
            ],
        };
        var document = GeneralWorkDocuments.Compose(source, Guid.NewGuid(), Now);
        Assert.Contains(document.Presentation.People, person => person.Role == "SHIFT SUPERVISOR");
        Assert.Contains(document.Presentation.People, person => person.Role == "CRAFT / PERMIT RECEIVER");
        Assert.Contains(document.Presentation.People, person => person.Role == "PERMIT AUTHORIZER");
        Assert.DoesNotContain(document.Presentation.People, person => person.Role == "REQUESTED BY");
    }

    [Fact]
    public void Historical_requester_participant_still_prints()
    {
        var source = new AuthoritativeGeneralWork
        {
            Permit = new Permit
            {
                Id = Guid.NewGuid(),
                PermitNumber = "PTW-2026-01003",
                PermitType = PermitType.GENERAL_WORK,
                Status = PermitStatus.CLOSED,
                CurrentRevision = 1,
                JobDescription = "Legacy",
                WorkOrder = "WO-9",
            },
            Participants =
            [
                new PermitParticipant { RoleName = "Requester", DisplayName = "Elena Voss" },
            ],
        };
        var document = GeneralWorkDocuments.Compose(source, Guid.NewGuid(), Now);
        Assert.Contains(document.Presentation.People, person => person.Role == "REQUESTED BY");
    }

    private static GeneralWorkPush Sample(string supervisorCode, string craft) => new()
    {
        EventId = Guid.Parse("aaaaaaaa-aaaa-4aaa-8aaa-aaaaaaaaaaaa"),
        PermitId = Guid.Parse("bbbbbbbb-bbbb-4bbb-8bbb-bbbbbbbbbbbb"),
        Revision = 1,
        EventType = nameof(PermitEventType.PERMIT_CREATED),
        OccurredAt = Now,
        Body = new GeneralWorkBody
        {
            PermitType = "GENERAL_WORK",
            AreaId = Guid.Parse("cccccccc-cccc-4ccc-8ccc-cccccccccccc"),
            AreaName = "Unit 2",
            WorkOrder = "WO-1",
            JobDescription = "Inspect",
            CompanyType = "CONTRACTOR",
            CompanyName = "Gulf",
            Requester = PlantShiftSupervisors.ByCode(supervisorCode)!.DisplayName,
            Craft = craft,
            Hazards = ["mechanical"],
            Controls = ["barricade"],
            Ppe = ["hard hat"],
            ModuleFacts =
            [
                new ModuleFactInput { Module = "CORE", Name = "shiftSupervisorCode", Value = supervisorCode },
            ],
        },
    };
}
