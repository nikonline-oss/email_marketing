namespace EmailMarketing.Core;

public sealed record TestSendCommand(
    string ToEmail,
    string? Name,
    IReadOnlyDictionary<string, string>? Attributes);
