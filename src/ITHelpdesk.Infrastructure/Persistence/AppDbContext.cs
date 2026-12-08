
using ITHelpdesk.Domain.Entities;
using ITHelpdesk.Domain.Entities.Chat;
using ITHelpdesk.Infrastructure.Identity;
using ITHelpdesk.Infrastructure.Persistence.Configurations;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Identity.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore;

namespace ITHelpdesk.Infrastructure.Persistence;

public class AppDbContext
    : IdentityDbContext<ApplicationUser, IdentityRole<Guid>, Guid>
{
    public AppDbContext(DbContextOptions<AppDbContext> options)
        : base(options)
    {
    }

    public DbSet<Department> Departments => Set<Department>();

    public DbSet<Employee> Employees => Set<Employee>();

    public DbSet<Ticket> Tickets => Set<Ticket>();

    public DbSet<TicketCategory> TicketCategories => Set<TicketCategory>();

    public DbSet<TicketComment> TicketComments => Set<TicketComment>();

    public DbSet<TicketHistory> TicketHistories => Set<TicketHistory>();

    public DbSet<TicketReopenRequest> TicketReopenRequests => Set<TicketReopenRequest>();

    public DbSet<TicketAttachment> TicketAttachments => Set<TicketAttachment>();

    public DbSet<SlaPolicy> SlaPolicies => Set<SlaPolicy>();

    public DbSet<TicketSla> TicketSlas => Set<TicketSla>();

    public DbSet<Notification> Notifications => Set<Notification>();

    public DbSet<KnowledgeArticle> KnowledgeArticles => Set<KnowledgeArticle>();

    public DbSet<KnowledgeArticleFeedback> KnowledgeArticleFeedbacks
        => Set<KnowledgeArticleFeedback>();

    public DbSet<UserRoleHistory> UserRoleHistories => Set<UserRoleHistory>();

    public DbSet<RefreshToken> RefreshTokens => Set<RefreshToken>();

    public DbSet<Conversation> Conversations => Set<Conversation>();

    public DbSet<ConversationParticipant> ConversationParticipants
        => Set<ConversationParticipant>();

    public DbSet<ChatMessage> ChatMessages => Set<ChatMessage>();

    public DbSet<ChatMessageReceipt> ChatMessageReceipts
    => Set<ChatMessageReceipt>();

    protected override void OnModelCreating(ModelBuilder modelBuilder)
    {
        base.OnModelCreating(modelBuilder);

        modelBuilder.ApplyConfigurationsFromAssembly(
            typeof(AppDbContext).Assembly);

        modelBuilder.Entity<ApplicationUser>(entity =>
        {
            entity.HasOne<Employee>()
                .WithOne()
                .HasForeignKey<ApplicationUser>(user => user.EmployeeId)
                .OnDelete(DeleteBehavior.Restrict);

            entity.HasIndex(user => user.EmployeeId)
                .IsUnique()
                .HasFilter("[EmployeeId] IS NOT NULL");
        });
        modelBuilder.Entity<UserRoleHistory>(entity =>
        {
            entity.HasOne<ApplicationUser>()
                .WithMany()
                .HasForeignKey(history => history.TargetUserId)
                .OnDelete(DeleteBehavior.Restrict);

            entity.HasOne<ApplicationUser>()
                .WithMany()
                .HasForeignKey(history => history.ChangedByUserId)
                .OnDelete(DeleteBehavior.Restrict);

            entity.HasIndex(history => history.TargetUserId);

            entity.HasIndex(history => history.ChangedByUserId);

            entity.HasIndex(history => history.ChangedAtUtc);
        });
        modelBuilder.Entity<RefreshToken>(entity =>
        {
            entity.HasKey(token => token.Id);

            entity.Property(token => token.TokenHash)
                .IsRequired()
                .HasMaxLength(256);

            entity.Property(token => token.ReplacedByTokenHash)
                .HasMaxLength(256);

            entity.HasOne<ApplicationUser>()
                .WithMany()
                .HasForeignKey(token => token.UserId)
                .OnDelete(DeleteBehavior.Cascade);

            entity.HasIndex(token => token.TokenHash)
                .IsUnique();

            entity.HasIndex(token => token.UserId);

            entity.HasIndex(token => token.ExpiresAtUtc);
        });
    }
}