using System.Text.Json;
using System.Text.Json.Serialization;
using Clinic.Sync.Common.Helpers;

namespace Clinic.Sync.Common.Serialization;

public sealed class UnixMillisecondsDateTimeOffsetConverter : JsonConverter<DateTimeOffset>
{
    public override DateTimeOffset Read(ref Utf8JsonReader reader, Type typeToConvert, JsonSerializerOptions options)
    {
        return reader.TokenType switch
        {
            JsonTokenType.Number => TimeHelper.FromUnixMilliseconds(reader.GetInt64()),
            JsonTokenType.String => DateTimeOffset.Parse(
                reader.GetString() ?? throw new JsonException("Date string cannot be null.")),
            _ => throw new JsonException($"Expected number or string for unix milliseconds, got {reader.TokenType}.")
        };
    }

    public override void Write(Utf8JsonWriter writer, DateTimeOffset value, JsonSerializerOptions options)
    {
        writer.WriteNumberValue(TimeHelper.ToUnixMilliseconds(value));
    }
}

public sealed class UnixMillisecondsNullableDateTimeOffsetConverter : JsonConverter<DateTimeOffset?>
{
    public override DateTimeOffset? Read(ref Utf8JsonReader reader, Type typeToConvert, JsonSerializerOptions options)
    {
        if (reader.TokenType == JsonTokenType.Null)
            return null;

        return reader.TokenType switch
        {
            JsonTokenType.Number => TimeHelper.FromUnixMilliseconds(reader.GetInt64()),
            JsonTokenType.String => DateTimeOffset.Parse(
                reader.GetString() ?? throw new JsonException("Date string cannot be null.")),
            _ => throw new JsonException($"Expected number, string, or null for unix milliseconds, got {reader.TokenType}.")
        };
    }

    public override void Write(Utf8JsonWriter writer, DateTimeOffset? value, JsonSerializerOptions options)
    {
        if (value is null)
        {
            writer.WriteNullValue();
            return;
        }

        writer.WriteNumberValue(TimeHelper.ToUnixMilliseconds(value.Value));
    }
}

public sealed class UnixMillisecondsDateOnlyConverter : JsonConverter<DateOnly>
{
    public override DateOnly Read(ref Utf8JsonReader reader, Type typeToConvert, JsonSerializerOptions options)
    {
        return reader.TokenType switch
        {
            JsonTokenType.Number => TimeHelper.FromUnixMillisecondsToDateOnly(reader.GetInt64()),
            JsonTokenType.String => DateOnly.Parse(
                reader.GetString() ?? throw new JsonException("Date string cannot be null.")),
            _ => throw new JsonException($"Expected number or string for unix milliseconds, got {reader.TokenType}.")
        };
    }

    public override void Write(Utf8JsonWriter writer, DateOnly value, JsonSerializerOptions options)
    {
        writer.WriteNumberValue(TimeHelper.ToUnixMilliseconds(value));
    }
}

public sealed class UnixMillisecondsNullableDateOnlyConverter : JsonConverter<DateOnly?>
{
    public override DateOnly? Read(ref Utf8JsonReader reader, Type typeToConvert, JsonSerializerOptions options)
    {
        if (reader.TokenType == JsonTokenType.Null)
            return null;

        return reader.TokenType switch
        {
            JsonTokenType.Number => TimeHelper.FromUnixMillisecondsToDateOnly(reader.GetInt64()),
            JsonTokenType.String => DateOnly.Parse(
                reader.GetString() ?? throw new JsonException("Date string cannot be null.")),
            _ => throw new JsonException($"Expected number, string, or null for unix milliseconds, got {reader.TokenType}.")
        };
    }

    public override void Write(Utf8JsonWriter writer, DateOnly? value, JsonSerializerOptions options)
    {
        if (value is null)
        {
            writer.WriteNullValue();
            return;
        }

        writer.WriteNumberValue(TimeHelper.ToUnixMilliseconds(value.Value));
    }
}
