namespace EmailMarketing.EntityFrameworkCore;

internal enum SegmentFieldKind
{
    Name,
    Email,
    Id,
    ConsentStatus,
    Unsubscribed,
    Blacklisted,
    Attribute
}

internal readonly record struct SegmentField(SegmentFieldKind Kind, string? AttributeKey)
{
    public bool IsNullable => Kind is SegmentFieldKind.Name or SegmentFieldKind.Attribute;

    public static bool TryParse(string? field, out SegmentField result)
    {
        result = default;

        if (string.IsNullOrWhiteSpace(field))
        {
            return false;
        }

        var normalized = field.Trim();

        if (normalized.Equals("name", StringComparison.OrdinalIgnoreCase))
        {
            result = new SegmentField(SegmentFieldKind.Name, null);
            return true;
        }

        if (normalized.Equals("email", StringComparison.OrdinalIgnoreCase))
        {
            result = new SegmentField(SegmentFieldKind.Email, null);
            return true;
        }

        if (normalized.Equals("id", StringComparison.OrdinalIgnoreCase))
        {
            result = new SegmentField(SegmentFieldKind.Id, null);
            return true;
        }

        if (normalized.Equals("consent", StringComparison.OrdinalIgnoreCase) ||
            normalized.Equals("consentstatus", StringComparison.OrdinalIgnoreCase))
        {
            result = new SegmentField(SegmentFieldKind.ConsentStatus, null);
            return true;
        }

        if (normalized.Equals("unsubscribed", StringComparison.OrdinalIgnoreCase))
        {
            result = new SegmentField(SegmentFieldKind.Unsubscribed, null);
            return true;
        }

        if (normalized.Equals("blacklisted", StringComparison.OrdinalIgnoreCase))
        {
            result = new SegmentField(SegmentFieldKind.Blacklisted, null);
            return true;
        }

        if (normalized.StartsWith("attr:", StringComparison.OrdinalIgnoreCase))
        {
            return TryCreateAttribute(normalized["attr:".Length..], out result);
        }

        if (normalized.StartsWith("attribute:", StringComparison.OrdinalIgnoreCase))
        {
            return TryCreateAttribute(normalized["attribute:".Length..], out result);
        }

        return false;
    }

    private static bool TryCreateAttribute(string key, out SegmentField result)
    {
        var trimmed = key.Trim();
        if (trimmed.Length == 0)
        {
            result = default;
            return false;
        }

        result = new SegmentField(SegmentFieldKind.Attribute, trimmed);
        return true;
    }
}
