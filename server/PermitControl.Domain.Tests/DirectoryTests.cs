using System.Reflection;
using System.Text.Json;
using PermitControl.Application;
using PermitControl.Domain;
using PermitControl.Infrastructure.Documents;

namespace PermitControl.Domain.Tests;

public sealed class DirectoryTests
{
    private static readonly DateTimeOffset Now = new(2026, 10, 23, 12, 0, 0, TimeSpan.Zero);
    private const string Pin = "135790";
    private const string Next = "246801";
    private const string Third = "102938";
    private const string Fourth = "564738";
    private const string Fifth = "908172";

    [Fact]
    public void Bootstrap_assigns_stable_codes_and_roles()
    {
        var world = DirectoryWorld.Bootstrap();
        var bobby = world.Users.Single(user => user.Id == DirectorySeed.Bobby);
        Assert.Equal("PCU-0001", bobby.PermitUserCode);
        Assert.Equal("Bobby Fitzgerald", bobby.DisplayName);
        Assert.Equal(nameof(AppRole.SUPER_ADMIN), Assert.Single(world.RolesOf(bobby.Id)));
        Assert.True(PermitCapabilities.Has(world.RolesOf(bobby.Id), nameof(AppRole.PERMIT_AUTHORIZER)));
        Assert.True(PermitCapabilities.Has(world.RolesOf(bobby.Id), nameof(AppRole.CRAFT_RECEIVER)));
        Assert.Equal("PCU-0002", world.Users.Single(user => user.Id == DirectorySeed.Patrick).PermitUserCode);
        foreach (var id in new[] { DirectorySeed.Patrick, DirectorySeed.Mike, DirectorySeed.Tommy, DirectorySeed.John })
        {
            var roles = world.RolesOf(id);
            Assert.Contains(nameof(AppRole.REQUESTER), roles);
            Assert.Contains(nameof(AppRole.PERMIT_AUTHORIZER), roles);
            Assert.Contains(nameof(AppRole.SHIFT_SUPERVISOR), roles);
        }

        foreach (var id in new[] { DirectorySeed.Cody, DirectorySeed.Myral, DirectorySeed.Angie })
        {
            var roles = world.RolesOf(id);
            Assert.Contains(nameof(AppRole.REQUESTER), roles);
            Assert.Contains(nameof(AppRole.PERMIT_AUTHORIZER), roles);
            Assert.DoesNotContain(nameof(AppRole.SHIFT_SUPERVISOR), roles);
        }

        Assert.Equal(8, world.Users.Select(user => user.PermitUserCode).Distinct().Count());
        Assert.All(world.Users, user => Assert.NotEqual(Guid.Empty, user.Id));
        Assert.All(world.Credentials, credential => Assert.Null(credential.PinHash));
        Assert.Contains("ON CONFLICT (\"Id\")", UserCodes.AllocateSql, StringComparison.Ordinal);
        Assert.Contains("RETURNING \"LastValue\"", UserCodes.AllocateSql, StringComparison.Ordinal);
    }

    [Fact]
    public void Windows_match_is_normalized_and_display_name_is_not_identity()
    {
        var world = DirectoryWorld.Bootstrap();
        var (error, token) = world.OpenWindows("lcy", "Bobby.Fitzgerald", Now);
        Assert.Null(error);
        Assert.Equal(DirectorySeed.Bobby, world.FindSession(token, Now)!.Id);
        var (domainError, domainToken) = world.OpenWindows(null, @"LCY\bobby.fitzgerald", Now);
        Assert.Null(domainError);
        Assert.Equal(DirectorySeed.Bobby, world.FindSession(domainToken, Now)!.Id);
        Assert.Equal("select-user", world.OpenWindows(null, "Bobby Fitzgerald", Now).Error);
        world.Users.Add(new User
        {
            Id = Guid.NewGuid(),
            PermitUserCode = "PCU-0099",
            Username = "plant\\shared",
            DisplayName = "Shared",
            Email = "shared@permit-control.local",
            WindowsDomain = "plant",
            WindowsUsername = "bobby.fitzgerald",
            Enabled = true,
            CreatedAt = Now,
        });
        Assert.Equal("select-user", world.OpenWindows(null, "bobby.fitzgerald", Now).Error);
    }

    [Fact]
    public void Job_title_and_personnel_code_do_not_grant_authority_or_rewrite_history()
    {
        var world = Ready();
        var permit = world.AddPermit(PermitType.GENERAL_WORK, "Gauge", "WO-1", PermitModuleKind.CORE);
        Assert.Null(world.Submit(permit.Id, DirectorySeed.Patrick, Now));
        Assert.Null(world.Authorize(permit.Id, DirectorySeed.Mike, Pin, 1, Now.AddMinutes(5)));
        var approval = world.Approvals.Single(item => item.Decision == "AUTHORIZED");
        Assert.Equal(nameof(AppRole.PERMIT_AUTHORIZER), approval.ActingRole);
        Assert.Equal("PCU-0003", approval.PermitUserCodeSnapshot);
        Assert.Equal("Mike Distefano", approval.DisplayNameSnapshot);
        var edits = world.Users.Single(user => user.Id == DirectorySeed.Cody);
        edits.JobTitle = "Shift Supervisor";
        edits.Department = "Finishing";
        edits.PersonnelReference = "5201";
        edits.PersonnelCode = "SS";
        edits.WindowsUsername = "cody.stanfill";
        Assert.Null(world.EditProfile(DirectorySeed.Bobby, DirectorySeed.Cody, edits));
        var cody = world.Users.Single(user => user.Id == DirectorySeed.Cody);
        Assert.Equal("PCU-0006", cody.PermitUserCode);
        Assert.Equal("Shift Supervisor", cody.JobTitle);
        Assert.DoesNotContain(nameof(AppRole.SHIFT_SUPERVISOR), world.RolesOf(cody.Id));
        Assert.Equal("Mike Distefano", approval.DisplayNameSnapshot);
        Assert.Equal("Shift Supervisor", world.Users.Single(user => user.Id == DirectorySeed.Mike).JobTitle);
    }

    [Fact]
    public void Pin_enrollment_change_history_age_and_lockout_are_enforced()
    {
        var world = DirectoryWorld.Bootstrap();
        Assert.Equal("pin-format-invalid", world.Enroll(DirectorySeed.Bobby, "12ab56", "12ab56", Now));
        Assert.Equal("pin-too-weak", world.Enroll(DirectorySeed.Bobby, "123456", "123456", Now));
        Assert.Null(world.Enroll(DirectorySeed.Bobby, Pin, Pin, Now));
        var credential = world.Credentials.Single(item => item.UserId == DirectorySeed.Bobby);
        Assert.Equal(PinCredentialState.ACTIVE, credential.State);
        Assert.NotNull(credential.PinChangedAt);
        Assert.StartsWith("$argon2id$", credential.PinHash, StringComparison.Ordinal);
        Assert.DoesNotContain(Pin, credential.PinHash, StringComparison.Ordinal);
        Assert.Equal("pin-minimum-age", world.ChangePin(DirectorySeed.Bobby, Pin, Next, Next, Now.AddHours(1)));
        Assert.Null(world.ChangePin(DirectorySeed.Bobby, Pin, Next, Next, Now.AddHours(25)));
        Assert.Equal("pin-not-accepted", world.ChangePin(DirectorySeed.Bobby, Pin, Third, Third, Now.AddHours(50)));
        Assert.Equal("pin-reuse-not-allowed", world.ChangePin(DirectorySeed.Bobby, Next, Pin, Pin, Now.AddHours(50)));
        Assert.Null(world.ChangePin(DirectorySeed.Bobby, Next, Third, Third, Now.AddHours(50)));
        Assert.Null(world.ChangePin(DirectorySeed.Bobby, Third, Fourth, Fourth, Now.AddHours(75)));
        Assert.Null(world.ChangePin(DirectorySeed.Bobby, Fourth, Fifth, Fifth, Now.AddHours(100)));
        Assert.Equal("pin-reuse-not-allowed", world.ChangePin(DirectorySeed.Bobby, Fifth, Next, Next, Now.AddHours(125)));
        Assert.Null(world.ChangePin(DirectorySeed.Bobby, Fifth, Pin, Pin, Now.AddHours(125)));
        for (var attempt = 0; attempt < 4; attempt++) Assert.Equal("pin-not-accepted", world.Verify(DirectorySeed.Bobby, "111119", Now.AddHours(130)));
        Assert.Equal("pin-locked", world.Verify(DirectorySeed.Bobby, "111119", Now.AddHours(130)));
        Assert.Equal("pin-locked", world.Verify(DirectorySeed.Bobby, Pin, Now.AddHours(130).AddMinutes(1)));
        Assert.Null(world.Verify(DirectorySeed.Bobby, Pin, Now.AddHours(130).AddMinutes(16)));
        Assert.Equal(0, world.Credentials.Single(item => item.UserId == DirectorySeed.Bobby).FailedAttempts);
        var profile = UserProfiles.View(world.Users.Single(user => user.Id == DirectorySeed.Bobby), credential, world.RolesOf(DirectorySeed.Bobby), [], [], false);
        var json = JsonSerializer.Serialize(profile);
        Assert.DoesNotContain("PinHash", json, StringComparison.Ordinal);
        Assert.DoesNotContain(Pin, json, StringComparison.Ordinal);
        Assert.All(world.Audits, audit => Assert.DoesNotContain(Pin, $"{audit.ReasonCode}{audit.EventType}", StringComparison.Ordinal));
    }

    [Fact]
    public void Repeat_enrollment_does_not_replace_an_active_pin()
    {
        var world = DirectoryWorld.Bootstrap();
        Assert.Null(world.Enroll(DirectorySeed.Bobby, Pin, Pin, Now));
        var credential = world.Credentials.Single(item => item.UserId == DirectorySeed.Bobby);
        var enrolledHash = credential.PinHash;
        Assert.NotNull(enrolledHash);
        Assert.Equal("pin-already-enrolled", world.Enroll(DirectorySeed.Bobby, Next, Next, Now.AddMinutes(1)));
        Assert.Equal(enrolledHash, credential.PinHash);
        Assert.Equal(PinCredentialState.ACTIVE, credential.State);
        Assert.Null(world.Verify(DirectorySeed.Bobby, Pin, Now.AddMinutes(2)));
        Assert.Equal("pin-not-accepted", world.Verify(DirectorySeed.Bobby, Next, Now.AddMinutes(2)));
        Assert.DoesNotContain(Pin, enrolledHash, StringComparison.Ordinal);
        Assert.DoesNotContain(Next, enrolledHash, StringComparison.Ordinal);
        Assert.All(world.Audits, audit => Assert.DoesNotContain(Pin, $"{audit.ReasonCode}{audit.EventType}", StringComparison.Ordinal));
    }

    [Fact]
    public void Admin_can_require_change_reset_enrollment_and_unlock()
    {
        var world = Ready();
        Assert.Null(world.RequireChange(DirectorySeed.Bobby, Pin, DirectorySeed.Patrick, Now.AddHours(1)));
        var permit = world.AddPermit(PermitType.GENERAL_WORK, "Gauge", "WO-1", PermitModuleKind.CORE);
        Assert.Null(world.Submit(permit.Id, DirectorySeed.Mike, Now.AddHours(1)));
        Assert.Equal("pin-change-required", world.Authorize(permit.Id, DirectorySeed.Patrick, Pin, 1, Now.AddHours(1)));
        Assert.Null(world.ChangePin(DirectorySeed.Patrick, Pin, Next, Next, Now.AddHours(1)));
        Assert.Null(world.Authorize(permit.Id, DirectorySeed.Patrick, Next, 1, Now.AddHours(1)));
        Assert.Null(world.ResetEnrollment(DirectorySeed.Bobby, Pin, DirectorySeed.Patrick, Now.AddHours(2), reason: "forgotten"));
        Assert.Equal("pin-not-enrolled", world.Verify(DirectorySeed.Patrick, Next, Now.AddHours(2)));
        Assert.Null(world.Enroll(DirectorySeed.Patrick, Third, Third, Now.AddHours(2)));
        Assert.Equal(CredentialAuditType.PIN_ENROLLMENT_RESET, world.Audits.Single(item => item.EventType == CredentialAuditType.PIN_ENROLLMENT_RESET).EventType);
        for (var attempt = 0; attempt < 5; attempt++) world.Verify(DirectorySeed.Patrick, "000001", Now.AddHours(3));
        Assert.Null(world.Unlock(DirectorySeed.Bobby, Pin, DirectorySeed.Patrick, Now.AddHours(3)));
        Assert.Equal(PinCredentialState.ACTIVE, world.Credentials.Single(item => item.UserId == DirectorySeed.Patrick).State);
        Assert.Contains(world.Audits, item => item.EventType == CredentialAuditType.PIN_UNLOCKED && item.PerformedByUserId == DirectorySeed.Bobby);
    }

    [Fact]
    public void Lifecycle_requires_the_acting_capability_pin_and_self_policy()
    {
        var world = Ready();
        var permit = world.AddPermit(PermitType.GENERAL_WORK, "Gauge", "WO-1", PermitModuleKind.CORE);
        var viewer = new User { DisplayName = "Viewer Only", WindowsUsername = "viewer.only" };
        Assert.Null(world.CreateUser(DirectorySeed.Bobby, viewer, [nameof(AppRole.VIEWER)], Now));
        Assert.Equal("capability-required", world.Submit(permit.Id, viewer.Id, Now));
        Assert.Null(world.Submit(permit.Id, DirectorySeed.Patrick, Now));
        Assert.Equal(PermitStatus.PENDING_REVIEW, world.Permits.Single().Status);
        Assert.Equal("capability-required", world.Authorize(permit.Id, viewer.Id, Pin, 1, Now));
        Assert.Equal("pin-not-accepted", world.Authorize(permit.Id, DirectorySeed.Mike, "000001", 1, Now));
        Assert.Equal(PermitStatus.PENDING_REVIEW, world.Permits.Single().Status);
        var own = world.AddPermit(PermitType.GENERAL_WORK, "Own", "WO-9", PermitModuleKind.CORE);
        own.CreatedBy = DirectorySeed.Bobby;
        Assert.Null(world.Submit(own.Id, DirectorySeed.Bobby, Now));
        Assert.Null(world.Authorize(own.Id, DirectorySeed.Bobby, Pin, 1, Now));
        Assert.Equal(PermitStatus.AUTHORIZED, own.Status);
        Assert.Null(world.Authorize(permit.Id, DirectorySeed.Patrick, Pin, 1, Now.AddMinutes(1)));
        var authorized = world.Events.Single(item => item.EventType == PermitEventType.PERMIT_AUTHORIZED && item.PermitId == permit.Id);
        Assert.Equal(DirectorySeed.Patrick, authorized.UserId);
        Assert.Equal(nameof(AppRole.PERMIT_AUTHORIZER), authorized.ActingRole);
        Assert.Equal("PCU-0002", authorized.PermitUserCodeSnapshot);
        Assert.Equal(PermitStatus.AUTHORIZED, world.Permits.Single(item => item.Id == permit.Id).Status);
        Assert.NotEqual("WORK AUTHORIZED", PermitDocumentStatus.Describe(PermitStatus.AUTHORIZED).Authority);
        Assert.Equal("capability-required", world.Accept(permit.Id, DirectorySeed.Mike, Pin, 1, Now.AddMinutes(2)));
        Assert.Equal("pin-not-accepted", world.Accept(permit.Id, DirectorySeed.Bobby, "000001", 1, Now.AddMinutes(2)));
        Assert.Null(world.Accept(permit.Id, DirectorySeed.Bobby, Pin, 1, Now.AddMinutes(2)));
        Assert.Equal(PermitStatus.AUTHORIZED, world.Permits.Single(item => item.Id == permit.Id).Status);
        var hot = world.AddPermit(PermitType.HOT_WORK, "Weld", "WO-2", PermitModuleKind.HOT_WORK, PermitModuleKind.FIRE_WATCH);
        Assert.Null(world.Submit(hot.Id, DirectorySeed.Patrick, Now));
        Assert.Null(world.Authorize(hot.Id, DirectorySeed.Mike, Pin, 1, Now));
        Assert.Null(world.Accept(hot.Id, DirectorySeed.Bobby, Pin, 1, Now));
        Assert.Equal("specialty-incomplete", world.Activate(hot.Id, DirectorySeed.Bobby, Pin, 1, Now));
        Assert.Null(world.Activate(permit.Id, DirectorySeed.Bobby, Pin, 1, Now.AddMinutes(3), nameof(AppRole.CRAFT_RECEIVER)));
        Assert.Equal(PermitStatus.ACTIVE, world.Permits.Single(item => item.Id == permit.Id).Status);
        Assert.Equal("WORK AUTHORIZED", PermitDocumentStatus.Describe(PermitStatus.ACTIVE).Authority);
        var document = GeneralWorkDocuments.Compose(new AuthoritativeGeneralWork
        {
            Permit = world.Permits.Single(item => item.Id == permit.Id),
            Approvals = world.Approvals.Where(item => item.PermitId == permit.Id).ToArray(),
        }, Guid.NewGuid(), Now);
        Assert.Contains("WORK AUTHORIZED", document.Banner);
        Assert.Contains(document.Sections.SelectMany(section => section.Lines), line => line.Contains("PCU-0001", StringComparison.Ordinal));
        Assert.DoesNotContain(Pin, document.Contains(Pin) ? Pin : "", StringComparison.Ordinal);
        Assert.False(document.Contains(Pin));
        var bytes = System.Text.Encoding.Latin1.GetBytes(string.Join('\n', document.Banner.Concat(document.Sections.SelectMany(section => section.Lines))));
        world.Users.Single(user => user.Id == DirectorySeed.Bobby).DisplayName = "Robert Fitzgerald";
        Assert.Contains("Bobby Fitzgerald", System.Text.Encoding.Latin1.GetString(bytes));
    }

    [Fact]
    public void Authorization_can_be_withdrawn_without_erasing_history_or_advancing_the_revision()
    {
        var world = Ready();
        var permit = world.AddPermit(PermitType.GENERAL_WORK, "Gauge", "WO-1", PermitModuleKind.CORE);
        var number = permit.PermitNumber;
        var id = permit.Id;
        var viewer = new User { DisplayName = "Viewer Only", WindowsUsername = "viewer.withdraw" };
        Assert.Null(world.CreateUser(DirectorySeed.Bobby, viewer, [nameof(AppRole.VIEWER)], Now));
        Assert.Null(world.Submit(permit.Id, DirectorySeed.Patrick, Now));
        Assert.Equal("lifecycle-conflict", world.WithdrawAuthorization(permit.Id, DirectorySeed.Bobby, Pin, 1, WithdrawalReasons.PermitRequiresCorrection, null, Now));
        Assert.Null(world.Authorize(permit.Id, DirectorySeed.Bobby, Pin, 1, Now.AddMinutes(1)));
        Assert.Null(world.Accept(permit.Id, DirectorySeed.Bobby, Pin, 1, Now.AddMinutes(2)));
        Assert.Equal("capability-required", world.WithdrawAuthorization(permit.Id, viewer.Id, Pin, 1, WithdrawalReasons.PermitRequiresCorrection, null, Now.AddMinutes(3)));
        Assert.Equal("pin-not-accepted", world.WithdrawAuthorization(permit.Id, DirectorySeed.Bobby, "000001", 1, WithdrawalReasons.PermitRequiresCorrection, null, Now.AddMinutes(3)));
        Assert.Equal("reason-required", world.WithdrawAuthorization(permit.Id, DirectorySeed.Bobby, Pin, 1, "NOT_A_REASON", null, Now.AddMinutes(3)));
        Assert.Equal("comments-required", world.WithdrawAuthorization(permit.Id, DirectorySeed.Bobby, Pin, 1, WithdrawalReasons.Other, "  ", Now.AddMinutes(3)));
        Assert.Equal(PermitStatus.AUTHORIZED, world.Permits.Single(item => item.Id == id).Status);
        var device = Guid.NewGuid();
        Assert.Null(world.WithdrawAuthorization(permit.Id, DirectorySeed.Bobby, Pin, 1, WithdrawalReasons.PermitRequiresCorrection, null, Now.AddMinutes(4), device));
        var current = world.Permits.Single(item => item.Id == id);
        Assert.Equal(PermitStatus.PENDING_REVIEW, current.Status);
        Assert.NotEqual(PermitStatus.ACTIVE, current.Status);
        Assert.Equal("NOT AUTHORIZED FOR WORK", PermitDocumentStatus.Describe(current.Status).Authority);
        Assert.Equal(number, current.PermitNumber);
        Assert.Equal(id, current.Id);
        Assert.Equal(1, current.CurrentRevision);
        var authorized = world.Events.Single(item => item.PermitId == id && item.EventType == PermitEventType.PERMIT_AUTHORIZED);
        var withdrawn = world.Events.Single(item => item.PermitId == id && item.EventType == PermitEventType.PERMIT_AUTHORIZATION_WITHDRAWN);
        Assert.Equal(DirectorySeed.Bobby, authorized.UserId);
        Assert.Equal(DirectorySeed.Bobby, withdrawn.UserId);
        Assert.Equal(1, withdrawn.PermitRevision);
        Assert.Equal(nameof(AppRole.PERMIT_AUTHORIZER), withdrawn.ActingRole);
        Assert.Equal("PCU-0001", withdrawn.PermitUserCodeSnapshot);
        Assert.Equal("Bobby Fitzgerald", withdrawn.DisplayNameSnapshot);
        Assert.Equal("IT Manager", withdrawn.JobTitleSnapshot);
        Assert.Equal(Now.AddMinutes(4), withdrawn.OccurredAt);
        Assert.Equal(withdrawn.OccurredAt, withdrawn.RecordedAt);
        Assert.Equal(device, withdrawn.DeviceId);
        Assert.NotNull(withdrawn.Payload);
        using (var withdrawnPayload = JsonDocument.Parse(withdrawn.Payload))
        {
            Assert.Equal(WithdrawalReasons.PermitRequiresCorrection, withdrawnPayload.RootElement.GetProperty("reason").GetString());
        }

        Assert.Contains(WithdrawalReasons.PermitRequiresCorrection, withdrawn.Payload);
        Assert.DoesNotContain(Pin, withdrawn.Payload);
        Assert.Equal("Permit Requires Correction", WithdrawalReasons.Display(withdrawn.EventType, withdrawn.Payload));
        Assert.Contains(world.Approvals, item => item.PermitId == id && item.Decision == "AUTHORIZED");
        Assert.Contains(world.Events, item => item.PermitId == id && item.EventType == PermitEventType.PERMIT_ACCEPTED);
        Assert.Equal("lifecycle-conflict", world.Activate(id, DirectorySeed.Bobby, Pin, 1, Now.AddMinutes(5), nameof(AppRole.PERMIT_AUTHORIZER)));
        Assert.Null(world.Authorize(id, DirectorySeed.Mike, Pin, 1, Now.AddMinutes(6)));
        Assert.Equal("lifecycle-conflict", world.Activate(id, DirectorySeed.Bobby, Pin, 1, Now.AddMinutes(7), nameof(AppRole.CRAFT_RECEIVER)));
        Assert.Null(world.Accept(id, DirectorySeed.Bobby, Pin, 1, Now.AddMinutes(8)));
        Assert.Null(world.Activate(id, DirectorySeed.Bobby, Pin, 1, Now.AddMinutes(9), nameof(AppRole.CRAFT_RECEIVER)));
        Assert.Equal(PermitStatus.ACTIVE, world.Permits.Single(item => item.Id == id).Status);
        Assert.Equal("lifecycle-conflict", world.WithdrawAuthorization(id, DirectorySeed.Bobby, Pin, 1, WithdrawalReasons.ScopeChanged, null, Now.AddMinutes(10)));
        Assert.Equal(PermitStatus.ACTIVE, world.Permits.Single(item => item.Id == id).Status);
        foreach (var status in new[] { PermitStatus.SUSPENDED, PermitStatus.CLOSED, PermitStatus.CANCELLED, PermitStatus.EXPIRED, PermitStatus.SUPERSEDED })
        {
            current.Status = status;
            Assert.Equal("lifecycle-conflict", world.WithdrawAuthorization(id, DirectorySeed.Bobby, Pin, 1, WithdrawalReasons.ConditionsChanged, null, Now.AddMinutes(11)));
        }
    }

    [Fact]
    public void Administration_allocates_the_next_code_and_keeps_disabled_codes()
    {
        var world = Ready();
        Assert.Equal("capability-required", world.CreateUser(DirectorySeed.Patrick, new User { DisplayName = "New Person", WindowsUsername = "new.person" }, [nameof(AppRole.REQUESTER)], Now));
        var profile = new User { DisplayName = "New Person", WindowsUsername = "new.person", JobTitle = "Operator", PersonnelCode = "SS", PersonnelReference = "5200" };
        Assert.Null(world.CreateUser(DirectorySeed.Bobby, profile, [nameof(AppRole.REQUESTER)], Now));
        Assert.Equal("PCU-0009", profile.PermitUserCode);
        world.Users.Single(user => user.Id == DirectorySeed.Angie).Enabled = false;
        var second = new User { DisplayName = "Another Person", WindowsUsername = "another.person" };
        Assert.Null(world.CreateUser(DirectorySeed.Bobby, second, [nameof(AppRole.VIEWER)], Now));
        Assert.Equal("PCU-0010", second.PermitUserCode);
        Assert.Equal("PCU-0008", world.Users.Single(user => user.Id == DirectorySeed.Angie).PermitUserCode);
        world.Users.Single(user => user.PermitUserCode == "PCU-0009").Enabled = false;
        var third = new User { DisplayName = "Third Person", WindowsUsername = "third.person", PermitUserCode = "PCU-0009" };
        Assert.Null(world.CreateUser(DirectorySeed.Bobby, third, [nameof(AppRole.REQUESTER)], Now));
        Assert.Equal("PCU-0011", third.PermitUserCode);
        Assert.NotEqual(Guid.Empty, third.Id);
        foreach (var code in new[] { "PCU-0001", "PCU-0002", "PCU-0003", "PCU-0004", "PCU-0005", "PCU-0006", "PCU-0007", "PCU-0008", "PCU-0009" })
            Assert.Single(world.Users, user => user.PermitUserCode == code);
        var stored = world.Users.Single(user => user.Id == profile.Id);
        var rewrite = new User
        {
            Id = Guid.NewGuid(),
            PermitUserCode = "PCU-9999",
            DisplayName = "Renamed Person",
            WindowsUsername = "renamed.person",
            JobTitle = "Technician",
        };
        Assert.Null(world.EditProfile(DirectorySeed.Bobby, stored.Id, rewrite));
        Assert.Equal(stored.Id, world.Users.Single(user => user.PermitUserCode == "PCU-0009").Id);
        Assert.Equal("PCU-0009", world.Users.Single(user => user.Id == stored.Id).PermitUserCode);
        Assert.Equal("Renamed Person", world.Users.Single(user => user.Id == stored.Id).DisplayName);
        Assert.Null(world.AddQualification(DirectorySeed.Bobby, profile.Id, QualificationType.GAS_TESTER, Now));
        Assert.Contains(world.Qualifications, item => item.UserId == profile.Id && item.QualificationType == QualificationType.GAS_TESTER);
        Assert.Equal("capability-required", world.SetRoles(DirectorySeed.Patrick, null, profile.Id, [nameof(AppRole.SUPER_ADMIN)], Now));
        Assert.Null(typeof(UserProfileEdit).GetProperty("PermitUserCode"));
        Assert.Null(typeof(DirectoryWorld).GetMethod("DeleteUser"));
    }

    [Fact]
    public void Concurrent_creation_assigns_distinct_codes_and_ignores_a_client_code()
    {
        var world = DirectoryWorld.Bootstrap();
        var profiles = Enumerable.Range(0, 4).Select(index => new User
        {
            DisplayName = $"Person {index}",
            WindowsUsername = $"person.{index}",
            PermitUserCode = "PCU-0001",
            Id = DirectorySeed.Bobby,
        }).ToArray();
        var errors = new System.Collections.Concurrent.ConcurrentQueue<string?>();
        Parallel.ForEach(profiles, profile => errors.Enqueue(world.CreateUser(DirectorySeed.Bobby, profile, [nameof(AppRole.REQUESTER)], Now)));
        Assert.All(errors, Assert.Null);
        Assert.Equal(["PCU-0009", "PCU-0010", "PCU-0011", "PCU-0012"], profiles.Select(profile => profile.PermitUserCode).OrderBy(code => code).ToArray());
        Assert.Equal(4, profiles.Select(profile => profile.Id).Distinct().Count());
        Assert.DoesNotContain(profiles, profile => profile.Id == DirectorySeed.Bobby);
        Assert.Equal(12, world.Users.Select(user => user.PermitUserCode).Distinct().Count());
    }

    [Fact]
    public void User_search_matches_a_permit_control_id_without_a_short_numeric_guess()
    {
        Assert.True(UserDirectorySearch.Matches("PCU-0009", "Alex Smith", "alex.smith", "Maintenance Technician", "PCU-0009"));
        Assert.True(UserDirectorySearch.Matches("PCU-0009", "Alex Smith", "alex.smith", "Maintenance Technician", "pcu-0009"));
        Assert.True(UserDirectorySearch.Matches("PCU-0009", "Alex Smith", "alex.smith", "Maintenance Technician", "0009"));
        Assert.True(UserDirectorySearch.Matches("PCU-0001", "Bobby Fitzgerald", "bobby.fitzgerald", "IT Manager", "Bobby"));
        Assert.False(UserDirectorySearch.Matches("PCU-0009", "Alex Smith", "alex.smith", "Maintenance Technician", "9"));
        Assert.False(UserDirectorySearch.Matches("PCU-0009", "Alex Smith", "alex.smith", "Maintenance Technician", "0001"));
        Assert.False(UserDirectorySearch.CodeMatches("PCU-0008", "0009"));
    }

    [Fact]
    public void Missing_ppe_blocks_authorization_and_return_for_correction_keeps_history()
    {
        var world = Ready();
        foreach (var type in Enum.GetValues<PermitType>())
        {
            Assert.Contains("PPE", PermitPreparation.RequiredModules(type));
            Assert.Contains("PPE", PermitPreparation.Blocking(type, "Work", "WO-1", 1, 0));
            Assert.DoesNotContain("PPE", PermitPreparation.Blocking(type, "Work", "WO-1", 1, 1));
        }

        var permit = world.AddPermit(PermitType.GENERAL_WORK, "Gauge", "WO-1", PermitModuleKind.PPE);
        world.Ppe.RemoveAll(item => item.PermitId == permit.Id);
        Assert.Null(world.Submit(permit.Id, DirectorySeed.Patrick, Now));
        Assert.Equal("permit-incomplete", world.Authorize(permit.Id, DirectorySeed.Mike, Pin, 1, Now));
        Assert.Equal(PermitStatus.PENDING_REVIEW, world.Permits.Single(item => item.Id == permit.Id).Status);

        world.Ppe.Add(new PermitPpe { Id = Guid.NewGuid(), PermitId = permit.Id, Label = "Gloves" });
        Assert.Null(world.Authorize(permit.Id, DirectorySeed.Mike, Pin, 1, Now.AddMinutes(1)));
        var authorized = world.Approvals.Single(item => item.PermitId == permit.Id && item.Decision == "AUTHORIZED");
        Assert.Equal(1, authorized.PermitRevision);
        Assert.Equal("Mike Distefano", authorized.DisplayNameSnapshot);

        Assert.Equal("lifecycle-conflict", world.Activate(permit.Id, DirectorySeed.Bobby, Pin, 1, Now.AddMinutes(2)));
        world.Ppe.RemoveAll(item => item.PermitId == permit.Id);
        Assert.Null(world.Accept(permit.Id, DirectorySeed.Bobby, Pin, 1, Now.AddMinutes(2)));
        Assert.Equal("permit-incomplete", world.Activate(permit.Id, DirectorySeed.Bobby, Pin, 1, Now.AddMinutes(3), nameof(AppRole.CRAFT_RECEIVER)));

        Assert.Null(world.ReturnForCorrection(permit.Id, DirectorySeed.Mike, 1, Now.AddMinutes(4)));
        var current = world.Permits.Single(item => item.Id == permit.Id);
        Assert.Equal(PermitStatus.PENDING_REVIEW, current.Status);
        Assert.Equal(2, current.CurrentRevision);
        Assert.Equal(permit.Id, current.Id);
        Assert.Equal("PTW-2026-00021", current.PermitNumber);
        Assert.Contains(world.Approvals, item => item.PermitId == permit.Id && item.Decision == "AUTHORIZED" && item.PermitRevision == 1);
        var returnedForCorrection = Assert.Single(world.Events, item => item.PermitId == permit.Id && item.EventType == PermitEventType.PERMIT_RETURNED_FOR_CORRECTION && item.PermitRevision == 2);
        Assert.Null(returnedForCorrection.Payload);
        Assert.Equal("revision-conflict", world.Authorize(permit.Id, DirectorySeed.Bobby, Pin, 1, Now.AddMinutes(5)));
        Assert.Equal("permit-incomplete", world.Authorize(permit.Id, DirectorySeed.Bobby, Pin, 2, Now.AddMinutes(5)));
        world.Ppe.Add(new PermitPpe { Id = Guid.NewGuid(), PermitId = permit.Id, Label = "Hard hat" });
        Assert.Null(world.Authorize(permit.Id, DirectorySeed.Bobby, Pin, 2, Now.AddMinutes(6)));
        Assert.NotEqual(PermitStatus.ACTIVE, current.Status);

        var historical = GeneralWorkDocuments.Compose(new AuthoritativeGeneralWork
        {
            Permit = new Permit
            {
                Id = permit.Id,
                PermitNumber = current.PermitNumber,
                PermitType = PermitType.GENERAL_WORK,
                Status = PermitStatus.AUTHORIZED,
                CurrentRevision = 1,
                JobDescription = "Gauge",
                WorkOrder = "WO-1",
            },
            Approvals = [authorized],
        }, Guid.NewGuid(), Now);
        var historicalBytes = new PdfSharpPermitRenderer().Render(historical);
        current.Status = PermitStatus.PENDING_REVIEW;
        current.CurrentRevision = 2;
        var corrected = GeneralWorkDocuments.Compose(new AuthoritativeGeneralWork
        {
            Permit = current,
            Approvals = [authorized],
        }, Guid.NewGuid(), Now.AddMinutes(4));
        var correctedBytes = new PdfSharpPermitRenderer().Render(corrected);
        Assert.Contains("NOT ACTIVE FOR WORK", historical.Banner);
        Assert.Contains("REV 01", historical.Banner);
        Assert.Contains("PENDING REVIEW", corrected.Banner);
        Assert.Contains("NOT AUTHORIZED FOR WORK", corrected.Banner);
        Assert.Contains("REV 02", corrected.Banner);
        Assert.True(corrected.Contains("Rev 01"));
        Assert.False(corrected.Contains("WORK AUTHORIZED"));
        Assert.NotEqual(historicalBytes, correctedBytes);
        var active = GeneralWorkDocuments.Compose(new AuthoritativeGeneralWork
        {
            Permit = new Permit
            {
                Id = permit.Id,
                PermitNumber = current.PermitNumber,
                PermitType = PermitType.GENERAL_WORK,
                Status = PermitStatus.ACTIVE,
                CurrentRevision = 2,
                JobDescription = "Gauge",
                WorkOrder = "WO-1",
            },
        }, Guid.NewGuid(), Now);
        Assert.Contains("WORK AUTHORIZED", active.Banner);
        Assert.DoesNotContain("WORK AUTHORIZED", corrected.Banner);
        current.Status = PermitStatus.ACTIVE;
        Assert.Equal("lifecycle-conflict", world.ReturnForCorrection(permit.Id, DirectorySeed.Mike, 2, Now.AddMinutes(7)));
        current.Status = PermitStatus.SUSPENDED;
        Assert.Equal("lifecycle-conflict", world.ReturnForCorrection(permit.Id, DirectorySeed.Mike, 2, Now.AddMinutes(8)));
        current.Status = PermitStatus.CLOSED;
        Assert.Equal("lifecycle-conflict", world.ReturnForCorrection(permit.Id, DirectorySeed.Mike, 2, Now.AddMinutes(9)));
    }

    [Fact]
    public void Readiness_correction_preserves_identity_and_reauthorizes_an_authorized_permit()
    {
        var world = Ready();
        var permit = world.AddPermit(PermitType.CONFINED_SPACE, "Tank", "WO-3", PermitModuleKind.CONFINED_SPACE, PermitModuleKind.ATMOSPHERIC_MONITORING);
        Assert.Null(world.Submit(permit.Id, DirectorySeed.Patrick, Now));
        var id = permit.Id;
        var number = permit.PermitNumber;
        Assert.Null(world.CorrectReadiness(id, "PPE", "Gloves", null, false, DirectorySeed.Bobby, Now));
        var ppeEvent = Assert.Single(world.Events, item => item.PermitId == id && item.EventType == PermitEventType.PERMIT_UPDATED);
        Assert.NotNull(ppeEvent.Payload);
        using (var ppePayload = JsonDocument.Parse(ppeEvent.Payload))
        {
            Assert.Equal("PPE", ppePayload.RootElement.GetProperty("requirementCode").GetString());
            Assert.Equal("READINESS_CORRECTION", ppePayload.RootElement.GetProperty("correctionType").GetString());
        }
        Assert.Equal(id, permit.Id);
        Assert.Equal(number, permit.PermitNumber);
        Assert.Equal(PermitStatus.PENDING_REVIEW, permit.Status);
        Assert.Equal(1, permit.CurrentRevision);
        Assert.Contains(world.Ppe, item => item.PermitId == id && item.Label == "Gloves");
        Assert.Null(world.Authorize(id, DirectorySeed.Mike, Pin, 1, Now.AddMinutes(1)));
        var authorized = world.Events.Single(item => item.PermitId == id && item.EventType == PermitEventType.PERMIT_AUTHORIZED);
        Assert.Equal("authorization-impact", world.CorrectReadiness(id, "GAS_TESTER", null, DirectorySeed.Cody, false, DirectorySeed.Bobby, Now.AddMinutes(2)));
        Assert.Equal(PermitStatus.AUTHORIZED, permit.Status);
        Assert.Equal("qualification-required", world.CorrectReadiness(id, "GAS_TESTER", null, DirectorySeed.Cody, true, DirectorySeed.Bobby, Now.AddMinutes(2)));
        Assert.Null(world.AddQualification(DirectorySeed.Bobby, DirectorySeed.Cody, QualificationType.GAS_TESTER, Now));
        Assert.Null(world.CorrectReadiness(id, "GAS_TESTER", null, DirectorySeed.Cody, true, DirectorySeed.Bobby, Now.AddMinutes(3)));
        Assert.Equal(PermitStatus.PENDING_REVIEW, permit.Status);
        Assert.Equal(2, permit.CurrentRevision);
        Assert.Equal(id, permit.Id);
        Assert.Equal(number, permit.PermitNumber);
        Assert.Contains(world.Events, item => item.Id == authorized.Id && item.EventType == PermitEventType.PERMIT_AUTHORIZED);
        Assert.Contains(world.Participants, item => item.UserId == DirectorySeed.Cody && item.RoleName == nameof(QualificationType.GAS_TESTER));
        var gasTesterEvent = Assert.Single(world.Events, item => item.PermitId == id && item.EventType == PermitEventType.PERMIT_RETURNED_FOR_CORRECTION);
        Assert.NotNull(gasTesterEvent.Payload);
        using (var gasPayload = JsonDocument.Parse(gasTesterEvent.Payload))
        {
            Assert.Equal("GAS_TESTER", gasPayload.RootElement.GetProperty("requirementCode").GetString());
            Assert.Equal("READINESS_CORRECTION", gasPayload.RootElement.GetProperty("correctionType").GetString());
        }
        Assert.DoesNotContain(world.Events, item => item.Payload == "GAS_TESTER" || item.Payload == "PPE" || item.Payload == "ATMOSPHERIC_MONITORING");
        permit.Status = PermitStatus.ACTIVE;
        Assert.Equal("active-correction-blocked", world.CorrectReadiness(id, "PPE", "Face shield", null, true, DirectorySeed.Bobby, Now.AddMinutes(4)));
        Assert.Equal(PermitStatus.ACTIVE, permit.Status);
        Assert.DoesNotContain(world.Ppe, item => item.Label == "Face shield");
        foreach (PermitType type in Enum.GetValues<PermitType>())
        {
            var targets = ReadinessCatalog.ForType(type);
            Assert.Contains(targets, item => item.Code == "PPE" && item.Mode == "ppe");
            Assert.Contains(targets, item => item.Code == "SCOPE" && item.Section == "Scope");
        }

        Assert.Equal("person", ReadinessCatalog.Find("ATTENDANT")!.Mode);
        Assert.Equal("person", ReadinessCatalog.Find("GAS_TESTER")!.Mode);
        Assert.DoesNotContain(ReadinessCatalog.ForType(PermitType.GENERAL_WORK), item => item.Code == "ATTENDANT");
        Assert.Contains(ReadinessCatalog.ForType(PermitType.EXCAVATION), item => item.Code == "COMPETENT_PERSON");
        Assert.Contains(ReadinessCatalog.ForType(PermitType.LIVE_ELECTRICAL), item => item.Code == "QUALIFIED_ELECTRICAL_WORKER");
        Assert.Contains(ReadinessCatalog.ForType(PermitType.HOT_WORK), item => item.Code == "FIRE_WATCH");
    }

    [Fact]
    public void Atmospheric_monitoring_correction_stores_json_payload_and_the_monitoring_statement()
    {
        var world = Ready();
        var permit = world.AddPermit(PermitType.CONFINED_SPACE, "Tank", "WO-3", PermitModuleKind.CONFINED_SPACE, PermitModuleKind.ATMOSPHERIC_MONITORING);
        var id = permit.Id;
        var number = permit.PermitNumber;
        Assert.Null(world.Submit(permit.Id, DirectorySeed.Patrick, Now));
        Assert.Equal("atmosphere-field-required", world.CorrectReadiness(permit.Id, "ATMOSPHERIC_MONITORING", "24/7", null, false, DirectorySeed.Bobby, Now));
        Assert.Empty(world.Tests);
        Assert.DoesNotContain(world.Events, item => item.EventType == PermitEventType.PERMIT_UPDATED);
        Assert.Empty(world.ModuleFacts);

        Assert.Equal("atmosphere-value-invalid", world.CorrectReadiness(permit.Id, "ATMOSPHERIC_MONITORING", null, null, false, DirectorySeed.Bobby, Now, fields: [("continuous", new string('x', 501))]));
        Assert.Empty(world.ModuleFacts);
        Assert.Empty(world.Tests);

        Assert.Null(world.CorrectReadiness(permit.Id, "ATMOSPHERIC_MONITORING", null, null, false, DirectorySeed.Bobby, Now.AddMinutes(1), fields: [("continuous", "24/7")]));
        var updated = Assert.Single(world.Events, item => item.PermitId == permit.Id && item.EventType == PermitEventType.PERMIT_UPDATED);
        Assert.NotNull(updated.Payload);
        var payload = JsonSerializer.Deserialize<ReadinessCorrectionPayload>(updated.Payload, PermitEventPayloads.Json);
        Assert.NotNull(payload);
        Assert.Equal("ATMOSPHERIC_MONITORING", payload.RequirementCode);
        Assert.Equal("READINESS_CORRECTION", payload.CorrectionType);
        Assert.Equal(id, permit.Id);
        Assert.Equal(number, permit.PermitNumber);
        Assert.Equal(PermitStatus.PENDING_REVIEW, permit.Status);
        Assert.Empty(world.Tests);
        var fact = Assert.Single(world.ModuleFacts);
        Assert.Equal(PermitModuleKind.ATMOSPHERIC_MONITORING, fact.ModuleKind);
        Assert.Equal("continuous", fact.Name);
        Assert.Equal("24/7", fact.Value);
        Assert.NotEqual("ATMOSPHERIC_MONITORING", fact.Value);
        Assert.False(AtmosphericMonitoring.Satisfied(PermitType.CONFINED_SPACE, world.ModuleFacts.Select(item => (item.Name, item.Value))));

        Assert.Null(world.CorrectReadiness(permit.Id, "ATMOSPHERIC_MONITORING", null, null, false, DirectorySeed.Bobby, Now.AddMinutes(2), fields: [("continuous", "24/7"), ("atmospheric", "Test before entry")]));
        Assert.Equal(2, world.ModuleFacts.Count);
        Assert.Equal("24/7", world.ModuleFacts.Single(item => item.Name == "continuous").Value);
        Assert.True(AtmosphericMonitoring.Satisfied(PermitType.CONFINED_SPACE, world.ModuleFacts.Select(item => (item.Name, item.Value))));
        Assert.Empty(world.Tests);

        foreach (PermitType type in Enum.GetValues<PermitType>())
        {
            foreach (var target in ReadinessCatalog.ForType(type))
            {
                using var document = JsonDocument.Parse(PermitEventPayloads.Readiness(target.Code));
                Assert.Equal(target.Code, document.RootElement.GetProperty("requirementCode").GetString());
                Assert.Equal("READINESS_CORRECTION", document.RootElement.GetProperty("correctionType").GetString());
            }
        }

        using var safetyWatch = JsonDocument.Parse(PermitEventPayloads.Readiness("SAFETY_WATCH"));
        Assert.Equal("SAFETY_WATCH", safetyWatch.RootElement.GetProperty("requirementCode").GetString());
    }

    [Fact]
    public void Plant_workflow_issues_closes_and_reviews_without_a_pending_queue()
    {
        var world = Ready();
        Assert.Null(world.Enroll(DirectorySeed.Cody, Pin, Pin, Now));
        var permit = world.AddPermit(PermitType.GENERAL_WORK, "Inspect the pump", "WO-42", PermitModuleKind.CORE);
        permit.CreatedBy = DirectorySeed.Bobby;
        permit.AreaId = Guid.NewGuid();
        permit.EquipmentTag = "P-210 manual";
        world.Controls.Add(new PermitControlRecord { Id = Guid.NewGuid(), PermitId = permit.Id, Label = "Barricade" });
        var id = permit.Id;
        var number = permit.PermitNumber;
        Assert.Equal("equipment-owner-signoff-required", world.Issue(id, DirectorySeed.Bobby, Pin, 1, Now));
        Assert.Equal(PermitStatus.DRAFT, permit.Status);
        Assert.Null(world.AssignEquipmentOwner(id, DirectorySeed.Cody, DirectorySeed.Bobby, Now));
        Assert.Equal("equipment-owner-required", world.AcknowledgeEquipment(id, DirectorySeed.Bobby, Pin, 1, Now));
        Assert.Null(world.AcknowledgeEquipment(id, DirectorySeed.Cody, Pin, 1, Now));
        Assert.Null(world.Accept(id, DirectorySeed.Bobby, Pin, 1, Now.AddMinutes(1)));
        Assert.Null(world.Issue(id, DirectorySeed.Bobby, Pin, 1, Now.AddMinutes(2)));
        Assert.Equal(PermitStatus.ACTIVE, permit.Status);
        Assert.Equal(id, permit.Id);
        Assert.Equal(number, permit.PermitNumber);
        Assert.Equal("WORK AUTHORIZED", PermitDocumentStatus.Describe(permit.Status).Authority);
        Assert.Contains(world.Events, item => item.EventType == PermitEventType.PERMIT_ISSUED && item.PermitId == id);
        Assert.DoesNotContain(world.Events, item => item.PermitId == id && item.EventType == PermitEventType.PERMIT_SUBMITTED);
        Assert.Equal("suspension-reason-required", world.Suspend(id, DirectorySeed.Bobby, "OVERNIGHT", Pin, 1, Now.AddMinutes(3)));
        Assert.Null(world.Suspend(id, DirectorySeed.Bobby, "EMERGENCY", Pin, 1, Now.AddMinutes(3)));
        Assert.Equal(PermitStatus.SUSPENDED, permit.Status);
        Assert.Equal("WORK NOT AUTHORIZED", PermitDocumentStatus.Describe(permit.Status).Authority);
        Assert.Null(world.Reauthorize(id, DirectorySeed.Bobby, Pin, 1, Now.AddMinutes(3)));
        Assert.Equal(PermitStatus.ACTIVE, permit.Status);
        Assert.Contains(world.Events, item => item.EventType == PermitEventType.PERMIT_REAUTHORIZED && item.PermitId == id);
        Assert.Null(world.Suspend(id, DirectorySeed.Bobby, "UNSAFE_CONDITION", Pin, 1, Now.AddMinutes(3)));
        Assert.Equal(PermitStatus.SUSPENDED, permit.Status);
        var checklist = PlantWorkflow.CloseoutItems.ToDictionary(item => item.Code, item => (Completed: false, NotApplicable: false));
        Assert.Equal("closeout-incomplete", world.Close(id, DirectorySeed.Bobby, checklist, null, Pin, 1, Now.AddMinutes(4)));
        foreach (var item in checklist.Keys.ToArray()) checklist[item] = (true, false);
        Assert.Equal("closeout-signoff-required", world.Close(id, DirectorySeed.Bobby, checklist, null, Pin, 1, Now.AddMinutes(4)));
        Assert.Null(world.SignCloseout(id, DirectorySeed.Cody, PlantWorkflow.EquipmentOwnerRole, Pin, 1, Now.AddMinutes(5)));
        Assert.Null(world.SignCloseout(id, DirectorySeed.Bobby, nameof(AppRole.CRAFT_RECEIVER), Pin, 1, Now.AddMinutes(5)));
        Assert.Null(world.Close(id, DirectorySeed.Bobby, checklist, "Area clear", Pin, 1, Now.AddMinutes(6)));
        Assert.Equal(PermitStatus.CLOSED, permit.Status);
        Assert.Equal(PermitAdminReviewState.AWAITING_REVIEW, permit.AdminReviewState);
        Assert.Equal("HISTORICAL RECORD", PermitDocumentStatus.Describe(permit.Status).Authority);
        Assert.Equal(PlantWorkflow.CloseoutItems.Count, world.CloseoutItems.Count);
        Assert.Equal("capability-required", world.MarkReviewed(id, DirectorySeed.Cody, Pin, 1, Now.AddMinutes(7)));
        Assert.Null(world.MarkReviewed(id, DirectorySeed.Bobby, Pin, 1, Now.AddMinutes(7)));
        Assert.Equal(PermitStatus.CLOSED, permit.Status);
        Assert.Equal(PermitAdminReviewState.REVIEWED, permit.AdminReviewState);
        Assert.Contains(world.Events, item => item.EventType == PermitEventType.PERMIT_REVIEWED);
        var copy = world.CopyForNewWork(id, "PTW-2026-00099", DirectorySeed.Bobby, Now.AddMinutes(8));
        Assert.NotNull(copy);
        Assert.NotEqual(id, copy.Id);
        Assert.Equal("PTW-2026-00099", copy.PermitNumber);
        Assert.Equal(PermitStatus.DRAFT, copy.Status);
        Assert.Equal(permit.EquipmentTag, copy.EquipmentTag);
        Assert.Equal(PermitStatus.CLOSED, permit.Status);
        Assert.Equal("PENDING REVIEW", PermitDocumentStatus.Describe(PermitStatus.PENDING_REVIEW).Status);
        Assert.Equal("NOT ACTIVE FOR WORK", PermitDocumentStatus.Describe(PermitStatus.AUTHORIZED).Authority);
        Assert.DoesNotContain("OVERNIGHT", PlantWorkflow.SuspensionReasons);
        Assert.True(PermitCapabilities.Has([nameof(AppRole.SAFETY)], nameof(AppRole.CLOSED_PERMIT_REVIEWER)));
        Assert.True(PermitCapabilities.Has([nameof(AppRole.SUPER_ADMIN)], nameof(AppRole.CLOSED_PERMIT_REVIEWER)));
        Assert.DoesNotContain(world.Approvals, item => item.PermitId == copy.Id);
    }

    private static DirectoryWorld Ready()
    {
        var world = DirectoryWorld.Bootstrap();
        Assert.Null(world.Enroll(DirectorySeed.Bobby, Pin, Pin, Now));
        Assert.Null(world.Enroll(DirectorySeed.Patrick, Pin, Pin, Now));
        Assert.Null(world.Enroll(DirectorySeed.Mike, Pin, Pin, Now));
        return world;
    }
}

file static class DirectoryUsers
{
    public static Guid CreatePlainUser(this DirectoryWorld world, string name)
    {
        var profile = new User { DisplayName = name, WindowsUsername = name.Replace(' ', '.').ToLowerInvariant() };
        var error = world.CreateUser(DirectorySeed.Bobby, profile, [nameof(AppRole.REQUESTER)], new DateTimeOffset(2026, 10, 23, 12, 0, 0, TimeSpan.Zero));
        Assert.Null(error);
        return profile.Id;
    }
}
