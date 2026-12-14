using Microsoft.EntityFrameworkCore;
using Npgsql;
using PermitControl.Domain;
using PermitControl.Infrastructure.Persistence;

namespace PermitControl.Infrastructure.Catalog;

public sealed class PublishedFormPackService(PermitDbContext database)
{
    public async Task<PublishedConfiguration> ReadAsync(CancellationToken cancellationToken = default)
    {
        var publication = await database.FormPublications.AsNoTracking()
            .FirstOrDefaultAsync(item => item.Id == 1, cancellationToken);
        var version = publication?.PublishedVersion ?? 0;
        var pack = await LoadPackAsync(version, cancellationToken);
        var (catalogs, ready) = await LoadCatalogsAsync(version, cancellationToken);
        if (ready && pack.ConfigurationVersion <= 0)
            pack = new PublishedFormPack(1, pack.Fields, pack.Rules);
        return new PublishedConfiguration(pack, catalogs, ready, publication?.PublishedAt);
    }

    public async Task<PublishedFormPack> GetPublishedAsync(CancellationToken cancellationToken = default)
    {
        var configuration = await ReadAsync(cancellationToken);
        return configuration.Pack;
    }

    public async Task<Phase3CatalogBundle> GetCatalogsAsync(CancellationToken cancellationToken = default)
    {
        var configuration = await ReadAsync(cancellationToken);
        return configuration.Catalogs;
    }

    /// <summary>
    /// Published PPE only. Null means no approved snapshot, so callers may keep
    /// their own development fallback. An empty list is an approved empty catalog.
    /// </summary>
    public async Task<IReadOnlyList<FormCatalogItem>?> GetPpeAsync(CancellationToken cancellationToken = default)
    {
        var configuration = await ReadAsync(cancellationToken);
        if (!configuration.ConfigurationReady) return null;
        return configuration.Catalogs.Ppe.ToArray();
    }

    private async Task<PublishedFormPack> LoadPackAsync(int version, CancellationToken cancellationToken)
    {
        if (version <= 0) return new PublishedFormPack(0, [], []);

        var fields = await database.PermitFieldDefinitions.AsNoTracking()
            .Where(item => item.Enabled && item.ConfigurationVersion == version)
            .OrderBy(item => item.DisplayOrder)
            .ThenBy(item => item.Code)
            .ToListAsync(cancellationToken);
        if (fields.Count == 0) return new PublishedFormPack(version, [], []);

        var fieldIds = fields.Select(item => item.Id).ToArray();
        var choices = await database.PermitFieldChoices.AsNoTracking()
            .Where(item => fieldIds.Contains(item.FieldDefinitionId) && item.Enabled)
            .OrderBy(item => item.DisplayOrder)
            .ToListAsync(cancellationToken);
        var choiceMap = choices.GroupBy(item => item.FieldDefinitionId)
            .ToDictionary(group => group.Key, group => (IReadOnlyList<PublishedFieldChoice>)group
                .Select(item => new PublishedFieldChoice(item.Code, item.Label, item.DisplayOrder, item.Enabled, item.IsPlaceholder))
                .ToArray());

        var rules = await database.PermitRules.AsNoTracking()
            .Where(item => item.Enabled && item.ConfigurationVersion == version)
            .OrderBy(item => item.ConditionCode)
            .ThenBy(item => item.ActionTarget)
            .ToListAsync(cancellationToken);

        return new PublishedFormPack(
            version,
            fields.Select(item => new PublishedFieldDefinition(
                item.Code,
                item.Label,
                item.FieldType,
                item.ModuleKind,
                item.PermitType,
                item.Required,
                item.DisplayOrder,
                item.Enabled,
                item.IsPlaceholder,
                choiceMap.TryGetValue(item.Id, out var list) ? list : [])).ToArray(),
            rules.Select(item => new PublishedRule(
                item.ConditionCode,
                item.ConditionValue,
                item.Action,
                item.ActionTarget,
                item.Enabled)).ToArray());
    }

    private async Task<(Phase3CatalogBundle Catalogs, bool Ready)> LoadCatalogsAsync(int version, CancellationToken cancellationToken)
    {
        var empty = EmptyCatalogs();
        List<PublishedCatalogItem> rows = [];
        if (version > 0)
        {
            try
            {
                rows = await database.PublishedCatalogItems.AsNoTracking()
                    .Where(item => item.ConfigurationVersion == version)
                    .OrderBy(item => item.DisplayOrder)
                    .ThenBy(item => item.Name)
                    .ToListAsync(cancellationToken);
            }
            catch (PostgresException exception) when (exception.SqlState == PostgresErrorCodes.UndefinedTable)
            {
                rows = [];
            }
        }

        var live = await LoadLiveCatalogsAsync(cancellationToken);
        if (HasCatalogRows(live)) return (live, true);

        if (!CatalogPublicationRules.ConfigurationReady(version, rows.Count))
            return (empty, false);

        FormCatalogItem[] Of(string catalog) => rows
            .Where(item => item.Catalog.Equals(catalog, StringComparison.OrdinalIgnoreCase))
            .Select(item => new FormCatalogItem(
                item.Code,
                item.Name,
                string.IsNullOrWhiteSpace(item.Classification) ? item.Catalog : item.Classification,
                item.IsPlaceholder,
                item.Enabled,
                item.DisplayOrder))
            .ToArray();

        return (new Phase3CatalogBundle(
            Of("MATERIAL"),
            Of(CatalogPublicationRules.Departments),
            Of(CatalogPublicationRules.FireExtinguishers),
            Of(CatalogPublicationRules.WorkPlatforms),
            Of(CatalogPublicationRules.Hazards),
            Of(CatalogPublicationRules.Ppe),
            Of(CatalogPublicationRules.Controls),
            Of(CatalogPublicationRules.WorkActivities)), true);
    }

    /// <summary>
    /// Administration edits these tables. When no published snapshot exists yet,
    /// Permit creation uses the same rows Administration displays.
    /// </summary>
    private async Task<Phase3CatalogBundle> LoadLiveCatalogsAsync(CancellationToken cancellationToken)
    {
        var hazards = await database.HazardDefinitions.AsNoTracking().OrderBy(item => item.DisplayOrder).ThenBy(item => item.Name).ToListAsync(cancellationToken);
        var controls = await database.ControlDefinitions.AsNoTracking().OrderBy(item => item.DisplayOrder).ThenBy(item => item.Name).ToListAsync(cancellationToken);
        var ppe = await database.PpeDefinitions.AsNoTracking().OrderBy(item => item.DisplayOrder).ThenBy(item => item.Name).ToListAsync(cancellationToken);
        var extinguishers = await database.FireExtinguisherDefinitions.AsNoTracking().OrderBy(item => item.DisplayOrder).ThenBy(item => item.Name).ToListAsync(cancellationToken);
        var platforms = await database.WorkPlatformDefinitions.AsNoTracking().OrderBy(item => item.DisplayOrder).ThenBy(item => item.Name).ToListAsync(cancellationToken);
        var departments = await database.DepartmentDefinitions.AsNoTracking().OrderBy(item => item.DisplayOrder).ThenBy(item => item.Name).ToListAsync(cancellationToken);
        var activities = await database.WorkTypes.AsNoTracking().OrderBy(item => item.DisplayOrder).ThenBy(item => item.Name).ToListAsync(cancellationToken);
        var materials = await database.MaterialDefinitions.AsNoTracking().OrderBy(item => item.DisplayOrder).ThenBy(item => item.Name).ToListAsync(cancellationToken);

        return new Phase3CatalogBundle(
            materials.Select(item => new FormCatalogItem(item.Code, item.Name, "MATERIAL", item.IsPlaceholder, item.Enabled, item.DisplayOrder)).ToArray(),
            departments.Select(item => new FormCatalogItem(item.Code, item.Name, "DEPARTMENT", item.IsPlaceholder, item.Enabled, item.DisplayOrder)).ToArray(),
            extinguishers.Select(item => new FormCatalogItem(item.Code, item.Name, "FIRE_EXTINGUISHER", item.IsPlaceholder, item.Enabled, item.DisplayOrder)).ToArray(),
            platforms.Select(item => new FormCatalogItem(item.Code, item.Name, "WORK_PLATFORM", item.IsPlaceholder, item.Enabled, item.DisplayOrder)).ToArray(),
            hazards.Select(item => new FormCatalogItem(item.Code, item.Name, "HAZARD", item.IsPlaceholder, item.Enabled, item.DisplayOrder)).ToArray(),
            ppe.Select(item => new FormCatalogItem(item.Code, item.Name, item.Classification.ToString(), item.IsPlaceholder, item.Enabled, item.DisplayOrder)).ToArray(),
            controls.Select(item => new FormCatalogItem(item.Code, item.Name, "CONTROL", item.IsPlaceholder, item.Enabled, item.DisplayOrder)).ToArray(),
            activities.Select(item => new FormCatalogItem(item.Code, item.Name, "WORK_ACTIVITY", false, item.Enabled, item.DisplayOrder)).ToArray());
    }

    private static bool HasCatalogRows(Phase3CatalogBundle catalogs) =>
        catalogs.Hazards.Count + catalogs.Controls.Count + catalogs.Ppe.Count
        + catalogs.FireExtinguishers.Count + catalogs.WorkPlatforms.Count
        + catalogs.Departments.Count + catalogs.WorkActivities.Count > 0;

    private static Phase3CatalogBundle EmptyCatalogs() => new([], [], [], [], [], [], [], []);
}

public sealed record Phase3CatalogBundle(
    IReadOnlyList<FormCatalogItem> Materials,
    IReadOnlyList<FormCatalogItem> Departments,
    IReadOnlyList<FormCatalogItem> FireExtinguishers,
    IReadOnlyList<FormCatalogItem> WorkPlatforms,
    IReadOnlyList<FormCatalogItem> Hazards,
    IReadOnlyList<FormCatalogItem> Ppe,
    IReadOnlyList<FormCatalogItem> Controls,
    IReadOnlyList<FormCatalogItem> WorkActivities);

public sealed record PublishedFormPackView(
    int ConfigurationVersion,
    IReadOnlyList<PublishedFieldDefinition> Fields,
    IReadOnlyList<PublishedRule> Rules,
    Phase3CatalogBundle Catalogs,
    bool ConfigurationReady,
    DateTimeOffset? PublishedAt);

public sealed record PublishedConfiguration(
    PublishedFormPack Pack,
    Phase3CatalogBundle Catalogs,
    bool ConfigurationReady,
    DateTimeOffset? PublishedAt);
