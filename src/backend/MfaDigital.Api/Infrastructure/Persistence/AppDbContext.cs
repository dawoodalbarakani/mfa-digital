using Microsoft.AspNetCore.Identity.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore;
using MfaDigital.Api.Modules.Identity.Domain;
using MfaDigital.Api.Modules.Missions.Domain;
using MfaDigital.Api.Modules.Organizations.Domain;
using MfaDigital.Api.Modules.CitizenServices.Domain;
using MfaDigital.Api.Modules.ConsularCases.Domain;
using MfaDigital.Api.Modules.Operations.Domain;

namespace MfaDigital.Api.Infrastructure.Persistence;

public sealed class AppDbContext(DbContextOptions<AppDbContext> options)
    : IdentityDbContext<ApplicationUser, ApplicationRole, Guid>(options)
{
    public DbSet<OrganizationUnit> OrganizationUnits => Set<OrganizationUnit>();
    public DbSet<Mission> Missions => Set<Mission>();
    public DbSet<UserMissionAssignment> UserMissionAssignments => Set<UserMissionAssignment>();
    public DbSet<RefreshToken> RefreshTokens => Set<RefreshToken>();
    public DbSet<MfaLoginChallenge> MfaLoginChallenges => Set<MfaLoginChallenge>();
    public DbSet<ServiceDefinition> ServiceDefinitions => Set<ServiceDefinition>();
    public DbSet<BeneficiaryProfile> BeneficiaryProfiles => Set<BeneficiaryProfile>();
    public DbSet<ServiceRequest> ServiceRequests => Set<ServiceRequest>();
    public DbSet<ServiceRequestEvent> ServiceRequestEvents => Set<ServiceRequestEvent>();
    public DbSet<ConsularCase> ConsularCases => Set<ConsularCase>();
    public DbSet<CaseAssignment> CaseAssignments => Set<CaseAssignment>();
    public DbSet<CaseReview> CaseReviews => Set<CaseReview>();
    public DbSet<CaseDocumentMetadata> CaseDocumentMetadata => Set<CaseDocumentMetadata>();
    public DbSet<CaseActivity> CaseActivities => Set<CaseActivity>();
    public DbSet<SlaPolicy> SlaPolicies => Set<SlaPolicy>();
    public DbSet<AuditEvent> AuditEvents => Set<AuditEvent>();
    public DbSet<NotificationOutboxMessage> NotificationOutboxMessages => Set<NotificationOutboxMessage>();
    public DbSet<NotificationDeliveryAttempt> NotificationDeliveryAttempts => Set<NotificationDeliveryAttempt>();

    protected override void OnModelCreating(ModelBuilder modelBuilder)
    {
        base.OnModelCreating(modelBuilder);
        modelBuilder.Entity<OrganizationUnit>(entity =>
        {
            entity.ToTable("organization_units");
            entity.HasKey(x => x.Id);
            entity.Property(x => x.Code).HasMaxLength(32).IsRequired();
            entity.Property(x => x.NameAr).HasMaxLength(200).IsRequired();
            entity.Property(x => x.NameEn).HasMaxLength(200).IsRequired();
            entity.Property(x => x.Type).HasConversion<string>().HasMaxLength(32);
            entity.Property(x => x.Status).HasConversion<string>().HasMaxLength(16);
            entity.HasIndex(x => x.Code).IsUnique();
            entity.HasOne(x => x.Parent).WithMany(x => x.Children).HasForeignKey(x => x.ParentId).OnDelete(DeleteBehavior.Restrict);
        });
        modelBuilder.Entity<Mission>(entity =>
        {
            entity.ToTable("missions");
            entity.HasKey(x => x.Id);
            entity.Property(x => x.Code).HasMaxLength(32).IsRequired();
            entity.Property(x => x.NameAr).HasMaxLength(200).IsRequired();
            entity.Property(x => x.NameEn).HasMaxLength(200).IsRequired();
            entity.Property(x => x.CountryCode).HasMaxLength(2).IsFixedLength().IsRequired();
            entity.Property(x => x.City).HasMaxLength(120).IsRequired();
            entity.Property(x => x.Status).HasConversion<string>().HasMaxLength(16);
            entity.HasIndex(x => x.Code).IsUnique();
            entity.HasIndex(x => x.CountryCode);
            entity.HasOne(x => x.OrganizationUnit).WithMany().HasForeignKey(x => x.OrganizationUnitId).OnDelete(DeleteBehavior.Restrict);
        });
        modelBuilder.Entity<ApplicationUser>().HasOne<OrganizationUnit>().WithMany().HasForeignKey(x => x.OrganizationUnitId).OnDelete(DeleteBehavior.Restrict);
        modelBuilder.Entity<UserMissionAssignment>(entity =>
        {
            entity.ToTable("identity_user_missions");
            entity.HasKey(x => new { x.UserId, x.MissionId });
            entity.HasOne(x => x.User).WithMany(x => x.MissionAssignments).HasForeignKey(x => x.UserId).OnDelete(DeleteBehavior.Cascade);
            entity.HasOne<Mission>().WithMany().HasForeignKey(x => x.MissionId).OnDelete(DeleteBehavior.Restrict);
        });
        modelBuilder.Entity<RefreshToken>(entity =>
        {
            entity.ToTable("identity_refresh_tokens");
            entity.HasKey(x => x.Id);
            entity.Property(x => x.TokenHash).HasMaxLength(64).IsRequired();
            entity.HasIndex(x => x.TokenHash).IsUnique();
            entity.HasIndex(x => new { x.UserId, x.ExpiresAtUtc });
            entity.HasIndex(x => new { x.UserId, x.FamilyId });
            entity.HasOne<ApplicationUser>().WithMany().HasForeignKey(x => x.UserId).OnDelete(DeleteBehavior.Cascade);
        });
        modelBuilder.Entity<MfaLoginChallenge>(entity =>
        {
            entity.ToTable("identity_mfa_login_challenges");
            entity.HasKey(x => x.Id);
            entity.Property(x => x.TokenHash).HasMaxLength(64).IsRequired();
            entity.HasIndex(x => x.TokenHash).IsUnique();
            entity.HasIndex(x => new { x.UserId, x.ExpiresAtUtc });
            entity.HasOne<ApplicationUser>().WithMany().HasForeignKey(x => x.UserId).OnDelete(DeleteBehavior.Cascade);
        });
        modelBuilder.Entity<ServiceDefinition>(entity =>
        {
            entity.ToTable("service_definitions");
            entity.HasKey(x => x.Id);
            entity.Property(x => x.Code).HasMaxLength(32).IsRequired();
            entity.Property(x => x.NameAr).HasMaxLength(200).IsRequired();
            entity.Property(x => x.NameEn).HasMaxLength(200).IsRequired();
            entity.Property(x => x.DescriptionAr).HasMaxLength(2000).IsRequired();
            entity.Property(x => x.DescriptionEn).HasMaxLength(2000).IsRequired();
            entity.HasIndex(x => x.Code).IsUnique();
        });
        modelBuilder.Entity<BeneficiaryProfile>(entity =>
        {
            entity.ToTable("beneficiary_profiles");
            entity.HasKey(x => x.Id);
            entity.Property(x => x.ReferenceCode).HasMaxLength(48).IsRequired();
            entity.Property(x => x.FullNameAr).HasMaxLength(200).IsRequired();
            entity.Property(x => x.FullNameEn).HasMaxLength(200).IsRequired();
            entity.Property(x => x.ContactEmail).HasMaxLength(256);
            entity.Property(x => x.ContactPhone).HasMaxLength(40);
            entity.HasIndex(x => new { x.MissionId, x.ReferenceCode }).IsUnique();
            entity.HasOne<Mission>().WithMany().HasForeignKey(x => x.MissionId).OnDelete(DeleteBehavior.Restrict);
        });
        modelBuilder.Entity<ServiceRequest>(entity =>
        {
            entity.ToTable("service_requests");
            entity.HasKey(x => x.Id);
            entity.Property(x => x.TrackingNumber).HasMaxLength(32).IsRequired();
            entity.Property(x => x.Status).HasConversion<string>().HasMaxLength(32);
            entity.Property(x => x.ApplicantNotes).HasMaxLength(2000);
            entity.HasIndex(x => x.TrackingNumber).IsUnique();
            entity.HasIndex(x => new { x.MissionId, x.Status, x.CreatedAtUtc });
            entity.HasOne(x => x.ServiceDefinition).WithMany().HasForeignKey(x => x.ServiceDefinitionId).OnDelete(DeleteBehavior.Restrict);
            entity.HasOne(x => x.Beneficiary).WithMany().HasForeignKey(x => x.BeneficiaryId).OnDelete(DeleteBehavior.Restrict);
            entity.HasOne<Mission>().WithMany().HasForeignKey(x => x.MissionId).OnDelete(DeleteBehavior.Restrict);
        });
        modelBuilder.Entity<ServiceRequestEvent>(entity =>
        {
            entity.ToTable("service_request_events");
            entity.HasKey(x => x.Id);
            entity.Property(x => x.FromStatus).HasConversion<string>().HasMaxLength(32);
            entity.Property(x => x.ToStatus).HasConversion<string>().HasMaxLength(32);
            entity.Property(x => x.Note).HasMaxLength(2000);
            entity.HasIndex(x => new { x.ServiceRequestId, x.CreatedAtUtc });
            entity.HasOne(x => x.ServiceRequest).WithMany(x => x.Events).HasForeignKey(x => x.ServiceRequestId).OnDelete(DeleteBehavior.Cascade);
        });
        modelBuilder.Entity<ConsularCase>(entity =>
        {
            entity.ToTable("consular_cases");
            entity.HasKey(x => x.Id);
            entity.Property(x => x.CaseNumber).HasMaxLength(32).IsRequired();
            entity.Property(x => x.CaseType).HasMaxLength(80).IsRequired();
            entity.Property(x => x.Status).HasConversion<string>().HasMaxLength(32);
            entity.HasIndex(x => x.CaseNumber).IsUnique();
            entity.HasIndex(x => x.ServiceRequestId).IsUnique();
            entity.HasIndex(x => new { x.MissionId, x.Status, x.CreatedAtUtc });
            entity.HasOne(x => x.ServiceRequest).WithMany().HasForeignKey(x => x.ServiceRequestId).OnDelete(DeleteBehavior.Restrict);
            entity.HasOne<Mission>().WithMany().HasForeignKey(x => x.MissionId).OnDelete(DeleteBehavior.Restrict);
        });
        modelBuilder.Entity<CaseAssignment>(entity =>
        {
            entity.ToTable("consular_case_assignments");
            entity.HasKey(x => x.Id);
            entity.HasIndex(x => new { x.ConsularCaseId, x.UnassignedAtUtc });
            entity.HasOne(x => x.ConsularCase).WithMany(x => x.Assignments).HasForeignKey(x => x.ConsularCaseId).OnDelete(DeleteBehavior.Cascade);
            entity.HasOne<ApplicationUser>().WithMany().HasForeignKey(x => x.AssignedUserId).OnDelete(DeleteBehavior.Restrict);
            entity.HasOne<ApplicationUser>().WithMany().HasForeignKey(x => x.AssignedByUserId).OnDelete(DeleteBehavior.Restrict);
        });
        modelBuilder.Entity<CaseReview>(entity =>
        {
            entity.ToTable("consular_case_reviews");
            entity.HasKey(x => x.Id);
            entity.Property(x => x.Outcome).HasConversion<string>().HasMaxLength(32);
            entity.Property(x => x.Notes).HasMaxLength(4000).IsRequired();
            entity.HasIndex(x => new { x.ConsularCaseId, x.CreatedAtUtc });
            entity.HasOne(x => x.ConsularCase).WithMany(x => x.Reviews).HasForeignKey(x => x.ConsularCaseId).OnDelete(DeleteBehavior.Cascade);
            entity.HasOne<ApplicationUser>().WithMany().HasForeignKey(x => x.ReviewerUserId).OnDelete(DeleteBehavior.Restrict);
        });
        modelBuilder.Entity<CaseDocumentMetadata>(entity =>
        {
            entity.ToTable("consular_case_document_metadata");
            entity.HasKey(x => x.Id);
            entity.Property(x => x.DocumentTypeCode).HasMaxLength(48).IsRequired();
            entity.Property(x => x.FileName).HasMaxLength(255).IsRequired();
            entity.Property(x => x.ContentType).HasMaxLength(100).IsRequired();
            entity.Property(x => x.Status).HasConversion<string>().HasMaxLength(32);
            entity.Property(x => x.ReviewNote).HasMaxLength(2000);
            entity.HasIndex(x => new { x.ConsularCaseId, x.DocumentTypeCode });
            entity.HasOne(x => x.ConsularCase).WithMany(x => x.Documents).HasForeignKey(x => x.ConsularCaseId).OnDelete(DeleteBehavior.Cascade);
            entity.HasOne<ApplicationUser>().WithMany().HasForeignKey(x => x.SubmittedByUserId).OnDelete(DeleteBehavior.Restrict);
            entity.HasOne<ApplicationUser>().WithMany().HasForeignKey(x => x.ReviewedByUserId).OnDelete(DeleteBehavior.Restrict);
        });
        modelBuilder.Entity<SlaPolicy>(entity =>
        {
            entity.ToTable("operations_sla_policies");
            entity.HasKey(x => x.Id);
            entity.Property(x => x.ScopeKey).HasMaxLength(64).IsRequired();
            entity.HasIndex(x => x.ScopeKey).IsUnique();
            entity.HasOne<Mission>().WithMany().HasForeignKey(x => x.MissionId).OnDelete(DeleteBehavior.Restrict);
        });
        modelBuilder.Entity<AuditEvent>(entity =>
        {
            entity.ToTable("operations_audit_events");
            entity.HasKey(x => x.Id);
            entity.Property(x => x.Action).HasMaxLength(80).IsRequired();
            entity.Property(x => x.EntityType).HasMaxLength(80).IsRequired();
            entity.Property(x => x.Reason).HasMaxLength(500).IsRequired();
            entity.Property(x => x.CorrelationId).HasMaxLength(100);
            entity.HasIndex(x => new { x.MissionId, x.OccurredAtUtc });
            entity.HasIndex(x => new { x.EntityType, x.EntityId, x.OccurredAtUtc });
            entity.HasIndex(x => new { x.ActorUserId, x.OccurredAtUtc });
        });
        modelBuilder.Entity<NotificationOutboxMessage>(entity =>
        {
            entity.ToTable("operations_notification_outbox");
            entity.HasKey(x => x.Id);
            entity.Property(x => x.EventType).HasMaxLength(80).IsRequired();
            entity.Property(x => x.Channel).HasMaxLength(16).IsRequired();
            entity.Property(x => x.IdempotencyKey).HasMaxLength(128).IsRequired();
            entity.Property(x => x.PayloadJson).HasMaxLength(4096).IsRequired();
            entity.Property(x => x.Status).HasConversion<string>().HasMaxLength(24).IsRequired();
            entity.Property(x => x.LastError).HasMaxLength(500);
            entity.Property(x => x.Version).IsConcurrencyToken();
            entity.HasIndex(x => x.IdempotencyKey).IsUnique();
            entity.HasIndex(x => new { x.MissionId, x.Status, x.CreatedAtUtc });
        });
        modelBuilder.Entity<NotificationDeliveryAttempt>(entity =>
        {
            entity.ToTable("operations_notification_delivery_attempts");
            entity.HasKey(x => x.Id);
            entity.Property(x => x.ProviderName).HasMaxLength(40).IsRequired();
            entity.Property(x => x.Outcome).HasMaxLength(24).IsRequired();
            entity.Property(x => x.FailureReason).HasMaxLength(500);
            entity.HasIndex(x => new { x.NotificationOutboxMessageId, x.AttemptNumber }).IsUnique();
            entity.HasOne<NotificationOutboxMessage>().WithMany()
                .HasForeignKey(x => x.NotificationOutboxMessageId).OnDelete(DeleteBehavior.Cascade);
        });
        modelBuilder.Entity<CaseActivity>(entity =>
        {
            entity.ToTable("consular_case_activities");
            entity.HasKey(x => x.Id);
            entity.Property(x => x.ActivityType).HasMaxLength(48).IsRequired();
            entity.Property(x => x.Description).HasMaxLength(2000).IsRequired();
            entity.HasIndex(x => new { x.ConsularCaseId, x.CreatedAtUtc });
            entity.HasOne(x => x.ConsularCase).WithMany(x => x.Activities).HasForeignKey(x => x.ConsularCaseId).OnDelete(DeleteBehavior.Cascade);
            entity.HasOne<ApplicationUser>().WithMany().HasForeignKey(x => x.ActorUserId).OnDelete(DeleteBehavior.Restrict);
        });
    }
}
