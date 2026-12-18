using EmailMarketing.Core;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace EmailMarketing.EntityFrameworkCore;

internal sealed class SegmentConfiguration : IEntityTypeConfiguration<Segment>
{
    public void Configure(EntityTypeBuilder<Segment> builder)
    {
        builder.ToTable("em_segments");
        builder.HasKey(item => item.Id);
        builder.Property(item => item.Name).HasMaxLength(200).IsRequired();
        builder.Property(item => item.Description).HasMaxLength(2000);

        var rulesProperty = builder.Property(item => item.Rules)
            .HasConversion(
                value => JsonValueConversions.Serialize(value),
                value => JsonValueConversions.DeserializeRules(value))
            .HasColumnName("RulesJson");
        rulesProperty.Metadata.SetValueComparer(JsonValueConversions.RulesComparer);
    }
}
