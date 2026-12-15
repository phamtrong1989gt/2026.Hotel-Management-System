using System.Diagnostics.CodeAnalysis;
using System.Net;
using System.Text;
using System.Text.Encodings.Web;
using System.Text.Json;
using System.Text.RegularExpressions;
using App.Modules.PMS.Application.DTO;
using App.Modules.PMS.Domain;

namespace App.Modules.PMS.Application;

/// <summary>
/// Luật thuần của nguồn tra cứu mã số thuế (quyết định EInvoice #41): địa chỉ https, chỗ điền <c>{mst}</c>, header gửi kèm, đọc đường dẫn JSON. Không đọc / ghi gì.
/// </summary>
public static partial class EInvoiceTaxLookupRules
{
    /// <summary>Chỗ điền mã số thuế trong địa chỉ / thân.</summary>
    public const string CodeSlot = "{mst}";

    /// <summary>Số nguồn tối đa. [AI-PROPOSED]</summary>
    public const int MaxSources = 10;

    /// <summary>Số header tối đa của một nguồn. [AI-PROPOSED]</summary>
    public const int MaxHeaders = 10;

    /// <summary>Độ dài tối đa tên header.</summary>
    public const int HeaderNameMax = 100;

    /// <summary>Độ dài tối đa giá trị header.</summary>
    public const int HeaderValueMax = 500;

    /// <summary>Số ký tự tối đa của phản hồi trả về màn «Gọi thử».</summary>
    public const int ResponseTextMax = 20000;

    /// <summary>Số trường lá tối đa trả về màn «Gọi thử».</summary>
    public const int PathsMax = 200;

    /// <summary>Số ký tự tối đa của một giá trị trả về.</summary>
    public const int ValueMax = 500;

    /// <summary>Số giây tối đa cho CẢ vòng tra cứu qua các nguồn (mỗi nguồn còn có thời gian chờ riêng).</summary>
    public const int LookupTotalSeconds = 20;

    /// <summary>Cổng được phép gọi ra (chỉ HTTPS chuẩn và cổng phụ phổ biến) — cùng luật lúc lưu và lúc nối.</summary>
    public static readonly IReadOnlySet<int> AllowedPorts = new HashSet<int> { 443, 8443 };

    /// <summary>Thay cho giá trị khoá nếu nguồn gửi trả lại.</summary>
    public const string Redacted = "***";

    public const string FieldUrl = "Url";
    public const string FieldBody = "Body";
    public const string FieldHeaders = "Headers";
    public const string FieldTaxCode = "TaxCode";
    public const string FieldName = "Name";

    public const string MsgTaxCodeRequired = "Nhập mã số thuế cần tra cứu";
    public const string MsgTaxCodeFormat = "Mã số thuế phải gồm 10 hoặc 13 chữ số";
    public const string MsgUrlHttps = "Địa chỉ gọi phải bắt đầu bằng https://";
    public const string MsgUrlBlocked = "Địa chỉ gọi phải là máy chủ công khai trên Internet";
    public const string MsgNeedSlot = "Địa chỉ gọi (hoặc nội dung gửi của POST) phải có chỗ điền {mst}";
    public const string MsgHeaderName = "Tên khoá gửi kèm không hợp lệ: {0}";
    public const string MsgHeaderValue = "Giá trị của khoá «{0}» không hợp lệ (tối đa 500 ký tự, không dấu)";
    public const string MsgHeaderRetype = "Nhập lại giá trị của khoá «{0}»";
    public const string MsgHeaderRetypeChanged = "Đã đổi cách gọi, địa chỉ hoặc nội dung gửi nên phải nhập lại giá trị của khoá «{0}» (khoá đã lưu không tự gửi sang lời gọi mới)";
    public const string MsgHeaderRetypeOrigin = "Đã đổi sang máy chủ khác nên phải nhập lại giá trị của khoá «{0}» (khoá đã lưu không tự gửi sang máy chủ mới)";
    public const string MsgUrlPort = "Địa chỉ gọi chỉ được dùng cổng 443 hoặc 8443";
    public const string MsgLookupTimeout = "Tra cứu quá thời gian cho phép, vui lòng thử lại hoặc nhập tay";
    public const string MsgHeaderDuplicate = "Khoá gửi kèm bị trùng: {0}";
    public const string MsgHeaderTooMany = "Chỉ được khai tối đa 10 khoá gửi kèm";
    public const string MsgHeaderTooLong = "Tổng độ dài các khoá gửi kèm quá lớn";
    public const string MsgSourceUnreadable = "Không đọc được khoá đã lưu của nguồn tra cứu, vui lòng nhập lại khoá";
    public const string MsgTooManySources = "Chỉ được khai tối đa 10 nguồn tra cứu";
    public const string MsgSourceNotFound = "Nguồn tra cứu không còn tồn tại";
    public const string MsgNoSource = "Chưa cấu hình nguồn tra cứu mã số thuế đang bật";
    public const string MsgNotFound = "Không tìm thấy thông tin của mã số thuế này, vui lòng nhập tay";
    public const string MsgCallFailed = "Không gọi được nguồn tra cứu, vui lòng thử lại hoặc nhập tay";
    public const string MsgBlocked = "Địa chỉ không được phép gọi (chỉ https tới máy chủ công khai)";
    public const string MsgTimeout = "Nguồn không phản hồi trong thời gian chờ";
    public const string MsgConnect = "Không kết nối được tới nguồn";
    public const string MsgTooLarge = "Phản hồi của nguồn quá lớn";
    public const string MsgNotJson = "Phản hồi của nguồn không phải JSON";
    public const string MsgHttpStatus = "Nguồn trả mã lỗi {0}";

    private static readonly HashSet<string> _forbiddenHeaders = new(StringComparer.OrdinalIgnoreCase)
    {
        "Host", "Content-Length", "Transfer-Encoding", "Connection", "Upgrade", "Expect", "TE", "Trailer", "Keep-Alive", "Proxy-Authorization", "Proxy-Connection",
    };

    // Đuôi tên miền nội bộ: phân giải được ở mạng riêng / mDNS / giả lập; không có trên Internet công khai.
    private static readonly string[] _internalSuffixes =
    [
        "localhost", "local", "internal", "lan", "intranet", "corp", "home", "localdomain", "home.arpa", "in-addr.arpa", "ip6.arpa",
    ];

    private static readonly JsonSerializerOptions _pretty = new() { WriteIndented = true, Encoder = JavaScriptEncoder.UnsafeRelaxedJsonEscaping };

    [GeneratedRegex(@"^[!#$%&'*+\-.^_`|~0-9A-Za-z]{1,100}$")]
    private static partial Regex HeaderNameRegex();

    /// <summary>Bỏ khoảng trắng đầu cuối và giữa; rỗng ⇒ null.</summary>
    public static string? NormalizeTaxCode(string? taxCode)
    {
        var value = string.Concat((taxCode ?? string.Empty).Where(c => !char.IsWhiteSpace(c)));
        return value.Length == 0 ? null : value;
    }

    /// <summary>Câu lỗi của mã số thuế, hoặc null khi đúng (10 hoặc 13 chữ số, được có gạch nối — cùng luật hoá đơn R-09-01-25).</summary>
    public static string? CheckTaxCode(string? normalized)
    {
        if (normalized is null)
            return MsgTaxCodeRequired;
        return normalized.All(c => char.IsAsciiDigit(c) || c == '-') && EInvoiceLineBuilder.IsTaxCodeFormatOk(normalized) ? null : MsgTaxCodeFormat;
    }

    /// <summary>Địa chỉ khai có dạng https tuyệt đối, không kèm tài khoản trong địa chỉ.</summary>
    public static bool IsHttpsUrl(string? url)
        => !string.IsNullOrWhiteSpace(url)
           && !url.Any(char.IsWhiteSpace)
           && Uri.TryCreate(url.Replace(CodeSlot, "0", StringComparison.Ordinal), UriKind.Absolute, out var uri)
           && uri.Scheme == Uri.UriSchemeHttps
           && string.IsNullOrEmpty(uri.UserInfo);

    /// <summary>
    /// Máy chủ của địa chỉ là TÊN MIỀN công khai: không phải địa chỉ IP viết thẳng (kể cả dạng số thập phân / hệ 16), không phải localhost, tên một nhãn (tên máy nội bộ)
    /// hay đuôi nội bộ (.local, .internal, .lan …) — những tên đó không cần (hoặc không đi qua) DNS công khai nên lớp kiểm IP sau phân giải không bảo vệ được.
    /// </summary>
    public static bool IsPublicHostName(string? url)
    {
        if (!TryParseAddress(url, out var uri) || uri.HostNameType is UriHostNameType.IPv4 or UriHostNameType.IPv6)
            return false;
        var host = uri.IdnHost.TrimEnd('.').ToLowerInvariant();
        if (host.Length == 0 || !host.Contains('.') || IPAddress.TryParse(host, out _))
            return false;
        var labels = host.Split('.');
        if (labels[^1].All(char.IsAsciiDigit))
            return false;   // đuôi toàn số (999.999.0.1, 1.2.3.4.5) — không phải tên miền thật
        return !_internalSuffixes.Any(s => host == s || host.EndsWith("." + s, StringComparison.Ordinal));
    }

    /// <summary>Cổng của địa chỉ nằm trong <see cref="AllowedPorts"/> (không ghi cổng = 443).</summary>
    public static bool IsAllowedPort(string? url) => TryParseAddress(url, out var uri) && AllowedPorts.Contains(uri.Port);

    /// <summary>Hai lời gọi GIỐNG HỆT nhau (cách gọi, địa chỉ từng ký tự, nội dung gửi) — điều kiện DUY NHẤT để dùng lại khoá đã lưu; đổi bất kỳ chỗ nào ⇒ nhập lại khoá.</summary>
    public static bool SameCall(EInvoiceTaxLookupMethod storedMethod, string? storedUrl, string? storedBody, EInvoiceTaxLookupMethod method, string? url, string? body)
        => storedMethod == method
           && string.Equals((storedUrl ?? string.Empty).Trim(), (url ?? string.Empty).Trim(), StringComparison.Ordinal)
           && string.Equals(NullIfBlank(storedBody), NullIfBlank(body), StringComparison.Ordinal);

    /// <summary>Bỏ khoảng trắng đầu cuối; rỗng ⇒ null.</summary>
    public static string? NullIfBlank(string? value) => string.IsNullOrWhiteSpace(value) ? null : value.Trim();

    /// <summary>Có chỗ điền mã số thuế ở địa chỉ, hoặc ở thân khi POST.</summary>
    public static bool HasCodeSlot(EInvoiceTaxLookupMethod method, string url, string? body)
        => url.Contains(CodeSlot, StringComparison.Ordinal)
           || (method == EInvoiceTaxLookupMethod.Post && (body?.Contains(CodeSlot, StringComparison.Ordinal) ?? false));

    /// <summary>Mã số thuế không nằm trong phần máy chủ của địa chỉ (chỉ đường dẫn / tham số) — không để người tra cứu đổi được nơi gọi.</summary>
    public static bool IsSlotOutsideHost(string url)
    {
        var scheme = url.IndexOf("://", StringComparison.Ordinal);
        if (scheme < 0)
            return false;
        var pathStart = url.IndexOfAny(['/', '?', '#'], scheme + 3);
        var authority = pathStart < 0 ? url[(scheme + 3)..] : url[(scheme + 3)..pathStart];
        return !authority.Contains('{') && !authority.Contains('}');
    }

    private static bool TryParseAddress(string? url, [NotNullWhen(true)] out Uri? uri)
    {
        uri = null;
        return !string.IsNullOrWhiteSpace(url) && Uri.TryCreate(url.Replace(CodeSlot, "0", StringComparison.Ordinal), UriKind.Absolute, out uri);
    }

    /// <summary>Điền mã số thuế (mã hoá URL) vào địa chỉ.</summary>
    public static string BuildUrl(string url, string taxCode) => url.Replace(CodeSlot, Uri.EscapeDataString(taxCode), StringComparison.Ordinal);

    /// <summary>Điền mã số thuế (mã hoá chuỗi JSON) vào thân.</summary>
    public static string? BuildBody(string? body, string taxCode)
        => body?.Replace(CodeSlot, JsonEncodedText.Encode(taxCode).ToString(), StringComparison.Ordinal);

    /// <summary>Hai địa chỉ cùng máy chủ đích (giao thức + tên miền + cổng) — điều kiện để dùng lại khoá đã lưu.</summary>
    public static bool SameOrigin(string left, string right)
        => Uri.TryCreate(left.Replace(CodeSlot, "0", StringComparison.Ordinal), UriKind.Absolute, out var a)
           && Uri.TryCreate(right.Replace(CodeSlot, "0", StringComparison.Ordinal), UriKind.Absolute, out var b)
           && Uri.Compare(a, b, UriComponents.SchemeAndServer, UriFormat.Unescaped, StringComparison.OrdinalIgnoreCase) == 0;

    /// <summary>
    /// Ghép danh sách header sẽ dùng: giá trị trống = giữ khoá đã lưu cùng tên (<paramref name="stored"/> — chỉ truyền khi cùng máy chủ đích).
    /// Trả về (danh sách, null) hoặc (null, câu lỗi). Câu lỗi chỉ nêu TÊN khoá, không bao giờ nêu giá trị.
    /// </summary>
    public static (List<EInvoiceTaxLookupHeader>? Headers, string? Error) MergeHeaders(
        IReadOnlyList<(string? Name, string? Value)> inputs, IReadOnlyList<EInvoiceTaxLookupHeader> stored, string retypeFormat = MsgHeaderRetype)
    {
        if (inputs.Count > MaxHeaders)
            return (null, MsgHeaderTooMany);

        var result = new List<EInvoiceTaxLookupHeader>(inputs.Count);
        foreach (var (rawName, rawValue) in inputs)
        {
            var name = (rawName ?? string.Empty).Trim();
            if (!HeaderNameRegex().IsMatch(name) || _forbiddenHeaders.Contains(name))
                return (null, string.Format(MsgHeaderName, name.Length > HeaderNameMax ? name[..HeaderNameMax] : name));
            if (result.Exists(h => string.Equals(h.Name, name, StringComparison.OrdinalIgnoreCase)))
                return (null, string.Format(MsgHeaderDuplicate, name));

            var value = (rawValue ?? string.Empty).Trim();
            if (value.Length == 0)
            {
                value = stored.FirstOrDefault(h => string.Equals(h.Name, name, StringComparison.OrdinalIgnoreCase))?.Value ?? string.Empty;
                if (value.Length == 0)
                    return (null, string.Format(retypeFormat, name));
            }

            if (value.Length > HeaderValueMax || value.Any(c => c < 0x20 || c > 0x7E))
                return (null, string.Format(MsgHeaderValue, name));
            result.Add(new EInvoiceTaxLookupHeader(name, value));
        }

        return (result, null);
    }

    /// <summary>Danh sách header ⇒ chuỗi JSON để mã hoá khi lưu; rỗng ⇒ null.</summary>
    public static string? SerializeHeaders(IReadOnlyList<EInvoiceTaxLookupHeader> headers)
        => headers.Count == 0 ? null : JsonSerializer.Serialize(headers);

    /// <summary>Chuỗi JSON đã giải mã ⇒ danh sách header; rỗng / hỏng ⇒ danh sách trống.</summary>
    public static List<EInvoiceTaxLookupHeader> ParseHeaders(string? json)
    {
        if (string.IsNullOrWhiteSpace(json))
            return [];
        try
        {
            return JsonSerializer.Deserialize<List<EInvoiceTaxLookupHeader>>(json) ?? [];
        }
        catch (JsonException)
        {
            return [];
        }
    }

    /// <summary>Chuỗi header đã tuần tự có vừa cột mã hoá không.</summary>
    public static bool FitsColumn(string? json, int maxPlainBytes) => json is null || Encoding.UTF8.GetByteCount(json) <= maxPlainBytes;

    /// <summary>Đọc giá trị của đường dẫn <c>a.b.0.c</c>; không có hoặc không phải giá trị đơn ⇒ null.</summary>
    public static string? ReadPath(JsonElement root, string? path)
    {
        if (string.IsNullOrWhiteSpace(path))
            return null;
        var current = root;
        foreach (var segment in path.Trim().Split('.'))
        {
            if (current.ValueKind == JsonValueKind.Object && current.TryGetProperty(segment, out var property))
                current = property;
            else if (current.ValueKind == JsonValueKind.Array && int.TryParse(segment, out var index) && index >= 0 && index < current.GetArrayLength())
                current = current[index];
            else
                return null;
        }

        return Scalar(current);
    }

    /// <summary>Mọi trường lá của kết quả JSON (cho ô chọn «Lấy từ trường»).</summary>
    public static List<EInvoiceTaxLookupPathDTO> Flatten(JsonElement root)
    {
        var result = new List<EInvoiceTaxLookupPathDTO>();
        Walk(root, string.Empty, result, 0);
        return result;
    }

    /// <summary>JSON viết thụt dòng, cắt ở <see cref="ResponseTextMax"/> ký tự.</summary>
    public static string Pretty(JsonElement root) => Cut(JsonSerializer.Serialize(root, _pretty), ResponseTextMax);

    /// <summary>Che mọi giá trị khoá đã gửi nếu nguồn trả ngược lại.</summary>
    public static string Redact(string text, IEnumerable<EInvoiceTaxLookupHeader> headers)
    {
        foreach (var header in headers.Where(h => h.Value.Length >= 4).OrderByDescending(h => h.Value.Length))
            text = text.Replace(header.Value, Redacted, StringComparison.Ordinal);
        return text;
    }

    /// <summary>Cắt chuỗi.</summary>
    public static string Cut(string value, int max) => value.Length <= max ? value : value[..max];

    private static string? Scalar(JsonElement element) => element.ValueKind switch
    {
        JsonValueKind.String => element.GetString(),
        JsonValueKind.Number => element.GetRawText(),
        JsonValueKind.True => "true",
        JsonValueKind.False => "false",
        _ => null,
    };

    private static void Walk(JsonElement element, string prefix, List<EInvoiceTaxLookupPathDTO> result, int depth)
    {
        if (result.Count >= PathsMax || depth > 8)
            return;
        switch (element.ValueKind)
        {
            case JsonValueKind.Object:
                foreach (var property in element.EnumerateObject())
                    Walk(property.Value, prefix.Length == 0 ? property.Name : $"{prefix}.{property.Name}", result, depth + 1);
                break;
            case JsonValueKind.Array:
                var index = 0;
                foreach (var item in element.EnumerateArray().Take(20))
                    Walk(item, prefix.Length == 0 ? $"{index++}" : $"{prefix}.{index++}", result, depth + 1);
                break;
            default:
                if (prefix.Length > 0)
                    result.Add(new EInvoiceTaxLookupPathDTO { Path = prefix, Value = Cut(Scalar(element) ?? "null", ValueMax) });
                break;
        }
    }
}
