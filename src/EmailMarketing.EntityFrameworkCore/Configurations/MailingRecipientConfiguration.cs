using EmailMarketing.Core;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace EmailMarketing.EntityFrameworkCore;

internal sealed class MailingRecipientConfiguration : IEntityTypeConfiguration<MailingRecipient>
{
    public void Configure(EntityTypeBuilder<MailingRecipient> builder)
    {
        builder.ToTable("em_mailing_recipients");
        builder.HasKey(item => item.Id);
        builder.Property(item => item.Email).HasMaxLength(320).IsRequired();
        builder.Property(item => item.Name).HasMaxLength(300);

        var attributesProperty = builder.Property(item => item.Attributes)
            .HasConversion(
                value => JsonValueConversions.Serialize(value),
                value => JsonValueConversions.DeserializeDictionary(value))
            .HasColumnName("AttributesJson");
        attributesProperty.Metadata.SetValueComparer(JsonValueConversions.DictionaryComparer);

        builder.Property(item => item.PublicToken).HasMaxLength(128).IsRequired();
        builder.Property(item => item.Status).IsRequired();
        builder.Property(item => item.ClickCount).HasDefaultValue(0).IsRequired();
        builder.Property(item => item.LastError).HasMaxLength(4000);
        builder.HasIndex(item => item.PublicToken).IsUnique();
        builder.HasIndex(item => new { item.MailingId, item.Email }).IsUnique();
        builder.HasIndex(item => new { item.MailingId, item.Status, item.NextAttemptAt });
        builder.HasOne<Mailing>()
            .WithMany()
            .HasForeignKey(item => item.MailingId)
            .OnDelete(DeleteBehavior.Cascade);
        builder.HasOne<Contact>()
            .WithMany()
            .HasForeignKey(item => item.ContactId)
            .OnDelete(DeleteBehavior.Cascade);
    }
}
