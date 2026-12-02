using ITHelpdesk.Domain.Entities;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace ITHelpdesk.Infrastructure.Persistence.Configurations;

public class KnowledgeArticleConfiguration
    : IEntityTypeConfiguration<KnowledgeArticle>
{
    public void Configure(EntityTypeBuilder<KnowledgeArticle> builder)
    {
        builder.ToTable("KnowledgeArticles");

        builder.HasKey(a => a.Id);

        builder.Property(a => a.Title)
            .IsRequired()
            .HasMaxLength(200);

        builder.Property(a => a.Slug)
            .IsRequired()
            .HasMaxLength(250);

        builder.Property(a => a.Summary)
            .IsRequired()
            .HasMaxLength(500);

        builder.Property(a => a.Content)
            .IsRequired()
            .HasColumnType("nvarchar(max)");

        builder.Property(a => a.Status)
            .IsRequired();

        builder.Property(a => a.ViewCount)
            .HasDefaultValue(0);

        builder.Property(a => a.HelpfulCount)
            .HasDefaultValue(0);

        builder.Property(a => a.NotHelpfulCount)
            .HasDefaultValue(0);

        builder.HasIndex(a => a.Slug)
            .IsUnique();

        builder.HasIndex(a => new { a.Status, a.PublishedAt });

        builder.HasOne(a => a.Category)
            .WithMany()
            .HasForeignKey(a => a.CategoryId)
            .OnDelete(DeleteBehavior.Restrict);

        builder.HasOne(a => a.Author)
            .WithMany()
            .HasForeignKey(a => a.AuthorId)
            .OnDelete(DeleteBehavior.Restrict);
    }
}
