using PermitControl.Domain;

namespace PermitControl.Domain.Tests;

public sealed class WorkActivityMappingTests
{
    [Fact]
    public void Direct_specialty_activities_map_to_classifications()
    {
        var codes = WorkActivityMapping.ClassificationsFrom(
        [
            WorkActivityMapping.HotWork,
            WorkActivityMapping.ConfinedSpace,
            WorkActivityMapping.Entry,
            WorkActivityMapping.LineBreak,
        ]);
        Assert.Equal([PermitType.HOT_WORK, PermitType.CONFINED_SPACE], codes);
        Assert.Equal(["ENTRY", "LINE_BREAK"], WorkActivityMapping.Unresolved(
        [
            WorkActivityMapping.HotWork,
            WorkActivityMapping.Entry,
            WorkActivityMapping.LineBreak,
        ]));
    }

    [Fact]
    public void Hazardous_energy_requires_loto_without_title_classification()
    {
        Assert.True(WorkActivityMapping.RequiresLotoIsolation([WorkActivityMapping.ControlOfHazardousEnergy]));
        Assert.Empty(WorkActivityMapping.ClassificationsFrom([WorkActivityMapping.ControlOfHazardousEnergy]));
    }

    [Fact]
    public void Resolve_from_activities_sets_primary_and_title()
    {
        var set = PermitClassificationModel.Resolve(
            WorkActivityMapping.ClassificationsFrom([WorkActivityMapping.ConfinedSpace, WorkActivityMapping.HotWork]));
        Assert.Equal(PermitType.HOT_WORK, set.Primary);
        Assert.Equal("HOT WORK / CONFINED SPACE PERMIT", PermitClassificationModel.DisplayTitle(set));
        Assert.Equal(
            "HOT WORK / CONFINED SPACE PERMIT",
            PermitClassificationModel.DisplayTitle(
                PermitClassificationModel.Resolve(
                    WorkActivityMapping.ClassificationsFrom([WorkActivityMapping.HotWork, WorkActivityMapping.ConfinedSpace]))));
    }
}
