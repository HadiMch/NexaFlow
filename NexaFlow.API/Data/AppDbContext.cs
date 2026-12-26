using Microsoft.AspNetCore.Identity.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore;
using NexaFlow.API.Models;
using NexaFlow.API.Data.Configurations;

namespace NexaFlow.API.Data;

public class AppDbContext : IdentityDbContext<ApplicationUser>
{
    public AppDbContext(DbContextOptions<AppDbContext> options)
        : base(options)
    {
    }
    public DbSet<WorkspacePurgeAuditEvent> WorkspacePurgeAuditEvents { get; set; } = null!;

    public DbSet<Customer> Customers { get; set; } = null!;
    public DbSet<Product> Products { get; set; } = null!;
    public DbSet<CustomerActivity> CustomerActivities { get; set; } = null!;
    public DbSet<BusinessTask> BusinessTasks { get; set; } = null!;
    public DbSet<Workspace> Workspaces { get; set; } = null!;
    public DbSet<WorkspaceMembership> WorkspaceMemberships { get; set; } = null!;
    public DbSet<WorkspaceInvitation> WorkspaceInvitations { get; set; } = null!;
    public DbSet<WorkspaceInvitationDelivery> WorkspaceInvitationDeliveries { get; set; } = null!;
    public DbSet<PendingEmailChange> PendingEmailChanges { get; set; } = null!;
    public DbSet<PendingPasswordReset> PendingPasswordResets { get; set; } = null!;
    public DbSet<PendingAccountRegistration> PendingAccountRegistrations { get; set; } = null!;
    public DbSet<AccountRegistrationDelivery> AccountRegistrationDeliveries { get; set; } = null!;
    public DbSet<AccountSecurityNotification> AccountSecurityNotifications
    { get; set; } = null!;
    public DbSet<AccountSession> AccountSessions { get; set; } = null!;
    public DbSet<AccountSecurityEvent> AccountSecurityEvents
    { get; set; } = null!;
    public DbSet<WorkspaceOwnershipTransfer> WorkspaceOwnershipTransfers
    { get; set; } = null!;
    public DbSet<WorkspaceOwnershipTransferAuditEvent>
        WorkspaceOwnershipTransferAuditEvents
    { get; set; } = null!;
    public DbSet<AccountMfaAuthenticator> AccountMfaAuthenticators
    { get; set; } = null!;

    public DbSet<AccountMfaRecoveryCode> AccountMfaRecoveryCodes
    { get; set; } = null!;

    public DbSet<AccountMfaChallenge> AccountMfaChallenges
    { get; set; } = null!;
    public DbSet<AccountPasskey> AccountPasskeys { get; set; } = null!;
    public DbSet<AccountPasskeyCeremony> AccountPasskeyCeremonies { get; set; } = null!;

    public DbSet<ExternalAuthenticationOperation>
        ExternalAuthenticationOperations
    { get; set; } = null!;

    public DbSet<AiConversation> AiConversations => Set<AiConversation>();

    public DbSet<AiConversationMessage> AiConversationMessages =>
        Set<AiConversationMessage>();

    public DbSet<AiConversationGenerationClaim> AiConversationGenerationClaims =>
        Set<AiConversationGenerationClaim>();

    protected override void OnModelCreating(ModelBuilder modelBuilder)
    {
        modelBuilder.ApplyConfiguration(new NexaFlow.API.Data.Configurations.AiGenerationUsageConfiguration());

        base.OnModelCreating(modelBuilder);
        modelBuilder.ApplyConfiguration(new NexaFlow.API.Data.Configurations.AiConversationGenerationClaimConfiguration());

        modelBuilder.ApplyConfiguration(new NexaFlow.API.Data.Configurations.AiConversationConfiguration());
        modelBuilder.ApplyConfiguration(new NexaFlow.API.Data.Configurations.AiConversationMessageConfiguration());

        modelBuilder.ApplyConfiguration(
            new ExternalAuthenticationOperationConfiguration());

        modelBuilder.ApplyConfiguration(
            new AccountMfaAuthenticatorConfiguration());

        modelBuilder.ApplyConfiguration(
            new AccountMfaRecoveryCodeConfiguration());

        modelBuilder.ApplyConfiguration(
            new AccountMfaChallengeConfiguration());

        modelBuilder.ApplyConfiguration(
            new AccountPasskeyConfiguration());

        modelBuilder.ApplyConfiguration(
            new AccountPasskeyCeremonyConfiguration());


        modelBuilder.ApplyConfiguration(
            new WorkspacePurgeAuditEventConfiguration());

        modelBuilder.ApplyConfiguration(
            new AccountRegistrationDeliveryConfiguration());

        modelBuilder.ApplyConfiguration(
            new PendingAccountRegistrationConfiguration());

        modelBuilder.ApplyConfiguration(new WorkspaceOwnershipTransferAuditConfiguration());

        modelBuilder.ApplyConfiguration(
            new WorkspaceOwnershipTransferConfiguration());

        modelBuilder.ApplyConfiguration(
            new WorkspaceInvitationConfiguration());

        modelBuilder.ApplyConfiguration(
            new WorkspaceInvitationDeliveryConfiguration());

        modelBuilder.ApplyConfiguration(
            new AccountSessionConfiguration());

        modelBuilder.ApplyConfiguration(
            new AccountSecurityEventConfiguration());

        // Enforce account email uniqueness at the database level.
        modelBuilder.Entity<ApplicationUser>()
            .HasIndex(user => user.NormalizedEmail)
            .IsUnique();

        // Account email change requests.
        modelBuilder.ApplyConfiguration(
            new PendingEmailChangeConfiguration());

        // Account password reset requests.
        modelBuilder.ApplyConfiguration(
            new PendingPasswordResetConfiguration());

        // Account security notification outbox.
        modelBuilder.ApplyConfiguration(
            new AccountSecurityNotificationConfiguration());

        // Existing CRM relationship.
        modelBuilder.Entity<CustomerActivity>()
            .HasOne(activity => activity.Customer)
            .WithMany(customer => customer.Activities)
            .HasForeignKey(activity => activity.CustomerId)
            .OnDelete(DeleteBehavior.Cascade);

        // Workspace.
        modelBuilder.ApplyConfiguration(new NexaFlow.API.Data.Configurations.WorkspaceLifecycleConfiguration());

        modelBuilder.Entity<Workspace>(entity =>
        {
            entity.HasKey(workspace => workspace.Id);

            entity.Property(workspace => workspace.Name)
                .IsRequired()
                .HasMaxLength(120);

            entity.Property(workspace => workspace.CreatedAt)
                .IsRequired();
        });

        // Memberships.
        modelBuilder.Entity<WorkspaceMembership>(entity =>
        {
            entity.HasKey(membership => new
            {
                membership.WorkspaceId,
                membership.UserId
            });

            entity.HasOne(membership => membership.Workspace)
                .WithMany(workspace => workspace.Members)
                .HasForeignKey(membership => membership.WorkspaceId)
                .OnDelete(DeleteBehavior.Cascade);

            entity.HasOne(membership => membership.User)
                .WithMany()
                .HasForeignKey(membership => membership.UserId)
                .OnDelete(DeleteBehavior.Restrict);

            entity.Property(membership => membership.Role)
                .HasConversion<string>()
                .HasMaxLength(16)
                .IsRequired();

            entity.Property(membership => membership.CreatedAt)
                .IsRequired();
            entity.Property(membership => membership.NormalizedWorkspaceName)
                .HasMaxLength(240);

            entity.HasIndex(membership => new
            {
                membership.UserId,
                membership.NormalizedWorkspaceName
            })
                .IsUnique()
                .HasFilter("\"Role\" = 'Owner' AND \"NormalizedWorkspaceName\" IS NOT NULL")
                .HasDatabaseName("UX_WorkspaceMemberships_Owner_NormalizedName");

            entity.HasIndex(membership => membership.UserId);

            entity.HasIndex(membership => membership.WorkspaceId)
                .IsUnique()
                .HasFilter("\"Role\" = 'Owner'")
                .HasDatabaseName(
                    "UX_WorkspaceMemberships_SingleOwner");
        });

        // Customers are owned by a workspace.
        modelBuilder.Entity<Customer>(entity =>
        {
            entity.HasOne(customer => customer.Workspace)
                .WithMany()
                .HasForeignKey(customer => customer.WorkspaceId)
                .OnDelete(DeleteBehavior.Restrict);

            entity.HasIndex(customer => customer.WorkspaceId);
        });

        // Products are owned by a workspace.
        modelBuilder.Entity<Product>(entity =>
        {
            entity.HasOne(product => product.Workspace)
                .WithMany()
                .HasForeignKey(product => product.WorkspaceId)
                .OnDelete(DeleteBehavior.Restrict);

            entity.HasIndex(product => product.WorkspaceId);
        });

        // Tasks are owned by a workspace.
        modelBuilder.Entity<BusinessTask>(entity =>
        {
            entity.HasOne(task => task.Workspace)
                .WithMany()
                .HasForeignKey(task => task.WorkspaceId)
                .OnDelete(DeleteBehavior.Restrict);

            entity.HasIndex(task => task.WorkspaceId);
        });
    }
}