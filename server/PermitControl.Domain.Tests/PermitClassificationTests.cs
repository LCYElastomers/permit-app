using PermitControl.Domain;

namespace PermitControl.Domain.Tests;

public sealed class PermitClassificationTests
{
    [Fact]
    public void Empty_selection_defaults_to_general_work()
    {
        var set = PermitClassificationModel.Resolve([]);
        Assert.Equal(PermitType.GENERAL_WORK, set.Primary);
        Assert.Equal("GENERAL WORK PERMIT", PermitClassificationModel.DisplayTitle(set));
        Assert.DoesNotContain("COMBINED", PermitClassificationModel.DisplayTitle(set));
    }

    [Fact]
    public void Specialty_set_omits_general_work_from_title_and_sets_primary_by_rank()
    {
        var set = PermitClassificationModel.Resolve(
        [
            PermitType.GENERAL_WORK,
            PermitType.CONFINED_SPACE,
            PermitType.HOT_WORK,
        ]);

        Assert.Equal(PermitType.HOT_WORK, set.Primary);
        Assert.Equal(PermitType.HOT_WORK, PermitClassificationModel.CompatibilityPermitType(set));
        Assert.Equal("HOT WORK / CONFINED SPACE PERMIT", PermitClassificationModel.DisplayTitle(set));
        Assert.DoesNotContain("GENERAL WORK", PermitClassificationModel.DisplayTitle(set));
        Assert.DoesNotContain("COMBINED", PermitClassificationModel.DisplayTitle(set));
    }

    [Fact]
    public void Title_order_follows_catalog_rank_not_selection_order()
    {
        var set = PermitClassificationModel.Resolve(
        [
            PermitType.LIVE_ELECTRICAL,
            PermitType.EXCAVATION,
            PermitType.HOT_WORK,
        ]);

        Assert.Equal(PermitType.EXCAVATION, set.Primary);
        Assert.Equal("EXCAVATION / HOT WORK / LIVE ELECTRICAL PERMIT", PermitClassificationModel.DisplayTitle(set));
    }

    [Fact]
    public void Configurable_catalog_can_reorder_primary_and_title()
    {
        var catalog = PermitClassificationModel.DefaultCatalog.Select(item => new ClassificationDefinition
        {
            Id = item.Id,
            Code = item.Code,
            Name = item.Name,
            TitleFragment = item.TitleFragment,
            DisplayOrder = item.Code == nameof(PermitType.CONFINED_SPACE) ? 5 : item.DisplayOrder,
            Enabled = item.Enabled,
            IsSpecialty = item.IsSpecialty,
            CreatedAt = item.CreatedAt,
        }).ToArray();

        var set = PermitClassificationModel.Resolve(
            [PermitType.HOT_WORK, PermitType.CONFINED_SPACE],
            catalog);

        Assert.Equal(PermitType.CONFINED_SPACE, set.Primary);
        Assert.Equal("CONFINED SPACE / HOT WORK PERMIT", PermitClassificationModel.DisplayTitle(set, catalog));
    }

    [Theory]
    [InlineData(ClassificationMatchMode.MATCH_ANY, new[] { PermitType.HOT_WORK }, true)]
    [InlineData(ClassificationMatchMode.MATCH_ANY, new[] { PermitType.CONFINED_SPACE }, true)]
    [InlineData(ClassificationMatchMode.MATCH_ANY, new[] { PermitType.EXCAVATION }, false)]
    [InlineData(ClassificationMatchMode.MATCH_ALL, new[] { PermitType.HOT_WORK, PermitType.CONFINED_SPACE }, true)]
    [InlineData(ClassificationMatchMode.MATCH_ALL, new[] { PermitType.HOT_WORK, PermitType.EXCAVATION }, false)]
    public void Archive_filter_uses_classification_codes(ClassificationMatchMode mode, PermitType[] filters, bool expected)
    {
        var held = new[] { PermitType.HOT_WORK, PermitType.CONFINED_SPACE };
        Assert.Equal(expected, PermitClassificationModel.MatchesArchiveFilter(held, filters, mode));
    }

    [Fact]
    public void Legacy_permit_type_backfill_keeps_historical_single_classification()
    {
        var set = PermitClassificationModel.FromLegacyPermitType(PermitType.LIVE_ELECTRICAL);
        Assert.Equal(PermitType.LIVE_ELECTRICAL, set.Primary);
        Assert.Equal("LIVE ELECTRICAL PERMIT", PermitClassificationModel.DisplayTitle(set));
        var rows = PermitClassificationModel.Materialize(
            Guid.NewGuid(),
            1,
            set,
            ClassificationSource.LEGACY_PERMIT_TYPE,
            DateTimeOffset.UtcNow);
        Assert.Single(rows);
        Assert.Equal("LIVE_ELECTRICAL", rows[0].ClassificationCode);
    }

    [Fact]
    public void Requirement_contract_unions_modules_and_keeps_shared_title()
    {
        var result = PermitRequirementContract.Evaluate(new PermitRequirementInput(
            Activities: ["Hot Work", "Confined Space"],
            Hazards: ["fire/hot work"],
            Controls: ["JSA"],
            SelectedPpe: ["hard hat"],
            Answers: new Dictionary<string, string>(),
            SelectedClassifications: [PermitType.HOT_WORK, PermitType.CONFINED_SPACE],
            FormConfigurationVersion: 1,
            ClassificationCatalogVersion: 1));

        Assert.Equal(PermitType.HOT_WORK, result.Classifications.Primary);
        Assert.Equal("HOT WORK / CONFINED SPACE PERMIT", result.DisplayTitle);
        Assert.Contains(PermitModuleKind.HOT_WORK, result.RequiredModules);
        Assert.Contains(PermitModuleKind.CONFINED_SPACE, result.RequiredModules);
        Assert.Contains(PermitModuleKind.FIRE_WATCH, result.RequiredModules);
        Assert.Empty(result.ReadinessBlockers);
    }

    [Fact]
    public void Sign_off_assurance_rejects_signing_as_another_user()
    {
        var self = Guid.Parse("11111111-1111-4111-8111-111111111111");
        var other = Guid.Parse("22222222-2222-4222-8222-222222222222");
        Assert.True(SignOffAssurance.ActorMaySign(self, self));
        Assert.False(SignOffAssurance.ActorMaySign(self, other));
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
}
