using System.Text.Json.Serialization;

namespace EmailMarketing.Core;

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
