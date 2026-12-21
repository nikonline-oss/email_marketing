using System.Text.Json.Serialization;

namespace EmailMarketing.EntityFrameworkCore;

[JsonConverter(typeof(JsonStringEnumConverter))]
public enum RecipientStatus
{
    Pending,
    Sent,
    Failed,
    Skipped
}
