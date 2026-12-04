using ITHelpdesk.Domain.Entities.Chat;
using ITHelpdesk.Infrastructure.Identity;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace ITHelpdesk.Infrastructure.Persistence.Configurations.Chat;

public class ConversationConfiguration
    : IEntityTypeConfiguration<Conversation>
{
    public void Configure(EntityTypeBuilder<Conversation> builder)
    {
        builder.ToTable("Conversations", table =>
        {
            table.HasCheckConstraint(
                "CK_Conversations_DifferentUsers",
                "[User1Id] <> [User2Id]");
        });

        builder.HasKey(x => x.Id);

        builder.HasOne<ApplicationUser>()
            .WithMany()
            .HasForeignKey(x => x.User1Id)
            .OnDelete(DeleteBehavior.Restrict);

        builder.HasOne<ApplicationUser>()
            .WithMany()
            .HasForeignKey(x => x.User2Id)
            .OnDelete(DeleteBehavior.Restrict);

        builder.HasIndex(x => new { x.User1Id, x.User2Id })
            .IsUnique();

        builder.HasIndex(x => x.LastMessageAt);
    }
}
