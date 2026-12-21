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

        if (!TryGetFieldValue(new Contact(), rule.Field, out _))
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
        var normalized = field.Trim();

        if (normalized.Equals("name", StringComparison.OrdinalIgnoreCase))
        {
            value = contact.Name;
            return true;
        }

        if (normalized.Equals("email", StringComparison.OrdinalIgnoreCase))
        {
            value = contact.Email;
            return true;
        }

        if (normalized.Equals("id", StringComparison.OrdinalIgnoreCase))
        {
            value = contact.Id.ToString("D");
            return true;
        }

        if (normalized.Equals("consent", StringComparison.OrdinalIgnoreCase) ||
            normalized.Equals("consentstatus", StringComparison.OrdinalIgnoreCase))
        {
            value = contact.ConsentStatus.ToString();
            return true;
        }

        if (normalized.Equals("unsubscribed", StringComparison.OrdinalIgnoreCase))
        {
            value = contact.IsUnsubscribed ? "true" : "false";
            return true;
        }

        if (normalized.Equals("blacklisted", StringComparison.OrdinalIgnoreCase))
        {
            value = contact.IsBlacklisted ? "true" : "false";
            return true;
        }

        if (normalized.StartsWith("attr:", StringComparison.OrdinalIgnoreCase))
        {
            var key = normalized["attr:".Length..].Trim();
            if (key.Length == 0)
            {
                value = null;
                return false;
            }

            value = contact.Attributes.TryGetValue(key, out var attributeValue) ? attributeValue : null;
            return true;
        }

        if (normalized.StartsWith("attribute:", StringComparison.OrdinalIgnoreCase))
        {
            var key = normalized["attribute:".Length..].Trim();
            if (key.Length == 0)
            {
                value = null;
                return false;
            }

            value = contact.Attributes.TryGetValue(key, out var attributeValue) ? attributeValue : null;
            return true;
        }

        value = null;
        return false;
    }
}
