using EmailMarketing.Core;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace EmailMarketing.EntityFrameworkCore;

internal sealed class ContactConfiguration : IEntityTypeConfiguration<Contact>
{
    public void Configure(EntityTypeBuilder<Contact> builder)
    {
        builder.ToTable("em_contacts");
        builder.HasKey(item => item.Id);
        builder.Property(item => item.Email).HasMaxLength(320).IsRequired();
        builder.HasIndex(item => item.Email).IsUnique();
        builder.Property(item => item.Name).HasMaxLength(300);

        var attributesProperty = builder.Property(item => item.Attributes)
            .HasConversion(
                value => JsonValueConversions.Serialize(value),
                value => JsonValueConversions.DeserializeDictionary(value))
            .HasColumnName("AttributesJson");
        attributesProperty.Metadata.SetValueComparer(JsonValueConversions.DictionaryComparer);

        builder.Property(item => item.ConsentStatus).IsRequired();
        builder.Property(item => item.IsBlacklisted).IsRequired();
        builder.Property(item => item.IsUnsubscribed).IsRequired();
    }
}
