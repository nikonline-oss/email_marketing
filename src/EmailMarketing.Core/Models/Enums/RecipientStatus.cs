using System.Text.Json.Serialization;

namespace EmailMarketing.Core;

[JsonConverter(typeof(JsonStringEnumConverter))]
public enum RecipientStatus
{
    Pending,
    Sent,
    Failed,
    Skipped
}
