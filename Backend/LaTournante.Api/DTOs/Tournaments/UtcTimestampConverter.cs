using System.Globalization;
using System.Text.Json;
using System.Text.Json.Serialization;

namespace LaTournante.Api.DTOs.Tournaments;

// Le formulaire envoie datetime-local sans décalage. L'interprétation UTC est identique sous Windows et Docker.
public sealed class UtcTimestampConverter : JsonConverter<DateTimeOffset?>
{
    public override DateTimeOffset? Read(ref Utf8JsonReader reader, Type typeToConvert, JsonSerializerOptions options)
    {
        if (reader.TokenType == JsonTokenType.Null) return null;
        if (reader.TokenType != JsonTokenType.String || !DateTimeOffset.TryParse(reader.GetString(),
                CultureInfo.InvariantCulture, DateTimeStyles.AssumeUniversal, out var timestamp))
            throw new JsonException("Date invalide.");
        return timestamp;
    }
    public override void Write(Utf8JsonWriter writer, DateTimeOffset? value, JsonSerializerOptions options)
    {
        if (value.HasValue) writer.WriteStringValue(value.Value);
        else writer.WriteNullValue();
    }
}
