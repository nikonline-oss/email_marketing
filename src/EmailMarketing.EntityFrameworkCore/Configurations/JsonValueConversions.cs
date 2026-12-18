using System.Text.Json;
using EmailMarketing.Core;
using Microsoft.EntityFrameworkCore.ChangeTracking;

namespace EmailMarketing.EntityFrameworkCore;

internal static class JsonValueConversions
{
    private static readonly JsonSerializerOptions JsonOptions = new(JsonSerializerDefaults.Web);

    public static readonly ValueComparer<Dictionary<string, string>> DictionaryComparer = new(
        (left, right) => Serialize(left) == Serialize(right),
        value => Serialize(value).GetHashCode(),
        value => DeserializeDictionary(Serialize(value)));

    public static readonly ValueComparer<List<SegmentRule>> RulesComparer = new(
        (left, right) => Serialize(left) == Serialize(right),
        value => Serialize(value).GetHashCode(),
        value => DeserializeRules(Serialize(value)));

    public static readonly ValueComparer<List<MailingSegment>> MailingSegmentsComparer = new(
        (left, right) => Serialize(left) == Serialize(right),
        value => Serialize(value).GetHashCode(),
        value => DeserializeMailingSegments(Serialize(value)));

    public static string Serialize<T>(T value) => JsonSerializer.Serialize(value, JsonOptions);

    public static Dictionary<string, string> DeserializeDictionary(string? json)
    {
        var value = string.IsNullOrWhiteSpace(json)
            ? null
            : JsonSerializer.Deserialize<Dictionary<string, string>>(json, JsonOptions);

        return value is null
            ? new Dictionary<string, string>(StringComparer.OrdinalIgnoreCase)
            : new Dictionary<string, string>(value, StringComparer.OrdinalIgnoreCase);
    }

    public static List<SegmentRule> DeserializeRules(string? json)
    {
        return string.IsNullOrWhiteSpace(json)
            ? []
            : JsonSerializer.Deserialize<List<SegmentRule>>(json, JsonOptions) ?? [];
    }

    public static List<MailingSegment> DeserializeMailingSegments(string? json)
    {
        return string.IsNullOrWhiteSpace(json)
            ? []
            : JsonSerializer.Deserialize<List<MailingSegment>>(json, JsonOptions) ?? [];
    }
}
