
using ITHelpdesk.Domain.Entities.Chat;
using ITHelpdesk.Infrastructure.Identity;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace ITHelpdesk.Infrastructure.Persistence.Configurations.Chat;

public class ChatMessageReceiptConfiguration
    : IEntityTypeConfiguration<ChatMessageReceipt>
{
    public void Configure(EntityTypeBuilder<ChatMessageReceipt> builder)
    {
        builder.ToTable("ChatMessageReceipts");

        builder.HasKey(x => x.Id);

        builder.HasOne(x => x.Message)
            .WithMany()
            .HasForeignKey(x => x.MessageId)
            .OnDelete(DeleteBehavior.Cascade);

        builder.HasOne<ApplicationUser>()
            .WithMany()
            .HasForeignKey(x => x.UserId)
            .OnDelete(DeleteBehavior.Restrict);

        builder.Property(x => x.DeliveredAt);

        builder.Property(x => x.ReadAt);

        builder.HasIndex(x => new { x.MessageId, x.UserId })
            .IsUnique();

        builder.HasIndex(x => x.UserId);
    }
}
