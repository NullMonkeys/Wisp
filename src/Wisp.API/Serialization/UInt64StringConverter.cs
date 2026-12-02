using System.Globalization;
using System.Text.Json;
using System.Text.Json.Serialization;

namespace Wisp.API.Serialization;

/// <summary>
/// Writes <see cref="ulong"/> (Discord snowflakes) as JSON strings, since they don't fit in a JavaScript number
/// </summary>
internal sealed class UInt64StringConverter : JsonConverter<ulong>
{
    public override ulong Read(ref Utf8JsonReader reader, Type typeToConvert, JsonSerializerOptions options)
    {
        if (reader.TokenType == JsonTokenType.Number)
        {
            return reader.GetUInt64();
        }

        return ulong.TryParse(reader.GetString(), NumberStyles.None, CultureInfo.InvariantCulture, out var value)
            ? value
            : throw new JsonException("Expected an unsigned 64-bit integer.");
    }

    public override void Write(Utf8JsonWriter writer, ulong value, JsonSerializerOptions options)
    {
        writer.WriteStringValue(value.ToString(CultureInfo.InvariantCulture));
    }
}
