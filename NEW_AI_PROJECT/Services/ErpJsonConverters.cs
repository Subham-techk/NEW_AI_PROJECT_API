using System.Globalization;
using System.Text.Json;
using System.Text.Json.Serialization;

namespace NEW_AI_PROJECT.Services;

/// <summary>
/// The UI sends dates as "YYYY-MM-DD" and an empty date as "". They are stored as real DATE columns,
/// so "" (or null) becomes NULL on the way in and "" again on the way out.
/// </summary>
public class EmptyStringDateConverter : JsonConverter<DateOnly?>
{
    private const string Format = "yyyy-MM-dd";

    public override bool HandleNull => true;

    public override DateOnly? Read(ref Utf8JsonReader reader, Type typeToConvert, JsonSerializerOptions options)
    {
        if (reader.TokenType == JsonTokenType.Null)
            return null;

        var text = reader.TokenType == JsonTokenType.String ? reader.GetString() : null;
        if (string.IsNullOrWhiteSpace(text))
            return text is null ? throw new JsonException("A date must be text in the form YYYY-MM-DD.") : null;

        // A full date-time ("2026-04-01T10:30") is accepted too; only its date part is kept.
        var datePart = text.Length > Format.Length ? text[..Format.Length] : text;

        return DateOnly.TryParseExact(datePart, Format, CultureInfo.InvariantCulture, DateTimeStyles.None, out var date)
            ? date
            : throw new JsonException($"'{text}' is not a date in the form YYYY-MM-DD.");
    }

    public override void Write(Utf8JsonWriter writer, DateOnly? value, JsonSerializerOptions options) =>
        writer.WriteStringValue(value?.ToString(Format, CultureInfo.InvariantCulture) ?? "");
}

/// <summary>
/// Amounts: a cleared number box arrives as null and is read as 0. On the way out, the trailing zeros of
/// the DECIMAL(18,4) column are dropped (1500.0000 is sent as 1500).
/// </summary>
public class AmountConverter : JsonConverter<decimal>
{
    public override bool HandleNull => true;

    public override decimal Read(ref Utf8JsonReader reader, Type typeToConvert, JsonSerializerOptions options) => reader.TokenType switch
    {
        JsonTokenType.Null => 0m,
        JsonTokenType.Number => reader.GetDecimal(),
        JsonTokenType.String when string.IsNullOrWhiteSpace(reader.GetString()) => 0m,
        JsonTokenType.String when decimal.TryParse(reader.GetString(), NumberStyles.Number, CultureInfo.InvariantCulture, out var value) => value,
        _ => throw new JsonException("A number was expected.")
    };

    public override void Write(Utf8JsonWriter writer, decimal value, JsonSerializerOptions options) =>
        writer.WriteRawValue(value.ToString("0.####", CultureInfo.InvariantCulture));
}

/// <summary>Whole numbers (days, packages, year): null is read as 0 and a fraction is rounded.</summary>
public class WholeNumberConverter : JsonConverter<int>
{
    public override bool HandleNull => true;

    public override int Read(ref Utf8JsonReader reader, Type typeToConvert, JsonSerializerOptions options)
    {
        decimal value = reader.TokenType switch
        {
            JsonTokenType.Null => 0m,
            JsonTokenType.Number => reader.GetDecimal(),
            JsonTokenType.String when string.IsNullOrWhiteSpace(reader.GetString()) => 0m,
            JsonTokenType.String when decimal.TryParse(reader.GetString(), NumberStyles.Number, CultureInfo.InvariantCulture, out var parsed) => parsed,
            _ => throw new JsonException("A number was expected.")
        };

        return value is >= int.MinValue and <= int.MaxValue
            ? (int)Math.Round(value, MidpointRounding.AwayFromZero)
            : throw new JsonException("The number is too large.");
    }

    public override void Write(Utf8JsonWriter writer, int value, JsonSerializerOptions options) => writer.WriteNumberValue(value);
}
