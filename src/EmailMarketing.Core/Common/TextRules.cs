namespace EmailMarketing.Core;

public static class TextRules
{
    public static string RequireName(string? value, string fieldName)
    {
        if (string.IsNullOrWhiteSpace(value))
        {
            throw EmailMarketingException.Validation($"{fieldName} is required.");
        }

        return value.Trim();
    }

    public static string RequireSubject(string? value)
    {
        var subject = RequireName(value, "Subject");

        if (subject.Contains('\r') || subject.Contains('\n'))
        {
            throw EmailMarketingException.Validation("Subject must not contain line breaks.");
        }

        return subject;
    }

    public static string RequireHtml(string? value)
    {
        if (string.IsNullOrWhiteSpace(value))
        {
            throw EmailMarketingException.Validation("HTML body is required.");
        }

        return value;
    }

    public static string? Optional(string? value) =>
        string.IsNullOrWhiteSpace(value) ? null : value.Trim();
}
