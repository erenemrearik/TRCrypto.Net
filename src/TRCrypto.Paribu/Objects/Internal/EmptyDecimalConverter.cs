using System.Globalization;
using System.Text.Json;

namespace TRCrypto.Paribu.Objects.Internal;

/// <summary>Bos metni <c>null</c> okuyan sayi cevirici.</summary>
/// <remarks>Defterin bir tarafi bosken borsa fiyat yerine <c>""</c> gonderir.</remarks>
internal class EmptyDecimalConverter : JsonConverter<decimal?>
{
    /// <inheritdoc />
    public override decimal? Read(ref Utf8JsonReader reader, Type typeToConvert, JsonSerializerOptions options)
    {
        if (reader.TokenType == JsonTokenType.Number)
            return reader.GetDecimal();

        var text = reader.GetString();
        return string.IsNullOrEmpty(text)
            ? null
            : decimal.Parse(text!, NumberStyles.Any, CultureInfo.InvariantCulture);
    }

    /// <inheritdoc />
    public override void Write(Utf8JsonWriter writer, decimal? value, JsonSerializerOptions options)
        => writer.WriteStringValue(value?.ToString(CultureInfo.InvariantCulture) ?? string.Empty);
}
