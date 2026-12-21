using System.Text.Json.Serialization;

namespace EmailMarketing.EntityFrameworkCore;

[JsonConverter(typeof(JsonStringEnumConverter))]
public enum SegmentKind
{
    Static,
    Dynamic
}
