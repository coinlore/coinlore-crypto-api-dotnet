using System.Buffers;
using System.Globalization;
using System.Text;
using System.Text.Json;
using System.Text.Json.Serialization;

namespace CoinLore.CryptoApi;

/// <summary>
/// Reads a decimal from a JSON string or number. The API sends prices, volumes and supplies as
/// decimal strings; <see cref="decimal"/> holds them exactly to 28 significant digits. A value
/// outside decimal's range (about ±7.9e28), or one that is not a number, reads as null.
/// </summary>
internal sealed class FlexibleDecimalConverter : JsonConverter<decimal?>
{
    public override bool HandleNull => true;

    public override decimal? Read(ref Utf8JsonReader reader, Type typeToConvert, JsonSerializerOptions options)
    {
        switch (reader.TokenType)
        {
            case JsonTokenType.Null:
                return null;
            case JsonTokenType.Number:
                return reader.TryGetDecimal(out var number) ? number : Parse(Raw(ref reader));
            case JsonTokenType.String:
                return Parse(reader.GetString());
            default:
                reader.Skip();
                return null;
        }
    }

    public override void Write(Utf8JsonWriter writer, decimal? value, JsonSerializerOptions options)
    {
        if (value is null)
        {
            writer.WriteNullValue();
        }
        else
        {
            writer.WriteStringValue(value.Value.ToString(CultureInfo.InvariantCulture));
        }
    }

    private static decimal? Parse(string? text) =>
        decimal.TryParse(text, NumberStyles.Float, CultureInfo.InvariantCulture, out var value) ? value : null;

    private static string Raw(ref Utf8JsonReader reader) =>
        Encoding.UTF8.GetString(reader.HasValueSequence ? reader.ValueSequence.ToArray() : reader.ValueSpan.ToArray());
}

/// <summary>Reads JSON null as the type's default, so a null count or flag does not fail a whole response.</summary>
internal sealed class NullAsDefaultConverter<T> : JsonConverter<T> where T : struct
{
    public override bool HandleNull => true;

    public override T Read(ref Utf8JsonReader reader, Type typeToConvert, JsonSerializerOptions options)
    {
        if (reader.TokenType == JsonTokenType.Null)
        {
            return default;
        }
        return JsonSerializer.Deserialize<T>(ref reader, Plain)!;
    }

    public override void Write(Utf8JsonWriter writer, T value, JsonSerializerOptions options) =>
        JsonSerializer.Serialize(writer, value, Plain);

    private static readonly JsonSerializerOptions Plain = new() { NumberHandling = JsonNumberHandling.AllowReadingFromString };
}

internal static class JsonDefaults
{
    public static readonly JsonSerializerOptions Options = new()
    {
        NumberHandling = JsonNumberHandling.AllowReadingFromString,
        Converters =
        {
            new FlexibleDecimalConverter(),
            new NullAsDefaultConverter<int>(),
            new NullAsDefaultConverter<long>(),
            new NullAsDefaultConverter<bool>(),
        },
    };
}
