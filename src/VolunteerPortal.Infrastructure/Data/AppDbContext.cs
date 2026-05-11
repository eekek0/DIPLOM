using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Identity.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore;
using VolunteerPortal.Domain;

namespace VolunteerPortal.Infrastructure.Data;

public sealed class AppDbContext : IdentityDbContext<ApplicationUser, IdentityRole, string>
{
    public AppDbContext(DbContextOptions<AppDbContext> options) : base(options)
    {
    }

    public DbSet<RefreshToken> RefreshTokens => Set<RefreshToken>();
    public DbSet<PortalSettings> PortalSettings => Set<PortalSettings>();
    public DbSet<AuditLogEntry> AuditLogEntries => Set<AuditLogEntry>();
    public DbSet<EventEntity> Events => Set<EventEntity>();
    public DbSet<EventRewardEntity> EventRewards => Set<EventRewardEntity>();
    public DbSet<EventRequirementEntity> EventRequirements => Set<EventRequirementEntity>();
    public DbSet<EventParticipationEntity> EventParticipations => Set<EventParticipationEntity>();
    public DbSet<ParticipationRequirementEntity> ParticipationRequirements => Set<ParticipationRequirementEntity>();
    public DbSet<EventCommentEntity> EventComments => Set<EventCommentEntity>();
    public DbSet<EventAlbumEntity> EventAlbums => Set<EventAlbumEntity>();
    public DbSet<AlbumPhotoEntity> AlbumPhotos => Set<AlbumPhotoEntity>();
    public DbSet<NewsItemEntity> NewsItems => Set<NewsItemEntity>();
    public DbSet<DonationCampaignEntity> DonationCampaigns => Set<DonationCampaignEntity>();
    public DbSet<DonationNeedEntity> DonationNeeds => Set<DonationNeedEntity>();
    public DbSet<InKindPledgeEntity> InKindPledges => Set<InKindPledgeEntity>();
    public DbSet<ReportEntity> Reports => Set<ReportEntity>();
    public DbSet<NotificationEntity> Notifications => Set<NotificationEntity>();

    protected override void OnModelCreating(ModelBuilder modelBuilder)
    {
        base.OnModelCreating(modelBuilder);

        modelBuilder.Entity<ApplicationUser>(b =>
        {
            b.Property(u => u.FirstName).HasMaxLength(120);
            b.Property(u => u.LastName).HasMaxLength(120);
            b.Property(u => u.Patronymic).HasMaxLength(120);
            b.Property(u => u.StudentBookNumber).HasMaxLength(5);
            b.Property(u => u.GroupName).HasMaxLength(64);
            b.Property(u => u.EmployeePosition).HasMaxLength(256);
            b.Property(u => u.EmployeePhone).HasMaxLength(32);
            b.HasIndex(u => u.StudentBookNumber).IsUnique().HasFilter("\"StudentBookNumber\" IS NOT NULL");
        });

        modelBuilder.Entity<RefreshToken>(b =>
        {
            b.HasKey(x => x.Id);
            b.HasIndex(x => x.TokenHash).IsUnique();
            b.HasOne(x => x.User).WithMany(u => u.RefreshTokens).HasForeignKey(x => x.UserId).OnDelete(DeleteBehavior.Cascade);
        });

        modelBuilder.Entity<PortalSettings>(b => { b.HasKey(x => x.Id); });

        modelBuilder.Entity<AuditLogEntry>(b =>
        {
            b.HasKey(x => x.Id);
            b.HasIndex(x => x.CreatedAtUtc);
        });

        modelBuilder.Entity<EventEntity>(b =>
        {
            b.HasKey(x => x.Id);
            b.Property(x => x.Title).HasMaxLength(500);
            b.HasIndex(x => x.StartAtUtc);
            b.HasIndex(x => x.Status);
        });

        modelBuilder.Entity<EventRewardEntity>(b =>
        {
            b.HasKey(x => x.Id);
            b.Property(x => x.Text).HasMaxLength(2000);
            b.HasOne(x => x.Event).WithMany(e => e.Rewards).HasForeignKey(x => x.EventId).OnDelete(DeleteBehavior.Cascade);
        });

        modelBuilder.Entity<EventRequirementEntity>(b =>
        {
            b.HasKey(x => x.Id);
            b.Property(x => x.Text).HasMaxLength(2000);
            b.HasOne(x => x.Event).WithMany(e => e.Requirements).HasForeignKey(x => x.EventId).OnDelete(DeleteBehavior.Cascade);
        });

        modelBuilder.Entity<EventParticipationEntity>(b =>
        {
            b.HasKey(x => x.Id);
            b.HasIndex(x => new { x.EventId, x.UserId }).IsUnique();
            b.HasOne(x => x.Event).WithMany(e => e.Participations).HasForeignKey(x => x.EventId).OnDelete(DeleteBehavior.Cascade);
            b.HasOne(x => x.User).WithMany().HasForeignKey(x => x.UserId).OnDelete(DeleteBehavior.Restrict);
        });

        modelBuilder.Entity<ParticipationRequirementEntity>(b =>
        {
            b.HasKey(x => new { x.EventParticipationId, x.EventRequirementId });
            b.HasOne(x => x.Participation)
                .WithMany(p => p.ConfirmedRequirements)
                .HasForeignKey(x => x.EventParticipationId)
                .OnDelete(DeleteBehavior.Cascade);
            b.HasOne(x => x.Requirement)
                .WithMany()
                .HasForeignKey(x => x.EventRequirementId)
                .OnDelete(DeleteBehavior.Restrict);
        });

        modelBuilder.Entity<EventCommentEntity>(b =>
        {
            b.HasKey(x => x.Id);
            b.Property(x => x.Body).HasMaxLength(4000);
            b.HasOne(x => x.Event).WithMany(e => e.Comments).HasForeignKey(x => x.EventId).OnDelete(DeleteBehavior.Cascade);
            b.HasOne(x => x.Author).WithMany().HasForeignKey(x => x.AuthorUserId).OnDelete(DeleteBehavior.Restrict);
        });

        modelBuilder.Entity<EventAlbumEntity>(b =>
        {
            b.HasKey(x => x.Id);
            b.HasIndex(x => x.EventId).IsUnique();
            b.HasOne(x => x.Event).WithOne(e => e.Album).HasForeignKey<EventAlbumEntity>(x => x.EventId).OnDelete(DeleteBehavior.Cascade);
        });

        modelBuilder.Entity<AlbumPhotoEntity>(b =>
        {
            b.HasKey(x => x.Id);
            b.Property(x => x.ObjectKey).HasMaxLength(1024);
            b.HasOne(x => x.Album).WithMany(a => a.Photos).HasForeignKey(x => x.AlbumId).OnDelete(DeleteBehavior.Cascade);
            b.HasOne(x => x.UploadedBy).WithMany().HasForeignKey(x => x.UploadedByUserId).OnDelete(DeleteBehavior.Restrict);
        });

        modelBuilder.Entity<NewsItemEntity>(b =>
        {
            b.HasKey(x => x.Id);
            b.Property(x => x.Title).HasMaxLength(500);
            b.Property(x => x.ArticleUrl).HasMaxLength(2000);
        });

        modelBuilder.Entity<DonationCampaignEntity>(b =>
        {
            b.HasKey(x => x.Id);
            b.Property(x => x.Title).HasMaxLength(500);
        });

        modelBuilder.Entity<DonationNeedEntity>(b =>
        {
            b.HasKey(x => x.Id);
            b.HasOne(x => x.Campaign).WithMany(c => c.Needs).HasForeignKey(x => x.CampaignId).OnDelete(DeleteBehavior.Cascade);
        });

        modelBuilder.Entity<InKindPledgeEntity>(b =>
        {
            b.HasKey(x => x.Id);
            b.HasOne(x => x.Campaign).WithMany(c => c.Pledges).HasForeignKey(x => x.CampaignId).OnDelete(DeleteBehavior.Cascade);
            b.HasOne(x => x.User).WithMany().HasForeignKey(x => x.UserId).OnDelete(DeleteBehavior.Restrict);
        });

        modelBuilder.Entity<ReportEntity>(b =>
        {
            b.HasKey(x => x.Id);
            b.Property(x => x.ObjectKey).HasMaxLength(1024);
            b.Property(x => x.FileName).HasMaxLength(500);
        });

        modelBuilder.Entity<NotificationEntity>(b =>
        {
            b.HasKey(x => x.Id);
            b.HasOne(x => x.User).WithMany().HasForeignKey(x => x.UserId).OnDelete(DeleteBehavior.Cascade);
        });
    }
}
