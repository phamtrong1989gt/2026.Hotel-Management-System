using System.Globalization;
using System.Text.Json;
using System.Text.Json.Serialization;

namespace App.Modules.PMS.Application.HotelLink;

/// <summary>Ngày <c>yyyy-MM-dd</c> (phần giờ phía sau, nếu có, bị bỏ); chuỗi trống = không có.</summary>
public sealed class HotelLinkDateConverter : JsonConverter<DateOnly?>
{
    public const string Format = "yyyy-MM-dd";

    public override DateOnly? Read(ref Utf8JsonReader reader, Type typeToConvert, JsonSerializerOptions options)
    {
        if (reader.TokenType == JsonTokenType.Null)
            return null;
        var text = reader.TokenType == JsonTokenType.String ? reader.GetString() : null;
        if (text is { Length: 0 })
            return null;
        if (text is { Length: >= 10 } && DateOnly.TryParseExact(text[..10], Format, CultureInfo.InvariantCulture, DateTimeStyles.None, out var date))
            return date;
        throw new JsonException("Ngày không đọc được");
    }

    public override void Write(Utf8JsonWriter writer, DateOnly? value, JsonSerializerOptions options)
    {
        if (value is { } date)
            writer.WriteStringValue(date.ToString(Format, CultureInfo.InvariantCulture));
        else
            writer.WriteNullValue();
    }
}
