using PermitControl.Domain;

namespace PermitControl.Domain.Tests;

public sealed class OpfEquipmentTests
{
    [Fact]
    public void Source_query_targets_WmsData_equipment_columns()
    {
        Assert.Equal("WMS_DATA", OpfEquipmentSource.Database);
        Assert.Equal("dbo.EQUIPMENTS", OpfEquipmentSource.Table);
        Assert.Contains("EQUIPMENTNO", OpfEquipmentSource.ListSql, StringComparison.Ordinal);
        Assert.Contains("DESCRIPTION", OpfEquipmentSource.ListSql, StringComparison.Ordinal);
        Assert.Contains("FUNCTLOCATION", OpfEquipmentSource.ListSql, StringComparison.Ordinal);
        Assert.DoesNotContain("INSERT", OpfEquipmentSource.ListSql, StringComparison.OrdinalIgnoreCase);
        Assert.DoesNotContain("UPDATE", OpfEquipmentSource.ListSql, StringComparison.OrdinalIgnoreCase);
        Assert.DoesNotContain("DELETE", OpfEquipmentSource.ListSql, StringComparison.OrdinalIgnoreCase);
        Assert.Equal("SELECT 1", OpfEquipmentSource.PingSql);
    }

    [Fact]
    public void Command_kinds_support_check_and_refresh_only()
    {
        Assert.Equal("CHECK", OpfEquipmentCommandKinds.Check);
        Assert.Equal("REFRESH", OpfEquipmentCommandKinds.Refresh);
        Assert.Equal("PENDING", OpfEquipmentCommandStatus.Pending);
    }

    [Fact]
    public void Capability_is_admin_manage_only()
    {
        Assert.Equal("EQUIPMENT_INTEGRATION_MANAGE", EquipmentIntegrationCapabilities.Manage);
    }
}
