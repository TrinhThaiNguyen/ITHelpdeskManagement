using ITHelpdesk.Domain.Entities;
using ITHelpdesk.Infrastructure.Identity;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace ITHelpdesk.Infrastructure.Persistence.Configurations;

public class KnowledgeArticleFeedbackConfiguration
    : IEntityTypeConfiguration<KnowledgeArticleFeedback>
{
    public void Configure(EntityTypeBuilder<KnowledgeArticleFeedback> builder)
    {
        builder.ToTable("KnowledgeArticleFeedbacks");

        builder.HasKey(f => f.Id);

        builder.Property(f => f.IsHelpful)
            .IsRequired();

        builder.HasIndex(f => new { f.ArticleId, f.UserId })
            .IsUnique();

        builder.HasOne(f => f.Article)
            .WithMany(a => a.Feedbacks)
            .HasForeignKey(f => f.ArticleId)
            .OnDelete(DeleteBehavior.Restrict);

        builder.HasOne<ApplicationUser>()
            .WithMany()
            .HasForeignKey(f => f.UserId)
            .OnDelete(DeleteBehavior.Restrict);
    }
}
