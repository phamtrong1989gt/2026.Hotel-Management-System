using System.Globalization;
using System.Text.Json;
using System.Text.Json.Serialization;

namespace App.Modules.PMS.Application.HotelLink;

/// <summary>Số của Hotel Link có lúc tới dạng chuỗi; chuỗi trống = không có. Chữ không phải số ⇒ lỗi (không đoán).</summary>
public sealed class HotelLinkNumberConverter : JsonConverter<decimal?>
{
    public override decimal? Read(ref Utf8JsonReader reader, Type typeToConvert, JsonSerializerOptions options)
    {
        if (reader.TokenType == JsonTokenType.Null)
            return null;
        if (reader.TokenType == JsonTokenType.Number)
            return reader.GetDecimal();
        if (reader.TokenType == JsonTokenType.String)
        {
            var text = reader.GetString();
            if (string.IsNullOrWhiteSpace(text))
                return null;
            if (decimal.TryParse(text, NumberStyles.Number, CultureInfo.InvariantCulture, out var value))
                return value;
        }

        throw new JsonException("Giá trị số không đọc được");
    }

    public override void Write(Utf8JsonWriter writer, decimal? value, JsonSerializerOptions options)
    {
        if (value is { } number)
            writer.WriteNumberValue(number);
        else
            writer.WriteNullValue();
    }
}
