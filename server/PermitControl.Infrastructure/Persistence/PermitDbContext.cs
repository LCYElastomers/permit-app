using Microsoft.EntityFrameworkCore;
using PermitControl.Domain;

namespace PermitControl.Infrastructure.Persistence;

public sealed class PermitDbContext(DbContextOptions<PermitDbContext> options) : DbContext(options)
{
    public DbSet<User> Users => Set<User>();
    public DbSet<Role> Roles => Set<Role>();
    public DbSet<UserRole> UserRoles => Set<UserRole>();
    public DbSet<UserCredential> UserCredentials => Set<UserCredential>();
    public DbSet<UserPinHistory> UserPinHistories => Set<UserPinHistory>();
    public DbSet<UserQualification> UserQualifications => Set<UserQualification>();
    public DbSet<CredentialAudit> CredentialAudits => Set<CredentialAudit>();
    public DbSet<UserNotificationPreference> UserNotificationPreferences => Set<UserNotificationPreference>();
    public DbSet<UserSession> UserSessions => Set<UserSession>();
    public DbSet<UserCodeCounter> UserCodeCounters => Set<UserCodeCounter>();
    public DbSet<PermitPolicySetting> PermitPolicies => Set<PermitPolicySetting>();
    public DbSet<Area> Areas => Set<Area>();
    public DbSet<Equipment> Equipment => Set<Equipment>();
    public DbSet<Contractor> Contractors => Set<Contractor>();
    public DbSet<Permit> Permits => Set<Permit>();
    public DbSet<PermitRevision> PermitRevisions => Set<PermitRevision>();
    public DbSet<PermitEvent> PermitEvents => Set<PermitEvent>();
    public DbSet<PermitParticipant> PermitParticipants => Set<PermitParticipant>();
    public DbSet<PermitApproval> PermitApprovals => Set<PermitApproval>();
    public DbSet<PermitSignature> PermitSignatures => Set<PermitSignature>();
    public DbSet<PermitSignatureArtifact> PermitSignatureArtifacts => Set<PermitSignatureArtifact>();
    public DbSet<PermitModule> PermitModules => Set<PermitModule>();
    public DbSet<PermitHazard> PermitHazards => Set<PermitHazard>();
    public DbSet<PermitControlRecord> PermitControls => Set<PermitControlRecord>();
    public DbSet<PermitPpe> PermitPpe => Set<PermitPpe>();
    public DbSet<AtmosphericTest> AtmosphericTests => Set<AtmosphericTest>();
    public DbSet<Isolation> Isolations => Set<Isolation>();
    public DbSet<PermitSuspension> PermitSuspensions => Set<PermitSuspension>();
    public DbSet<PermitExtension> PermitExtensions => Set<PermitExtension>();
    public DbSet<PermitReauthorization> PermitReauthorizations => Set<PermitReauthorization>();
    public DbSet<PermitClosure> PermitClosures => Set<PermitClosure>();
    public DbSet<PermitCloseoutItem> PermitCloseoutItems => Set<PermitCloseoutItem>();
    public DbSet<Attachment> Attachments => Set<Attachment>();
    public DbSet<Device> Devices => Set<Device>();
    public DbSet<SyncEvent> SyncEvents => Set<SyncEvent>();
    public DbSet<PermitNumberCounter> PermitNumberCounters => Set<PermitNumberCounter>();
    public DbSet<PermitExport> PermitExports => Set<PermitExport>();
    public DbSet<PermitModuleFact> PermitModuleFacts => Set<PermitModuleFact>();
    public DbSet<WorkType> WorkTypes => Set<WorkType>();
    public DbSet<HazardDefinition> HazardDefinitions => Set<HazardDefinition>();
    public DbSet<ControlDefinition> ControlDefinitions => Set<ControlDefinition>();
    public DbSet<PpeDefinition> PpeDefinitions => Set<PpeDefinition>();
    public DbSet<MaterialDefinition> MaterialDefinitions => Set<MaterialDefinition>();
    public DbSet<DepartmentDefinition> DepartmentDefinitions => Set<DepartmentDefinition>();
    public DbSet<FireExtinguisherDefinition> FireExtinguisherDefinitions => Set<FireExtinguisherDefinition>();
    public DbSet<WorkPlatformDefinition> WorkPlatformDefinitions => Set<WorkPlatformDefinition>();
    public DbSet<PermitTemplate> PermitTemplates => Set<PermitTemplate>();
    public DbSet<PermitTemplateItem> PermitTemplateItems => Set<PermitTemplateItem>();
    public DbSet<PermitFieldDefinition> PermitFieldDefinitions => Set<PermitFieldDefinition>();
    public DbSet<PermitFieldChoice> PermitFieldChoices => Set<PermitFieldChoice>();
    public DbSet<FormPublication> FormPublications => Set<FormPublication>();
    public DbSet<PermitRule> PermitRules => Set<PermitRule>();
    public DbSet<PublishedCatalogItem> PublishedCatalogItems => Set<PublishedCatalogItem>();
    public DbSet<ConfigurationAudit> ConfigurationAudits => Set<ConfigurationAudit>();
    public DbSet<ClassificationDefinition> ClassificationDefinitions => Set<ClassificationDefinition>();
    public DbSet<PermitClassification> PermitClassifications => Set<PermitClassification>();
    public DbSet<OpfEquipment> OpfEquipment => Set<OpfEquipment>();
    public DbSet<OpfEquipmentIntegrationStatus> OpfEquipmentIntegrationStatuses => Set<OpfEquipmentIntegrationStatus>();
    public DbSet<OpfEquipmentSyncRun> OpfEquipmentSyncRuns => Set<OpfEquipmentSyncRun>();
    public DbSet<OpfEquipmentCommand> OpfEquipmentCommands => Set<OpfEquipmentCommand>();

    protected override void OnModelCreating(ModelBuilder modelBuilder)
    {
        ModelConfiguration.Configure(modelBuilder);
    }
}
