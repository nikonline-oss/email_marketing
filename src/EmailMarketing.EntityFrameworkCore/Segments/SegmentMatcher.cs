namespace EmailMarketing.EntityFrameworkCore;

public static class SegmentMatcher
{
    public static bool Matches(Contact contact, IReadOnlyList<SegmentRule> rules)
    {
        foreach (var rule in rules)
        {
            if (!Matches(contact, rule))
            {
                return false;
            }
        }

        return true;
    }

    public static void ValidateRule(SegmentRule rule)
    {
        if (rule is null)
        {
            throw EmailMarketingException.Validation("Segment rule must not be null.");
        }

        if (string.IsNullOrWhiteSpace(rule.Field))
        {
            throw EmailMarketingException.Validation("Segment rule field is required.");
        }

        if (!SegmentField.TryParse(rule.Field, out _))
        {
            throw EmailMarketingException.Validation(
                $"Unknown segment rule field '{rule.Field}'. Use name, email, id, consent, unsubscribed, blacklisted or attr:<key>.");
        }
    }

    private static bool Matches(Contact contact, SegmentRule rule)
    {
        var hasValue = TryGetFieldValue(contact, rule.Field, out var value);

        if (!hasValue)
        {
            return false;
        }

        return rule.Operator switch
        {
            SegmentRuleOperator.Exists => value is not null,
            SegmentRuleOperator.NotExists => value is null,
            _ => rule.Operator switch
            {
                SegmentRuleOperator.Equals => Compare(value, rule.Value, StringComparison.OrdinalIgnoreCase),
                SegmentRuleOperator.NotEquals => !Compare(value, rule.Value, StringComparison.OrdinalIgnoreCase),
                SegmentRuleOperator.Contains => (value ?? string.Empty)
                    .Contains(rule.Value ?? string.Empty, StringComparison.OrdinalIgnoreCase),
                SegmentRuleOperator.StartsWith => (value ?? string.Empty)
                    .StartsWith(rule.Value ?? string.Empty, StringComparison.OrdinalIgnoreCase),
                SegmentRuleOperator.EndsWith => (value ?? string.Empty)
                    .EndsWith(rule.Value ?? string.Empty, StringComparison.OrdinalIgnoreCase),
                _ => false
            }
        };
    }

    private static bool Compare(string? left, string? right, StringComparison comparison) =>
        string.Equals(left ?? string.Empty, right ?? string.Empty, comparison);

    private static bool TryGetFieldValue(Contact contact, string field, out string? value)
    {
        if (!SegmentField.TryParse(field, out var parsed))
        {
            value = null;
            return false;
        }

        value = parsed.Kind switch
        {
            SegmentFieldKind.Name => contact.Name,
            SegmentFieldKind.Email => contact.Email,
            SegmentFieldKind.Id => contact.Id.ToString("D"),
            SegmentFieldKind.ConsentStatus => contact.ConsentStatus.ToString(),
            SegmentFieldKind.Unsubscribed => contact.IsUnsubscribed ? "true" : "false",
            SegmentFieldKind.Blacklisted => contact.IsBlacklisted ? "true" : "false",
            SegmentFieldKind.Attribute => contact.Attributes.TryGetValue(parsed.AttributeKey!, out var attributeValue)
                ? attributeValue
                : null,
            _ => null
        };

        return true;
    }
}
