using Microsoft.EntityFrameworkCore;
using PRTracker.Infrastructure.Persistence.Models;

namespace PRTracker.Infrastructure.Persistence;

public sealed class AppDbContext : DbContext
{
    public AppDbContext(DbContextOptions<AppDbContext> options) : base(options)
    {
    }

    public DbSet<User> Users => Set<User>();
    public DbSet<ExternalIdentity> ExternalIdentities => Set<ExternalIdentity>();
    public DbSet<RefreshToken> RefreshTokens => Set<RefreshToken>();
    public DbSet<Workspace> Workspaces => Set<Workspace>();
    public DbSet<WorkspaceMembership> WorkspaceMemberships => Set<WorkspaceMembership>();
    public DbSet<GitHubInstallation> GitHubInstallations => Set<GitHubInstallation>();
    public DbSet<WorkspaceGitHubInstallation> WorkspaceGitHubInstallations => Set<WorkspaceGitHubInstallation>();
    public DbSet<GitHubInstallationIntent> GitHubInstallationIntents => Set<GitHubInstallationIntent>();
    public DbSet<GitHubRepository> GitHubRepositories => Set<GitHubRepository>();
    public DbSet<WorkspaceRepository> WorkspaceRepositories => Set<WorkspaceRepository>();
    public DbSet<WebhookDelivery> WebhookDeliveries => Set<WebhookDelivery>();
    public DbSet<ConsumerDedup> ConsumerDedups => Set<ConsumerDedup>();

    protected override void OnModelCreating(ModelBuilder modelBuilder)
    {
        modelBuilder.HasDefaultSchema("prtracker");

        modelBuilder.Entity<User>(b =>
        {
            b.ToTable("users");
            b.HasKey(x => x.Id);
            b.Property(x => x.Id).ValueGeneratedNever();
            b.Property(x => x.Email).HasMaxLength(320);
            b.Property(x => x.DisplayName).HasMaxLength(200);
            b.Property(x => x.PasswordHash).HasMaxLength(500);
            b.Property(x => x.CreatedAt).HasColumnType("timestamptz");
            b.Property(x => x.UpdatedAt).HasColumnType("timestamptz");
            b.HasIndex(x => x.Email).IsUnique();
        });

        modelBuilder.Entity<Workspace>(b =>
        {
            b.ToTable("workspaces");
            b.HasKey(x => x.Id);
            b.Property(x => x.Id).ValueGeneratedNever();
            b.Property(x => x.Name).HasMaxLength(200);
            b.Property(x => x.CreatedAt).HasColumnType("timestamptz");
        });

        modelBuilder.Entity<WorkspaceMembership>(b =>
        {
            b.ToTable("workspace_memberships");
            b.HasKey(x => new { x.WorkspaceId, x.UserId });
            b.Property(x => x.Role).HasMaxLength(20);
            b.Property(x => x.CreatedAt).HasColumnType("timestamptz");
            b.HasOne(x => x.Workspace).WithMany().HasForeignKey(x => x.WorkspaceId).OnDelete(DeleteBehavior.Cascade);
            b.HasOne(x => x.User).WithMany().HasForeignKey(x => x.UserId).OnDelete(DeleteBehavior.Cascade);
        });

        modelBuilder.Entity<GitHubInstallation>(b =>
        {
            b.ToTable("github_installations");
            b.HasKey(x => x.InstallationId);
            b.Property(x => x.InstallationId).ValueGeneratedNever();
            b.Property(x => x.AccountType).HasMaxLength(20);
            b.Property(x => x.Login).HasMaxLength(200);
            b.Property(x => x.CreatedAt).HasColumnType("timestamptz");
        });

        modelBuilder.Entity<WorkspaceGitHubInstallation>(b =>
        {
            b.ToTable("workspace_github_installations");
            b.HasKey(x => new { x.WorkspaceId, x.InstallationId });
            b.Property(x => x.CreatedAt).HasColumnType("timestamptz");
            b.HasIndex(x => x.InstallationId).IsUnique();
            b.HasOne(x => x.Workspace).WithMany().HasForeignKey(x => x.WorkspaceId).OnDelete(DeleteBehavior.Cascade);
            b.HasOne(x => x.Installation).WithMany().HasForeignKey(x => x.InstallationId).OnDelete(DeleteBehavior.Cascade);
        });

        modelBuilder.Entity<GitHubInstallationIntent>(b =>
        {
            b.ToTable("github_installation_intents");
            b.HasKey(x => x.Id);
            b.Property(x => x.Id).ValueGeneratedNever();
            b.Property(x => x.Nonce).HasMaxLength(200);
            b.Property(x => x.CreatedAt).HasColumnType("timestamptz");
            b.Property(x => x.ExpiresAt).HasColumnType("timestamptz");
            b.HasIndex(x => x.Nonce).IsUnique();
            b.HasOne(x => x.Workspace).WithMany().HasForeignKey(x => x.WorkspaceId).OnDelete(DeleteBehavior.Cascade);
        });

        modelBuilder.Entity<GitHubRepository>(b =>
        {
            b.ToTable("github_repositories");
            b.HasKey(x => x.RepositoryId);
            b.Property(x => x.RepositoryId).ValueGeneratedNever();
            b.Property(x => x.FullName).HasMaxLength(300);
            b.Property(x => x.OwnerLogin).HasMaxLength(200);
            b.Property(x => x.Name).HasMaxLength(200);
            b.Property(x => x.DefaultBranch).HasMaxLength(200);
            b.Property(x => x.CreatedAt).HasColumnType("timestamptz");
            b.Property(x => x.UpdatedAt).HasColumnType("timestamptz");
            b.HasIndex(x => x.FullName).IsUnique();
        });

        modelBuilder.Entity<WorkspaceRepository>(b =>
        {
            b.ToTable("workspace_repositories");
            b.HasKey(x => new { x.WorkspaceId, x.RepositoryId });
            b.Property(x => x.SyncState).HasMaxLength(30);
            b.Property(x => x.LastSyncedAt).HasColumnType("timestamptz");
            b.HasOne(x => x.Workspace).WithMany().HasForeignKey(x => x.WorkspaceId).OnDelete(DeleteBehavior.Cascade);
            b.HasOne(x => x.Repository).WithMany().HasForeignKey(x => x.RepositoryId).OnDelete(DeleteBehavior.Cascade);
        });

        modelBuilder.Entity<WebhookDelivery>(b =>
        {
            b.ToTable("webhook_deliveries");
            b.HasKey(x => x.DeliveryId);
            b.Property(x => x.DeliveryId).HasMaxLength(200);
            b.Property(x => x.EventType).HasMaxLength(100);
            b.Property(x => x.ReceivedAt).HasColumnType("timestamptz");
        });

        modelBuilder.Entity<ConsumerDedup>(b =>
        {
            b.ToTable("consumer_dedup");
            b.HasKey(x => new { x.ConsumerName, x.EventId });
            b.Property(x => x.ConsumerName).HasMaxLength(100);
            b.Property(x => x.EventId).HasMaxLength(200);
            b.Property(x => x.ProcessedAt).HasColumnType("timestamptz");
        });

        modelBuilder.Entity<ExternalIdentity>(b =>
        {
            b.ToTable("external_identities");
            b.HasKey(x => x.Id);
            b.Property(x => x.Id).ValueGeneratedNever();
            b.Property(x => x.Provider).HasMaxLength(50);
            b.Property(x => x.ProviderSubject).HasMaxLength(200);
            b.Property(x => x.Email).HasMaxLength(320);
            b.Property(x => x.CreatedAt).HasColumnType("timestamptz");
            b.HasIndex(x => new { x.Provider, x.ProviderSubject }).IsUnique();
            b.HasOne(x => x.User)
                .WithMany()
                .HasForeignKey(x => x.UserId)
                .OnDelete(DeleteBehavior.Cascade);
        });

        modelBuilder.Entity<RefreshToken>(b =>
        {
            b.ToTable("refresh_tokens");
            b.HasKey(x => x.Id);
            b.Property(x => x.Id).ValueGeneratedNever();
            b.Property(x => x.UserId).IsRequired();
            b.Property(x => x.TokenHash).HasMaxLength(200);
            b.Property(x => x.CreatedAt).HasColumnType("timestamptz");
            b.Property(x => x.ExpiresAt).HasColumnType("timestamptz");
            b.Property(x => x.RevokedAt).HasColumnType("timestamptz");
            b.Property(x => x.ReplacedByTokenId);
            b.Property(x => x.FamilyId).IsRequired();
            b.Property(x => x.UserAgent).HasMaxLength(300);
            b.Property(x => x.IpAddress).HasMaxLength(80);
            b.HasIndex(x => new { x.UserId, x.FamilyId });
            b.HasIndex(x => x.TokenHash).IsUnique();

            b.HasOne(x => x.User)
                .WithMany()
                .HasForeignKey(x => x.UserId)
                .OnDelete(DeleteBehavior.Cascade);

            b.HasOne<RefreshToken>()
                .WithMany()
                .HasForeignKey(x => x.ReplacedByTokenId)
                .OnDelete(DeleteBehavior.Restrict);
        });
    }
}

