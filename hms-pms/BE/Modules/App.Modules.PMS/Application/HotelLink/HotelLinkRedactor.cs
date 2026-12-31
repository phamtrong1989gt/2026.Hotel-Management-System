using System.Text.Encodings.Web;
using System.Text.Json;
using System.Text.Json.Nodes;
using System.Text.RegularExpressions;

namespace App.Modules.PMS.Application.HotelLink;

/// <summary>
/// MỘT chỗ duy nhất che bí mật và dữ liệu khách trước khi bất kỳ chữ nào của Hotel Link đi vào log hay nhật ký (R-16-01-4).
/// Thân JSON: che theo TÊN trường, che bí mật và email nằm ngay trong tên trường, rồi che trong từng giá trị (thay cả giá trị bằng chuỗi nên thân vẫn là JSON); chữ tự do: che email, dãy số dài và đúng các giá trị bí mật được đưa vào; thân trông như JSON mà đọc không được thì bỏ cả thân.
/// Che hai lần ra cùng kết quả.
/// </summary>
public static partial class HotelLinkRedactor
{
    public const string Mask = "***";

    private static readonly HashSet<string> Hidden = new(StringComparer.OrdinalIgnoreCase)
    {
        "Credential", "HotelAuthenticationChannelKey", "Access_token", "Refresh_token", "Token", "Authorization", "Password",
        "Guests", "Guest", "GuestName", "FirstName", "LastName", "FullName", "Title", "Email", "Phone", "Mobile", "Address", "City", "State", "Country", "CountryCode",
        "PostalCode", "Nationality", "SpecialRequest", "SpecialRequests", "Remark", "Remarks", "Note", "Notes", "Comment", "Comments",
        "CreditCard", "CardNumber", "CardHolder", "PaymentCard",
    };

    // Trường mà dãy số dài là mã phòng / mã đơn hoặc tiền, không phải số điện thoại hay số giấy tờ. «Rooms» · «Bookings» là danh sách mã ở lệnh gửi đi.
    private static readonly HashSet<string> NumbersKept = new(StringComparer.OrdinalIgnoreCase)
    {
        "RoomId", "RoomCode", "Rooms", "BookingId", "ExtBookingRef", "Bookings",
        "Amount", "Deposit", "TaxFee", "TaxFeeOnArrival", "Discount", "PaymentFee", "Rate",
    };

    private static readonly JsonSerializerOptions Output = new() { Encoder = JavaScriptEncoder.UnsafeRelaxedJsonEscaping };

    public static string? Redact(string? text, params string?[] secrets)
    {
        if (string.IsNullOrEmpty(text))
            return text;

        var trimmed = text.TrimStart();
        if (trimmed.StartsWith('{') || trimmed.StartsWith('['))
        {
            try
            {
                return Walk(JsonNode.Parse(text), null, secrets)?.ToJsonString(Output) ?? string.Empty;
            }
            catch (Exception ex) when (ex is JsonException or ArgumentException)
            {
                return $"(nội dung không đọc được, {text.Length} ký tự)";
            }
        }

        // Trang HTML hay chữ không phải JSON: không giữ thân, chỉ giữ độ dài.
        return trimmed.StartsWith('<') ? $"(nội dung không đọc được, {text.Length} ký tự)" : Text(text, secrets, maskNumbers: true);
    }

    private static JsonNode? Walk(JsonNode? node, string? name, string?[] secrets)
    {
        switch (node)
        {
            case JsonObject obj:
                foreach (var key in obj.Select(x => x.Key).ToList())
                {
                    if (Hidden.Contains(key))
                        obj[key] = Mask;
                    else
                        Replace(obj[key], Walk(obj[key], key, secrets), x => obj[key] = x);
                    var safe = Text(key, secrets, maskNumbers: false);
                    if (safe == key)
                        continue;
                    var child = obj[key];
                    obj.Remove(key);
                    while (obj.ContainsKey(safe))
                        safe += "*";
                    obj[safe] = child;
                }
                return obj;
            case JsonArray array:
                for (var i = 0; i < array.Count; i++)
                {
                    var index = i;
                    Replace(array[index], Walk(array[index], name, secrets), x => array[index] = x);
                }
                return array;
            case JsonValue value when value.GetValueKind() == JsonValueKind.String:
                var original = value.GetValue<string>();
                var maskNumbers = !(name is not null && NumbersKept.Contains(name)) && !Money().IsMatch(original);
                var redacted = Text(original, secrets, maskNumbers);
                return redacted == original ? value : JsonValue.Create(redacted);
            case JsonValue value when value.GetValueKind() == JsonValueKind.Number && !(name is not null && NumbersKept.Contains(name)) && LongInteger().IsMatch(value.ToJsonString()):
                return JsonValue.Create(Mask);
            default:
                return node;
        }
    }

    private static void Replace(JsonNode? before, JsonNode? after, Action<JsonNode?> set)
    {
        if (!ReferenceEquals(before, after))
            set(after);
    }

    private static string Text(string text, string?[] secrets, bool maskNumbers)
    {
        foreach (var secret in secrets)
        {
            if (!string.IsNullOrWhiteSpace(secret) && secret.Length >= 3)
                text = text.Replace(secret, Mask, StringComparison.Ordinal);
        }

        text = Email().Replace(text, Mask);
        return maskNumbers ? LongNumber().Replace(text, Mask) : text;
    }

    // Cả chuỗi là một số thập phân ⇒ tiền (vd «150000000.00»).
    [GeneratedRegex(@"^-?\d+\.\d{1,4}$")]
    private static partial Regex Money();

    // Số nguyên dài ở trường lạ: có thể là điện thoại hay số giấy tờ gửi dạng số.
    [GeneratedRegex(@"^-?\d{9,}$")]
    private static partial Regex LongInteger();

    [GeneratedRegex(@"[A-Za-z0-9._%+\-]+@[A-Za-z0-9.\-]+\.[A-Za-z]{2,}")]
    private static partial Regex Email();

    // Số điện thoại / số giấy tờ / số thẻ trong câu chữ tự do; ngày «yyyy-MM-dd» không khớp vì có gạch nối.
    [GeneratedRegex(@"(?<![\w\-.])\+?\d(?:[ ]?\d){8,}(?![\w\-]|\.\d)")]
    private static partial Regex LongNumber();
}
