using System.Text.Json.Serialization;

namespace EmailMarketing.EntityFrameworkCore;

[JsonConverter(typeof(JsonStringEnumConverter))]
public enum MailingStatus
{
    Draft,
    Scheduled,
    Preparing,
    Sending,
    Paused,
    Sent,
    Cancelled,
    Failed
}
