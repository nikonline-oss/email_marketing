namespace EmailMarketing.Core;

public sealed record MailingSegmentCommand(Guid SegmentId, bool Include = true);
