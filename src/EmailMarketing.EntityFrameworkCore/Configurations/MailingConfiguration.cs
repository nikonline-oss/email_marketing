using EmailMarketing.Core;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace EmailMarketing.EntityFrameworkCore;

internal sealed class MailingConfiguration : IEntityTypeConfiguration<Mailing>
{
    public void Configure(EntityTypeBuilder<Mailing> builder)
    {
        builder.ToTable("em_mailings");
        builder.HasKey(item => item.Id);
        builder.Property(item => item.Name).HasMaxLength(200).IsRequired();
        builder.Property(item => item.Subject).HasMaxLength(1000).IsRequired();
        builder.Property(item => item.FromEmail).HasMaxLength(320).IsRequired();
        builder.Property(item => item.FromName).HasMaxLength(300);
        builder.Property(item => item.HtmlBody).IsRequired();
        builder.Property(item => item.Status).IsRequired();

        var segmentsProperty = builder.Property(item => item.Segments)
            .HasConversion(
                value => JsonValueConversions.Serialize(value),
                value => JsonValueConversions.DeserializeMailingSegments(value))
            .HasColumnName("SegmentsJson");
        segmentsProperty.Metadata.SetValueComparer(JsonValueConversions.MailingSegmentsComparer);

        builder.Property(item => item.LastError).HasMaxLength(4000);
        builder.HasIndex(item => new { item.Status, item.ScheduledAt });
    }
}
