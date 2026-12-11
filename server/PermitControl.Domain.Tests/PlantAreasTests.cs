using PermitControl.Domain;

namespace PermitControl.Domain.Tests;

public sealed class PlantAreasTests
{
    [Fact]
    public void Confirmed_catalog_has_fifteen_areas_in_display_order()
    {
        Assert.Equal(15, PlantAreas.Confirmed.Count);
        Assert.Equal(
            new[]
            {
                "100", "200", "300", "400", "500", "600", "700", "800", "900",
                "Plant Admin", "Reaction Lab", "QC Lab", "West Admin", "Product Warehouse", "Other",
            },
            PlantAreas.Confirmed.Select(item => item.Name).ToArray());
        Assert.Equal(Enumerable.Range(1, 15).ToArray(), PlantAreas.Confirmed.Select(item => item.DisplayOrder).ToArray());
        Assert.Equal(15, PlantAreas.Confirmed.Select(item => item.Id).Distinct().Count());
        Assert.Equal(15, PlantAreas.Confirmed.Select(item => item.Name).Distinct(StringComparer.Ordinal).Count());
        Assert.All(PlantAreas.Confirmed, item => Assert.NotEqual(Guid.Empty, item.Id));
        Assert.True(PlantAreas.IsConfirmed("Plant Admin"));
        Assert.True(PlantAreas.IsConfirmed("Reaction Lab"));
        Assert.True(PlantAreas.IsConfirmed("QC Lab"));
        Assert.True(PlantAreas.IsConfirmed("West Admin"));
        Assert.True(PlantAreas.IsConfirmed("Product Warehouse"));
        Assert.True(PlantAreas.IsConfirmed("Other"));
        Assert.False(PlantAreas.IsConfirmed("Tank Farm"));
        Assert.False(PlantAreas.IsConfirmed("Unit 1"));
        Assert.False(PlantAreas.IsConfirmed("Unit 2"));
        Assert.False(PlantAreas.IsConfirmed("Wastewater"));
    }

    [Fact]
    public void Historical_inactive_area_names_still_format_for_display()
    {
        Assert.Equal("Tank Farm", PlantAreas.Format("Tank Farm", null));
        Assert.Equal("Unit 1", PlantAreas.Format("Unit 1", "ignored"));
    }

    [Fact]
    public void Other_requires_a_description_for_issue_readiness()
    {
        var permit = new Permit
        {
            Id = Guid.NewGuid(),
            PermitNumber = "PTW-2026-00100",
            PermitType = PermitType.GENERAL_WORK,
            Status = PermitStatus.DRAFT,
            AreaId = PlantAreas.Other,
            EquipmentTag = "P-1",
            JobDescription = "Inspect",
            WorkOrder = "WO-1",
            CurrentRevision = 1,
        };
        var missing = PlantWorkflow.MissingForIssue(permit, PlantAreas.OtherName, 1, 1, 1, true, [], [PermitModuleKind.CORE], []);
        Assert.Contains("Other Area Description", missing);
        permit.OtherAreaDescription = "North Tank Pad";
        Assert.DoesNotContain("Other Area Description", PlantWorkflow.MissingForIssue(permit, PlantAreas.OtherName, 1, 1, 1, true, [], [PermitModuleKind.CORE], []));
    }

    [Fact]
    public void Format_shows_other_with_the_permit_location()
    {
        Assert.Equal("Reaction Lab", PlantAreas.Format("Reaction Lab", "ignored"));
        Assert.Equal("Other", PlantAreas.Format("Other", null));
        Assert.Equal("Other · North Tank Pad", PlantAreas.Format("Other", "North Tank Pad"));
        Assert.True(PlantAreas.IsOther("Other"));
        Assert.False(PlantAreas.IsOther("100"));
    }

    [Fact]
    public void Pdf_area_line_uses_other_description()
    {
        var document = GeneralWorkDocuments.Compose(new AuthoritativeGeneralWork
        {
            Permit = new Permit
            {
                Id = Guid.NewGuid(),
                PermitNumber = "PTW-2026-00101",
                PermitType = PermitType.GENERAL_WORK,
                Status = PermitStatus.ACTIVE,
                JobDescription = "Inspect",
                WorkOrder = "WO-1",
                CurrentRevision = 1,
                OtherAreaDescription = "North Tank Pad",
            },
            AreaName = "Other",
            OtherAreaDescription = "North Tank Pad",
        }, Guid.NewGuid(), new DateTimeOffset(2026, 11, 2, 12, 0, 0, TimeSpan.Zero));
        Assert.Contains(document.Sections, section => section.Title == "WORK LOCATION" && section.Lines.Any(line => line.Contains("Other · North Tank Pad", StringComparison.Ordinal)));
    }
}
