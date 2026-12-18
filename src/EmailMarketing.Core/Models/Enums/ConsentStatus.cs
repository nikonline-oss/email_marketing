using System.Text.Json.Serialization;

namespace EmailMarketing.Core;

[JsonConverter(typeof(JsonStringEnumConverter))]
public enum ConsentStatus
{
    Unknown,
    Confirmed,
    Declined
}
