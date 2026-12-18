using EmailMarketing.Core;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace EmailMarketing.EntityFrameworkCore;

internal sealed class SegmentMembershipConfiguration : IEntityTypeConfiguration<SegmentMembership>
{
    public void Configure(EntityTypeBuilder<SegmentMembership> builder)
    {
        builder.ToTable("em_segment_contacts");
        builder.HasKey(item => new { item.SegmentId, item.ContactId });
        builder.HasOne<Segment>()
            .WithMany()
            .HasForeignKey(item => item.SegmentId)
            .OnDelete(DeleteBehavior.Cascade);
        builder.HasOne<Contact>()
            .WithMany()
            .HasForeignKey(item => item.ContactId)
            .OnDelete(DeleteBehavior.Cascade);
    }
}
