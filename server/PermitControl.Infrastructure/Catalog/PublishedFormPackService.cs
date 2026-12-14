using Microsoft.EntityFrameworkCore;
using PermitControl.Domain;
using PermitControl.Infrastructure.Persistence;

namespace PermitControl.Infrastructure.Catalog;

public sealed class PublishedFormPackService(PermitDbContext database)
{
    public async Task<PublishedFormPack> GetPublishedAsync(CancellationToken cancellationToken = default)
    {
        var publication = await database.FormPublications.AsNoTracking()
            .FirstOrDefaultAsync(item => item.Id == 1, cancellationToken);
        var version = publication?.PublishedVersion ?? 0;
        if (version <= 0)
            return PublishedFormPacks.Default;

        var fields = await database.PermitFieldDefinitions.AsNoTracking()
            .Where(item => item.Enabled && item.ConfigurationVersion == version)
            .OrderBy(item => item.DisplayOrder)
            .ThenBy(item => item.Code)
            .ToListAsync(cancellationToken);
        if (fields.Count == 0)
            return PublishedFormPacks.Default;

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

    public async Task<IReadOnlyList<FormCatalogItem>> GetPpeAsync(CancellationToken cancellationToken = default)
    {
        var rows = await database.PpeDefinitions.AsNoTracking()
            .Where(item => item.Enabled)
            .OrderBy(item => item.DisplayOrder)
            .ThenBy(item => item.Name)
            .ToListAsync(cancellationToken);
        if (rows.Count == 0)
            return [.. PublishedFormPacks.DefaultPlantStandardPpe, .. PublishedFormPacks.DefaultAdditionalPpe];
        return rows.Select(item => new FormCatalogItem(
            item.Code,
            item.Name,
            item.Classification.ToString(),
            item.IsPlaceholder,
            item.Enabled,
            item.DisplayOrder)).ToArray();
    }

    public async Task<Phase3CatalogBundle> GetCatalogsAsync(CancellationToken cancellationToken = default)
    {
        var materials = await LoadOrDefault(
            database.MaterialDefinitions,
            PublishedFormPacks.DefaultMaterials,
            cancellationToken);
        var departments = await LoadOrDefault(
            database.DepartmentDefinitions,
            PublishedFormPacks.DefaultDepartments,
            cancellationToken);
        var extinguishers = await LoadOrDefault(
            database.FireExtinguisherDefinitions,
            PublishedFormPacks.DefaultFireExtinguishers,
            cancellationToken);
        var platforms = await LoadOrDefault(
            database.WorkPlatformDefinitions,
            PublishedFormPacks.DefaultWorkPlatforms,
            cancellationToken);
        var hazards = await LoadHazardsAsync(cancellationToken);
        var ppe = await GetPpeAsync(cancellationToken);
        return new Phase3CatalogBundle(materials, departments, extinguishers, platforms, hazards, ppe);
    }

    private async Task<IReadOnlyList<FormCatalogItem>> LoadHazardsAsync(CancellationToken cancellationToken)
    {
        var rows = await database.HazardDefinitions.AsNoTracking()
            .Where(item => item.Enabled)
            .OrderBy(item => item.DisplayOrder)
            .ThenBy(item => item.Name)
            .ToListAsync(cancellationToken);
        if (rows.Count == 0) return PublishedFormPacks.DefaultHazards;
        return rows.Select(item => new FormCatalogItem(
            item.Code,
            item.Name,
            "HAZARD",
            item.IsPlaceholder,
            item.Enabled,
            item.DisplayOrder)).ToArray();
    }

    private static async Task<IReadOnlyList<FormCatalogItem>> LoadOrDefault<T>(
        DbSet<T> set,
        IReadOnlyList<FormCatalogItem> fallback,
        CancellationToken cancellationToken) where T : class
    {
        var query = set.AsNoTracking();
        var rows = await query.ToListAsync(cancellationToken);
        if (rows.Count == 0) return fallback;
        return rows.Select(MapCoded).Where(item => item.Enabled).OrderBy(item => item.DisplayOrder).ToArray();
    }

    private static FormCatalogItem MapCoded(object row) => row switch
    {
        MaterialDefinition item => new(item.Code, item.Name, "MATERIAL", item.IsPlaceholder, item.Enabled, item.DisplayOrder),
        DepartmentDefinition item => new(item.Code, item.Name, "DEPARTMENT", item.IsPlaceholder, item.Enabled, item.DisplayOrder),
        FireExtinguisherDefinition item => new(item.Code, item.Name, "FIRE_EXTINGUISHER", item.IsPlaceholder, item.Enabled, item.DisplayOrder),
        WorkPlatformDefinition item => new(item.Code, item.Name, "WORK_PLATFORM", item.IsPlaceholder, item.Enabled, item.DisplayOrder),
        _ => new("", "", "", true, false, 0),
    };
}

public sealed record Phase3CatalogBundle(
    IReadOnlyList<FormCatalogItem> Materials,
    IReadOnlyList<FormCatalogItem> Departments,
    IReadOnlyList<FormCatalogItem> FireExtinguishers,
    IReadOnlyList<FormCatalogItem> WorkPlatforms,
    IReadOnlyList<FormCatalogItem> Hazards,
    IReadOnlyList<FormCatalogItem> Ppe);

public sealed record PublishedFormPackView(
    int ConfigurationVersion,
    IReadOnlyList<PublishedFieldDefinition> Fields,
    IReadOnlyList<PublishedRule> Rules,
    Phase3CatalogBundle Catalogs);
