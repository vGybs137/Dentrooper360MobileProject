using System.Text.Json;

namespace Clinic.Sync.Common.Serialization;

public static class MobileSyncJsonSerializerOptions
{
    public static JsonSerializerOptions Create()
    {
        return new JsonSerializerOptions
        {
            PropertyNamingPolicy = JsonNamingPolicy.SnakeCaseLower,
            PropertyNameCaseInsensitive = true,
            Converters =
            {
                new UnixMillisecondsDateTimeOffsetConverter(),
                new UnixMillisecondsNullableDateTimeOffsetConverter(),
                new UnixMillisecondsDateOnlyConverter(),
                new UnixMillisecondsNullableDateOnlyConverter()
            }
        };
    }
}
