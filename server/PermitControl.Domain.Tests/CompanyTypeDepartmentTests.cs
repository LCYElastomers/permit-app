using PermitControl.Domain;

namespace PermitControl.Domain.Tests;

public sealed class CompanyTypeDepartmentTests
{
    [Fact]
    public void Confirmed_departments_are_exactly_the_four_labels()
    {
        Assert.Equal(
            ["Mechanical", "Civil", "I&E", "Engineering"],
            PlantDepartments.Confirmed.Select(item => item.Name).ToArray());
        Assert.Equal(
            ["Mechanical", "Civil", "I&E", "Engineering"],
            PublishedFormPacks.DefaultDepartments.Select(item => item.Name).ToArray());
        Assert.All(PublishedFormPacks.DefaultDepartments, item => Assert.True(item.Enabled));
        Assert.All(PublishedFormPacks.DefaultDepartments, item => Assert.False(item.IsPlaceholder));
    }

    [Fact]
    public void Lcy_create_requires_active_department_code()
    {
        var push = SamplePush("LCY", "LCY - Mechanical", null);
        Assert.Equal("department-required", GeneralWorkAcceptance.Validate(push));

        push = SamplePush("LCY", "LCY - Mechanical", "OPS");
        Assert.Equal("department-required", GeneralWorkAcceptance.Validate(push));

        push = SamplePush("LCY", "LCY - Mechanical", "MECH");
        Assert.Null(GeneralWorkAcceptance.Validate(push));
    }

    [Fact]
    public void Contractor_create_requires_company_name()
    {
        var push = SamplePush("CONTRACTOR", "", null);
        Assert.Equal("company-name-required", GeneralWorkAcceptance.Validate(push));

        push = SamplePush("CONTRACTOR", "Gulf Mechanical", "MECH");
        Assert.Null(GeneralWorkAcceptance.Validate(push));
    }

    [Fact]
    public void Facts_and_pdf_company_use_lcy_department_label()
    {
        var push = SamplePush("LCY", "ignored", "IE");
        Assert.Null(GeneralWorkAcceptance.Validate(push));
        var plan = GeneralWorkAcceptance.Build(push, "PTW-2026-00999", DateTimeOffset.Parse("2026-12-14T12:00:00Z"));
        Assert.Contains("LCY - I\\u0026E", plan.Event.Payload, StringComparison.Ordinal);

        var source = new AuthoritativeGeneralWork
        {
            Permit = new Permit
            {
                Id = Guid.NewGuid(),
                PermitNumber = "PTW-2026-00999",
                PermitType = PermitType.GENERAL_WORK,
                Status = PermitStatus.ACTIVE,
                CompanyType = CompanyType.LCY,
                CurrentRevision = 1,
                JobDescription = "Work",
                WorkOrder = "WO-1",
            },
            ModuleFacts =
            [
                new PermitModuleFact { ModuleKind = PermitModuleKind.CORE, Name = "departmentCode", Value = "CIVIL" },
            ],
            CompanyName = "stale contractor",
        };
        var document = GeneralWorkDocuments.Compose(source, Guid.NewGuid(), DateTimeOffset.Parse("2026-12-14T12:00:00Z"));
        Assert.Contains(document.Sections.SelectMany(section => section.Lines), line => line.Contains("LCY - Civil", StringComparison.Ordinal));
    }

    [Fact]
    public void Contractor_pdf_shows_entered_company_name()
    {
        var source = new AuthoritativeGeneralWork
        {
            Permit = new Permit
            {
                Id = Guid.NewGuid(),
                PermitNumber = "PTW-2026-00998",
                PermitType = PermitType.GENERAL_WORK,
                Status = PermitStatus.ACTIVE,
                CompanyType = CompanyType.CONTRACTOR,
                CurrentRevision = 1,
                JobDescription = "Work",
                WorkOrder = "WO-1",
            },
            CompanyName = "Baytown Fabrication",
            ModuleFacts =
            [
                new PermitModuleFact { ModuleKind = PermitModuleKind.CORE, Name = "departmentCode", Value = "MECH" },
            ],
        };
        var document = GeneralWorkDocuments.Compose(source, Guid.NewGuid(), DateTimeOffset.Parse("2026-12-14T12:00:00Z"));
        Assert.Contains(document.Sections.SelectMany(section => section.Lines), line => line.Contains("Baytown Fabrication", StringComparison.Ordinal));
        Assert.DoesNotContain(document.Sections.SelectMany(section => section.Lines), line => line.Contains("LCY - Mechanical", StringComparison.Ordinal));
    }

    private static GeneralWorkPush SamplePush(string companyType, string companyName, string? departmentCode) => new()
    {
        EventId = Guid.Parse("11111111-1111-4111-8111-111111111111"),
        PermitId = Guid.Parse("22222222-2222-4222-8222-222222222222"),
        Revision = 1,
        EventType = nameof(PermitEventType.PERMIT_CREATED),
        OccurredAt = DateTimeOffset.Parse("2026-12-14T12:00:00Z"),
        Body = new GeneralWorkBody
        {
            PermitType = "GENERAL_WORK",
            AreaId = Guid.Parse("33333333-3333-4333-8333-333333333333"),
            AreaName = "Unit 2",
            WorkOrder = "WO-1",
            JobDescription = "Inspect pump",
            CompanyType = companyType,
            CompanyName = companyName,
            Requester = "Mike Distefano",
            Craft = "Jordan",
            Hazards = ["mechanical"],
            Controls = ["barricade"],
            Ppe = ["hard hat"],
            ModuleFacts =
            [
                new ModuleFactInput { Module = "CORE", Name = "shiftSupervisorCode", Value = "MIKE" },
                ..(departmentCode is null
                    ? Array.Empty<ModuleFactInput>()
                    : [new ModuleFactInput { Module = "CORE", Name = "departmentCode", Value = departmentCode }]),
            ],
        },
    };
}
