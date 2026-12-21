using System.Text.Json.Serialization;

namespace EmailMarketing.EntityFrameworkCore;

[JsonConverter(typeof(JsonStringEnumConverter))]
public enum ConsentStatus
{
    Unknown,
    Confirmed,
    Declined
}
